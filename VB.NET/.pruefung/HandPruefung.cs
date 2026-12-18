using System;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using CNC26.App;
static class HandPruefung {
 const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic;
 static object Ruf(object o,string n,params object[] a)=>o.GetType().GetMethod(n,F).Invoke(o,a);
 static object Get(object o,string n)=>o.GetType().GetField(n,F).GetValue(o);
 public static void Pruefen() {
  using var f=new Form();using var b=new ZeichenFeld{Size=new Size(1000,650)};f.Controls.Add(b);f.CreateControl();b.CreateControl();
  using var bm=new Bitmap(1000,650);b.DrawToBitmap(bm,b.ClientRectangle);
  var links=new MouseEventArgs(MouseButtons.Left,1,300,200,0);
  if((bool)Ruf(b,"RahmenMausDown",links,Keys.None))throw new Exception("Normale LM verschiebt Ansicht");
  if(!(bool)Ruf(b,"RahmenMausDown",links,Keys.Control) || !(bool)Get(b,"MausPan") || b.Cursor!=Cursors.Hand)throw new Exception("Strg+LM aktiviert Hand nicht sofort");
  Ruf(b,"OnMouseMove",new MouseEventArgs(MouseButtons.Left,1,350,230,0));
  if((double)Get(b,"PanX")!=50 || (double)Get(b,"PanY")!=30)throw new Exception("Strg+LM verschiebt nicht");
  Ruf(b,"OnMouseUp",new MouseEventArgs(MouseButtons.Left,1,350,230,0));
  if((bool)Get(b,"MausPan") || b.Cursor!=Cursors.Default)throw new Exception("Loslassen beendet Hand nicht");
  Ruf(b,"OnMouseClick",links);if((bool)Get(b,"HandKlick"))throw new Exception("Nachklick nicht unterdrückt");
  b.EditSetzen(true);b.DrawToBitmap(bm,b.ClientRectangle);
  if(!(bool)Ruf(b,"RahmenMausDown",links,Keys.Control))throw new Exception("Strg+LM im Editor fehlt");
  Ruf(b,"OnMouseUp",links);
  var mitte=new MouseEventArgs(MouseButtons.Middle,1,400,300,0);
  Ruf(b,"OnMouseDown",mitte);if(!(bool)Get(b,"MausPan"))throw new Exception("MM funktioniert nicht mehr");
  Ruf(b,"OnMouseUp",mitte);if((bool)Get(b,"MausPan"))throw new Exception("MM bleibt aktiv");
  Console.WriteLine("Hand geprüft: Strg+LM sofort, Verschiebung, Loslassen, normale LM, Nachklickschutz, Editor und MM.");
 }
}