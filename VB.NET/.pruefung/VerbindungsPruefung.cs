using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Drawing;
using CNC26.App;
static class VerbindungsPruefung {
 sealed class TestPort : IGerPort {
  readonly string antwort;readonly int abVersuch;readonly Queue<string> teile=new();
  public readonly ManualResetEventSlim Sendet=new(false);
  public bool Offen,Freigegeben;public int Versuche;public string Gesendet="";
  public bool ZugriffLesenVerweigert,ZugriffSchliessenVerweigert;
  public TestPort(string text,int ab=1){antwort=text;abVersuch=ab;}
  public void Oeffnen(){Offen=true;}
  public void EingangLeeren(){teile.Clear();}
  public void Senden(string text){
   Versuche++;Gesendet+=text;Sendet.Set();
   if(Versuche>=abVersuch)for(int i=0;i<antwort.Length;i+=3)teile.Enqueue(antwort.Substring(i,Math.Min(3,antwort.Length-i)));
  }
  public string EmpfangLesen()=>ZugriffLesenVerweigert?throw new UnauthorizedAccessException():teile.Count>0?teile.Dequeue():"";
  public void Dispose(){Offen=false;Freigegeben=true;if(ZugriffSchliessenVerweigert)throw new UnauthorizedAccessException();}
 }
 const string Id="ID:CNC26:7029:IT-BORK:0.1.3:OK:";
 static void Fordern(bool wert,string text){if(!wert)throw new Exception(text);}
 static void Ungueltig(string text){Fordern(GerProtokoll.IdVersuchen(text)==null,"Ungültige ID erkannt: "+text);}
 static void Pumpen(Func<bool> fertig){var uhr=System.Diagnostics.Stopwatch.StartNew();while(!fertig()&&uhr.ElapsedMilliseconds<2000){Application.DoEvents();Thread.Sleep(2);}Fordern(fertig(),"Fensteraktion nicht abgeschlossen");}
 public static void Pruefen(){
  Fordern(GerProtokoll.Telegramm("ID","","","","","")=="ID::::::","ID-Anfrage hat falsche Feldzahl");
  var id=GerProtokoll.IdVersuchen(Id);Fordern(id!=null&&id.Model=="7029"&&id.Hersteller=="IT-BORK"&&id.Firmware=="0.1.3","ID-Daten falsch");
  foreach(var text in new[]{"CNC26:7029:72:0:0:IT-BORK:","CNC26: 7029: 72: 0: 0:IT-BORK:","CNC26:7029:7.2:0:0:IT-BORK:","CNC26: 7029: 7,2: 0: 0:IT-BORK:"}){
   var neu=GerProtokoll.IdVersuchen(text);
   Fordern(neu!=null&&neu.Model=="7029"&&neu.Hersteller=="IT-BORK"&&neu.Firmware=="7.2"&&GerProtokoll.IdLesen(text).Firmware=="7.2","Neue ID-Antwort nicht erkannt");
  }
  Ungueltig("CNC26:7029:7:0:0:IT-BORK:");
  foreach(var text in new[]{"ID:CNC26:7029:IT-BORK:0.1.3:OK",Id+":","ID:ZellRad:AVRKit:DB8PR:1.0:OK:","ID:CNC26:7029:IT-BORK:0.1.3:ERR:","ID:CNC26::IT-BORK:0.1.3:OK:","ID:CNC26:7029:ABCDEFGHIJKLM:0.1.3:OK:","ID:CNC26:7029:Ä:0.1.3:OK:"})Ungueltig(text);
  Task.Run(async()=>{
   var a=new TestPort(Id);var b=new TestPort("CNC26:7030:72:0:0:WERKSTATT:");var leer=new TestPort("");
   var ports=new Dictionary<string,TestPort>{{"COM14",a},{"COM15",b},{"COM16",leer}};
   using(var verb=new MaschinenVerb((name,baud)=>{Fordern(baud==128000,"Baudrate falsch");return ports[name];})){
    var funde=await verb.SuchenAsync(new[]{"COM14","COM15","COM16"},128000);
    Fordern(funde.Count==2&&a.Versuche==1&&b.Versuche==1&&leer.Versuche==2,"Suche oder Versuchszahl falsch: "+funde.Count+" / "+a.Versuche+" / "+b.Versuche+" / "+leer.Versuche);
    Fordern(leer.Freigegeben&&!verb.IstVerbunden,"Stiller Port nicht freigegeben oder vor Auswahl verbunden");
    Fordern(a.Gesendet=="ID::::::\n"&&leer.Gesendet=="ID::::::\nID::::::\n","Anfrageformat falsch");
    Fordern(await verb.AuswaehlenAsync(funde[0]),"Erste Auswahl fehlgeschlagen");
    Fordern(verb.Port=="COM14"&&a.Versuche==1,"Auswahl sendet zusätzliche ID");
    Fordern(await verb.AuswaehlenAsync(funde[1]),"Zweite Auswahl fehlgeschlagen");
    Fordern(verb.Port=="COM15"&&b.Versuche==1,"Maschinenwechsel sendet zusätzliche ID");
    verb.FundeFreigeben();Fordern(a.Freigegeben&&!b.Freigegeben,"Nicht ausgewählte Ports bleiben offen");
    var erneut=await verb.SuchenAsync(new[]{"COM15"},128000);
    Fordern(erneut.Count==1&&b.Versuche==1,"Aktive Maschine bei neuer Suche erneut abgefragt");
    await verb.TrennenAsync();Fordern(b.Freigegeben&&!verb.IstVerbunden&&verb.Kennung==null,"Trennen unvollständig");
   }
   var spaet=new TestPort(Id,2);
   using(var verb=new MaschinenVerb((name,baud)=>spaet)){
    var funde=await verb.SuchenAsync(new[]{"COM14"},128000);
    Fordern(funde.Count==1&&spaet.Versuche==2,"Zweiter Versuch findet Maschine nicht");
    await verb.AuswaehlenAsync(funde[0]);Fordern(spaet.Versuche==2,"Dritte ID bei Auswahl gesendet");
   }
   var neuFw=new TestPort(Id);var still=new TestPort("");
   using(var verb=new MaschinenVerb((name,baud)=>baud==115200?neuFw:still)){
    var funde=await verb.SuchenMitAltAsync(new[]{"COM14"},128000);
    Fordern(funde.Count==1&&funde[0].Baudrate==115200,"Ausweichbaudrate 115200 nicht gefunden");
   }
   var altFw=new TestPort(Id);var still2=new TestPort("");
   using(var verb=new MaschinenVerb((name,baud)=>baud==128000?altFw:still2)){
    var funde=await verb.SuchenMitAltAsync(new[]{"COM14"},115200);
    Fordern(funde.Count==1&&funde[0].Baudrate==128000,"Ausweichbaudrate 128000 nicht gefunden");
   }
   var keine=new TestPort("");int versuche=0;
   using(var verb=new MaschinenVerb((name,baud)=>{versuche++;return keine;})){
    var funde=await verb.SuchenMitAltAsync(new[]{"COM14"},115200);
    Fordern(funde.Count==0&&versuche==2,"Suche ohne Maschine probiert nicht genau zwei Baudraten: "+versuche);
   }
   var entfernt=new TestPort(Id);
   using(var verb=new MaschinenVerb((name,baud)=>entfernt)){
    var funde=await verb.SuchenAsync(new[]{"COM14"},128000);
    Fordern(await verb.AuswaehlenAsync(funde.Single()),"Testgerät nicht verbunden");
    entfernt.ZugriffLesenVerweigert=entfernt.ZugriffSchliessenVerweigert=true;
    await verb.MeldungenLesenAsync();
    Fordern(entfernt.Freigegeben&&!verb.IstVerbunden&&verb.Port=="","COM-Verbindungszustand nach verweigertem Zugriff nicht freigegeben");
   }
   foreach(var antwort in new[]{"","ID:Fremd:7029:IT-BORK:0.1.3:OK:\n",new string('x',81)+"\n"}){
    var falsch=new TestPort(antwort);using var verb=new MaschinenVerb((name,baud)=>falsch,10);
    var funde=await verb.SuchenAsync(new[]{"COM14"},128000);
    Fordern(funde.Count==0&&falsch.Versuche==2&&falsch.Freigegeben,"Nicht gefunden wird nicht regulär beendet");
   }
   var warten=new TestPort("");
   using(var verb=new MaschinenVerb((name,baud)=>warten)){
    var auftrag=verb.SuchenAsync(new[]{"COM14"},128000);
    Fordern(warten.Sendet.Wait(1000),"Suche nicht gestartet");verb.Abbrechen();
    var funde=await auftrag;Fordern(funde.Count==0&&warten.Freigegeben&&warten.Versuche==1,"Abbruch nicht regulär beendet");
   }
  }).GetAwaiter().GetResult();
  var bekannt=new VerbZuordnung{Port="COM14",Typ="CNC26",Model="7029",Hersteller="IT-BORK"};
  var eins=new GerFund("COM14",128000,new GerKennung("CNC26","7029","IT-BORK","NEU"));
  var zwei=new GerFund("COM15",128000,new GerKennung("CNC26","7029","IT-BORK","1.0"));
  Fordern(bekannt.Finden(new[]{eins,zwei})==eins,"Gespeicherte Auswahl oder Firmwarewechsel nicht erkannt");
  Fordern(bekannt.Finden(new[]{zwei})==zwei,"Eindeutiger COM-Wechsel nicht erkannt");
  Fordern(bekannt.Finden(new[]{zwei,new GerFund("COM16",128000,zwei.Kennung)})==null,"Mehrdeutiger COM-Wechsel automatisch gewählt");
  var anzeige=new TestPort(Id);GerFund gespeichert=null;int speicherzahl=0;
  using(var verb=new MaschinenVerb((name,baud)=>anzeige))using(var fenster=new FormVerbindung(verb,128000,null,()=>new[]{"COM14"},fund=>{gespeichert=fund;speicherzahl++;})){
   fenster.StartPosition=FormStartPosition.Manual;fenster.Location=new Point(-2500,-2500);fenster.Show();
   var wahl=(ComboBox)typeof(FormVerbindung).GetField("GerWahl",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(fenster);
   Pumpen(()=>wahl.Items.Count==1&&wahl.Enabled);wahl.DroppedDown=false;wahl.SelectedIndex=0;
   typeof(ComboBox).GetMethod("OnSelectionChangeCommitted",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(wahl,new object[]{EventArgs.Empty});
   Pumpen(()=>gespeichert!=null&&wahl.Enabled);
   Fordern(gespeichert.Port=="COM14"&&speicherzahl==1&&anzeige.Versuche==1&&verb.IstVerbunden,"Auswahl speichert oder verbindet nicht sofort");
   using var bild=new Bitmap(fenster.Width,fenster.Height);fenster.DrawToBitmap(bild,new Rectangle(Point.Empty,fenster.Size));bild.Save(".pruefung/Verbindung.png");fenster.Close();
  }
  using(var haupt=new Form1()){
   ToolStripMenuItem maschine=null;foreach(ToolStripItem eintrag in haupt.MainMenuStrip.Items)if(eintrag.Text=="&Maschine")maschine=(ToolStripMenuItem)eintrag;
   Fordern(maschine!=null&&maschine.DropDownItems[0].Text=="Maschine auswählen …"&&maschine.DropDownItems[0].Enabled,"Auswahlmenü fehlt");
  }
  Console.WriteLine("Automatische Suche geprüft: 100 ms, höchstens zwei ID-Abfragen, zwei Maschinen, stille/fremde Geräte ohne Ausnahme, sofortige Auswahl, Wiederzuordnung, Abbruch und Portfreigabe. Keine reale Hardware angesprochen.");
 }
}
