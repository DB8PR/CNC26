using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using CNC26.App;
using CNC26.Core;

static class DauerHandPruefung {
 const BindingFlags Privat=BindingFlags.Instance|BindingFlags.NonPublic;
 const string Halten="DL::::::\n", Bremse="BR::::::\n", Stopp="STOP::::::\n", Status="POS?::::::\n";
 const string Fahrwerte="G:60000:50000:40000:::\n";
 sealed class TestPort : IGerPort {
  readonly ConcurrentQueue<string> empfang=new();
  public readonly ConcurrentQueue<string> Gesendet=new();
  public string Firmware="7.3";
  public bool Belegt, Stumm;
  public int GFehler;
  public bool Markiert;
  public bool GStumm, GReserve;
  public int FFehler;
  public void AntwortEinreihen(string text)=>empfang.Enqueue(text);
  public void Oeffnen(){}
  public void EingangLeeren(){empfang.Clear();}
  public void Senden(string text){
   Gesendet.Enqueue(text);
   if(text=="ID::::::\n")empfang.Enqueue(Firmware=="74"?"CNC26:7029:74:0:0:IT-BORK:\r\n":$"ID:CNC26:7029:IT-BORK:{Firmware}:OK:\r\n");
   if(text==Status&&!Stumm)empfang.Enqueue($"Pos?: {(Belegt?0:1)}: -30: 10: 0:OK:\r\n");
   if(text=="F::1121::60000::\n")empfang.Enqueue("F:0:1120:0:60000:?:\r\n");
   if(text==Fahrwerte&&!GStumm){
    if(GFehler>0){GFehler--;empfang.Enqueue("G:59900:50000:40000::?:\r\n");}
    else empfang.Enqueue($"G: 60000: 50000: 40000:{(GReserve?" 0":"")}:{(Markiert?"?":"OK")}:\r\n");
   }
   if(text=="F:250:::60000::\n"){
    if(FFehler>0){FFehler=-1;empfang.Enqueue("F:249:::60000:?:\r\n");}
    else if(FFehler<0){FFehler=0;empfang.Enqueue("F:250:0:0:60000:?:\r\n");}
   }
  }
  public string EmpfangLesen()=>empfang.TryDequeue(out var text)?text:"";
  public void Dispose(){}
 }
 static void Fordern(bool stimmt,string meldung){if(!stimmt)throw new Exception(meldung);}
 static void Warte(Func<bool> fertig,int ms=2000){
  var uhr=Stopwatch.StartNew();
  while(!fertig()&&uhr.ElapsedMilliseconds<ms){Application.DoEvents();Thread.Sleep(2);}
  Fordern(fertig(),"Tastaturaktion nicht abgeschlossen");
 }
 static void Zeit(int ms){var uhr=Stopwatch.StartNew();Warte(()=>uhr.ElapsedMilliseconds>=ms,ms+500);}
 static void Taste(Form1 form,Keys taste,int msg=0x100,bool wiederholt=false){
  var nachricht=Message.Create(form.Handle,msg,IntPtr.Zero,wiederholt?(IntPtr)0x40000000:IntPtr.Zero);
  typeof(Form1).GetMethod("HandTaste",Privat)!.Invoke(form,new object[]{nachricht,taste});
 }
 static Form1 Fenster(MaschinenVerb verb,TestPort port){
  Task.Run(async()=>{var funde=await verb.SuchenAsync(new[]{"COM99"},128000);Fordern(await verb.AuswaehlenAsync(funde.Single()),"Testgerät nicht verbunden");}).GetAwaiter().GetResult();
  port.Gesendet.Clear();
  var form=new Form1(verb);
  _=form.Handle;
  var panel=typeof(Form1).GetField("EinstWerte",Privat)!.GetValue(form);
  typeof(EinstPanel).GetField("Daten",Privat)!.SetValue(panel,new Maschinendaten{HandSchritte=250,HandGkw=50000});
  ((EinstPanel)panel!).ProjektFahrtSetzen(new FahrTempo{G1=60000,G2=50000,G3=40000});
  return form;
 }
 public static void Pruefen(){
  SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
  var port=new TestPort();
  using(var verb=new MaschinenVerb((_,_)=>port))using(var form=Fenster(verb,port)){
   var start=(Task)typeof(Form1).GetMethod("FahrtwerteAnB",Privat)!.Invoke(form,new object[]{"beim Verbinden",false})!;
   Warte(()=>start.IsCompleted);start.GetAwaiter().GetResult();
   Fordern(port.Gesendet.SequenceEqual(new[]{"GN:60000:50000:40000:::\n",Fahrwerte}),"GN-Probe und Rückfall auf G beim Verbinden fehlen");
   var diagnose=(TextBox)typeof(Form1).GetField("Diagnose",Privat)!.GetValue(form)!;
   typeof(Form1).GetMethod("VerbAnzeige",Privat)!.Invoke(form,null);
   ((System.Windows.Forms.Timer)typeof(Form1).GetField("VerbTimer",Privat)!.GetValue(form)!).Stop();
   ((System.Windows.Forms.Timer)typeof(Form1).GetField("EmpfangTimer",Privat)!.GetValue(form)!).Stop();
   var signal=form.MainMenuStrip.Items.OfType<ToolStripButton>().Single(x=>x.Text=="Signalton");
   Fordern(signal.Enabled,"Signaltaste bei verbundener Steuerkarte gesperrt");
   signal.PerformClick();
   Warte(()=>diagnose.Text.Contains("TX B:300:300::::"));
   port.AntwortEinreihen("B:301:300:0:0:?:\r\n");
   verb.MeldungenLesenAsync().GetAwaiter().GetResult();
   Zeit(120);
   verb.MeldungenLesenAsync().GetAwaiter().GetResult();
   Fordern(port.Gesendet.Count(x=>x.StartsWith("B:"))==1&&port.Gesendet.Contains("B:300:300::::\n"),"Signalton wurde geprüft, wiederholt oder falsch gesendet");
   var tx="COM99 TX "+Fahrwerte.TrimEnd();
   var rx="COM99 RX G: 60000: 50000: 40000::OK:";
   Warte(()=>diagnose.Text.Contains(rx));
   Fordern(diagnose.Text.IndexOf(tx,StringComparison.Ordinal)>=0&&diagnose.Text.IndexOf(tx,StringComparison.Ordinal)<diagnose.Text.IndexOf(rx,StringComparison.Ordinal),"G-Telegramme fehlen oder sind vertauscht");
   port.AntwortEinreihen("UNBEKANNT:1::<\0\r\n");
   verb.MeldungenLesenAsync().GetAwaiter().GetResult();
   Warte(()=>diagnose.Text.Contains("COM99 RX UNBEKANNT:1::<<00>"));
   typeof(Form1).GetMethod("DiagnoseEintrag",Privat)!.Invoke(form,new object[]{"Bedienhinweis"});
   Fordern(diagnose.Text.Contains(tx)&&System.Text.RegularExpressions.Regex.IsMatch(diagnose.Text,@"(?m)^\d{2}-\d{2} \d{2}:\d{2}:\d{2} Bedienhinweis\r$"),"Bedienhinweis ohne Zeitstempel oder Protokoll überschrieben");
   port.Gesendet.Clear();
   port.GStumm=true;
   var stumm=verb.FahrwerteSendenAsync(new FahrTempo{G1=60000,G2=50000,G3=40000});
   Warte(()=>stumm.IsCompleted);
   Fordern(!stumm.GetAwaiter().GetResult()&&port.Gesendet.Count==4&&verb.FahrwerteHinweis.Contains("Keine G-Antwort"),"Fehlende G-Antwort wird nicht erneut angefordert");
   port.GStumm=false;port.GReserve=true;port.Gesendet.Clear();
   port.Markiert=true;port.GFehler=2;
   var pruefung=verb.FahrwerteSendenAsync(new FahrTempo{G1=60000,G2=50000,G3=40000});
   Warte(()=>pruefung.IsCompleted);
   Fordern(pruefung.GetAwaiter().GetResult()&&port.Gesendet.SequenceEqual(Enumerable.Repeat(Fahrwerte,3)),"Abweichung im G-Echo wird nicht korrigiert");
   port.Gesendet.Clear();
   string fehler=null;
   verb.UebertragungsFehler+=text=>fehler=text;
   port.GFehler=4;
   pruefung=verb.FahrwerteSendenAsync(new FahrTempo{G1=60000,G2=50000,G3=40000});
   Warte(()=>pruefung.IsCompleted);
   Fordern(!pruefung.GetAwaiter().GetResult()&&fehler!=null&&port.Gesendet.SequenceEqual(Enumerable.Repeat(Fahrwerte,4)),"Drei Wiederholungen oder Fehleranzeige fehlen");
   port.Gesendet.Clear();
   Fordern(GerProtokoll.HandBefehl("Z",-250,50000,true)=="F:::-250:50000::","Z-Telegramm enthält falsche Fahrwerte");
   Fordern(GerProtokoll.PosFertigLesen("E:1:0:0:0:OK:")==null&&GerProtokoll.PosFertigLesen("Pos?:1::0:0:OK:")==null,"Fremder oder unvollständiger Status gibt Dauerfahrt frei");
   Taste(form,Keys.Control|Keys.Right);
   Fordern(port.Gesendet.IsEmpty,"Kurze Fahrt zu früh gesendet");
   Taste(form,Keys.Right,0x101);
   Warte(()=>port.Gesendet.Contains("F:250:::60000::\n"));
   Zeit(230);
   Fordern(port.Gesendet.SequenceEqual(new[]{"F:250:::60000::\n"}),"Kurze Fahrt sendet zusätzliche Telegramme oder verwendet nicht G1");
   port.Gesendet.Clear();
   foreach(var (taste,telegramm) in new[]{(Keys.Up,"F::-250::60000::\n"),(Keys.Down,"F::250::60000::\n")}){
    Taste(form,Keys.Control|taste);Taste(form,taste,0x101);
    Warte(()=>port.Gesendet.Count==1);
    Fordern(port.Gesendet.SequenceEqual(new[]{telegramm}),"Kurze Y-Fahrt verwendet die falsche Richtung");
    Zeit(30);port.Gesendet.Clear();
   }

   port.FFehler=1;
   Taste(form,Keys.Control|Keys.Right);Taste(form,Keys.Right,0x101);
   Warte(()=>port.Gesendet.Count==1);
   Zeit(25);
   var uhr=Stopwatch.StartNew();
   while(port.Gesendet.Count==1&&uhr.ElapsedMilliseconds<1000){
    verb.MeldungenLesenAsync().GetAwaiter().GetResult();
    Thread.Sleep(10);
   }
   Fordern(port.Gesendet.SequenceEqual(Enumerable.Repeat("F:250:::60000::\n",2)),"Markiertes F-Echo wird nicht allgemein geprüft");
   verb.MeldungenLesenAsync().GetAwaiter().GetResult();
   port.Gesendet.Clear();

   Taste(form,Keys.Control|Keys.Down);
   Taste(form,Keys.Control|Keys.Down,wiederholt:true);
   Warte(()=>port.Gesendet.Count(x=>x==Halten)>=3);
   verb.MeldungenLesenAsync().GetAwaiter().GetResult();
   Zeit(110);
   verb.MeldungenLesenAsync().GetAwaiter().GetResult();
   var ablauf=port.Gesendet.ToArray();
   Fordern(ablauf[0]==Status&&ablauf[1]=="F::1121::60000::\n"&&ablauf.Skip(2).All(x=>x==Halten),"Dauerfahrt muss mit einem F starten und danach nur DL senden");
   Taste(form,Keys.ControlKey,0x101);
   Taste(form,Keys.Down,0x101);
   Warte(()=>port.Gesendet.Contains(Bremse));Zeit(260);
   Fordern(port.Gesendet.Last()==Bremse&&port.Gesendet.Count(x=>x==Bremse)==1&&!port.Gesendet.Contains(Stopp),"Loslassen muss genau einmal BR senden und DL beenden");
   typeof(Form).GetMethod("OnDeactivate",Privat)!.Invoke(form,new object[]{EventArgs.Empty});
   Warte(()=>port.Gesendet.Contains(Stopp));
   Fordern(port.Gesendet.Last()==Stopp,"Fensterwechsel während der Bremsrampe stoppt nicht sofort");
   port.Gesendet.Clear();

   Taste(form,Keys.Control|Keys.Right);Warte(()=>port.Gesendet.Contains(Halten));
   Taste(form,Keys.Right,0x101);Warte(()=>port.Gesendet.Contains(Bremse));
   port.AntwortEinreihen("E:1:250:0:0:OK:\r\n");
   verb.MeldungenLesenAsync().GetAwaiter().GetResult();
   typeof(Form).GetMethod("OnDeactivate",Privat)!.Invoke(form,new object[]{EventArgs.Empty});
   Zeit(150);Fordern(!port.Gesendet.Contains(Stopp),"Nach bestätigtem Bremsende wird unnötig STOP gesendet");
   port.Gesendet.Clear();

   port.Belegt=true;Taste(form,Keys.Control|Keys.Right);
   Warte(()=>port.Gesendet.Contains(Status));Zeit(170);Taste(form,Keys.Right,0x101);
   Fordern(port.Gesendet.SequenceEqual(new[]{Status}),"Dauerfahrt verlängert eine fremde Fahrt");
   port.Belegt=false;port.Gesendet.Clear();

   Taste(form,Keys.Control|Keys.Up);Warte(()=>port.Gesendet.Contains(Status));
   Taste(form,Keys.Up,0x101);Zeit(160);
   Fordern(port.Gesendet.SequenceEqual(new[]{Status}),"Loslassen während der Startprüfung löst Fahrt aus");
   port.Gesendet.Clear();

   port.Stumm=true;Taste(form,Keys.Control|Keys.Right);
   Warte(()=>port.Gesendet.Contains(Status));Zeit(170);Taste(form,Keys.Right,0x101);
   Fordern(port.Gesendet.SequenceEqual(new[]{Status}),"Dauerfahrt startet ohne bestätigten Stillstand");
   port.Stumm=false;port.Gesendet.Clear();

   var panel=(EinstPanel)typeof(Form1).GetField("EinstWerte",Privat)!.GetValue(form)!;
   panel.ProjektFahrtSetzen(new FahrTempo{G1=46000});
   Taste(form,Keys.Control|Keys.Up);Warte(()=>port.Gesendet.Contains(Halten));
   Fordern(port.Gesendet.Contains("F::-256::46000::\n"),"Mindestreserve oder Y-Richtung bei niedrigem G1 falsch");
   typeof(Form).GetMethod("OnDeactivate",Privat)!.Invoke(form,new object[]{EventArgs.Empty});
   Warte(()=>port.Gesendet.Contains(Stopp));Zeit(120);
   Fordern(port.Gesendet.Last()==Stopp,"Fensterwechsel beendet Dauerfahrt nicht");
   port.Gesendet.Clear();

   panel.ProjektFahrtSetzen(new FahrTempo{G1=60100});
   Taste(form,Keys.Control|Keys.PageUp);Warte(()=>port.Gesendet.Contains(Halten));
   Fordern(port.Gesendet.Contains("F:::1129:60100::\n"),"Startstrecke reicht bei G1 = 60100 nicht für beide Rampen");
   typeof(Form1).GetMethod("HandSchliessen",Privat)!.Invoke(form,new object[]{form,new FormClosingEventArgs(CloseReason.UserClosing,false)});
   Zeit(150);Fordern(port.Gesendet.Last()==Stopp,"Schließen beendet Dauerfahrt nicht");
  }
  var neueY=new TestPort{Firmware="74"};
  using(var verb=new MaschinenVerb((_,_)=>neueY))using(var form=Fenster(verb,neueY)){
   foreach(var (taste,telegramm) in new[]{(Keys.Up,"F::250::60000::\n"),(Keys.Down,"F::-250::60000::\n")}){
    Taste(form,Keys.Control|taste);Taste(form,taste,0x101);
    Warte(()=>neueY.Gesendet.Contains(telegramm));
    Zeit(30);neueY.Gesendet.Clear();
   }
  }
  var ohneBr=new TestPort{Firmware="7.2"};
  using(var verb=new MaschinenVerb((_,_)=>ohneBr))using(var form=Fenster(verb,ohneBr)){
   Taste(form,Keys.Control|Keys.Right);Warte(()=>ohneBr.Gesendet.Contains(Halten));
   Taste(form,Keys.Right,0x101);Warte(()=>ohneBr.Gesendet.Contains(Stopp));
   Fordern(!ohneBr.Gesendet.Contains(Bremse),"Firmware 7.2 erhält den neuen Bremsbefehl");
  }
  var alt=new TestPort{Firmware="7.1"};
  using(var verb=new MaschinenVerb((_,_)=>alt))using(var form=Fenster(verb,alt)){
   Taste(form,Keys.Control|Keys.Left);Warte(()=>!alt.Gesendet.IsEmpty);
   Zeit(320);Taste(form,Keys.Left,0x101);
   Fordern(alt.Gesendet.SequenceEqual(new[]{"X:-250:0:0:50000::\n"}),"V7.1 erhält Dauerbefehle");
  }
  Console.WriteLine("Dauerfahrt geprüft: Tippen, Halten ohne Quittungen, Loslassen, fehlende Stillstandsbestätigung, früher Abbruch, Fensterwechsel, Schließen und Firmware 7.1.");
 }
}
