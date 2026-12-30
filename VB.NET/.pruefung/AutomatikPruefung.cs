using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using CNC26.App;
using CNC26.Core;
static class AutomatikPruefung {
 const BindingFlags Privat=BindingFlags.Instance|BindingFlags.NonPublic;
 sealed class TestForm : Form1 {
  public TestForm(MaschinenVerb verb):base(verb){}
  protected override void OnLoad(EventArgs e){}
  protected override void OnShown(EventArgs e){}
  protected override bool ShowWithoutActivation=>true;
 }
 sealed class TestPort : IGerPort {
  readonly ConcurrentQueue<string> empfang=new();
  public readonly ConcurrentQueue<string> Gesendet=new();
  public int X=100,Y=-100,Z=37;
  public bool Fehler,Stumm,Spindel,StartSperre,Busy,StummZ,SpaetesOK,HalteRueck,StoppStumm,SpindelStumm,Pumpe,PumpeStumm,PumpeEinStumm;
  public int PumpeVerlust;
  public int HalteTempo;
  int zielX,zielY,zielZ;bool offen;
  public void Oeffnen(){}
  public void EingangLeeren()=>empfang.Clear();
  public void Dispose(){}
  public string EmpfangLesen()=>empfang.TryDequeue(out var text)?text:"";
  public void Fertig(){if(offen){X=zielX;Y=zielY;Z=zielZ;offen=false;}empfang.Enqueue($"E:1:{X+(Fehler?1:0)}:{Y}:{Z}:OK:\r\n");}
  public void Senden(string text){
   Gesendet.Enqueue(text);
   var feld=text.Split(':');
   int Zahl(int index)=>int.TryParse(feld[index],NumberStyles.Integer,CultureInfo.InvariantCulture,out var wert)?wert:0;
   switch(feld[0]){
    case "ID":empfang.Enqueue("CNC26:7029:73:0:0:IT-BORK:\r\n");break;
    case "SPINDEL":if(Zahl(1)==0||!StartSperre)Spindel=Zahl(1)!=0;if(!SpindelStumm)empfang.Enqueue($"SPINDEL:{(Spindel?1:0)}:0:0:0:WERT:\r\n");break;
    case "SPINDEL?":if(!SpindelStumm)empfang.Enqueue($"SPINDEL?:{(Spindel?1:0)}:0:0:0:OK:\r\n");break;
    case "PUMPE":if(Zahl(1)==1&&(PumpeEinStumm||PumpeVerlust>0)){if(PumpeVerlust>0)PumpeVerlust--;break;}if(!PumpeStumm){Pumpe=Zahl(1)==1;empfang.Enqueue($"PUMPE:{(Pumpe?1:0)}:0:0:0:WERT:\r\n");}break;
    case "PUMPE?":if(!PumpeStumm)empfang.Enqueue($"PUMPE?:{(Pumpe?1:0)}:0:0:0:OK:\r\n");break;
    case "POS?":empfang.Enqueue($"Pos?:{(Busy?0:1)}:{X}:{Y}:{Z}:OK:\r\n");break;
    case "GN":
     empfang.Enqueue($"NG:{feld[1]}:{feld[2]}:{feld[3]}:0:OK:\r\n");
     break;
    case "F":
     zielX=X+Zahl(1);zielY=Y+Zahl(2);zielZ=Z+Zahl(3);
     if(Stumm||(StummZ&&Zahl(3)!=0)||(HalteTempo!=0&&Zahl(4)==HalteTempo)){
      X+=Zahl(1)/2;Y+=Zahl(2)/2;Z+=Zahl(3)/2;offen=true;
     }else{X=zielX;Y=zielY;Z=zielZ;offen=false;Fertig();}
     break;
    case "STOP":
     if(SpaetesOK){SpaetesOK=false;empfang.Enqueue($"E:1:{zielX}:{zielY}:{zielZ}:OK:\r\n");}
     offen=false;Stumm=HalteRueck;StummZ=false;HalteTempo=0;
     if(!StoppStumm)empfang.Enqueue($"E:1:{X}:{Y}:{Z}:STOP:\r\n");break;
   }
  }
 }
 static void Fordern(bool ok,string text){if(!ok)throw new Exception(text);}
 static void Warte(Func<bool> fertig){
  var uhr=Stopwatch.StartNew();
  while(!fertig()&&uhr.ElapsedMilliseconds<4000){Application.DoEvents();Thread.Sleep(3);}
  Fordern(fertig(),"Automatik-Prüfung hat kein Ergebnis geliefert");
 }
 static T Feld<T>(object obj,string name)=>(T)typeof(Form1).GetField(name,Privat)!.GetValue(obj)!;
 static T PanelFeld<T>(EinstPanel obj,string name)=>(T)typeof(EinstPanel).GetField(name,Privat)!.GetValue(obj)!;
 static void Ruf(Form1 form,string name,params object[] werte)=>typeof(Form1).GetMethod(name,Privat)!.Invoke(form,werte);
 [System.Runtime.InteropServices.DllImport("user32.dll")]static extern bool PostMessage(IntPtr fenster,int meldung,IntPtr w,IntPtr l);
 static void OhneMaschinePruefen(){
  using var verb=new MaschinenVerb((_,_)=>new TestPort());
  using var form=new TestForm(verb){ShowInTaskbar=false,StartPosition=FormStartPosition.Manual,Location=new System.Drawing.Point(-3000,-3000),Size=new System.Drawing.Size(1280,800)};
  form.Show();_=form.Handle;Ruf(form,"VerbAnzeige");Application.DoEvents();
  int gemeldet=0;
  typeof(Form1).GetField("SucheGewuenscht",Privat)!.SetValue(form,new Func<bool>(()=>{gemeldet++;return false;}));
  void Tippen(Control traeger,System.Drawing.Point ort){                       // Echte Mausmeldungen: Windows leitet Klicks auf Deaktiviertes an den Träger.
   var lage=(IntPtr)((ort.Y<<16)|(ort.X&0xFFFF));
   PostMessage(traeger.Handle,0x202,IntPtr.Zero,lage);Application.DoEvents();Application.DoEvents();
  }
  var schieber=Feld<Control>(form,"RegPause");                               // Loslassen links oder oberhalb liefert negative Positionen.
  foreach(var ort in new[]{new System.Drawing.Point(-5,3),new System.Drawing.Point(3,-5),new System.Drawing.Point(-40,-40)})Tippen(schieber,ort);
  foreach(var name in new[]{"BtnZNull","BtnXYNull","BtnWerkzeug","BtnPumpe","BtnSpindel","BtnLicht","BtnTreiber","BtnXMinus","BtnXPlus","BtnYPlus","BtnYMinus","BtnZPlus","BtnZMinus"}){
   var taste=Feld<Button>(form,name);var vorher=gemeldet;
   Fordern(!taste.Enabled,name+" ist ohne Maschine nicht deaktiviert");
   Tippen(taste.Parent!,new System.Drawing.Point(taste.Left+taste.Width/2,taste.Top+taste.Height/2));
   Fordern(gemeldet==vorher+1,"Ohne Maschine fehlt der Hinweis bei "+name);
  }
  foreach(var name in new[]{"BtnSignal"}){
   var eintrag=Feld<ToolStripItem>(form,name);var zahl=gemeldet;
   Tippen(eintrag.Owner!,new System.Drawing.Point(eintrag.Bounds.Left+eintrag.Width/2,eintrag.Bounds.Top+eintrag.Height/2));
   Fordern(gemeldet==zahl+1,"Ohne Maschine fehlt der Hinweis bei "+name);
  }
  form.Close();
 }
 static bool? Lampe(Button taste)=>(bool?)taste.GetType().GetProperty("An")!.GetValue(taste);
 sealed class Sofort : IProgress<int> { readonly Action<int> tun; public Sofort(Action<int> a){tun=a;} public void Report(int wert)=>tun(wert); }
 public static void Pruefen(string pfad){
  WindowsFormsSynchronizationContext.AutoInstall=false; // DoEvents stellt den UI-Kontext sonst ab, Await liefe auf einem Nebenthread weiter.
  SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
  OhneMaschinePruefen();
  var port=new TestPort();
  using var verb=new MaschinenVerb((_,_)=>port);
  Task.Run(async()=>{var fund=await verb.SuchenAsync(new[]{"COM99"},128000);Fordern(await verb.AuswaehlenAsync(fund.Single()),"Testgerät nicht verbunden");}).GetAwaiter().GetResult();
  using var form=new TestForm(verb){ShowInTaskbar=false,StartPosition=FormStartPosition.Manual,Location=new System.Drawing.Point(-3000,-3000),Size=new System.Drawing.Size(1280,800)};
  form.Show();
  _=form.Handle;Ruf(form,"VerbAnzeige");
  Feld<System.Windows.Forms.Timer>(form,"VerbTimer").Stop();
  Feld<System.Windows.Forms.Timer>(form,"VerbTimer").Interval=60000;
  Feld<System.Windows.Forms.Timer>(form,"EmpfangTimer").Stop();
  var v=Feld<VorschauLeiste>(form,"Vorschau");
  var arm=Feld<ToolStripMenuItem>(form,"MenuAuto");
  var start=(ToolStripButton)typeof(VorschauLeiste).GetProperty("StartTaste",Privat|BindingFlags.Public)!.GetValue(v)!;
  var stopp=(ToolStripButton)typeof(VorschauLeiste).GetProperty("StopTaste",Privat|BindingFlags.Public)!.GetValue(v)!;
  var pause=(ToolStripButton)typeof(VorschauLeiste).GetProperty("PauseTaste",Privat|BindingFlags.Public)!.GetValue(v)!;
  var panel=Feld<EinstPanel>(form,"EinstWerte");
  var diagnose=Feld<TextBox>(form,"Diagnose");
  var pumpe=Feld<Button>(form,"BtnPumpe");
  pumpe.PerformClick();
  Warte(()=>pumpe.Enabled&&pumpe.Text=="Pumpe EIN");
  Fordern(port.Gesendet.Contains("PUMPE?::::::\n")&&port.Gesendet.Any(t=>t.StartsWith("PUMPE:1:"))&&port.Pumpe,"Pumpe wurde nicht abgefragt und eingeschaltet");
  pumpe.PerformClick();
  Warte(()=>pumpe.Enabled&&pumpe.Text=="Pumpe AUS");
  Fordern(port.Gesendet.Any(t=>t.StartsWith("PUMPE:0:"))&&!port.Pumpe&&Lampe(pumpe)==false,"Pumpe AUS ist nicht bestätigt oder die Lampe leuchtet");
  var znull=Feld<Button>(form,"BtnZNull");
  var fragen=new List<string>();var antworten=new Queue<bool>();
  typeof(Form1).GetField("Frage",Privat)!.SetValue(form,new Func<string,string,bool?>((titel,_)=>{fragen.Add(titel);return antworten.Count>0?antworten.Dequeue():null;}));
  var zblink=Feld<System.Windows.Forms.Timer>(form,"ZBlink");
  Fordern(znull.BackColor==System.Drawing.Color.RoyalBlue&&!zblink.Enabled,"Z-Null anfangs nicht dauerhaft blau");
  typeof(EinstPanel).GetField("RegFahrt",Privat)!.SetValue(panel,@"Software\Bork\CNC26Pruefung"); // Testwerte nicht in die echten Grundwerte schreiben.
  var hoehe=PanelFeld<NumericUpDown>(panel,"ZHoehe");
  var tiefe=PanelFeld<NumericUpDown>(panel,"ZTiefe");
  Fordern(hoehe.Increment==0.1m&&tiefe.Increment==0.1m&&hoehe.DecimalPlaces==1&&tiefe.DecimalPlaces==1,"Z-Steller nicht in 0,1 mm");
  panel.ProjektZSetzen(new ZWerte());
  var rechteck=new List<GerberLinie>{new(){X2=1,Y2=2,Fraesen=false},new(){X1=1,Y1=2,X2=3,Y2=2},new(){X1=3,Y1=2,Fraesen=false}};
  v.Laden(rechteck);port.Gesendet.Clear();
  typeof(EinstPanel).GetField("Daten",Privat)!.SetValue(panel,new Maschinendaten());
  start.PerformClick();Fordern(port.Gesendet.IsEmpty&&diagnose.Text.Contains("X und Y in Schritte/mm"),"Bewegung ohne Achsskalierung");
  var daten=new Maschinendaten{SchritteX=100,SchritteY=200,SchritteZ=100};
  typeof(EinstPanel).GetField("Daten",Privat)!.SetValue(panel,daten);
  panel.ProjektFahrtSetzen(new FahrTempo{G1=46000,G2=47000,G3=40000});
  start.PerformClick();Application.DoEvents();Fordern(port.Gesendet.IsEmpty&&fragen.Count==1&&fragen[0].Contains("Höhenposition")&&!verb.ZBereit&&start.Enabled,"Abbrechen der Z-Frage setzt Null oder fährt");
  fragen.Clear();antworten.Enqueue(false);start.PerformClick();Application.DoEvents();Fordern(port.Gesendet.IsEmpty&&fragen.Count==2&&fragen[1].Contains("Werkstückoberfläche")&&!verb.ZBereit,"Nein ohne Berührung bewegt oder setzt Null");
  Fordern(zblink.Enabled,"Start ohne Z-Null aktiviert das Blinken nicht");
  Warte(()=>znull.BackColor==System.Drawing.Color.Firebrick);
  Warte(()=>znull.BackColor==System.Drawing.Color.RoyalBlue);
  typeof(Button).GetMethod("OnClick",Privat)!.Invoke(znull,new object[]{EventArgs.Empty});Application.DoEvents();
  Fordern(!verb.ZBereit&&port.Gesendet.IsEmpty,"Nein bei Z-Null setzen bewegt oder setzt Null");antworten.Enqueue(true);
  typeof(Button).GetMethod("OnClick",Privat)!.Invoke(znull,new object[]{EventArgs.Empty});Warte(()=>!Feld<bool>(form,"VerbBeschaeftigt"));
  Fordern(verb.ZBereit&&port.Z==1037&&port.X==100&&port.Y==-100,"Z-Null hat nicht ausschließlich um 10 mm angehoben: "+diagnose.Text);
  Fordern(port.Gesendet.Contains("F:::1000:46000::\n"),"Z-Anheben verwendet nicht G1");
  Warte(()=>znull.BackColor==System.Drawing.Color.ForestGreen&&!zblink.Enabled);

  Feld<ToolStripMenuItem>(form,"MenuEdit").PerformClick();port.Gesendet.Clear();
  Fordern(!arm.Checked&&start.BackColor==System.Drawing.Color.RoyalBlue,"Bearbeiten schaltet nicht auf Blau");
  Fordern(verb.ZBereit&&znull.BackColor==System.Drawing.Color.ForestGreen,"Bearbeiten verwirft Z-Null");
  start.PerformClick();Application.DoEvents();Fordern(port.Gesendet.IsEmpty,"Bildschirmvorschau bewegt die Maschine");
  Feld<List<ToolStripMenuItem>>(form,"MenuSeiten")[0].PerformClick();
  start.PerformClick();Warte(()=>diagnose.Text.Contains("roter Startpunkt bestätigt"));
  var fahrten=port.Gesendet.Where(text=>text.StartsWith("F:")).ToArray();
  Fordern(fahrten.SequenceEqual(new[]{"F:100:400::46000::\n","F:::-950:46000::\n","F:::-250:40000::\n","F:200:::47000::\n","F:::1200:46000::\n","F:-300:-400::46000::\n"}),"XYZ-Folge, G1/G2/G3 oder Höhenbezug falsch: "+string.Join(" | ",fahrten));
  var alle=port.Gesendet.ToList();
  var kurz=alle.Where(t=>t.StartsWith("F:")||t.StartsWith("PUMPE:")).Select(t=>t.StartsWith("PUMPE:")?t.Substring(0,7):t).ToList();
  Fordern(kurz.SequenceEqual(new[]{"PUMPE:0","F:100:400::46000::\n","F:::-950:46000::\n","PUMPE:1","F:::-250:40000::\n","F:200:::47000::\n","PUMPE:0","F:::1200:46000::\n","F:-300:-400::46000::\n","PUMPE:0"}),"Pumpe läuft nicht genau beim Fräsen: "+string.Join(" | ",kurz));
  Fordern(!port.Pumpe,"Pumpe läuft nach der Automatik weiter");
  Fordern(alle.IndexOf("SPINDEL:1:::::\n")<alle.IndexOf("F:::-950:46000::\n")&&alle.Contains("SPINDEL:1:::::\n"),"Spindel wurde nicht vor dem Absenken eingeschaltet");
  Fordern(port.X==100&&port.Y==-100&&port.Z==1037&&!port.Spindel&&start.Enabled,"Rückkehr auf Überfahrhöhe oder Spindel AUS fehlt: "+$"X={port.X} Y={port.Y} Z={port.Z} Sp={port.Spindel} Start={start.Enabled} Busy={Feld<bool>(form,"VerbBeschaeftigt")} Auto={Feld<object>(form,"AutoAbbruch")!=null} "+diagnose.Text);

  port.Gesendet.Clear();port.Stumm=true;
  start.PerformClick();Warte(()=>port.Gesendet.Any(text=>text.StartsWith("F:")));
  Fordern(pumpe.Enabled&&Feld<bool>(form,"VerbBeschaeftigt"),"Pumpe ist während der Automatik gesperrt");
  pumpe.PerformClick();
  Warte(()=>port.Pumpe&&pumpe.Enabled&&pumpe.Text=="Pumpe EIN");
  pumpe.PerformClick();
  Warte(()=>!port.Pumpe&&pumpe.Enabled&&pumpe.Text=="Pumpe AUS");
  Fordern(Feld<bool>(form,"VerbBeschaeftigt")&&port.Gesendet.Count(t=>t.StartsWith("F:"))==1,"Pumpenquittung hat die laufende Fahrt beendet");
  verb.TempoVorgeben(new FahrTempo{G1=45000,G2=48000,G3=41000});
  Warte(()=>port.Gesendet.Contains("G::::45000::\n"));
  Fordern(port.Gesendet.Count(text=>text.StartsWith("F:"))==1&&!port.Gesendet.Contains("G::::48000::\n"),"Live-G startet neu oder verwendet falschen Gang");
  port.Stumm=false;port.Fertig();Warte(()=>!Feld<bool>(form,"VerbBeschaeftigt"));
  Fordern(port.Gesendet.Contains("F:::-950:45000::\n")&&port.Gesendet.Contains("F:::-250:41000::\n")&&port.Gesendet.Contains("F:200:::48000::\n")&&port.Gesendet.Contains("F:::1200:45000::\n"),"Folgeabschnitte verwenden alte Geschwindigkeiten");

  Fordern(!port.Pumpe,"Automatik hat das manuelle Ausschalten aufgehoben");
  Warte(()=>arm.Enabled);arm.PerformClick();Warte(()=>start.Enabled);
  port.Gesendet.Clear();port.PumpeStumm=true;
  start.PerformClick();
  try { Warte(()=>!Feld<bool>(form,"VerbBeschaeftigt")&&diagnose.Text.Contains("Pumpe wurde von BM nicht bestätigt")); } catch(Exception e) { throw new Exception($"Pumpenfehler: Start={start.Enabled}; TX={string.Join("|",port.Gesendet)}; {string.Join("|",diagnose.Lines.TakeLast(12))}",e); }
  Fordern(!port.Gesendet.Any(t=>t.StartsWith("F:"))&&!port.Spindel,"Fräslauf startet ohne Pumpenbestätigung");
  port.PumpeStumm=false;Warte(()=>arm.Enabled);arm.PerformClick();
  port.Gesendet.Clear();port.PumpeVerlust=1;Warte(()=>start.Enabled);start.PerformClick();
  Warte(()=>!Feld<bool>(form,"VerbBeschaeftigt")&&port.Gesendet.Any(t=>t.StartsWith("F:-300:-400:")));
  Fordern(port.Gesendet.Count(t=>t.StartsWith("PUMPE:1:"))==2&&port.X==100&&port.Y==-100&&port.Z==1037,"Eine verlorene Pumpenantwort bricht die Automatik ab");
  port.Gesendet.Clear();port.PumpeEinStumm=true;Warte(()=>arm.Enabled&&start.Enabled);start.PerformClick();
  Warte(()=>!Feld<bool>(form,"VerbBeschaeftigt")&&diagnose.Text.Contains("dreimal nicht bestätigt. Z auf Überfahrhöhe, Spindel AUS, Pumpe AUS."));
  var ende=port.Gesendet.Where(t=>t.StartsWith("F:")).ToArray();
  Fordern(port.Gesendet.Count(t=>t.StartsWith("PUMPE:1:"))==3&&ende.SequenceEqual(new[]{"F:100:400::46000::\n","F:::-950:46000::\n","F:::950:46000::\n"})&&port.Z==1037&&!port.Spindel&&!port.Pumpe,"Pumpenausfall hebt Z nicht oder schaltet nicht alles aus: "+string.Join(" | ",ende));
  port.PumpeEinStumm=false;port.X=100;port.Y=-100;Warte(()=>arm.Enabled);arm.PerformClick();
  port.Gesendet.Clear();tiefe.Value=-2.1m;Application.DoEvents();
  Fordern(port.Gesendet.IsEmpty&&port.Z==1037,"Eintauchtiefe löst im Stillstand eine Bewegung aus");
  hoehe.Value=10.1m;Warte(()=>!Feld<bool>(form,"VerbBeschaeftigt")&&start.Enabled);
  Fordern(port.Gesendet.Contains("F:::10:46000::\n")&&port.Z==1047,"Überfahrhöhe wird im Stillstand nicht direkt angefahren");
  port.Gesendet.Clear();panel.ProjektZSetzen(new ZWerte());
  Fordern(port.Gesendet.IsEmpty,"Laden von Z-Projektwerten löst eine Bewegung aus");
  hoehe.Value=10.1m;Warte(()=>!Feld<bool>(form,"VerbBeschaeftigt")&&start.Enabled);

  port.Gesendet.Clear();port.Fehler=true;
  start.PerformClick();Warte(()=>diagnose.Text.Contains("Position weicht vom Ziel ab")&&!Feld<bool>(form,"VerbBeschaeftigt"));
  Fordern(diagnose.Text.Contains("Position weicht vom Ziel ab")&&port.Gesendet.Contains("STOP::::::\n")&&port.Gesendet.Count(text=>text.StartsWith("F:"))==1,"Positionsfehler stoppt nicht: "+diagnose.Text+string.Join("|",port.Gesendet));
  port.Fehler=false;port.Gesendet.Clear();port.StartSperre=true;
  Warte(()=>arm.Enabled);arm.PerformClick();start.PerformClick();Warte(()=>diagnose.Text.Contains("Spindel EIN wurde")&&!Feld<bool>(form,"VerbBeschaeftigt"));
  Fordern(diagnose.Text.Contains("Spindel EIN wurde")&&!port.Gesendet.Any(text=>text.StartsWith("F:::-"))&&!port.Spindel,"Abgewiesener Spindelstart ließ Eintauchen zu");

  int bedienAbbrueche=0;
  EventHandler<System.Runtime.ExceptionServices.FirstChanceExceptionEventArgs> beobachter=(_,e)=>{if(e.Exception is OperationCanceledException)Interlocked.Increment(ref bedienAbbrueche);};
  AppDomain.CurrentDomain.FirstChanceException+=beobachter;
  port.StartSperre=false;port.Gesendet.Clear();port.Stumm=true;
  Warte(()=>arm.Enabled);arm.PerformClick();start.PerformClick();Warte(()=>port.Gesendet.Any(text=>text.StartsWith("F:")));
  var ursprungX=port.X-50;var ursprungY=port.Y-200;
  var abbruch=Feld<CancellationTokenSource>(form,"AutoAbbruch");
  stopp.PerformClick();Warte(()=>!Feld<bool>(form,"VerbBeschaeftigt")&&start.Enabled);
  Fordern(!abbruch.IsCancellationRequested,"Normaler Stopp löst weiterhin einen Ausnahmeabbruch aus");
  Fordern(port.Gesendet.Contains("STOP::::::\n")&&port.X==ursprungX&&port.Y==ursprungY&&port.Z==1047&&!port.Spindel,"Stopp bei Leerfahrt kehrt nicht auf Überfahrhöhe zum Start zurück");
  Fordern(diagnose.Text.Contains("zum roten Startpunkt zurückgefahren"),"Regulärer Stopp wird als Fehler gemeldet");

  port.Gesendet.Clear();port.StummZ=true;port.SpaetesOK=true;
  var startX=port.X;var startY=port.Y;
  start.PerformClick();Warte(()=>port.Gesendet.Any(text=>text.StartsWith("F:::-")));
  Fordern(port.Spindel,"Spindel vor Zustellung nicht eingeschaltet");
  stopp.PerformClick();Warte(()=>!Feld<bool>(form,"VerbBeschaeftigt")&&start.Enabled);
  var stoppfolge=port.Gesendet.ToList();var stopIndex=stoppfolge.IndexOf("STOP::::::\n");
  var danach=stoppfolge.Skip(stopIndex+1).Where(text=>text.StartsWith("F:")).ToArray();
  Fordern(danach.Length==2&&danach[0].StartsWith("F:::")&&!danach[0].StartsWith("F:::-")&&danach[1].Split(':')[3]=="","Stopp fährt nicht zuerst Z hoch und danach XY zurück");
  Fordern(port.X==startX&&port.Y==startY&&port.Z==1047&&!port.Spindel,"Rückfahrt nach Stopp beim Eintauchen falsch");

  port.Gesendet.Clear();port.HalteTempo=47000;
  startX=port.X;startY=port.Y;
  start.PerformClick();Warte(()=>port.Gesendet.Any(text=>text.StartsWith("F:200:::47000::")));
  Fordern(pause.Enabled&&port.Spindel,"Pause bei Fräsfahrt nicht verfügbar");
  pause.PerformClick();Warte(()=>verb.AutoPausiert&&pause.Checked);
  var pauseX=port.X;var pauseY=port.Y;var pauseZ=port.Z;
  int anzahlF=port.Gesendet.Count(text=>text.StartsWith("F:"));
  var ruhe=Stopwatch.StartNew();while(ruhe.ElapsedMilliseconds<3200){Application.DoEvents();Thread.Sleep(4);}
  Fordern(port.Spindel&&port.X==pauseX&&port.Y==pauseY&&port.Z==pauseZ&&port.Gesendet.Count(text=>text.StartsWith("F:"))==anzahlF,"Pause verändert Position oder schaltet Spindel aus");
  Fordern(port.Gesendet.Count(text=>text=="EN:0:::::\n")>=4,"Treiberfreigabe wird während Pause nicht erneuert");
  pause.PerformClick();Warte(()=>!Feld<bool>(form,"VerbBeschaeftigt")&&start.Enabled);
  Fordern(port.Gesendet.Contains("F:100:::47000::\n")&&port.Gesendet.Count(text=>text=="F:200:::47000::\n")==1,"Fortsetzen sendet nicht ausschließlich den Restweg");
  Fordern(port.X==startX&&port.Y==startY&&port.Z==1047&&!port.Spindel&&!pause.Checked,"Pause/Fortsetzen beendet die Bahn nicht korrekt");

  port.Gesendet.Clear();port.HalteTempo=47000;
  startX=port.X;startY=port.Y;
  start.PerformClick();Warte(()=>port.Gesendet.Any(text=>text.StartsWith("F:200:::47000::")));
  pause.PerformClick();Warte(()=>verb.AutoPausiert&&pause.Checked);
  stopp.PerformClick();Warte(()=>!Feld<bool>(form,"VerbBeschaeftigt")&&start.Enabled);
  Fordern(port.X==startX&&port.Y==startY&&port.Z==1047&&!port.Spindel,"Stopp aus Pause kehrt nicht zurück");
  port.Gesendet.Clear();port.HalteTempo=47000;port.HalteRueck=true;
  start.PerformClick();Warte(()=>port.Gesendet.Any(text=>text.StartsWith("F:200:::47000::")));
  stopp.PerformClick();
  Warte(()=>verb.AutoKehrtZurueck&&port.Gesendet.SkipWhile(text=>text!="STOP::::::\n").Skip(1).Any(text=>text.StartsWith("F:")));
  stopp.PerformClick();Warte(()=>!Feld<bool>(form,"VerbBeschaeftigt")&&arm.Enabled);
  Fordern(port.Gesendet.Count(text=>text=="STOP::::::\n")==2&&diagnose.Text.Contains("Rückfahrt angehalten")&&!port.Spindel,"Zweiter Stopp hält die Rückfahrt nicht an");
  port.HalteRueck=false;port.Stumm=false;
  AppDomain.CurrentDomain.FirstChanceException-=beobachter;
  Fordern(bedienAbbrueche==0,"Stopp oder Pause lösen weiterhin OperationCanceledException aus");
  port.Gesendet.Clear();port.HalteTempo=47000;
  int zeitAusnahmen=0;
  EventHandler<System.Runtime.ExceptionServices.FirstChanceExceptionEventArgs> zeitBeobachter=(_,e)=>{if(e.Exception is TimeoutException)Interlocked.Increment(ref zeitAusnahmen);};
  AppDomain.CurrentDomain.FirstChanceException+=zeitBeobachter;
  try {
   arm.PerformClick();start.PerformClick();
   Warte(()=>!Feld<bool>(form,"VerbBeschaeftigt")&&diagnose.Text.Contains("Automatik abgebrochen · Ziel nicht bestätigt"));
   var nachStopp=port.Gesendet.SkipWhile(t=>t!="STOP::::::\n").Skip(1).ToArray();
   Fordern(zeitAusnahmen==0&&!start.Enabled&&!port.Spindel&&nachStopp.Any(t=>t.StartsWith("SPINDEL:0:"))&&!nachStopp.Any(t=>t.StartsWith("F:")),"Zeitablauf löst Ausnahme aus oder hält die Automatik nicht kontrolliert an");
   Fordern(diagnose.Text.Contains("Halt bestätigt. Spindel AUS bestätigt.")&&diagnose.Text.Contains("Erwartet: E:1:"),"Zeitablauf zeigt keine eindeutige Bestätigung in der Diagnose");
   port.Gesendet.Clear();port.HalteTempo=47000;
   arm.PerformClick();start.PerformClick();
   Warte(()=>port.Gesendet.Any(t=>t.StartsWith("F:200:::47000::")));
   port.StoppStumm=true;port.SpindelStumm=true;
   Warte(()=>!Feld<bool>(form,"VerbBeschaeftigt")&&diagnose.Text.Contains("Halt nicht bestätigt. Spindel AUS nicht bestätigt."));
   Fordern(zeitAusnahmen==0&&!start.Enabled&&!port.Spindel,"Fehlende Halt-/Spindelbestätigung beendet die Anwendung oder lässt den Auftrag frei");
   port.StoppStumm=false;port.SpindelStumm=false;
  } finally {AppDomain.CurrentDomain.FirstChanceException-=zeitBeobachter;}
  var ordner=Directory.CreateTempSubdirectory("CNC26-XYZ-");
  try {
   var datei=Path.Combine(ordner.FullName,"Tempo.cnc26");
   var stand=Feld<WerkstueckDaten>(form,"Stand");
   var hash=ProjektDatei.Speichern(datei,stand,"");
   typeof(Form1).GetField("ProjektPfad",Privat)!.SetValue(form,datei);
   typeof(Form1).GetField("ProjektHash",Privat)!.SetValue(form,hash);
   typeof(Form1).GetField("StartMerken",Privat)!.SetValue(form,new Action<string>(_=>{}));
   Ruf(form,"FahrtGeaendert",new FahrTempo{G1=35000,G2=36000,G3=37000});
   tiefe.Value=-2.2m;
   var gespeichert=ProjektDatei.Laden(datei);
   Fordern(gespeichert.Fahrwerte.G1==35000&&gespeichert.ZWerte.Eintauchen==-2.2m&&gespeichert.ZWerte.Ueberfahrt==10.1m,"G-/Z-Änderung nicht sofort im Projekt gespeichert");
   port.Gesendet.Clear();Ruf(form,"ProjektLaden",datei);
   const string g="GN:35000:36000:37000:::\n";
   Warte(()=>port.Gesendet.Contains(g));
   Fordern(verb.ZBereit&&znull.BackColor==System.Drawing.Color.ForestGreen&&port.Gesendet.SequenceEqual(new[]{g}),"Erneutes Laden verwirft Z-Null oder sendet nicht ausschließlich G");
   var andere=Path.Combine(ordner.FullName,"AnderesProjekt.cnc26");
   gespeichert.Fahrwerte=new FahrTempo{G1=44000,G2=45000,G3=46000};
   ProjektDatei.Speichern(andere,gespeichert,"");
   Ruf(form,"ProjektLaden",andere);
   const string gNeu="GN:44000:45000:46000:::\n";
   Warte(()=>port.Gesendet.Contains(gNeu));
   Fordern(verb.ZBereit&&znull.BackColor==System.Drawing.Color.ForestGreen&&!zblink.Enabled&&port.Gesendet.SequenceEqual(new[]{g,gNeu}),"Andere Projektdatei verwirft den gültigen Z-Bezug oder sendet falsche Geschwindigkeiten");
   port.Gesendet.Clear();
   Ruf(form,"ProjektZLaden",new ZWerte{Eintauchen=-3m,Ueberfahrt=12m});
   Fordern(verb.ZBereit&&znull.BackColor==System.Drawing.Color.ForestGreen&&port.Gesendet.IsEmpty&&hoehe.Value==12m&&tiefe.Value==-3m,"Projektwechsel bewegt Z oder verwirft den Bezug");
   var invalid=new WerkstueckDaten{Format="CNC26",Version=1,ZWerte=new ZWerte{Ueberfahrt=-1}};
   bool abgewiesen=false;try{ProjektDatei.Pruefen(invalid);}catch(InvalidDataException){abgewiesen=true;}
   Fordern(abgewiesen,"Negative Überfahrhöhe akzeptiert");
   form.Size=new System.Drawing.Size(1280,800);form.PerformLayout();
   using var bild=new System.Drawing.Bitmap(form.Width,form.Height);form.DrawToBitmap(bild,form.ClientRectangle);
   bild.Save(Path.Combine(Environment.CurrentDirectory,".pruefung","XYZ-Bedienung.png"));
  } finally {typeof(Form1).GetField("ProjektPfad",Privat)!.SetValue(form,"");foreach(var datei in Directory.GetFiles(ordner.FullName))File.Delete(datei);ordner.Delete();}

  port.Gesendet.Clear();
  verb.TempoVorgeben(new FahrTempo{G1=35000});
  Task.Run(()=>verb.ZAnfahrenAsync(verb.Kennung,-100,10,35000,true,CancellationToken.None)).GetAwaiter().GetResult();
  Fordern(port.Gesendet.Contains("F:::-1000:35000::\n"),"Z-Richtungsumkehr nicht berücksichtigt");
  port.Busy=true;port.Gesendet.Clear();
  bool gesperrt=false;try{Task.Run(()=>verb.ZAnfahrenAsync(verb.Kennung,-100,10,35000,true,CancellationToken.None)).GetAwaiter().GetResult();}catch(InvalidDataException){gesperrt=true;}
  Fordern(gesperrt&&!verb.ZBereit&&!port.Gesendet.Any(text=>text.StartsWith("F:")),"Z-Null während aktiver Fahrt gesetzt");
  port.Busy=false;
  var werkzeug=Feld<Button>(form,"BtnWerkzeug");
  var spindelTaste=Feld<Button>(form,"BtnSpindel");
  var xyTaste=Feld<Button>(form,"BtnXYNull");
  var wechselStopp=Feld<Button>(form,"BtnAbbruch");
  var wechselDaten=new Maschinendaten{SchritteX=100,SchritteY=200,SchritteZ=260};
  typeof(EinstPanel).GetField("Daten",Privat)!.SetValue(panel,wechselDaten);
  panel.ProjektFahrtSetzen(new FahrTempo{G1=59800,G2=37000,G3=36000});
  verb.TempoVorgeben(panel.FahrtLesen());
  Task.Run(()=>verb.ZAnfahrenAsync(verb.Kennung,260,5,35000,true,CancellationToken.None)).GetAwaiter().GetResult();
  var zVorher=port.Z;
  var xVorher=port.X;var yVorher=port.Y;
  port.Gesendet.Clear();port.Spindel=true;
  Fordern(werkzeug.Enabled,"Werkzeugwechseltaste ist im Stillstand gesperrt");
  werkzeug.PerformClick();
  Warte(()=>werkzeug.Enabled&&verb.WerkzeugOben);
  var hoch=port.Gesendet.ToList();
  Fordern(port.Z==zVorher+6500&&port.X==xVorher&&port.Y==yVorher&&!port.Spindel&&hoch.Contains("SPINDEL:0:::::\n")&&hoch.Contains("F:::6500:59800::\n")&&hoch.IndexOf("SPINDEL:0:::::\n")<hoch.IndexOf("F:::6500:59800::\n"),"Werkzeugwechsel hebt Z nicht um 25 mm bei ausgeschalteter Spindel an");
  Fordern(!verb.ZBereit&&werkzeug.BackColor==System.Drawing.Color.Firebrick&&!spindelTaste.Enabled&&!xyTaste.Enabled&&!znull.Enabled&&!arm.Enabled,"Wechselstellung hat falsche Anzeige oder lässt weitere Bewegungen zu");
  wechselDaten.WerkzeugHub=30;wechselDaten.WerkzeugAbsenkung=18;
  port.Gesendet.Clear();
  werkzeug.PerformClick();
  Warte(()=>werkzeug.Enabled&&!verb.WerkzeugOben);
  Fordern(port.Z==zVorher+1300&&port.Gesendet.Contains("F:::-5200:59800::\n")&&!verb.ZBereit&&zblink.Enabled&&werkzeug.BackColor==System.Drawing.SystemColors.Control,"Werkzeugwechsel senkt 20 mm nicht korrekt ab oder fordert kein neues Z-Null");
  var zNeu=port.Z;
  port.Gesendet.Clear();werkzeug.PerformClick();Warte(()=>werkzeug.Enabled&&verb.WerkzeugOben);
  Fordern(port.Z==zNeu+7800&&port.Gesendet.Contains("F:::7800:59800::\n"),"Geänderte Höhe wird im nächsten Werkzeugwechsel nicht verwendet");
  werkzeug.PerformClick();Warte(()=>werkzeug.Enabled&&!verb.WerkzeugOben);
  Fordern(port.Z==zNeu+3120&&port.Gesendet.Contains("F:::-4680:59800::\n"),"Geänderte Abfahrt wird im nächsten Werkzeugwechsel nicht verwendet");
  werkzeug.PerformClick();Warte(()=>werkzeug.Enabled&&verb.WerkzeugOben);
  port.Z+=100;port.Gesendet.Clear();
  werkzeug.PerformClick();Warte(()=>werkzeug.Enabled&&!verb.WerkzeugOben);
  Fordern(!port.Gesendet.Any(t=>t.StartsWith("F:"))&&!verb.ZBereit&&diagnose.Text.Contains("Wechselposition hat sich geändert"),"Geänderte Position lässt automatisches Absenken zu");
  port.StummZ=true;port.Gesendet.Clear();
  werkzeug.PerformClick();Warte(()=>wechselStopp.Enabled&&port.Gesendet.Contains("F:::7800:59800::\n"));
  typeof(Button).GetMethod("OnClick",BindingFlags.Instance|BindingFlags.NonPublic)!.Invoke(wechselStopp,new object[]{EventArgs.Empty});
  Warte(()=>werkzeug.Enabled);
  Fordern(port.Gesendet.Contains("STOP::::::\n")&&!verb.WerkzeugOben&&!verb.ZBereit,"Stopp der Werkzeugwechselfahrt wird nicht quittiert oder lässt Z-Null freigegeben");
  pumpe.PerformClick();Warte(()=>pumpe.Enabled&&port.Pumpe);
  verb.ZVergessen();port.Gesendet.Clear();antworten.Enqueue(true);
  var frageLauf=(Task<bool>)typeof(Form1).GetMethod("ZNullErfragen",Privat)!.Invoke(form,null)!;Warte(()=>frageLauf.IsCompleted);
  var flaeche=(long)typeof(MaschinenVerb).GetMethod("ZBezugLesen",Privat)!.Invoke(verb,new object[]{(double)typeof(EinstPanel).GetMethod("ZFaktor",Privat|BindingFlags.Public)!.Invoke(panel,null)!})!;
  Fordern(frageLauf.Result&&verb.ZBereit&&!port.Gesendet.Any(t=>t.StartsWith("F:"))&&flaeche==port.Z-(long)Math.Round((double)panel.ZLesen().Ueberfahrt*(double)typeof(EinstPanel).GetMethod("ZFaktor",Privat|BindingFlags.Public)!.Invoke(panel,null)!),"Ja zur Z-Höhe setzt Null nicht unter der Überfahrhöhe oder fährt");
  // "Nicht mehr fragen" gilt ab dem nächsten Mal; nach einem Werkzeugwechsel wird trotzdem gefragt.
  bool Erfragen(){var lauf=(Task<bool>)typeof(Form1).GetMethod("ZNullErfragen",Privat)!.Invoke(form,null)!;Warte(()=>lauf.IsCompleted);return lauf.Result;}
  var haken=typeof(Form1).GetField("FrageHaken",Privat)!;var immer=typeof(EinstPanel).GetProperty("ZNachWechsel",Privat)!;var fragt=typeof(EinstPanel).GetProperty("ZFragen",Privat)!;
  haken.SetValue(form,true);verb.ZVergessen();antworten.Enqueue(true);
  Fordern(Erfragen()&&!(bool)fragt.GetValue(panel)!,"Haken 'nicht mehr fragen' wird nicht gemerkt");
  haken.SetValue(form,false);verb.ZVergessen();fragen.Clear();
  Fordern(Erfragen()&&fragen.Count==0&&verb.ZBereit,"Trotz Haken wird gefragt oder Null nicht übernommen");
  immer.SetValue(panel,true);verb.ZVergessen();fragen.Clear();
  Fordern(!Erfragen()&&fragen.Count==1&&!verb.ZBereit,"Nach Werkzeugwechsel fehlt die Rückfrage");
  antworten.Enqueue(true);Fordern(Erfragen()&&!(bool)immer.GetValue(panel)!,"Bestätigte Höhe hebt die Pflichtfrage nicht auf");
  fragt.SetValue(panel,true);
  // Geänderte Eintauchtiefe: erst senkrecht nachstellen, dann die nächste Strecke.
  var zielTyp=typeof(MaschinenVerb).Assembly.GetType("CNC26.App.AutoZiel")!;
  var bahn=(System.Collections.IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(zielTyp))!;
  void Ziel(int x,int y,int z,int gang,bool tief,int anzeige){var o=Activator.CreateInstance(zielTyp,true)!;
   foreach(var w in new (string,object)[]{("X",x),("Y",y),("Z",z),("Gang",gang),("Tief",tief),("Anzeige",anzeige),("SpindelEin",tief)})zielTyp.GetField(w.Item1)!.SetValue(o,w.Item2);bahn.Add(o);}
  Ziel(0,0,1000,1,false,-1);Ziel(0,0,-200,3,true,-1);Ziel(100,0,-200,2,true,0);Ziel(100,100,-200,2,true,1);Ziel(100,100,1000,1,false,-1);Ziel(0,0,1000,1,false,2);
  var zFaktor=typeof(EinstPanel).GetMethod("ZFaktor",Privat|BindingFlags.Public)!.Invoke(panel,null)!;
  var sofort=new Sofort(i=>{if(i==0)typeof(MaschinenVerb).GetMethod("TiefeVorgeben",Privat)!.Invoke(verb,new object[]{-300});});
  port.Gesendet.Clear();
  var fahrt=(Task)typeof(MaschinenVerb).GetMethod("AutoFahrenAsync",Privat)!.Invoke(verb,new object[]{verb.Kennung,bahn,zFaktor,0.0,sofort,CancellationToken.None})!;
  Warte(()=>fahrt.IsCompleted);fahrt.GetAwaiter().GetResult();
  var wege=port.Gesendet.Where(s=>s.StartsWith("F:")).Select(s=>string.Join(":",s.Split(':').Skip(1).Take(3))).ToList();
  var nach=wege.IndexOf("::-100");
  Fordern(nach>0&&wege[nach-1].StartsWith("100::")&&wege[nach+1].StartsWith(":100:")&&wege.Contains("::1300"),"Geänderte Eintauchtiefe wird nicht am Bahnstückende angefahren: "+string.Join(" | ",wege));
  Task.Run(()=>verb.TrennenAsync()).GetAwaiter().GetResult();Fordern(!verb.ZBereit,"Z-Bezug überlebt das Trennen");
  Fordern(!port.Pumpe,"Pumpe läuft nach dem Trennen weiter");
  Console.WriteLine("XYZ geprüft: Nullsetzen, 0,1-mm-Steller, G1/G2/G3, Spindelfolge, direkte Überfahrhöhe, passive Tiefe, Live-G, Projektspeicherung, Richtungsumkehr, Stopp mit Rückfahrt, Pause/Restweg, zweiter Stopp und Zeitablauf mit und ohne Bestätigung, Pumpenschaltung und Werkzeugwechsel mit einstellbaren Wegen, eingefrorener Abfahrt je Wechsel, Abbruch und neuem Z-Bezug.");
 }
}
