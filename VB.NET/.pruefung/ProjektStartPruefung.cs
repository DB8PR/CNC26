using System;
using System.IO;
using System.Reflection;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Forms;
using CNC26.Core;
using CNC26.App;
static class ProjektStartPruefung {
 const BindingFlags Flags=BindingFlags.NonPublic|BindingFlags.Instance;
 static object Aufruf(object o,string n,params object[] a)=>o.GetType().GetMethod(n,Flags).Invoke(o,a);
 static void Setzen(object o,string n,object w)=>o.GetType().GetField(n,Flags).SetValue(o,w);
 static object Lesen(object o,string n)=>o.GetType().GetField(n,Flags).GetValue(o);
 public static void Pruefen() {
  var ordner=Path.Combine(Environment.CurrentDirectory,".pruefung","ProjektFaelle",Guid.NewGuid().ToString("N"));Directory.CreateDirectory(ordner);
  var quelle=Path.Combine(ordner,"Neustart.Mill");var start=Path.Combine(ordner,"LetzteDatei.txt");var projekt=Path.Combine(ordner,"Mein Werkstück_"+DateTime.Now.ToString("yyyy-MM-dd")+".cncdb");
  var original=File.ReadAllBytes(@"E:\OneDrive - JGU\onedrive\! IMB Projekte\IMB CNC Maschine\CNC Fräsmaschine\XGerber\FräsT1 100x80+KQD.Mill");File.WriteAllBytes(quelle,original);
  using(var gerber=(OpenFileDialog)typeof(Form1).GetMethod("GerberDialog",BindingFlags.Static|BindingFlags.NonPublic)!.Invoke(null,null)!) {
   var filter=gerber.Filter.Split('|');
   if(gerber.FilterIndex!=1||filter[1]!="*.mill"||!filter[3].Contains("*.special*"))throw new Exception("Gerber-Dialog zeigt .mill nicht zuerst oder verliert .Special2");
  }
  double sollX; int dialoge=0;
  using(var form=new Form1()) {
   Setzen(form,"StartMerken",(Action<string>)(p=>File.WriteAllText(start,p)));
   Setzen(form,"SpeicherWahl",(Func<SaveFileDialog,DialogResult>)(d=>{
    dialoge++;if(d.Title!="Projekt speichern" || !d.FileName.StartsWith("Neustart_") || !d.FileName.Contains(DateTime.Now.ToString("yyyy-MM-dd")) || !d.FileName.EndsWith(".cncdb") || d.DefaultExt!="cncdb" || !d.Filter.Contains("*.cnc26"))throw new Exception("Name, Datum oder Projektendungen fehlen im Speicherdialog");d.FileName=projekt;return DialogResult.OK;
   }));
   Aufruf(form,"DateiLaden",quelle,true);
   if(!(bool)Lesen(form,"Ungesichert") || dialoge!=0 || File.Exists(start) || !form.Text.Contains("Neustart.Mill") || !form.Text.Contains("ungespeichert (Strg+S)"))throw new Exception("Importname oder Speicherstatus im Titel fehlt");
   var daten=(List<GerberLinie>)Lesen(form,"Soll");
   var kopie=daten.Select(l=>new GerberLinie{X1=l.X1+3,Y1=l.Y1+4,X2=l.X2+3,Y2=l.Y2+4,Fraesen=l.Fraesen,Korrektur=l.Korrektur,Neu=l.Neu}).ToList();sollX=kopie[1].X1;
   Setzen(form,"FraeserD",3.2);Aufruf(form,"ArbeitUebernehmen",kopie);
   if(dialoge!=0 || File.Exists(projekt))throw new Exception("Dialog während unbenannter Bearbeitung");
   Aufruf(form,"ManuellSpeichern",false);
   Aufruf(form,"ArbeitUebernehmen",kopie);Aufruf(form,"ManuellSpeichern",false);
   if(dialoge!=1 || !File.Exists(projekt) || File.ReadAllText(start)!=projekt || (bool)Lesen(form,"Ungesichert") || !form.Text.Contains(Path.GetFileName(projekt)) || !form.Text.Contains("Projekt gespeichert"))throw new Exception("Projektname, Speicherstatus oder Startpfad fehlt");
  }
  var hash=ProjektDatei.DateiHash(projekt);
  using(var neu=new Form1()) {
   Setzen(neu,"StartMerken",(Action<string>)(p=>File.WriteAllText(start,p)));
   Setzen(neu,"StartLesen",(Func<string>)(()=>File.ReadAllText(start)));
   Setzen(neu,"SpeicherWahl",(Func<SaveFileDialog,DialogResult>)(d=>throw new Exception("Unnötiger Dialog beim Laden")));
   Aufruf(neu,"StartLaden",null,EventArgs.Empty);
   var daten=(List<GerberLinie>)Lesen(neu,"Soll");
   if(daten[1].X1!=sollX || (double)Lesen(neu,"FraeserD")!=3.2)throw new Exception("Neustart lädt Original statt Bearbeitung");
   if(ProjektDatei.DateiHash(projekt)!=hash)throw new Exception("Neustart verändert gespeichertes Projekt");
   daten[1].X1+=0.1;Aufruf(neu,"ArbeitUebernehmen",daten);if((bool)Lesen(neu,"Ungesichert") || ProjektDatei.Laden(projekt).Koordinaten[1].X1!=sollX+0.1)throw new Exception("Stilles Speichern nach Neustart");
  }
  using(var nurImport=new Form1()) {
   var ziel=Path.Combine(ordner,"Nur Import.cnc26");int anfragen=0;
   Setzen(nurImport,"StartMerken",(Action<string>)(p=>{}));
   Setzen(nurImport,"WechselWahl",(Func<string,DialogResult>)(name=>name=="Neustart.Mill"?DialogResult.Yes:throw new Exception("Falsches Werkstück in der Speicherabfrage")));
   Setzen(nurImport,"SpeicherWahl",(Func<SaveFileDialog,DialogResult>)(d=>{anfragen++;d.FileName=ziel;return DialogResult.OK;}));
   Aufruf(nurImport,"DateiLaden",quelle,true);
   var ende=new FormClosingEventArgs(CloseReason.UserClosing,false);Aufruf(nurImport,"ProjektSchliessen",null,ende);
   if(ende.Cancel || anfragen!=1 || !File.Exists(ziel))throw new Exception("Reiner Import beim Schließen nicht gespeichert");
  }
  using(var abbruch=new Form1()) {
   Setzen(abbruch,"WechselWahl",(Func<string,DialogResult>)(name=>DialogResult.Yes));
   Setzen(abbruch,"SpeicherWahl",(Func<SaveFileDialog,DialogResult>)(d=>DialogResult.Cancel));
   Aufruf(abbruch,"DateiLaden",quelle,true);
   var ende=new FormClosingEventArgs(CloseReason.UserClosing,false);Aufruf(abbruch,"ProjektSchliessen",null,ende);
   if(!ende.Cancel || !(bool)Lesen(abbruch,"Ungesichert"))throw new Exception("Abbrechen verwirft Werkstück");
  }
  using(var wechsel=new Form1()) {
   Setzen(wechsel,"StartMerken",(Action<string>)(p=>{}));
   Setzen(wechsel,"SpeicherWahl",(Func<SaveFileDialog,DialogResult>)(d=>throw new Exception("Wechsel öffnet ungefragt den Speicherdialog")));
   Aufruf(wechsel,"DateiLaden",quelle,true);
   Setzen(wechsel,"WechselWahl",(Func<string,DialogResult>)(name=>DialogResult.Cancel));
   Aufruf(wechsel,"WerkstueckNeu",null,EventArgs.Empty);
   if(!(bool)Lesen(wechsel,"Ungesichert"))throw new Exception("Abbrechen beim Wechsel verliert den Import");
   Setzen(wechsel,"WechselWahl",(Func<string,DialogResult>)(name=>DialogResult.No));
   var zielHash=ProjektDatei.DateiHash(projekt);
   if(!(bool)Aufruf(wechsel,"DateiLaden",projekt,false) || ProjektDatei.DateiHash(projekt)!=zielHash)throw new Exception("Öffnen ohne Speichern fehlgeschlagen");
  }
  if(!File.ReadAllBytes(quelle).SequenceEqual(original))throw new Exception("Importquelle verändert");
  var alt=Path.Combine(ordner,"Bestand.CNC26");File.Copy(projekt,alt);
  var kopieNeu=Path.ChangeExtension(alt,".cncdb");
  using(var bestand=new Form1()) {
   Setzen(bestand,"StartMerken",(Action<string>)(p=>File.WriteAllText(start,p)));
   Setzen(bestand,"SpeicherWahl",(Func<SaveFileDialog,DialogResult>)(d=>throw new Exception("Strg+S verlangt bei Altprojekt einen neuen Namen")));
   if(!(bool)Aufruf(bestand,"DateiLaden",alt,false))throw new Exception("Bisherige Endung ließ sich nicht öffnen");
   Aufruf(bestand,"ManuellSpeichern",false);
   if(File.Exists(kopieNeu)||File.ReadAllText(start)!=alt)throw new Exception("Bisherige Projektdatei wurde ungefragt umgestellt");
   var altHash=ProjektDatei.DateiHash(alt);
   Setzen(bestand,"SpeicherWahl",(Func<SaveFileDialog,DialogResult>)(d=>{
    if(d.FileName!="Bestand.cncdb")throw new Exception("Speichern unter schlägt nicht die neue Endung vor");
    d.FileName=kopieNeu;return DialogResult.OK;
   }));
   Aufruf(bestand,"ManuellSpeichern",true);
   if(!File.Exists(kopieNeu)||ProjektDatei.DateiHash(alt)!=altHash||File.ReadAllText(start)!=kopieNeu)throw new Exception("Umstellung hat Altdatei verändert oder neue Datei nicht übernommen");
  }
  var umbenannt=Path.Combine(ordner,"Umbenannt.cncdb");File.Copy(projekt,umbenannt);
  using(var neu=new Form1()) {
   Setzen(neu,"StartLesen",(Func<string>)(()=>Path.ChangeExtension(umbenannt,".cnc26")));
   Setzen(neu,"StartMerken",(Action<string>)(p=>File.WriteAllText(start,p)));
   Aufruf(neu,"StartLaden",null,EventArgs.Empty);
   if(File.ReadAllText(start)!=umbenannt||!neu.Text.Contains("Umbenannt.cncdb"))throw new Exception("Manuell umbenanntes letztes Projekt fehlt beim Neustart");
  }
  File.Copy(projekt,quelle+".cnc26");
  using(var neu=new Form1()) {
   Setzen(neu,"StartMerken",(Action<string>)(p=>File.WriteAllText(start,p)));
   Aufruf(neu,"DateiLaden",quelle,false);
   if(File.ReadAllText(start)!=quelle+".cnc26")throw new Exception("Bisheriges Begleitprojekt wurde nicht erkannt");
   File.Copy(projekt,quelle+".cncdb");
   Aufruf(neu,"DateiLaden",quelle,false);
   if(File.ReadAllText(start)!=quelle+".cncdb")throw new Exception("Bei zwei Begleitprojekten wurde die neue Endung nicht bevorzugt");
  }
  using(var auswahl=(Form)Activator.CreateInstance(typeof(Form1).Assembly.GetType("CNC26.App.FormProjektWahl")!,ordner)!) {
   var liste=(ListView)Lesen(auswahl,"Liste");
   var namen=liste.Items.Cast<ListViewItem>().Select(item=>item.Text).ToArray();
   if(!namen.Contains("Bestand.CNC26")||!namen.Contains("Bestand.cncdb")||namen.Contains("Neustart.Mill"))throw new Exception("Projektauswahl zeigt nicht beide Endungen getrennt vom Gerber-Import");
  }
  using(var verschieben=new Form1()) {
   Setzen(verschieben,"SpeicherWahl",(Func<SaveFileDialog,DialogResult>)(d=>throw new Exception("Verschieben verlangt Speichern")));
   var innen=new List<GerberLinie>{new(){X1=-5,Y1=10,X2=5,Y2=10,Fraesen=false},new(){X1=5,Y1=10,X2=15,Y2=10}};
   Aufruf(verschieben,"ArbeitUebernehmen",innen);
   if(!ReferenceEquals(Lesen(verschieben,"Soll"),innen) || !(bool)Lesen(verschieben,"Ungesichert"))throw new Exception("Alter Trennsatz blockiert gültiges Verschieben");
   var aussen=new List<GerberLinie>{new(){X1=-1,Y1=10,X2=9,Y2=10}};
   Aufruf(verschieben,"ArbeitUebernehmen",aussen);
   if(!ReferenceEquals(Lesen(verschieben,"Soll"),innen) || !((TextBox)Lesen(verschieben,"Diagnose")).Text.Contains("Arbeitsbereich überschritten"))throw new Exception("Ungültige Fräslinie wurde übernommen oder blieb ohne Diagnose");
  }
  Console.WriteLine("Gerber-Filter, Speicherstatus, neue und alte Projektendung, Speichern unter, umbenannte Startdatei und Projektauswahl geprüft.");
 }
}
