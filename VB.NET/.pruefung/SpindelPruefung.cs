using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Drawing;
using CNC26.App;
static class SpindelPruefung {
 sealed class TestPort:IGerPort {
  readonly Queue<string> empfang=new();
  public readonly List<string> Befehle=new();
  public bool An,Stumm,Ignorieren,Defekt,Freigegeben;
  public int Fragen,AntwortAb=1;
  public TestPort(bool an){An=an;}
  public void Einspeisen(string text){empfang.Enqueue(text);}
  public void Oeffnen(){}
  public void EingangLeeren(){empfang.Clear();}
  public void Senden(string text){
   if(Defekt)throw new IOException("USB entfernt");
   Befehle.Add(text);
   if(text=="ID::::::\n")empfang.Enqueue("ID:CNC26:7029:IT-BORK:0.1.3:OK:\r\n");
   else if(text=="SPINDEL:1:::::\n"){if(!Ignorieren)An=true;}
   else if(text=="SPINDEL:0:::::\n"){if(!Ignorieren)An=false;}
   else if(text=="SPINDEL?::::::\n"){
    Fragen++;if(!Stumm&&Fragen>=AntwortAb)empfang.Enqueue("SPINDEL?: "+(An?"1":"0")+":::::\r\n");
   }else throw new Exception("Unerwarteter Befehl: "+text);
  }
  public string EmpfangLesen()=>empfang.Count>0?empfang.Dequeue():"";
  public void Dispose(){Freigegeben=true;}
 }
 sealed class TestFenster:Form1 {public Action BeimZeigen;public TestFenster(MaschinenVerb v):base(v){} protected override void OnLoad(EventArgs e){base.OnLoad(e);Location=new Point(-2500,-2500);} protected override void OnShown(EventArgs e){BeimZeigen?.Invoke();}}
 static void Fordern(bool b,string text){if(!b)throw new Exception(text);}
 static async Task Verbinden(MaschinenVerb v,string port="COM14"){
  var funde=await v.SuchenAsync(new[]{port},128000);Fordern(funde.Count==1,"ID fehlt");Fordern(await v.AuswaehlenAsync(funde[0]),"Auswahl fehlgeschlagen");
 }
 static object Feld(object o,string name)=>typeof(Form1).GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(o);
 static object Ruf(object o,string name)=>typeof(Form1).GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(o,null);
 static void Pumpen(Func<bool> fertig){var uhr=System.Diagnostics.Stopwatch.StartNew();while(!fertig()&&uhr.ElapsedMilliseconds<2000){Application.DoEvents();Thread.Sleep(2);}Fordern(fertig(),"UI-Aktion nicht abgeschlossen");}
 static void Anzeige(Form1 f){Ruf(f,"VerbAnzeige");((System.Windows.Forms.Timer)Feld(f,"VerbTimer")).Stop();}
 public static void Pruefen(){
  Fordern(GerProtokoll.SpindelFrage()=="SPINDEL?::::::"&&GerProtokoll.SpindelBefehl(true)=="SPINDEL:1:::::"&&GerProtokoll.SpindelBefehl(false)=="SPINDEL:0:::::","BASCOM-Befehle falsch");
  Fordern(GerProtokoll.SpindelLesen("SPINDEL?:1:::::")==true&&GerProtokoll.SpindelLesen("SPINDEL?: 0:::::")==false,"K1-Antwort nicht erkannt");
  Fordern(GerProtokoll.SpindelLesen("SPINDEL?:1:0:0:0:OK:")==true,"Numerische Spindelantwort nicht erkannt");
  Fordern(GerProtokoll.EnLesen("EN?:0:0:0:0:OK:")==true&&GerProtokoll.EnLesen("EN?:1:0:0:0:OK:")==false,"EN-Pinpegel falsch zugeordnet");
  Fordern(GerProtokoll.EnBefehl(true)=="EN:0:::::"&&GerProtokoll.EnBefehl(false)=="EN:1:::::","EN-Schaltbefehl enthält den falschen Pinpegel");
  Fordern(!GerProtokoll.SpindelLesen("SPINDEL?:1:2:0:0:OK:").HasValue&&!GerProtokoll.EnLesen("EN?:0:0:3:0:OK:").HasValue,"Ungültiges Reservefeld angenommen");
  foreach(var falsch in new[]{"SPINDEL?:2:::::","SPINDEL?:1::::ERR:","SPINDEL?:1::::", "ID:CNC26:7029:IT-BORK:0.1.3:OK:"})Fordern(!GerProtokoll.SpindelLesen(falsch).HasValue,"Falsche Statusantwort angenommen");

  // Am echten COM14 gemessen: Die ID war sauber; die Spindelantwort enthielt 04/05 in den Reservefeldern.
  var roh=System.Text.Encoding.Latin1.GetString(Convert.FromHexString("5350494E44454C3F3A313A0405043A3A043A3A0D0A"));
  Fordern(GerProtokoll.SpindelLesen(roh)==true,"Tatsächlich gemessene K1-Antwort wird verworfen");
  Fordern(!GerProtokoll.SpindelLesen("SPINDEL?:1\u0004:::::").HasValue,"Steuerzeichen im Zustandswert werden verschluckt");
  Fordern(!GerProtokoll.SpindelLesen("SPINDEL?:1:X:::\u0004:").HasValue,"Druckbare Inhalte in leeren Reservefeldern werden akzeptiert");
  Task.Run(async()=>{
   var port=new TestPort(true);using(var v=new MaschinenVerb((name,baud)=>port)){
    await Verbinden(v);Fordern(!v.SpindelAn.HasValue,"Zustand ohne Abfrage angenommen");
    Fordern(await v.SpindelPruefenAsync()==true,"Eingeschaltete Spindel beim Neustart übersehen");
    Fordern(port.Befehle.Count==2&&!port.Befehle.Any(t=>t.StartsWith("SPINDEL:")),"Startabfrage schaltet Maschine");
    Fordern(await v.SpindelSetzenAsync(false)==false&&!port.An,"Ausschalten nicht bestätigt");
    Fordern(await v.SpindelSetzenAsync(true)==true&&port.An,"Einschalten nicht bestätigt");
    Fordern(port.Befehle.Count(t=>t=="SPINDEL:1:::::\n")==1&&port.Befehle.Count(t=>t=="SPINDEL:0:::::\n")==1,"Schaltbefehl wiederholt");
    port.Ignorieren=true;Fordern(await v.SpindelSetzenAsync(false)==true,"Sollwert statt bestätigtem Istwert verwendet");
    port.Stumm=true;int vorher=port.Fragen,setzen=port.Befehle.Count(t=>t.StartsWith("SPINDEL:"));
    Fordern(!((await v.SpindelSetzenAsync(false)).HasValue)&&!v.SpindelAn.HasValue,"Ausbleibende Bestätigung als AUS angenommen");
    Fordern(port.Fragen-vorher==2&&port.Befehle.Count(t=>t.StartsWith("SPINDEL:"))-setzen==1,"Statuswiederholung schaltet erneut");
    port.Einspeisen("SPINDEL?:");await v.MeldungenLesenAsync();Fordern(!v.SpindelAn.HasValue,"Späte Teilantwort vorzeitig angenommen");
    port.Einspeisen("1:\u0004\u0005\u0004::\u0004::\r\n");await v.MeldungenLesenAsync();Fordern(v.SpindelAn==true,"Späte Zustandsmeldung nach Antwortfenster verloren");
    port.Defekt=true;Fordern(!((await v.SpindelPruefenAsync()).HasValue)&&!v.IstVerbunden&&port.Freigegeben,"USB-Fehler nicht freigegeben");
   }
   var spaet=new TestPort(false){AntwortAb=2};using(var v=new MaschinenVerb((name,baud)=>spaet)){
    await Verbinden(v);Fordern(await v.SpindelPruefenAsync()==false&&spaet.Fragen==2,"Zweite Statusabfrage fehlt");
   }
   var a=new TestPort(true);var b=new TestPort(false);using(var v=new MaschinenVerb((name,baud)=>name=="COM14"?a:b)){
    var funde=await v.SuchenAsync(new[]{"COM14","COM15"},128000);await v.AuswaehlenAsync(funde[0]);await v.SpindelPruefenAsync();
    await v.AuswaehlenAsync(funde[1]);Fordern(!v.SpindelAn.HasValue,"Zustand der alten Maschine übernommen");Fordern(await v.SpindelPruefenAsync()==false,"Neue Maschine nicht abgefragt");
    await v.TrennenAsync();Fordern(!v.SpindelAn.HasValue,"Zustand nach Trennen erhalten");
   }
  }).GetAwaiter().GetResult();
  WindowsFormsSynchronizationContext.AutoInstall=false; // DoEvents stellt den UI-Kontext sonst ab, Await liefe auf einem Nebenthread weiter.
  SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
  var uiport=new TestPort(true);using(var v=new MaschinenVerb((name,baud)=>uiport)){
   Task.Run(()=>Verbinden(v)).GetAwaiter().GetResult();
   using var f=new TestFenster(v);
   f.StartPosition=FormStartPosition.Manual;f.Location=new Point(-2500,-2500);f.Show();
   var taste=(Button)Feld(f,"BtnSpindel");var abfrage=(Task)Ruf(f,"SpindelAbfragen");Pumpen(()=>abfrage.IsCompleted);abfrage.GetAwaiter().GetResult();Anzeige(f);
   Fordern(taste.Text=="Spindel EIN"&&taste.BackColor==Color.Firebrick&&taste.Enabled,"Bestätigte Spindel leuchtet nicht rot");
   using(var bild=new Bitmap(f.MainMenuStrip.Width,f.MainMenuStrip.Height)){f.MainMenuStrip.DrawToBitmap(bild,new Rectangle(Point.Empty,bild.Size));bild.Save(".pruefung/SpindelEin.png");}
   taste.PerformClick();Pumpen(()=>taste.Enabled);Anzeige(f);Fordern(taste.Text=="Spindel AUS"&&taste.BackColor!=Color.Firebrick&&!uiport.An,"Taste schaltet nicht bestätigt aus");
   taste.PerformClick();Pumpen(()=>taste.Enabled);Anzeige(f);Fordern(taste.BackColor==Color.Firebrick&&uiport.An,"Taste schaltet nicht bestätigt ein");
   uiport.Stumm=true;abfrage=v.SpindelPruefenAsync();Pumpen(()=>abfrage.IsCompleted);Anzeige(f);
   uiport.Stumm=false;uiport.An=false;
   int vorErstklick=uiport.Befehle.Count;
   taste.PerformClick();Pumpen(()=>taste.Enabled);Anzeige(f);
   Fordern(uiport.An&&taste.Text=="Spindel EIN"&&uiport.Befehle.Skip(vorErstklick).Take(2).SequenceEqual(new[]{"SPINDEL?::::::\n","SPINDEL:1:::::\n"}),"Erster Klick fragt nicht ab und schaltet danach ein");
   uiport.Stumm=true;taste.PerformClick();Pumpen(()=>taste.Enabled);Anzeige(f);Fordern(taste.Text=="Spindel ?"&&taste.BackColor!=Color.Firebrick,"Unbekannter Zustand wird falsch angezeigt");
   int schalten=uiport.Befehle.Count(t=>t.StartsWith("SPINDEL:"));taste.PerformClick();Pumpen(()=>taste.Enabled);Anzeige(f);
   Fordern(uiport.Befehle.Count(t=>t.StartsWith("SPINDEL:"))==schalten,"Unbekannter Zustand schaltet blind");
   int vorEmpfang=uiport.Befehle.Count;uiport.Einspeisen("SPINDEL?:1:::::\r\n");
   var nachlesen=v.MeldungenLesenAsync();Pumpen(()=>nachlesen.IsCompleted);nachlesen.GetAwaiter().GetResult();
   Ruf(f,"SpindelStatusNeu"); // Zustandsereignis auf dem UI-Thread des Konsolen-Prüfprogramms ausführen.
   Pumpen(()=>taste.Text=="Spindel EIN");Anzeige(f);
   Fordern(taste.BackColor==Color.Firebrick&&uiport.Befehle.Count==vorEmpfang,"Späte Antwort aktualisiert Taste nicht ohne neue Anfrage");
   uiport.Stumm=false;uiport.An=true;taste.PerformClick();Pumpen(()=>taste.Enabled);Anzeige(f);
   Fordern(taste.Text=="Spindel AUS"&&!uiport.An,"Nach später Antwort fragt die Taste weiterhin nur ab statt zu schalten");
   v.TrennenAsync().GetAwaiter().GetResult();Anzeige(f);Fordern(!taste.Enabled&&taste.BackColor!=Color.Firebrick,"Getrennte Taste bleibt aktiv");f.Hide();
  }

  Exception nativFehler=null;string phase="Start";
  var uiThread=new Thread(()=>{
   SynchronizationContext.SetSynchronizationContext(null);
   var port=new TestPort(true);using var v=new MaschinenVerb((name,baud)=>port);
   try{
    phase="Probe";Task.Run(()=>Verbinden(v)).GetAwaiter().GetResult();phase="Form";
    using var f=new TestFenster(v);f.StartPosition=FormStartPosition.Manual;f.Location=new Point(-2500,-2500);
    phase="Handler";f.BeimZeigen=()=>f.BeginInvoke(new Action(async()=>{
     try{
      phase="Callback";Fordern(SynchronizationContext.Current is WindowsFormsSynchronizationContext,"Kein echter Windows-Forms-Kontext");
      var taste=(Button)Feld(f,"BtnSpindel");port.Stumm=true;phase="Abfrage";await v.SpindelPruefenAsync();phase="Anzeige";Anzeige(f);
      port.Einspeisen("SPINDEL?:1:::::\r\n");int vorher=port.Befehle.Count;
      var uhr=System.Diagnostics.Stopwatch.StartNew();while(taste.Text!="Spindel EIN"&&uhr.ElapsedMilliseconds<1000)await Task.Delay(10);
      Fordern(taste.Text=="Spindel EIN"&&taste.BackColor==Color.Firebrick&&port.Befehle.Count==vorher,"Laufender Empfang aktualisiert echte WinForms-Oberfläche nicht");
      port.Stumm=false;taste.PerformClick();uhr.Restart();while(!taste.Enabled&&uhr.ElapsedMilliseconds<1000)await Task.Delay(10);
      Fordern(taste.Text=="Spindel AUS"&&!port.An,"Nächster Klick im echten UI-Kontext schaltet nicht");
     }catch(Exception fehler){nativFehler=fehler;}finally{f.Hide();Application.ExitThread();}
    }));
    phase="Run";Application.Run(f);phase="Ende";
   }catch(Exception fehler){nativFehler=fehler;}
  });
  uiThread.IsBackground=true;uiThread.SetApartmentState(ApartmentState.STA);uiThread.Start();Fordern(uiThread.Join(5000),"Nativer UI-Test hängt: "+phase);if(nativFehler!=null)throw nativFehler;
  Console.WriteLine("Spindel geprüft: aktuelle BASCOM-Befehle, Startabfrage ohne Schalten, bestätigtes EIN/AUS, roter Taster, unbekannter Zustand, genau einmal Schalten, zwei Statusversuche, Maschinenwechsel, gemessene Rohbytes, späte Teilantworten, laufende Anzeige und USB-Fehler. Keine echte Hardware geschaltet.");
 }
}
