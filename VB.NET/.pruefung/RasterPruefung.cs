using System;
using System.Drawing;
using System.Reflection;
using System.Collections.Generic;
using System.Windows.Forms;
using CNC26.App;
using CNC26.Core;
static class RasterPruefung {
 const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic;
 static object Ruf(object o,string n,params object[] a)=>o.GetType().GetMethod(n,F).Invoke(o,a);
 static object Get(object o,string n)=>o.GetType().GetField(n,F).GetValue(o);
 static void Set(object o,string n,object v)=>o.GetType().GetField(n,F).SetValue(o,v);
 public static void Pruefen() {
  using var b=new ZeichenFeld{Size=new Size(1000,650)};
  var linien=new List<GerberLinie>{new(){Fraesen=false},new(){X1=12.3,Y1=14.7,X2=18.3,Y2=24.7},new(){Fraesen=false},new(){X1=32.3,Y1=34.7,X2=38.3,Y2=44.7}};
  b.OriginalSetzen(linien);b.EditSetzen(true);b.RahmenSetzen(300,200,5,false);
  Set(b,"Markiert",new HashSet<int>{0,1});Set(b,"ZiehStart",new Punkt2(20,20));
  var p=(Punkt2)Ruf(b,"RastVersatz",new Punkt2(24.4,26.4),false);
  if(Math.Abs(p.X-2.7)>1e-8 || Math.Abs(p.Y-5.3)>1e-8)throw new Exception("Auswahl rastet nicht absolut auf 5 mm");
  var frei=(Punkt2)Ruf(b,"RastVersatz",new Punkt2(24.4,26.4),true);
  if(Math.Abs(frei.X-4.4)>1e-8 || Math.Abs(frei.Y-6.4)>1e-8)throw new Exception("Strg hebt Rastung nicht auf");
  var nullweg=(Punkt2)Ruf(b,"RastVersatz",new Punkt2(20,20),false);
  if(nullweg.X!=0 || nullweg.Y!=0)throw new Exception("Klick versetzt Kontur");
  using var bm=new Bitmap(1000,650);b.DrawToBitmap(bm,b.ClientRectangle);
  var ort=Point.Round((PointF)Ruf(b,"Punkt",15.3,19.7));
  if((bool)Ruf(b,"RahmenMausDown",new MouseEventArgs(MouseButtons.Left,1,ort.X,ort.Y,0),Keys.Control))throw new Exception("Strg verschiebt Ansicht statt markierter Kontur");
  using var form=new Form1();var einst=(EinstPanel)Get(form,"EinstWerte");einst.RasterWeiteSetzen(2.5);
  if(!((ToolStripStatusLabel)Get(form,"StdRaster")).Text.Contains(2.5.ToString("0.###")) || (double)Get(Get(form,"Bild"),"RasterMm")!=2.5)throw new Exception("Rasterstatus oder Übergabe");
  Console.WriteLine("Raster geprüft: Gruppenrastung, Strg frei, Klick ohne Versatz, Strg-Zug auf Auswahl, Rasterweite und Statusanzeige.");
 }
}
