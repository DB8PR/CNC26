using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using CNC26.Core;
using CNC26.App;
static class StegPruefung {
 const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic;
 static object Ruf(object o,string n,params object[] a)=>o.GetType().GetMethod(n,F).Invoke(o,a);
 static object Get(object o,string n)=>o.GetType().GetField(n,F).GetValue(o);
 static double Len(GerberLinie l)=>Math.Sqrt((l.X2-l.X1)*(l.X2-l.X1)+(l.Y2-l.Y1)*(l.Y2-l.Y1));
 public static void Pruefen() {
  var p=new[]{(20.0,20.0),(60.0,20.0),(60.0,60.0),(20.0,60.0),(20.0,20.0)};
  var linien=new List<GerberLinie>{new(){X2=20,Y2=20,Fraesen=false}};
  for(int i=1;i<p.Length;i++)linien.Add(new(){X1=p[i-1].Item1,Y1=p[i-1].Item2,X2=p[i].Item1,Y2=p[i].Item2,Korrektur=FraesSeite.Mittig});
  var k=KonturPlan.Erkennen(linien);var folge=KonturPlan.Reihenfolge(k);var basis=KonturPlan.Berechnen(k,2);
  foreach(double anteil in new[]{0.0,0.125,0.25,0.999}) {
   var stege=new List<HalteSteg>{new(){Kontur=1,Anteil=anteil,Breite=2}};
   var w=StegPlan.Anwenden(basis,k,folge,stege,2);
   if(Math.Abs(w.Where(l=>l.Haltesteg).Sum(Len)-4)>1e-7 || w.Any(l=>l.Haltesteg&&l.Fraesen) || Math.Abs(w.Where(l=>l.Fraesen).Sum(Len)-156)>1e-7)throw new Exception("Steg-/Fräserbreite/Nahtstelle");
   for(int i=1;i<w.Count;i++)if(Math.Abs(w[i-1].X2-w[i].X1)+Math.Abs(w[i-1].Y2-w[i].Y1)>1e-7)throw new Exception("Steg unterbricht Fahrplan");
  }
  var doppelt=new List<HalteSteg>{new(){Kontur=1,Anteil=.125,Breite=2},new(){Kontur=1,Anteil=.125,Breite=2}};
  if(Math.Abs(StegPlan.Anwenden(basis,k,folge,doppelt,2).Where(l=>l.Haltesteg).Sum(Len)-4)>1e-7)throw new Exception("Überlappende Stege");
  var datei=Path.Combine(Environment.CurrentDirectory,".pruefung","Steg.cnc26");var stand=new WerkstueckDaten{Format="CNC26",Version=1,Koordinaten=linien,Stege=doppelt};
  ProjektDatei.Speichern(datei,stand,ProjektDatei.DateiHash(datei));if(ProjektDatei.Laden(datei).Stege[0].Anteil!=.125)throw new Exception("Steg nicht gespeichert");
  using(var form=new Form1()) {
   Ruf(form,"ArbeitUebernehmen",linien);
   var edit=(ToolStripMenuItem)form.MainMenuStrip.Items[3];edit.PerformClick();
   var b=(ZeichenFeld)Get(form,"Bild");b.Size=new Size(1000,650);using var bm=new Bitmap(1000,650);b.DrawToBitmap(bm,b.ClientRectangle);
   var leiste=(VorschauLeiste)Get(form,"Vorschau");var knopf=leiste.Werkzeuge.Items.OfType<ToolStripButton>().Single(x=>x.Text=="Haltesteg");
   if(!knopf.Available)throw new Exception("Haltestegknopf fehlt");knopf.PerformClick();
   var ort=Point.Round((PointF)Ruf(b,"Punkt",40.0,20.0));Ruf(b,"OnMouseClick",new MouseEventArgs(MouseButtons.Left,1,ort.X,ort.Y,0));
   var daten=(WerkstueckDaten)Get(form,"Stand");if(daten.Stege.Count!=1 || Math.Abs(daten.Stege[0].Anteil-.125)>.002)throw new Exception("LM setzt keinen Steg");
   b.DrawToBitmap(bm,b.ClientRectangle);bm.Save(@".pruefung\Haltesteg.png");
   var v=(List<GerberLinie>)Get(leiste,"Wege");if(!v.Any(x=>x.Haltesteg))throw new Exception("Vorschau ohne Steg");
   Ruf(form,"StegLoeschen",0);if(daten.Stege.Count!=0 || ((List<GerberLinie>)Get(leiste,"Wege")).Any(x=>x.Haltesteg))throw new Exception("Steg entfernen");
   b.StegModusWechsel();
  }
  Console.WriteLine("Haltestege geprüft: LM/Knopf, Breite einschließlich Fräser, Naht/Ecken, Überlappung, durchgehende Wege, Vorschau, Entfernen und Dateirundlauf.");
 }
}