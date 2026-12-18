using System;
using System.Drawing;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using CNC26.App;
using CNC26.Core;
static class FolgeAbhangPruefung {
 const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic;
 static object Ruf(object o,string n,params object[] a)=>o.GetType().GetMethod(n,F).Invoke(o,a);
 public static void Pruefen() {
  var linien=new List<GerberLinie>();
  void Q(double x,double y,double breite,double hoehe) {
   var p=new[]{(x,y),(x+breite,y),(x+breite,y+hoehe),(x,y+hoehe),(x,y)};
   linien.Add(new(){X2=x,Y2=y,Fraesen=false});
   for(int i=1;i<p.Length;i++)linien.Add(new(){X1=p[i-1].Item1,Y1=p[i-1].Item2,X2=p[i].Item1,Y2=p[i].Item2,Korrektur=FraesSeite.Mittig});
  }
  Q(30,30,10,10);Q(20,20,30,30);Q(70,20,10,10);Q(20,65,20,10);Q(65,50,10,2);Q(60,45,25,15);Q(10,10,90,80);
  var k=KonturPlan.Erkennen(linien);var alt=new List<int>{1,2,3,4,5,6,7};
  using var b=new ZeichenFeld{Size=new Size(1000,650)};b.OriginalSetzen(linien);b.Anzeigen(linien);b.FolgeStart(k,alt);
  using var bm=new Bitmap(1000,650);b.DrawToBitmap(bm,b.ClientRectangle);
  Point Schild(int n){var r=(Rectangle)Ruf(b,"FolgeSchild",k[n-1]);return new(r.Left+r.Width/2,r.Top+r.Height/2);}
  List<int> uebernommen=null;b.FolgeNeu+=f=>uebernommen=f;
  var a=Schild(1);var z=Schild(5);
  Ruf(b,"OnMouseDown",new MouseEventArgs(MouseButtons.Left,1,a.X,a.Y,0));Ruf(b,"OnMouseMove",new MouseEventArgs(MouseButtons.Left,1,z.X,z.Y,0));Ruf(b,"OnMouseUp",new MouseEventArgs(MouseButtons.Left,1,z.X,z.Y,0));
  if(uebernommen==null || uebernommen[0]!=5 || uebernommen.IndexOf(1)>uebernommen.IndexOf(2) || !KonturPlan.FolgeSicher(k,uebernommen))throw new Exception("Innenteil nicht vorgezogen/abhängige Kontur nicht nachgeordnet");
  if(!uebernommen.SequenceEqual(new[]{5,3,4,1,2,6,7}))throw new Exception("Unnötige Änderung unbeteiligter Konturen");
  Console.WriteLine("Manueller Tausch geprüft: gewünschtes Innenteil vorziehen und abhängige Außenkontur automatisch nachordnen.");
 }
}
