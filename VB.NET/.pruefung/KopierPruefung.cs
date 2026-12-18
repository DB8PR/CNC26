using System;
using System.Linq;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Reflection;
using System.Drawing;
using System.Collections.Generic;
using System.Windows.Forms;
using CNC26.Core;
using CNC26.App;
static class KopierPruefung {
 const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic;
 static object Ruf(object o,string n,params object[] a)=>o.GetType().GetMethod(n,F).Invoke(o,a);
 static object Get(object o,string n)=>o.GetType().GetField(n,F).GetValue(o);
 static void Set(object o,string n,object v)=>o.GetType().GetField(n,F).SetValue(o,v);
 public static void Pruefen() {
  var w=new List<GerberLinie>();
  void Q(double x,double y,double b) {w.Add(new(){X2=x,Y2=y,Fraesen=false});var p=new[]{(x,y),(x+b,y),(x+b,y+b),(x,y+b),(x,y)};for(int i=1;i<p.Length;i++)w.Add(new(){X1=p[i-1].Item1,Y1=p[i-1].Item2,X2=p[i].Item1,Y2=p[i].Item2,Korrektur=FraesSeite.Mittig});}
  Q(10,10,60);Q(30,30,20);
  var quelle=new WerkstueckDaten{Format="CNC26",Version=1,Koordinaten=w,Folge=new(){2,1},Stege=new(){new(){Kontur=1,Anteil=.25,Breite=2},new(){Kontur=2,Anteil=.125,Breite=1}},Quelle=@"X:\private\Original.Mill",Original=Encoding.UTF8.GetBytes("Original")};quelle.QuelleHash=ProjektDatei.Hash(quelle.Original);
  string alt=JsonSerializer.Serialize(quelle);
  var paket=KopierPlan.Auswahl(quelle,new(){1,2});
  if(paket.Stege.Count!=2 || paket.Gruppen.Count!=1 || paket.Original.Length!=0 || paket.Quelle!="")throw new Exception("Kopierpaket verliert Haltestege/Gruppe oder enthält Quelldaten");
  var ziel=KopierPlan.Einfuegen(quelle,paket,100,0);ProjektDatei.Pruefen(ziel);
  if(ziel.Stege.Count!=4 || ziel.Stege[2].Kontur!=3 || ziel.Stege[3].Kontur!=4 || !ziel.Folge.SequenceEqual(new[]{2,1,4,3}) || JsonSerializer.Serialize(quelle)!=alt)throw new Exception("Kopierzuordnung oder Originalerhalt");
  var teil=KopierPlan.Auswahl(quelle,new(){2});if(teil.Koordinaten.Count!=5 || teil.Stege.Single().Kontur!=1 || teil.Gruppen.Count!=0)throw new Exception("Teilkopie");
  var automatisch=JsonSerializer.Deserialize<WerkstueckDaten>(alt);foreach(var l in automatisch.Koordinaten)l.Korrektur=FraesSeite.Automatisch;
  if(KopierPlan.Auswahl(automatisch,new(){2}).Koordinaten.Where(l=>l.Fraesen).Any(l=>l.Korrektur!=FraesSeite.Innen))throw new Exception("Teilkopie verliert wirksame Bearbeitungsseite");
  var ordner=Path.Combine(Environment.CurrentDirectory,".pruefung","ProjektFaelle",Guid.NewGuid().ToString("N"));Directory.CreateDirectory(ordner);var pfad=Path.Combine(ordner,"Kopieren.cnc26");
  using(var f=new Form1()) {
   Set(f,"StartMerken",(Action<string>)(p=>{}));Ruf(f,"ArbeitUebernehmen",w);Ruf(f,"RahmenAkt",300.0,200.0,10.0,true);
   var stand=(WerkstueckDaten)Get(f,"Stand");stand.Stege=quelle.Stege;stand.Folge=quelle.Folge;Ruf(f,"PlanNeu");Ruf(f,"ProjektMerken");
   Set(f,"SpeicherWahl",(Func<SaveFileDialog,DialogResult>)(d=>{d.FileName=pfad;return DialogResult.OK;}));Ruf(f,"ManuellSpeichern",false);
   string ablage="";Set(f,"KopieAblage",(Action<string>)(s=>ablage=s));Set(f,"KopieLesen",(Func<string>)(()=>ablage));
   var edit=(ToolStripMenuItem)f.MainMenuStrip.Items[3];edit.PerformClick();var b=(ZeichenFeld)Get(f,"Bild");b.Size=new Size(1000,650);using var bm=new Bitmap(1000,650);b.DrawToBitmap(bm,b.ClientRectangle);
   void Taste(Keys t)=>Ruf(b,"ProcessCmdKey",new Message(),t);
   void Platz(double x,double y) {b.DrawToBitmap(bm,b.ClientRectangle);var p=Point.Round((PointF)Ruf(b,"Punkt",x,y));Ruf(b,"OnMouseMove",new MouseEventArgs(MouseButtons.None,0,p.X,p.Y,0));Ruf(b,"OnMouseDown",new MouseEventArgs(MouseButtons.Left,1,p.X,p.Y,0));Ruf(b,"OnMouseUp",new MouseEventArgs(MouseButtons.Left,1,p.X,p.Y,0));Ruf(b,"OnMouseClick",new MouseEventArgs(MouseButtons.Left,1,p.X,p.Y,0));}
   Set(b,"Markiert",new HashSet<int>{0,1});Taste(Keys.Control|Keys.C);
   if(string.IsNullOrEmpty(ablage) || JsonSerializer.Deserialize<WerkstueckDaten>(ablage).Stege.Count!=2)throw new Exception("Strg+C erstellt keine vollständige Kopie");
   Taste(Keys.Control|Keys.V);if((string)Get(b,"Modus")!="Einfügen")throw new Exception("Strg+V fehlt");Platz(110,10);
   var gespeichert=ProjektDatei.Laden(pfad);if(gespeichert.Stege.Count!=4 || gespeichert.Koordinaten.Count!=20 || gespeichert.Gruppen.Single().Teile[0]!=3)throw new Exception("Einfügen verliert Haltestege/Gruppe");
   Taste(Keys.Control|Keys.V);Platz(210,10);if(ProjektDatei.Laden(pfad).Stege.Count!=6)throw new Exception("Mehrfaches Einfügen");
   Taste(Keys.Control|Keys.Z);Taste(Keys.Control|Keys.Z);if(ProjektDatei.Laden(pfad).Stege.Count!=2)throw new Exception("Einfügen rückgängig");
   Taste(Keys.Control|Keys.V);Platz(290,190);if(ProjektDatei.Laden(pfad).Koordinaten.Count!=10 || (string)Get(b,"Modus")!="Einfügen")throw new Exception("Unzulässige Position verändert Werkstück");Taste(Keys.Escape);
   b.DrawToBitmap(bm,b.ClientRectangle);Set(b,"Markiert",new HashSet<int>{0,1});Taste(Keys.Control|Keys.C);
   var a=Point.Round((PointF)Ruf(b,"Punkt",40.0,10.0));var z=Point.Round((PointF)Ruf(b,"Punkt",140.0,10.0));
   Ruf(b,"OnMouseDown",new MouseEventArgs(MouseButtons.Left,1,a.X,a.Y,0));Ruf(b,"OnMouseMove",new MouseEventArgs(MouseButtons.Left,1,z.X,z.Y,0));Ruf(b,"OnMouseUp",new MouseEventArgs(MouseButtons.Left,1,z.X,z.Y,0));
   if(ProjektDatei.Laden(pfad).Stege.Count!=4)throw new Exception("Kopieren durch Ziehen verliert Stege");
   b.DrawToBitmap(bm,b.ClientRectangle);bm.Save(@".pruefung\Kopieren.png");
   Taste(Keys.Control|Keys.Z);Set(b,"Markiert",new HashSet<int>{0,1});Taste(Keys.Delete);Taste(Keys.Control|Keys.V);Platz(110,10);
   if(ProjektDatei.Laden(pfad).Stege.Count!=2 || ProjektDatei.Laden(pfad).Koordinaten.Count!=10)throw new Exception("Kopie nach Löschen der Quelle verloren");
   var vorher=ProjektDatei.DateiHash(pfad);
   Platz(140,10);Taste(Keys.Control|Keys.V);
   if((string)Get(b,"Modus")!="Verschieben")throw new Exception("Strg+V hängt die ausdrücklich markierte Gruppe nicht an die Maus");
   Platz(290,190);
   if((string)Get(b,"Modus")!="Verschieben"||ProjektDatei.DateiHash(pfad)!=vorher)throw new Exception("Verschieben außerhalb des Rahmens übernommen");
   Taste(Keys.Escape);
   if((string)Get(b,"Modus")!=""||ProjektDatei.DateiHash(pfad)!=vorher)throw new Exception("Escape übernimmt Verschieben");
   Taste(Keys.Control|Keys.V);Platz(160,20);
   var verschoben=ProjektDatei.Laden(pfad);
   if(verschoben.Koordinaten.Count!=10||verschoben.Stege.Count!=2||verschoben.Gruppen.Count!=1||Math.Abs(verschoben.Koordinaten[1].X1-160)>0.001||Math.Abs(verschoben.Koordinaten[1].Y1-20)>0.001)throw new Exception("Verschieben erzeugt eine Kopie oder verliert Geometrie, Gruppe oder Haltestege");
   Taste(Keys.Control|Keys.Z);
   if(Math.Abs(ProjektDatei.Laden(pfad).Koordinaten[1].X1-110)>0.001)throw new Exception("Verschieben per Strg+V lässt sich nicht rückgängig machen");
  }
  Console.WriteLine("Kopieren geprüft: Strg+C/V, echte Ablage-Schnittstelle, Platzieren, mehrfach, Originalerhalt, Haltestege/Gruppen, Grenzen, Ziehkopie, Quelllöschung, Verschieben per Strg+V, Escape und Rückgängig.");
 }
}
