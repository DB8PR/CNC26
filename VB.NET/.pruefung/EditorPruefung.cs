using System;
using System.Drawing;
using System.Reflection;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using CNC26.App;
using CNC26.Core;
static class EditorPruefung {
 static object Aufruf(object ziel,string name,params object[] werte) => ziel.GetType().GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(ziel,werte);
 static Point Ort(ZeichenFeld bild,double x,double y) {var p=(PointF)Aufruf(bild,"Punkt",x,y);return Point.Round(p);}
 static void Klick(ZeichenFeld bild,Point p,MouseButtons taste=MouseButtons.Left) => Aufruf(bild,"OnMouseClick",new MouseEventArgs(taste,1,p.X,p.Y,0));
 static void Bild(ZeichenFeld bild) { using var b=new Bitmap(bild.Width,bild.Height);bild.DrawToBitmap(b,bild.ClientRectangle); }
 // Neues Objekt mit gedrückter Maustaste; der Klick desselben Drucks darf nichts zusätzlich setzen.
 static void ZugPruefen() {
  using var bild=new ZeichenFeld{Size=new Size(1000,650)};
  var arbeit=new List<GerberLinie>(); int anzahl=0;
  bild.ArbeitNeu+=(daten)=>{arbeit=daten;anzahl++;bild.OriginalSetzen(daten);bild.Anzeigen(daten);Bild(bild);}; // Lage vor dem nächsten Ort() neu berechnen.
  bild.EditSetzen(true); Bild(bild);
  void Maus(string name,Point p)=>Aufruf(bild,name,new MouseEventArgs(MouseButtons.Left,1,p.X,p.Y,0));
  void Zug(Point a,Point b){Bild(bild);Maus("OnMouseDown",a);Maus("OnMouseMove",b);Bild(bild);Maus("OnMouseClick",b);Maus("OnMouseUp",b);}
  bild.WerkzeugWahl("Linie"); Zug(Ort(bild,10,10),Ort(bild,30,10));
  if(anzahl!=1||arbeit.Count(l=>l.Fraesen)!=1)throw new Exception("Linie durch Ziehen fehlt");
  Zug(Ort(bild,40,10),Ort(bild,40,30));
  if(anzahl!=2||arbeit.Count(l=>l.Fraesen)!=2)throw new Exception("Zweite gezogene Linie fehlt oder ist verbunden");
  bild.WerkzeugWahl("Kreis"); Zug(Ort(bild,20,15),Ort(bild,25,15));
  if(anzahl!=3||arbeit.Count(l=>l.Fraesen)!=130)throw new Exception("Kreis durch Ziehen fehlt");
  bild.WerkzeugWahl("Rechteck"); Zug(Ort(bild,12,12),Ort(bild,18,18));
  if(anzahl!=4||arbeit.Count(l=>l.Fraesen)!=134)throw new Exception("Rechteck durch Ziehen fehlt");
  Bild(bild);var a=Ort(bild,30,30);var b=Ort(bild,36,36);
  Maus("OnMouseDown",a);Maus("OnMouseClick",a);Maus("OnMouseUp",a);
  if(anzahl!=4)throw new Exception("Einfacher Klick erzeugt schon ein Objekt");
  Maus("OnMouseMove",b);Maus("OnMouseDown",b);Maus("OnMouseClick",b);Maus("OnMouseUp",b);
  if(anzahl!=5||arbeit.Count(l=>l.Fraesen)!=138)throw new Exception("Zweimal Klicken geht nicht mehr");
 }
 public static void Pruefen() {
  ZugPruefen();
  using var bild=new ZeichenFeld{Size=new Size(1000,650)};
  var arbeit=new List<GerberLinie>(); int anzahl=0;
  bild.ArbeitNeu+=(daten)=>{arbeit=daten;anzahl++;bild.OriginalSetzen(daten);bild.Anzeigen(daten);};
  bild.EditSetzen(true); Bild(bild);
  bild.WerkzeugWahl("Linie"); Klick(bild,Ort(bild,10,10));
  Klick(bild,Ort(bild,30,20));
  Klick(bild,Ort(bild,40,25),MouseButtons.Right); Klick(bild,Ort(bild,40,25));
  Klick(bild,Ort(bild,45,35),MouseButtons.Right); Klick(bild,Ort(bild,45,35));
  Aufruf(bild,"ProcessCmdKey",new Message(),Keys.Escape);
  if(anzahl!=1 || arbeit.Count(l=>l.Fraesen)!=3) throw new Exception("Linienzug nicht übernommen");
  var linien=arbeit.Where(l=>l.Fraesen).ToList();
  if(Math.Abs(linien[0].Y2-linien[0].Y1)>1e-6)throw new Exception("90-Grad-Modus");
  var letz=linien.Last();if(Math.Abs(Math.Abs(letz.X2-letz.X1)-Math.Abs(letz.Y2-letz.Y1))>1e-6)throw new Exception("45-Grad-Modus");
  Bild(bild); bild.WerkzeugWahl("Kreis"); Klick(bild,Ort(bild,20,15)); Klick(bild,Ort(bild,25,15));
  if(anzahl!=2 || arbeit.Count(l=>l.Fraesen)!=131)throw new Exception("Kreis nicht übernommen");
  if(arbeit.Where(l=>l.Fraesen).TakeLast(128).Any(l=>l.Korrektur!=FraesSeite.Innen)) throw new Exception("Kreis nicht innen");
  Bild(bild); bild.WerkzeugWahl("Rechteck"); Klick(bild,Ort(bild,12,12)); Klick(bild,Ort(bild,18,18));
  if(anzahl!=3 || arbeit.Count(l=>l.Fraesen)!=135)throw new Exception("Rechteck nicht übernommen");
  if(arbeit.Where(l=>l.Fraesen).TakeLast(4).Any(l=>l.Korrektur!=FraesSeite.Innen)) throw new Exception("Rechteck nicht innen");
  Bild(bild);bild.WerkzeugWahl("Rechteck"); // Auswahlmodus
  var rechteck=arbeit.Where(l=>l.Fraesen).TakeLast(4).First();
  var a=Ort(bild,(rechteck.X1+rechteck.X2)/2,rechteck.Y1);
  Aufruf(bild,"OnMouseDown",new MouseEventArgs(MouseButtons.Left,1,a.X,a.Y,0));
  Aufruf(bild,"OnMouseUp",new MouseEventArgs(MouseButtons.Left,1,a.X,a.Y,0));
  Aufruf(bild,"OnMouseDown",new MouseEventArgs(MouseButtons.Left,1,a.X,a.Y,0));
  Aufruf(bild,"OnMouseMove",new MouseEventArgs(MouseButtons.Left,0,a.X+20,a.Y+10,0));
  Aufruf(bild,"OnMouseUp",new MouseEventArgs(MouseButtons.Left,1,a.X+20,a.Y+10,0));
  if(anzahl!=4 || Math.Abs(arbeit.Where(l=>l.Fraesen).TakeLast(4).First().X1-rechteck.X1)<0.1) throw new Exception("Verschieben fehlgeschlagen");
  Bild(bild);using var b=new Bitmap(1000,650);bild.DrawToBitmap(b,bild.ClientRectangle);b.Save(@".pruefung\Editor.png");
  using(var form=new Form1()) {
   Aufruf(form,"DateiLaden",@"E:\OneDrive - JGU\onedrive\! IMB Projekte\IMB CNC Maschine\CNC Fräsmaschine\XGerber\FräsT1 100x80+KQD.Mill",false);
   var edit=(ToolStripMenuItem)form.MainMenuStrip.Items[3];
   if(edit.Text.Replace("&","")!="Bearbeiten") throw new Exception("Bearbeiten-Menü fehlt");
   edit.PerformClick();
   var leiste=(VorschauLeiste)typeof(Form1).GetField("Vorschau",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(form);
   var werkzeuge=leiste.Werkzeuge.Items.OfType<ToolStripButton>().Where(k=>new[]{"Linie","Kreis","Rechteck"}.Contains(k.Text)).ToList();
   if(werkzeuge.Count!=3 || werkzeuge.Any(k=>!k.Available)) throw new Exception("Editorwerkzeuge fehlen");
   for(int i=0;i<3;i++) {
    if(!edit.Checked)edit.PerformClick();
    var taste=(ToolStripButton)typeof(VorschauLeiste).GetProperty(new[]{"StartTaste","PauseTaste","StopTaste"}[i],BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public).GetValue(leiste);
    if(!taste.Enabled)throw new Exception("Bedientaste im Editor nicht erreichbar");
    taste.PerformClick();
    if(edit.Checked || werkzeuge.Any(k=>k.Available))throw new Exception("Bedientaste beendet Editor nicht");
    var takt=(Timer)typeof(VorschauLeiste).GetField("Takt",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(leiste);
    if(takt.Enabled!=(i==0))throw new Exception("Bedienfunktion nach Editorende falsch");
   }
   edit.PerformClick();form.MainMenuStrip.Items[2].PerformClick();
   if(edit.Checked || werkzeuge.Any(k=>k.Available))throw new Exception("Zeichnung beendet Editor nicht");
   using var hauptBild=new Bitmap(form.Width,form.Height); form.DrawToBitmap(hauptBild,new Rectangle(0,0,form.Width,form.Height)); hauptBild.Save(@".pruefung\EditorForm.png");
  }
  SpurZiehen();
  Console.WriteLine("Editor geprüft: Linienzug, 90/frei/45°, Escape, Kreis, Rechteck, Auswahl und wiederholtes Verschieben mit Frässpur.");
 }
 static void SpurZiehen() {
  using var bild=new ZeichenFeld{Size=new Size(1000,650)};
  using var bitmap=new Bitmap(bild.Width,bild.Height);
  var arbeit=new List<GerberLinie>{new(){X1=40,Y1=40,X2=90,Y2=40},new(){X1=90,Y1=40,X2=90,Y2=70},new(){X1=90,Y1=70,X2=40,Y2=70},new(){X1=40,Y1=70,X2=40,Y2=40}};
  void Setzen(List<GerberLinie> daten){arbeit=daten;bild.OriginalSetzen(daten);bild.Anzeigen(KonturPlan.Berechnen(KonturPlan.Erkennen(daten),8));}
  void Maus(string aktion,Point p)=>Aufruf(bild,aktion,new MouseEventArgs(MouseButtons.Left,1,p.X,p.Y,0));
  bool Gelb(Point p){var c=bitmap.GetPixel(p.X,p.Y);return c.R>220&&c.G>220&&c.B<50;}
  bild.ArbeitNeu+=Setzen;bild.EditSetzen(true);bild.WerkzeugSetzen(8);Setzen(arbeit);
  for(int i=0;i<2;i++) {
   bild.DrawToBitmap(bitmap,bild.ClientRectangle);
   double x=65+i*60,y=36+i*20;
   var alt=Ort(bild,x,y);var neu=Ort(bild,x+60,y+20);
   if(!Gelb(alt))throw new Exception("Frässpur an Ausgangsposition fehlt");
   Maus("OnMouseDown",alt);Maus("OnMouseMove",neu);
   bild.DrawToBitmap(bitmap,bild.ClientRectangle);
   if(Gelb(alt)||!Gelb(neu))throw new Exception("Frässpur zieht nicht mit der Auswahl mit");
   Maus("OnMouseUp",neu);
   if(Math.Abs(arbeit[0].X1-(100+i*60))>0.1)throw new Exception("Erneutes Fassen über die Frässpur fehlgeschlagen");
  }
 }
}
