using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using CNC26.App;
using CNC26.Core;

static class ReferenzPruefung {
 const string Nullauftrag="NP::::::\n", Fahrwerte="GN:40000:41000:42000:::\n";
 static readonly FahrTempo Werte=new(){G1=40000,G2=41000,G3=42000};
 sealed class Port : IGerPort {
  readonly ConcurrentQueue<string> rx=new();
  public readonly ConcurrentQueue<string> Tx=new();
  public bool StartAnfrage,FalscheQuittung;
  public int Firmware=73, Zustand=-1;
  public bool GrenzantwortFehlt,StoppantwortSpaeter,OhneRueckfahrt,VorbereitungAntwortFehlt;
  public void Oeffnen(){}
  public void EingangLeeren()=>rx.Clear();
  public void Dispose(){}
  public string EmpfangLesen()=>rx.TryDequeue(out var text)?text:"";
  public void Antwort(string text)=>rx.Enqueue(text);
  public void Senden(string text){
   Tx.Enqueue(text);
   if(text.StartsWith("ID:")) Antwort((StartAnfrage?"GN?: 0: 0: 0: 0::\r\n":"")+$"CNC26:7029:{Firmware}:0:0:IT-BORK:\r\n");
   else if(text.StartsWith("SPINDEL?:")) Antwort("SPINDEL?:0:0:0:0:OK:\r\n");
   else if(text.StartsWith("POS?:")) Antwort("Pos?:1:-40:65:500:OK:\r\n");
   else if(text=="F:::1000:35000::\n") Antwort("E:1:-40:65:1500:OK:\r\n");
   else if(text=="GW?::::::\n"&&Zustand>=0) Antwort($"GW?: {Zustand}:{(OhneRueckfahrt?0:1)}:0:0:OK:\r\n");
   else if(text=="NP:1:::::\n"&&!VorbereitungAntwortFehlt){Zustand=1;Antwort("NP:1:0:0:1500:OK:\r\n");}
   else if(text=="GW::::::\n"&&!GrenzantwortFehlt) Antwort("GW:29990:19990:0:0:OK:\r\n");
   else if(text=="STOP::::::\n"&&!StoppantwortSpaeter) Antwort("E:1:0:0:500:STOP:\r\n");
   else if(text.StartsWith("GN:")){
    var felder=text.Split(':');
    Antwort(FalscheQuittung?$"NG:{felder[3]}:{felder[2]}:0:0:OK:\r\n":$"NG: {felder[1]}: {felder[2]}: {felder[3]}: 0:OK:\r\n");
   }
  }
 }
 sealed class TestForm : Form1 {
  public TestForm(MaschinenVerb verb):base(verb){}
  protected override void OnLoad(EventArgs e){}
  protected override void OnShown(EventArgs e){}
  protected override bool ShowWithoutActivation=>true;
 }
 static void Fordern(bool ok,string text){if(!ok)throw new Exception(text);}
 static MaschinenVerb Verbinden(Port port,bool gBestaetigen=true){
  var verb=new MaschinenVerb((_,_)=>port);
  verb.TempoVorgeben(Werte);
  Task.Run(async()=>{
   var funde=await verb.SuchenAsync(new[]{"COM99"},128000);
   Fordern(!port.Tx.Contains(Fahrwerte),"GN wurde vor der Maschinenauswahl gesendet");
   Fordern(await verb.AuswaehlenAsync(funde.Single()),"Referenz-Testgerät fehlt");
   if(port.StartAnfrage)Fordern(port.Tx.Count(t=>t==Fahrwerte)==1,"GN-Anfrage während der Suche ging verloren");
   if(gBestaetigen)Fordern(await verb.FahrwerteSendenAsync(Werte),"Fahrwerte nicht bestätigt");
  }).GetAwaiter().GetResult();
  port.Tx.Clear();
  return verb;
 }
 const BindingFlags VerbIntern=BindingFlags.Instance|BindingFlags.NonPublic;
 static Task Starten(MaschinenVerb verb,CancellationToken stoppen=default)=>
  (Task)typeof(MaschinenVerb).GetMethod("ReferenzSendenAsync",VerbIntern)!.Invoke(verb,new object[]{verb.Kennung,stoppen})!;
 static bool BezugOffen(MaschinenVerb verb)=>(bool)typeof(MaschinenVerb).GetField("XYBezugNoetig",VerbIntern)!.GetValue(verb)!;
 static void Warten(Func<bool> fertig){
  var uhr=Stopwatch.StartNew();
  while(!fertig()&&uhr.ElapsedMilliseconds<4000){Application.DoEvents();Thread.Sleep(3);}
  Fordern(fertig(),"Nullfahrt-Prüfung hat das erwartete Ereignis nicht erreicht");
 }
 static Task<(int X,int Y,string Fehler)> BereichStarten(MaschinenVerb verb,CancellationToken stoppen=default)=>
  (Task<(int X,int Y,string Fehler)>)typeof(MaschinenVerb).GetMethod("BereichMessenAsync",VerbIntern)!.Invoke(verb,new object[]{verb.Kennung,Werte,stoppen})!;
 static void BereichPruefen(){
  const string Status="GW?::::::\n", Messen="GW::::::\n", Stopp="STOP::::::\n", Vorbereiten="NP:1:::::\n";
  void ZSetzen(MaschinenVerb verb,Port port) {
   verb.TempoVorgeben(new FahrTempo{G1=35000});
   Task.Run(()=>verb.ZAnfahrenAsync(verb.Kennung,100,10,35000,true,CancellationToken.None)).GetAwaiter().GetResult();
   Fordern(verb.ZBereit,"Z-Bezug fehlt vor der Bereichsmessung");
   port.Tx.Clear();
  }
  var bereit=new Port{Firmware=76,Zustand=1};
  using(var verb=Verbinden(bereit,false)){
   ZSetzen(verb,bereit);
   var weg=BereichStarten(verb).WaitAsync(TimeSpan.FromSeconds(3)).GetAwaiter().GetResult();
   Fordern(verb.ZBereit,"Erfolgreiche Grenzfahrt mit bestätigter Z-Rückkehr verwirft den Sitzungsbezug");
   Fordern(weg==(29990,19990,null)&&bereit.Tx.SequenceEqual(new[]{Status,Fahrwerte,Vorbereiten,Status,Messen}),"Ein zuvor bestätigter Nullpunkt wurde wiederverwendet");
  }
  var alt=new Port{Firmware=76,Zustand=1,OhneRueckfahrt=true};
  using(var verb=Verbinden(alt,false)){
   try{BereichStarten(verb).WaitAsync(TimeSpan.FromSeconds(3)).GetAwaiter().GetResult();throw new Exception("BM ohne Rückfahrt hat einen Fahrauftrag erhalten");}
   catch(InvalidOperationException e){Fordern(e.Message.Contains("Rückkehr")&&alt.Tx.SequenceEqual(new[]{Status}),"Fehlende Rückfahrt wird nicht vor der Bewegung erkannt");}
  }
  var ohneRef=new Port{Firmware=76,Zustand=0,VorbereitungAntwortFehlt=true};
  using(var verb=Verbinden(ohneRef,false)){
   var lauf=BereichStarten(verb);
   Warten(()=>ohneRef.Tx.Contains(Vorbereiten));
   ohneRef.Antwort("E:1:0:0:500:OK:\r\nNP:1:0");
   Fordern(!lauf.Wait(100)&&!ohneRef.Tx.Contains(Messen),"Grenzfahrt startet vor bestätigter Nullfahrt");
   ohneRef.Zustand=1;
   ohneRef.Antwort(":0:500:OK:\r\n");
   var weg=lauf.WaitAsync(TimeSpan.FromSeconds(3)).GetAwaiter().GetResult();
   Fordern(weg==(29990,19990,null)&&ohneRef.Tx.SequenceEqual(new[]{Status,Fahrwerte,Vorbereiten,Status,Messen}),"Grenzfahrt nach Nullfahrt mit falscher Befehlsfolge");
  }
  foreach(int zustand in new[]{2,3}){
   var gesperrt=new Port{Firmware=76,Zustand=zustand};
   using var verb=Verbinden(gesperrt,false);
   try{BereichStarten(verb).WaitAsync(TimeSpan.FromSeconds(3)).GetAwaiter().GetResult();throw new Exception("Gesperrte Grenzfahrt gestartet");}
   catch(InvalidOperationException){Fordern(gesperrt.Tx.SequenceEqual(new[]{Status}),"Gesperrte Steuerung bekam weitere Befehle");}
  }
  var fehler=new Port{Firmware=76,Zustand=0,VorbereitungAntwortFehlt=true};
  using(var verb=Verbinden(fehler,false)){
   var lauf=BereichStarten(verb);
   Warten(()=>fehler.Tx.Contains(Vorbereiten));
   fehler.Antwort("E:1:-30000:0:500:OK:\r\nERR:1:0:0:0:SUCHWEG:\r\n");
   var info=lauf.WaitAsync(TimeSpan.FromSeconds(3)).GetAwaiter().GetResult();
   Fordern(info.Fehler.Contains("für X.")&&info.Fehler.Contains("X -30000, Y 0")&&fehler.Tx.SequenceEqual(new[]{Status,Fahrwerte,Vorbereiten}),"Folgefahrt nach fehlender X-Referenz oder Halteposition fehlt");
  }
  var rueckfahrt=new Port{Firmware=76,Zustand=1,GrenzantwortFehlt=true};
  using(var verb=Verbinden(rueckfahrt,false)){
   var lauf=BereichStarten(verb);
   Warten(()=>rueckfahrt.Tx.Contains(Messen));
   rueckfahrt.Antwort("E:1:29990:19990:1000:OK:\r\nE:1:0:0:1000:OK:\r\nE:1:0:0:0:OK:\r\n");
   Fordern(!lauf.Wait(100),"Ein Zwischenhalt wurde als vollständige Rückkehr gewertet");
   rueckfahrt.Antwort("GW:29990:19990:0:0:OK:\r\n");
   Fordern(lauf.WaitAsync(TimeSpan.FromSeconds(3)).GetAwaiter().GetResult()==(29990,19990,null),"Abschluss der Grenzfahrt nach Rückkehr fehlt");
  }
  var suchweg=new Port{Firmware=76,Zustand=1,GrenzantwortFehlt=true};
  using(var verb=Verbinden(suchweg,false)){
   var lauf=BereichStarten(verb);
   Warten(()=>suchweg.Tx.Contains(Messen));
   suchweg.Antwort("E:1:30000:20000:500:OK:\r\nERR:1:1:0:0:SUCHWEG:\r\n");
   var info=lauf.WaitAsync(TimeSpan.FromSeconds(3)).GetAwaiter().GetResult();
   Fordern(info.Fehler.Contains("Grenzfahrt:")&&info.Fehler.Contains("X und Y")&&info.Fehler.Contains("X 30000, Y 20000"),"Suchweg-Fehler der Grenzfahrt ohne Achsen oder letzte Position");
  }
  var abbruch=new Port{Firmware=76,Zustand=1,GrenzantwortFehlt=true};
  using(var verb=Verbinden(abbruch,false))using(var stoppen=new CancellationTokenSource()){
   ZSetzen(verb,abbruch);
   var lauf=BereichStarten(verb,stoppen.Token);
   Warten(()=>abbruch.Tx.Contains(Messen));
   stoppen.Cancel();
   try{lauf.WaitAsync(TimeSpan.FromSeconds(3)).GetAwaiter().GetResult();throw new Exception("Laufende Grenzfahrt ließ sich nicht abbrechen");}
   catch(OperationCanceledException){Fordern(!verb.ZBereit&&verb.IstVerbunden&&abbruch.Tx.SequenceEqual(new[]{Status,Fahrwerte,Vorbereiten,Status,Messen,Stopp}),"Abbruch wartet nicht auf den Stopp");}
  }
  var oberflaeche=new Port{Firmware=76,Zustand=1,VorbereitungAntwortFehlt=true};
  var reg="Software\\Bork\\CNC26\\Pruefung\\"+Guid.NewGuid().ToString("N");
  var messpfad=reg+"\\Verfahrbereich\\COM99";
  object Bereich(EinstPanel panel,string methode,params object[] werte)=>typeof(EinstPanel).GetMethod(methode,VerbIntern)!.Invoke(panel,werte);
  string Gespeichert()=>Microsoft.Win32.Registry.GetValue("HKEY_CURRENT_USER\\"+messpfad,"XY",null) as string;
  try {
   using var verb=Verbinden(oberflaeche,false);
   using var form=new TestForm(verb){ShowInTaskbar=false,StartPosition=FormStartPosition.Manual,Location=new System.Drawing.Point(-3000,-3000)};
   var panel=(EinstPanel)typeof(Form1).GetField("EinstWerte",VerbIntern)!.GetValue(form)!;
   typeof(EinstPanel).GetField("RegFahrt",VerbIntern)!.SetValue(panel,reg);
   var daten=new Maschinendaten{SchritteX=100,SchritteY=100,WegX=300,WegY=200};
   typeof(EinstPanel).GetField("Daten",VerbIntern)!.SetValue(panel,daten);
   Bereich(panel,"EinstBinden");
   form.Show();
   typeof(Form1).GetMethod("VerbAnzeige",VerbIntern)!.Invoke(form,null);
   ((System.Windows.Forms.Timer)typeof(Form1).GetField("VerbTimer",VerbIntern)!.GetValue(form)!).Interval=60000;
   void Klick(Button b) {
    SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
    b.PerformClick();
   }
   form.MainMenuStrip.Items.OfType<ToolStripMenuItem>().Single(m=>m.Text=="Einstellungen").PerformClick();
   var reiter=(TabControl)typeof(EinstPanel).GetField("Reiter",VerbIntern)!.GetValue(panel)!;
   reiter.SelectedTab=reiter.TabPages.Cast<TabPage>().Single(t=>t.Text=="Arbeitsbereich");
   var taste=(Button)typeof(Form1).GetField("BtnBereich",VerbIntern)!.GetValue(form)!;
   var stoppTaste=(Button)typeof(Form1).GetField("BtnBereichStopp",VerbIntern)!.GetValue(form)!;
   var messwerte=(Label)typeof(EinstPanel).GetField("TxtMesswerte",VerbIntern)!.GetValue(panel)!;
   var messstand=(Label)typeof(EinstPanel).GetField("TxtMessstand",VerbIntern)!.GetValue(panel)!;
   var felder=(PropertyGrid)typeof(EinstPanel).GetField("BereichFelder",VerbIntern)!.GetValue(panel)!;
   Fordern(taste.Visible&&stoppTaste.Visible&&taste.Parent.Parent.Parent==reiter.SelectedTab,"Bereichstasten fehlen in Einstellungen → Arbeitsbereich");
   double breite()=> (double)typeof(Form1).GetField("ArbeitsX",VerbIntern)!.GetValue(form)!;
   Fordern(taste.Enabled,"Grenzfahrt-Taste für V7.6 gesperrt");
   Bereich(panel,"MessbereichSpeichern",18000,12000);
   Fordern(Gespeichert()!=null&&breite()==180,"Alter Bereich wird nicht aus der Kalibrierung berechnet");
   Klick(taste);
   Warten(()=>oberflaeche.Tx.Contains(Vorbereiten));
   Fordern(Gespeichert()==null&&breite()==300&&!oberflaeche.Tx.Contains(Messen),"Alte Grenzen oder alter Nullpunkt während der neuen Nullfahrt aktiv");
   oberflaeche.Antwort("NP:1:0:0:1500:OK:\r\n");
   Warten(()=>oberflaeche.Tx.Contains(Messen)&&taste.Enabled);
   Fordern(Gespeichert()?.Contains("29990")==true&&Math.Abs(breite()-299.9)<1e-6,"Neue Schritte nach der Grenzfahrt nicht gespeichert oder Zeichnungsrahmen falsch");
   Fordern(ReferenceEquals(felder.SelectedObject,daten)&&daten.MesswegX==$"{299.9:0.000} mm (29990 Schritte)"&&daten.MesswegY==$"{199.9:0.000} mm (19990 Schritte)"&&messwerte.Text.Contains("COM99")&&messstand.Text.Contains("gespeichert"),"Gemessene X/Y-Wege fehlen in den Arbeitsbereichsfeldern");
   using (var bild=new System.Drawing.Bitmap(form.Width,form.Height)){
    form.DrawToBitmap(bild,form.ClientRectangle);
    bild.Save(Path.Combine(Environment.CurrentDirectory,".pruefung","Arbeitsbereich-Einstellungen.png"));
   }
   using var neu=new EinstPanel(Path.GetTempPath(),reg);
   var datenNeu=new Maschinendaten{SchritteX=100,SchritteY=100};
   typeof(EinstPanel).GetField("Daten",VerbIntern)!.SetValue(neu,datenNeu);
   double geladen=0;neu.RahmenNeu+=(x,y,r,a)=>geladen=x;
   Bereich(neu,"MessbereichBinden","COM99",verb.Kennung);
   Fordern(Math.Abs(geladen-299.9)<1e-6&&datenNeu.MesswegX==daten.MesswegX,"Messgrenzen nach Laden der Einstellungen verloren");
   Bereich(neu,"MessbereichBinden","",null);
   Fordern(geladen==300&&datenNeu.MesswegX==daten.MesswegX,"Letzte Messung bei getrennter Maschine nicht mehr sichtbar");
   Bereich(neu,"MessbereichBinden","COM98",verb.Kennung);
   Fordern(geladen==300&&datenNeu.MesswegX=="–","Messgrenzen für einen anderen Anschluss übernommen");
   oberflaeche.Tx.Clear();
   Klick(taste);
   Warten(()=>oberflaeche.Tx.Contains(Vorbereiten)&&stoppTaste.Enabled);
   Klick(stoppTaste);
   Warten(()=>oberflaeche.Tx.Contains(Stopp)&&taste.Enabled&&!stoppTaste.Enabled);
   Fordern(Gespeichert()==null&&daten.MesswegX=="–"&&daten.MesswegY=="–"&&messwerte.Text.Contains("noch nicht gemessen")&&messstand.Text.Contains("abgebrochen"),"Stopp im Arbeitsbereich lässt Messwerte stehen oder meldet den Abbruch nicht");
   oberflaeche.Tx.Clear();oberflaeche.Zustand=3;
   Klick(taste);
   Warten(()=>oberflaeche.Tx.Contains(Status)&&taste.Enabled);
   Fordern(Gespeichert()==null&&breite()==300&&oberflaeche.Tx.SequenceEqual(new[]{Status}),"Sperre am Grenztaster behält alte Grenzen oder löst eine Fahrt aus");
  } finally {Microsoft.Win32.Registry.CurrentUser.DeleteSubKeyTree(reg,false);}
  Console.WriteLine("Grenzfahrt mit frischer Nullfahrt, STOP, Registry-Speicherung, Neubindung und Rücksetzen bei gesperrtem Start geprüft.");
 }
 static void NullstoppPruefen(){
  const string Status="GW?::::::\n", Stopp="STOP::::::\n";
  var port=new Port{Firmware=76,Zustand=0,StoppantwortSpaeter=true};
  using var verb=Verbinden(port,false);
  using var form=new TestForm(verb){ShowInTaskbar=false,StartPosition=FormStartPosition.Manual,Location=new System.Drawing.Point(-3000,-3000)};
  form.Show();
  typeof(Form1).GetMethod("VerbAnzeige",VerbIntern)!.Invoke(form,null);
  ((System.Windows.Forms.Timer)typeof(Form1).GetField("VerbTimer",VerbIntern)!.GetValue(form)!).Interval=60000;
  var start=(Button)typeof(Form1).GetField("BtnXYNull",VerbIntern)!.GetValue(form)!;
  var stopp=(Button)typeof(Form1).GetField("BtnAbbruch",VerbIntern)!.GetValue(form)!;
  Fordern(start.Enabled&&!stopp.Enabled,"Stopp ist vor dem Nullfahrtstart aktiv");
  start.PerformClick();
  Warten(()=>port.Tx.Contains(Nullauftrag)&&stopp.Enabled);
  port.Antwort("E:1:0:0:1000:OK:\r\n");
  Fordern(!start.Enabled,"Zwischenmeldung gibt die Nullfahrt vorzeitig frei");
  typeof(Button).GetMethod("OnClick",BindingFlags.Instance|BindingFlags.NonPublic)!.Invoke(stopp,new object[]{EventArgs.Empty});
  Warten(()=>port.Tx.Contains(Stopp));
  Fordern(!start.Enabled&&!stopp.Enabled,"Nullfahrt wird vor der STOP-Quittung freigegeben");
  port.Antwort("E:1:-300:200:1000:STOP:\r\n");
  Warten(()=>start.Enabled&&!stopp.Enabled);
  Fordern(port.Tx.SequenceEqual(new[]{Status,Nullauftrag,Stopp})&&verb.IstVerbunden&&BezugOffen(verb),"Nullfahrt-Stopp sendet falsche Befehle oder gibt den X/Y-Bezug frei");
  port.Tx.Clear();
  start.PerformClick();
  Warten(()=>port.Tx.Contains(Nullauftrag)&&stopp.Enabled);
  port.Antwort("NP:1:0:0:500:OK:\r\n");
  Warten(()=>start.Enabled&&!stopp.Enabled);
  Fordern(port.Tx.SequenceEqual(new[]{Status,Nullauftrag})&&!BezugOffen(verb),"Fertige Nullfahrt löst einen Stopp aus oder übernimmt den Bezug nicht");
  Console.WriteLine("Einzelne Nullfahrt: Stoppknopf, STOP-Quittung und normaler Abschluss geprüft.");
 }
 public static void Pruefen(){
  NullstoppPruefen();
  BereichPruefen();
  int bekannt=0,aktiv=0;
  Fordern(GerProtokoll.GrenzenLesen("FG:1:0:1:0::",ref bekannt,ref aktiv)&&bekannt==7&&aktiv==5,"FG-Snapshot mit leerer Info falsch");
  Fordern(GerProtokoll.GrenzenLesen("YFG:1:::::",ref bekannt,ref aktiv)&&bekannt==2&&aktiv==2,"YFG falsch");
  Fordern(!GerProtokoll.GrenzenLesen("XFG:2:0:0:0::",ref bekannt,ref aktiv),"Ungültiger Grenzwert akzeptiert");
  using(Verbinden(new Port{StartAnfrage=true},false)){}
  var erfolg=new Port();
  using(var verb=Verbinden(erfolg)){
   verb.TempoVorgeben(new FahrTempo{G1=35000,G2=43000,G3=44000});
   Task.Run(()=>verb.ZAnfahrenAsync(verb.Kennung,100,10,35000,true,CancellationToken.None)).GetAwaiter().GetResult();
   Fordern(verb.ZBereit,"Z-Bezug fehlt vor dem Neustart");
   erfolg.Tx.Clear();
   erfolg.Antwort("GN?::::\r\n");
   Task.Run(verb.MeldungenLesenAsync).GetAwaiter().GetResult();
   Fordern(erfolg.Tx.IsEmpty&&!BezugOffen(verb)&&verb.ZBereit,"Verkürzte GN-Anfrage verarbeitet");
   erfolg.Antwort("GN?");
   Task.Run(verb.MeldungenLesenAsync).GetAwaiter().GetResult();
   Fordern(erfolg.Tx.IsEmpty&&!BezugOffen(verb)&&verb.ZBereit,"Unvollständige GN-Anfrage verarbeitet");
   erfolg.Antwort(": 0: 0: 0: 0::\r\n");
   Task.Run(verb.MeldungenLesenAsync).GetAwaiter().GetResult();
   Fordern(erfolg.Tx.SequenceEqual(new[]{"GN:35000:43000:44000:::\n"})&&BezugOffen(verb)&&!verb.ZBereit,"Neustart meldet falsche Fahrwerte oder behält alte Bezüge");
   erfolg.Tx.Clear();
   var bahn=Array.CreateInstance(typeof(MaschinenVerb).Assembly.GetType("CNC26.App.AutoZiel")!,0);
   var auto=typeof(MaschinenVerb).GetMethod("AutoFahrenAsync",VerbIntern)!;
   try{
    Task.Run(()=>(Task)auto.Invoke(verb,new object[]{verb.Kennung,bahn,100d,0d,null,CancellationToken.None})!).GetAwaiter().GetResult();
    throw new Exception("Automatik startet ohne X/Y-Bezug nach einem Neustart");
   }catch(InvalidOperationException e){Fordern(e.Message.Contains("X/Y-Nullpunkt")&&erfolg.Tx.All(x=>x.StartsWith("PUMPE:0:")),"Automatik lehnt fehlenden X/Y-Bezug nicht vor dem ersten Telegramm ab");}
  }
  var frisch=new Port();
  using(var verb=Verbinden(frisch,false)){
   Starten(verb).WaitAsync(TimeSpan.FromSeconds(2)).GetAwaiter().GetResult();
   Fordern(frisch.Tx.SequenceEqual(new[]{Nullauftrag})&&BezugOffen(verb),"NP sendet weitere Befehle oder gibt den X/Y-Bezug frei");
   frisch.Antwort("NP:-500:-500:0:59800:BUSY:\r\nNP:1:-40:65:500:OK:\r\n");
   Task.Run(verb.MeldungenLesenAsync).GetAwaiter().GetResult();
   Fordern(frisch.Tx.SequenceEqual(new[]{Nullauftrag})&&BezugOffen(verb),"Eine NP-Antwort löst weitere Befehle aus oder gibt den X/Y-Bezug frei");
  }
  var falscheQuittung=new Port{FalscheQuittung=true};
  using(var verb=Verbinden(falscheQuittung,false)){
   Fordern(!verb.FahrwerteSendenAsync(Werte).GetAwaiter().GetResult()&&falscheQuittung.Tx.SequenceEqual(new[]{Fahrwerte})&&verb.FahrwerteHinweis.Contains("NG:42000:41000:0:0:OK:"),"Falsches NG wird nicht als Abweichung ausgewiesen");
  }
  var abbruch=new Port();
  using(var verb=Verbinden(abbruch))using(var stoppen=new CancellationTokenSource()){
   stoppen.Cancel();
   try{Starten(verb,stoppen.Token).GetAwaiter().GetResult();throw new Exception("Abgebrochener NP-Auftrag wurde gesendet");}
   catch(OperationCanceledException){Fordern(abbruch.Tx.IsEmpty&&!BezugOffen(verb),"Abbruch vor dem Senden verändert den Maschinenzustand");}
  }
  var oberflaeche=new Port();
  using(var verb=Verbinden(oberflaeche))using(var form=new TestForm(verb){ShowInTaskbar=false,StartPosition=FormStartPosition.Manual,Location=new System.Drawing.Point(-3000,-3000)}){
   const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
   form.Show();
   typeof(Form1).GetMethod("VerbAnzeige",flags)!.Invoke(form,null);
   ((System.Windows.Forms.Timer)typeof(Form1).GetField("VerbTimer",flags)!.GetValue(form)!).Interval=60000;
   var panel=(EinstPanel)typeof(Form1).GetField("EinstWerte",flags)!.GetValue(form)!;
   panel.ProjektFahrtSetzen(Werte);
   var taste=(Button)typeof(Form1).GetField("BtnXYNull",flags)!.GetValue(form)!;
   Fordern(taste.Enabled,"XY-Nullpunkt-Taste nicht freigegeben");
   taste.PerformClick();
   Warten(()=>oberflaeche.Tx.Contains(Nullauftrag)&&!(bool)typeof(Form1).GetField("VerbBeschaeftigt",flags)!.GetValue(form)!);
   Fordern(oberflaeche.Tx.SequenceEqual(new[]{Nullauftrag}),"XY-Nullpunkt-Taste sendet weitere Telegramme neben NP");
   var ordner=Directory.CreateTempSubdirectory("CNC26-G-Datei-");
   var datei=Path.Combine(ordner.FullName,"Tempo.cnc26");
   var gerber=Path.Combine(ordner.FullName,"Werkstueck.gbr");
   try{
    typeof(Form1).GetField("StartMerken",flags)!.SetValue(form,new Action<string>(_=>{}));
    var neu=new FahrTempo{G1=44000,G2=45000,G3=46000};
    ProjektDatei.Speichern(datei,new WerkstueckDaten{Format="CNC26",Version=1,Fahrwerte=neu},"");
    var laden=typeof(Form1).GetMethod("DateiLaden",flags)!;
    oberflaeche.Tx.Clear();
    Fordern((bool)laden.Invoke(form,new object[]{datei,false})!,"Projekt konnte nicht geladen werden");
    var gProjekt=GerProtokoll.FahrwerteBefehl(neu,true)+"\n";
    Warten(()=>oberflaeche.Tx.Contains(gProjekt));
    File.WriteAllText(gerber,"%FSLAX24Y24*%\n%MOMM*%\n%ADD10C,0.2*%\nD10*\nX0Y0D02*\nX10000Y0D01*\nM02*\n");
    Fordern((bool)laden.Invoke(form,new object[]{gerber,true})!,"Gerber-Datei konnte nicht geladen werden");
    var gGrund=GerProtokoll.FahrwerteBefehl(panel.FahrtLesen(),true)+"\n";
    Warten(()=>oberflaeche.Tx.Count>=2);
    Fordern(oberflaeche.Tx.SequenceEqual(new[]{gProjekt,gGrund}),"Dateiladen übermittelt die Projekt- bzw. Grundwerte nicht geordnet");
   }finally{
    typeof(Form1).GetField("Ungesichert",flags)!.SetValue(form,false);
    File.Delete(gerber);File.Delete(datei);ordner.Delete();
   }
  }
  Console.WriteLine("GN beim Verbindungsaufbau und im Betrieb geprüft; Neustart verwirft Bezüge. G-Quittung, Dateiladen und NP-Senden ohne Antwort geprüft.");
 }
}
