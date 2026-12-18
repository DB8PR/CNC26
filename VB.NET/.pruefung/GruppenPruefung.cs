using System;
using System.Linq;
using System.IO;
using System.Reflection;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using CNC26.Core;
using CNC26.App;
static class GruppenPruefung {
 const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic;
 static object Ruf(object o,string n,params object[] a)=>o.GetType().GetMethod(n,F).Invoke(o,a);
 static object Get(object o,string n)=>o.GetType().GetField(n,F).GetValue(o);
 static void Set(object o,string n,object v)=>o.GetType().GetField(n,F).SetValue(o,v);
 public static void Pruefen() {
  var linien=new List<GerberLinie>();
  void Quadrat(double x,double y,double b) {
   var p=new[]{(x,y),(x+b,y),(x+b,y+b),(x,y+b),(x,y)};
   linien.Add(new(){X2=x,Y2=y,Fraesen=false});
   for(int i=1;i<p.Length;i++)linien.Add(new(){X1=p[i-1].Item1,Y1=p[i-1].Item2,X2=p[i].Item1,Y2=p[i].Item2,Korrektur=FraesSeite.Mittig});
  }
  Quadrat(10,10,80);Quadrat(30,30,20);Quadrat(120,10,80);Quadrat(140,30,20);
  var k=KonturPlan.Erkennen(linien);
  var g=GruppenPlan.Erkennen(k,new(),new());
  if(g.Count!=2 || !g[0].Teile.SequenceEqual(new[]{1,2}) || !g[1].Teile.SequenceEqual(new[]{3,4}))throw new Exception("Plattengruppen nicht erkannt");
  var auto=KonturPlan.Reihenfolge(k);if(!auto.SequenceEqual(new[]{2,1,4,3}))throw new Exception("Automatik springt zwischen Platten");
  var pfad=Path.Combine(Environment.CurrentDirectory,".pruefung","Gruppen.cnc26");
  using(var form=new Form1()) {
   Set(form,"StartMerken",(Action<string>)(p=>{}));Ruf(form,"ArbeitUebernehmen",linien);
   Set(form,"SpeicherWahl",(Func<SaveFileDialog,DialogResult>)(d=>{d.FileName=pfad;return DialogResult.OK;}));Ruf(form,"ManuellSpeichern",false);
   var edit=(ToolStripMenuItem)form.MainMenuStrip.Items[3];edit.PerformClick();
   var b=(ZeichenFeld)Get(form,"Bild");b.Size=new Size(1000,650);using var bm=new Bitmap(1000,650);b.DrawToBitmap(bm,b.ClientRectangle);
   var p=Point.Round((PointF)Ruf(b,"Punkt",40.0,30.0));
   Ruf(b,"OnMouseDown",new MouseEventArgs(MouseButtons.Left,1,p.X,p.Y,0));Ruf(b,"OnMouseUp",new MouseEventArgs(MouseButtons.Left,1,p.X,p.Y,0));
   if(!((HashSet<int>)Get(b,"Markiert")).SetEquals(new[]{0,1}))throw new Exception("Gruppenauswahl nicht gemeinsam");
   b.WerkzeugWahl("Gruppe auflösen");
   if(((List<WerkGruppe>)Get(form,"ArbeitsGruppen")).Count!=1 || ((HashSet<int>)Get(b,"Markiert")).Count!=0)throw new Exception("Gruppe nicht vereinzelt");
   var stand=(WerkstueckDaten)Get(form,"Stand");stand.Stege.Add(new(){Kontur=2,Anteil=.125,Breite=2});Ruf(form,"ProjektMerken");
   Ruf(form,"PlanNeu");if(((List<WerkGruppe>)Get(form,"ArbeitsGruppen")).Count!=1)throw new Exception("Aufgelöste Gruppe automatisch neu erzeugt");
   using(var neu=new Form1()) {
    Set(neu,"StartMerken",(Action<string>)(p=>{}));Ruf(neu,"ProjektLaden",pfad);
    if(((List<WerkGruppe>)Get(neu,"ArbeitsGruppen")).Count!=1 || ((WerkstueckDaten)Get(neu,"Stand")).Stege.Count!=1)throw new Exception("Auflösen/Haltesteg nach Laden verloren");
   }
   Ruf(form,"GruppeAktion","Gruppieren",new List<int>{1,2});
   if(((List<WerkGruppe>)Get(form,"ArbeitsGruppen")).Count!=2)throw new Exception("Erneutes Gruppieren");
   Ruf(form,"FolgeAktion","Fräsfolge");b.DrawToBitmap(bm,b.ClientRectangle);
   Point Schild(int i) {var r=(Rectangle)Ruf(b,"GruppenSchild",i);return new(r.Left+r.Width/2,r.Top+r.Height/2);}
   var a=Schild(0);var z=Schild(1);
   Ruf(b,"OnMouseDown",new MouseEventArgs(MouseButtons.Left,1,a.X,a.Y,0));Ruf(b,"OnMouseMove",new MouseEventArgs(MouseButtons.Left,1,z.X,z.Y,0));
   b.DrawToBitmap(bm,b.ClientRectangle);bm.Save(@".pruefung\Werkgruppen.png");
   Ruf(b,"OnMouseUp",new MouseEventArgs(MouseButtons.Left,1,z.X,z.Y,0));
   if(!stand.Folge.SequenceEqual(new[]{4,3,2,1}) || !ProjektDatei.Laden(pfad).Folge.SequenceEqual(stand.Folge))throw new Exception("Ganzer Gruppentausch nicht gespeichert");
   var springend=new List<int>{2,4,1,3};Ruf(form,"FolgeSpeichern",springend);b.FolgeStart(k,springend);b.DrawToBitmap(bm,b.ClientRectangle);
   Point Nummer(int n) {var r=(Rectangle)Ruf(b,"FolgeSchild",k.Single(x=>x.Nummer==n));return new(r.Left+r.Width/2,r.Top+r.Height/2);}
   a=Nummer(4);z=Nummer(1);
   Ruf(b,"OnMouseDown",new MouseEventArgs(MouseButtons.Left,1,a.X,a.Y,0));Ruf(b,"OnMouseMove",new MouseEventArgs(MouseButtons.Left,1,z.X,z.Y,0));Ruf(b,"OnMouseUp",new MouseEventArgs(MouseButtons.Left,1,z.X,z.Y,0));
   if(!stand.Folge.SequenceEqual(new[]{4,3,2,1}) || !ProjektDatei.Laden(pfad).Folge.SequenceEqual(stand.Folge))throw new Exception("Nummerntausch zwischen Gruppen bleibt gesperrt oder zerreißt Gruppen");
   var bewegt=linien.Select(l=>new GerberLinie{X1=l.X1+1,Y1=l.Y1+1,X2=l.X2+1,Y2=l.Y2+1,Fraesen=l.Fraesen,Korrektur=l.Korrektur}).ToList();Ruf(form,"ArbeitUebernehmen",bewegt);
   if(!stand.Folge.SequenceEqual(new[]{4,3,2,1}))throw new Exception("Manuelle Folge durch Verschieben überschrieben");
  }
  var offen=new List<KonturDaten>{new(){Nummer=1,Punkte=new(){new(10,10),new(20,10)}},new(){Nummer=2,Punkte=new(){new(40,10),new(50,10)}}};
  if(GruppenPlan.Erkennen(offen,new(),new()).Count!=0 || GruppenPlan.Erkennen(offen,new(){new(){Teile=new(){1,2}}},new()).Count!=1)throw new Exception("Freie Konturen manuell gruppieren");
  Console.WriteLine("Werkstückgruppen geprüft: Plattenautomatik, gemeinsame Auswahl, Auflösen dauerhaft, Gruppieren, Haltestegerhalt, Gruppentausch, Speichern und manuelle Folge nach Verschieben.");
 }
}
