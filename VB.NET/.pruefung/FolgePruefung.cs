using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using CNC26.Core;
using CNC26.App;
static class FolgePruefung {
 const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic;
 static object Ruf(object o,string n,params object[] a)=>o.GetType().GetMethod(n,F).Invoke(o,a);
 static void Set(object o,string n,object v)=>o.GetType().GetField(n,F).SetValue(o,v);
 static object Get(object o,string n)=>o.GetType().GetField(n,F).GetValue(o);
 public static void Pruefen() {
  var linien=new List<GerberLinie>();
  void Quadrat(double x,double y,double b) {
   linien.Add(new(){X2=x,Y2=y,Fraesen=false});
   var p=new[]{(x,y),(x+b,y),(x+b,y+b),(x,y+b),(x,y)};
   for(int i=1;i<p.Length;i++)linien.Add(new(){X1=p[i-1].Item1,Y1=p[i-1].Item2,X2=p[i].Item1,Y2=p[i].Item2,Korrektur=FraesSeite.Mittig});
  }
  Quadrat(10,10,100);Quadrat(30,30,20);Quadrat(140,20,30);
  var k=KonturPlan.Erkennen(linien);
  if(KonturPlan.FolgeSicher(k,new(){1,2,3}))throw new Exception("Außen vor innen akzeptiert");
  var korr=KonturPlan.FolgeKorrigieren(k,new(){1,3,2});
  if(!KonturPlan.FolgeSicher(k,korr) || !korr.SequenceEqual(new[]{3,2,1}))throw new Exception("Reihenfolgekorrektur");
  var folge=new List<int>{3,2,1};var weg=KonturPlan.Berechnen(k,2,folge);
  if(weg.Skip(1).Take(4).Min(l=>Math.Min(l.X1,l.X2))!=140 || weg.Skip(6).Take(4).Min(l=>Math.Min(l.X1,l.X2))!=30 || weg.Skip(11).Take(4).Min(l=>Math.Min(l.X1,l.X2))!=10)throw new Exception("Fahrtwege folgen nicht manueller Folge");
  var projekt=new WerkstueckDaten{Format="CNC26",Version=1,Koordinaten=linien,Folge=folge};
  var pfad=Path.Combine(Environment.CurrentDirectory,".pruefung","Folge.cnc26");
  ProjektDatei.Speichern(pfad,projekt,ProjektDatei.DateiHash(pfad));
  if(!ProjektDatei.Laden(pfad).Folge.SequenceEqual(folge))throw new Exception("Fräsfolge nicht gespeichert");
  using(var form=new Form1()) {
   Set(form,"StartMerken",(Action<string>)(p=>{}));
   Ruf(form,"ArbeitUebernehmen",linien);Ruf(form,"FolgeAktion","Fräsfolge");
   var bild=(ZeichenFeld)Get(form,"Bild");bild.Size=new Size(1000,650);
   using var bm=new Bitmap(1000,650);bild.DrawToBitmap(bm,bild.ClientRectangle);
   Set(form,"SpeicherWahl",(Func<SaveFileDialog,DialogResult>)(d=>{d.FileName=pfad;return DialogResult.OK;}));
   Ruf(form,"ManuellSpeichern",false);Ruf(form,"FolgeAktion","Fräsfolge");bild.DrawToBitmap(bm,bild.ClientRectangle);
   Set(form,"SpeicherWahl",(Func<SaveFileDialog,DialogResult>)(d=>throw new Exception("Erneuter Namensdialog bei Fräsfolge")));
   Point Schild(int nummer) {var r=(Rectangle)Ruf(bild,"FolgeSchild",k.Single(x=>x.Nummer==nummer));return new Point(r.Left+r.Width/2,r.Top+r.Height/2);}
   void Maus(string name,Point p)=>Ruf(bild,name,new MouseEventArgs(MouseButtons.Left,1,p.X,p.Y,0));
   void Tausch(int a,int b) {Maus("OnMouseDown",Schild(a));Maus("OnMouseMove",Schild(b));Maus("OnMouseUp",Schild(b));Ruf(bild,"OnMouseClick",new MouseEventArgs(MouseButtons.Left,1,Schild(b).X,Schild(b).Y,0));}
   Maus("OnMouseDown",Schild(1));Maus("OnMouseUp",Schild(1));
   if(!bild.FolgeErgebnis().SequenceEqual(new[]{2,1,3}))throw new Exception("Einfacher Klick verändert Fräsfolge");
   Tausch(1,3);bild.DrawToBitmap(bm,bild.ClientRectangle);Tausch(2,3);if(!bild.FolgeErgebnis().SequenceEqual(folge))throw new Exception("Nummerntausch");
   bild.DrawToBitmap(bm,bild.ClientRectangle);Tausch(2,3);bild.DrawToBitmap(bm,bild.ClientRectangle);Tausch(2,3);bild.DrawToBitmap(bm,bild.ClientRectangle);
   if(!bild.FolgeErgebnis().SequenceEqual(folge))throw new Exception("Wiederholter Tausch");
   Maus("OnMouseDown",Schild(1));Maus("OnMouseMove",new Point(980,10));Maus("OnMouseUp",new Point(980,10));
   if(!bild.FolgeErgebnis().SequenceEqual(folge))throw new Exception("Ablegen auf freier Fläche verändert Folge");
   bild.DrawToBitmap(bm,bild.ClientRectangle);bm.Save(@".pruefung\Fraesfolge.png");
   if(!bild.FolgeAktiv || !ProjektDatei.Laden(pfad).Folge.SequenceEqual(folge) || (bool)Get(form,"Ungesichert"))throw new Exception("Tausch nicht sofort gespeichert");
   if(!((ToolStripStatusLabel)Get(form,"StdDatei")).Text.Contains("gespeichert"))throw new Exception("Speicherhinweis fehlt");
   Tausch(1,2);
   if(!bild.FolgeErgebnis().SequenceEqual(folge) || !ProjektDatei.Laden(pfad).Folge.SequenceEqual(folge))throw new Exception("Unsicherer Tausch nicht abgewiesen");
   Ruf(bild,"ProcessCmdKey",new Message(),Keys.Escape);
   if(bild.FolgeAktiv || !((WerkstueckDaten)Get(form,"Stand")).Folge.SequenceEqual(folge))throw new Exception("Escape verwirft gespeicherte Änderung");
   using(var neu=new Form1()) {
    Set(neu,"StartMerken",(Action<string>)(p=>{}));Ruf(neu,"ProjektLaden",pfad);
    if(!((WerkstueckDaten)Get(neu,"Stand")).Folge.SequenceEqual(folge))throw new Exception("Fräsfolge nach Neustart verloren");
   }
   Ruf(form,"FolgeAktion","Fräsfolge");bild.FolgeAuto();
   if(!ProjektDatei.Laden(pfad).Folge.SequenceEqual(KonturPlan.Reihenfolge(k)))throw new Exception("Automatik nicht sofort gespeichert");
   Ruf(bild,"ProcessCmdKey",new Message(),Keys.Escape);
   Ruf(form,"FolgeAktion","Fräsfolge");var leiste=(VorschauLeiste)Get(form,"Vorschau");((ToolStripButton)typeof(VorschauLeiste).GetProperty("StartTaste",BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public).GetValue(leiste)).PerformClick();
   if(bild.FolgeAktiv)throw new Exception("Start beendet Fräsfolge nicht");
  }
  Console.WriteLine("Fräsfolge geprüft: Nummern ziehen/tauschen, wiederholter Tausch, ungültiges Ablegen, Innen-vor-Außen-Prüfung, Korrektur, Fahrtwege, Speichern, Übernehmen und Escape.");
 }
}