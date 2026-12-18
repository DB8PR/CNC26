using System;
using System.IO;
using System.Reflection;
using System.Linq;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using CNC26.Core;
using CNC26.App;
static class ArbeitsfeldPruefung {
 const BindingFlags Flags=BindingFlags.NonPublic|BindingFlags.Instance;
 static object Aufruf(object o,string n,params object[] a)=>o.GetType().GetMethod(n,Flags).Invoke(o,a);
 static void Setzen(object o,string n,object w)=>o.GetType().GetField(n,Flags).SetValue(o,w);
 static object Lesen(object o,string n)=>o.GetType().GetField(n,Flags).GetValue(o);
 static Point Ort(ZeichenFeld b,double x,double y)=>Point.Round((PointF)Aufruf(b,"Punkt",x,y));
 sealed class LayoutForm : Form1 {
  protected override void OnLoad(EventArgs e){}
  protected override void OnShown(EventArgs e){}
  protected override bool ShowWithoutActivation=>true;
 }
 static void GesamtansichtPruefen() {
  using var form=new LayoutForm{ShowInTaskbar=false,StartPosition=FormStartPosition.Manual,Location=new Point(-3000,-3000),Size=new Size(1100,800)};
  form.Show();Application.DoEvents();
  var bild=(ZeichenFeld)typeof(Form1).GetField("Bild",Flags)!.GetValue(form)!;
  bild.RahmenSetzen(252,237,10,true);
  var daten=new List<GerberLinie>{new(){X1=22,Y1=18,X2=132,Y2=18},new(){X1=132,Y1=18,X2=132,Y2=98},new(){X1=132,Y1=98,X2=22,Y2=98},new(){X1=22,Y1=98,X2=22,Y2=18}};
  bild.OriginalSetzen(daten);bild.Anzeigen(daten);
  using var raster=new Bitmap(bild.Width,bild.Height);
  bild.DrawToBitmap(raster,bild.ClientRectangle);
  var urspruenglich=Ort(bild,132,18).X-Ort(bild,22,18).X;
  var vorschau=(VorschauLeiste)typeof(Form1).GetField("Vorschau",Flags)!.GetValue(form)!;
  vorschau.Items.OfType<ToolStripButton>().Single(k=>k.Text=="Gesamtansicht").PerformClick();
  bild.DrawToBitmap(raster,bild.ClientRectangle);
  var start=Ort(bild,22,18);var ende=Ort(bild,132,98);
  var breite=ende.X-start.X;var hoehe=start.Y-ende.Y;
  if(breite<2*urspruenglich||hoehe<bild.Height*0.8||start.X<45||ende.X>=bild.Width||ende.Y<0||start.Y>=bild.Height-30||Math.Abs(breite/110d-hoehe/80d)>0.03)throw new Exception("Gesamtansicht passt nicht alle Konturen maßstäblich in die Zeichenfläche ein");
  var groesse=bild.ClientSize;
  var edit=(ToolStripMenuItem)typeof(Form1).GetField("MenuEdit",Flags)!.GetValue(form)!;
  edit.PerformClick();Application.DoEvents();
  bild.DrawToBitmap(raster,bild.ClientRectangle);
  if(bild.ClientSize!=groesse||Ort(bild,22,18)!=start||Ort(bild,132,98)!=ende)throw new Exception("Zeichnung oder Zeichenfläche springt beim Wechsel zu Bearbeiten");
  var anker=Ort(bild,80,40);var welt=(Punkt2)Aufruf(bild,"Welt",anker);
  Aufruf(bild,"OnMouseWheel",new MouseEventArgs(MouseButtons.None,0,anker.X,anker.Y,120));
  bild.DrawToBitmap(raster,bild.ClientRectangle);
  var neu=(Punkt2)Aufruf(bild,"Welt",anker);
  if(Math.Abs(neu.X-welt.X)>0.001||Math.Abs(neu.Y-welt.Y)>0.001)throw new Exception("Zoomanker geht nach Gesamtansicht verloren");
  var zoomOrt=Ort(bild,80,40);
  edit.PerformClick();Application.DoEvents();bild.DrawToBitmap(raster,bild.ClientRectangle);
  if(bild.ClientSize!=groesse||Ort(bild,80,40)!=zoomOrt)throw new Exception("Der gezoomte Ausschnitt springt beim Schließen der Bearbeitung");
  vorschau.Items.OfType<ToolStripButton>().Single(k=>k.Text=="Gesamtansicht").PerformClick();
  using var ansicht=new Bitmap(form.Width,form.Height);form.DrawToBitmap(ansicht,form.ClientRectangle);
  ansicht.Save(Path.Combine(Environment.CurrentDirectory,".pruefung","Gesamtansicht.png"));
 }
 static void Klick(ZeichenFeld b,Point p)=>Aufruf(b,"OnMouseClick",new MouseEventArgs(MouseButtons.Left,1,p.X,p.Y,0));
 public static void Pruefen() {
  GesamtansichtPruefen();
  var maschine=new Maschinendaten();if(maschine.WegX!=300 || maschine.WegY!=200)throw new Exception("X/Y-Vorgabe");
  maschine.WegX=250;maschine.WegY=180;maschine.RasterMm=5;
  var json=System.Text.Json.JsonSerializer.Serialize(maschine);var geladen=System.Text.Json.JsonSerializer.Deserialize<Maschinendaten>(json);
  if(geladen.WegX!=250 || geladen.WegY!=180 || geladen.RasterMm!=5)throw new Exception("Rahmeneinstellungen nicht gespeichert");
  ArbeitsRahmen.Pruefen(new[]{new GerberLinie{X1=1,Y1=1,X2=299,Y2=199}},300,200,2);
  foreach(var l in new[]{new GerberLinie{X1=-1,Y1=10,X2=5,Y2=10},new GerberLinie{X1=10,Y1=10,X2=301,Y2=10},new GerberLinie{X1=10,Y1=10,X2=20,Y2=201}}) {
   bool fehler=false;try{ArbeitsRahmen.Pruefen(new[]{l},300,200);}catch(InvalidDataException){fehler=true;}if(!fehler)throw new Exception("Rahmenüberschreitung akzeptiert");
  }
  bool radius=false;try{ArbeitsRahmen.Pruefen(new[]{new GerberLinie{X1=0.5,Y1=10,X2=10,Y2=10}},300,200,2);}catch(InvalidDataException){radius=true;}if(!radius)throw new Exception("Werkzeugradius nicht berücksichtigt");
  using(var bild=new ZeichenFeld{Size=new Size(1000,650)}) {
   bild.Anzeigen(new());bild.RahmenSetzen(300,200,10,true);
   using var raster=new Bitmap(1000,650);bild.DrawToBitmap(raster,bild.ClientRectangle);raster.Save(@".pruefung\Arbeitsfeld.png");
   double x=0,y=0;bild.MausMass+=(xx,yy,b,h,l)=>{x=xx;y=yy;};var ort=Ort(bild,123,87);
   Aufruf(bild,"OnMouseMove",new MouseEventArgs(MouseButtons.None,0,ort.X,ort.Y,0));
   if(Math.Abs(x-123)>0.25 || Math.Abs(y-87)>0.25)throw new Exception("Mauskoordinaten/Skalierung");
   var altWelt=(Punkt2)Aufruf(bild,"Welt",ort);double mass=(double)Lesen(bild,"Mass");
   Aufruf(bild,"OnMouseWheel",new MouseEventArgs(MouseButtons.None,0,ort.X,ort.Y,120));bild.DrawToBitmap(raster,bild.ClientRectangle);
   var neuWelt=(Punkt2)Aufruf(bild,"Welt",ort);
   if(Math.Abs(neuWelt.X-altWelt.X)>0.001 || Math.Abs(neuWelt.Y-altWelt.Y)>0.001 || Math.Abs((double)Lesen(bild,"Mass")/mass-1.25)>1e-8)throw new Exception("Zoom verändert absolute Koordinaten");
   var stil=new AnzeigeDaten{ZoomSchritt=-3};
   var zurueck=System.Text.Json.JsonSerializer.Deserialize<AnzeigeDaten>(System.Text.Json.JsonSerializer.Serialize(stil));
   if(zurueck.ZoomSchritt!=-3 || System.Text.Json.JsonSerializer.Deserialize<AnzeigeDaten>("{}").ZoomSchritt!=3)throw new Exception("Zoomschritt nicht gespeichert/Altbestand");
   foreach(int schritt in new[]{-3,1,6,0}) {
    bild.AnsichtSetzen(new AnzeigeDaten{ZoomSchritt=schritt});bild.AnsichtEinpassen();bild.DrawToBitmap(raster,bild.ClientRectangle);
    double basis=(double)Lesen(bild,"Mass");
    Aufruf(bild,"OnMouseWheel",new MouseEventArgs(MouseButtons.None,0,ort.X,ort.Y,120));bild.DrawToBitmap(raster,bild.ClientRectangle);
    if(Math.Abs((double)Lesen(bild,"Mass")/basis-Math.Pow(1.25,schritt/3.0))>1e-8)throw new Exception("Zoomschritt/Richtung falsch");
   }
   bild.AnsichtSetzen(new AnzeigeDaten());
   bild.AnsichtEinpassen();bild.RahmenSetzen(300,200,10,false);using var ohneRaster=new Bitmap(1000,650);bild.DrawToBitmap(ohneRaster,bild.ClientRectangle);
   bild.RahmenSetzen(300,200,10,true);bild.DrawToBitmap(raster,bild.ClientRectangle);int anders=0;
   for(int ix=50;ix<990&&anders<100;ix++)for(int iy=5;iy<610&&anders<100;iy++)if(raster.GetPixel(ix,iy)!=ohneRaster.GetPixel(ix,iy))anders++;
   if(anders<100)throw new Exception("Raster nicht geschaltet");
  }
  using(var b=new ZeichenFeld{Size=new Size(1000,650)}) {
   var daten=new List<GerberLinie>{new(){X2=20,Y2=20,Fraesen=false},new(){X1=20,Y1=20,X2=40,Y2=20},new(){X2=60,Y2=30,Fraesen=false},new(){X1=60,Y1=30,X2=80,Y2=30}};
   b.OriginalSetzen(daten); b.Anzeigen(daten);b.EditSetzen(true);using var bm=new Bitmap(1000,650);b.DrawToBitmap(bm,b.ClientRectangle);
   void Maus(string name,Point q)=>Aufruf(b,name,new MouseEventArgs(MouseButtons.Left,1,q.X,q.Y,0));
   Maus("OnMouseDown",Ort(b,10,40));Maus("OnMouseMove",Ort(b,90,10));Maus("OnMouseUp",Ort(b,90,10));
   if(((HashSet<int>)Lesen(b,"Markiert")).Count!=2)throw new Exception("Mehrfachauswahl fehlt");
   List<GerberLinie> neu=null;b.ArbeitNeu+=d=>neu=d;
   Maus("OnMouseDown",Ort(b,30,20));Maus("OnMouseMove",Ort(b,40,30));Maus("OnMouseUp",Ort(b,40,30));
   if(neu==null || Math.Abs(neu[1].X1-30)>0.3 || Math.Abs(neu[3].X1-70)>0.3 || daten[1].X1!=20)throw new Exception("Gruppe verschieben/Originalerhalt");
   b.AuswahlKopieren();neu=null;Maus("OnMouseDown",Ort(b,30,20));Maus("OnMouseMove",Ort(b,50,40));Maus("OnMouseUp",Ort(b,50,40));
   if(neu==null || neu.Count!=8 || neu[1].X1!=20 || Math.Abs(neu[5].X1-40)>0.3 || !neu[5].Fraesen || neu[4].Fraesen)throw new Exception("Gruppe kopieren");
   Console.WriteLine("Auswahlrahmen, gemeinsames Verschieben und Kopieren mit Originalerhalt geprüft.");
  }
  var ordner=Path.Combine(Environment.CurrentDirectory,".pruefung","ProjektFaelle",Guid.NewGuid().ToString("N"));Directory.CreateDirectory(ordner);var projekt=Path.Combine(ordner,"Freies Blech.cnc26");
  var grund=Path.Combine(ordner,"Grundeinstellungen.json"); var werte=new Maschinendaten(); werte.Anzeige.ZoomSchritt=-3; GrundDaten.Speichern(werte,grund); if(GrundDaten.Laden(grund).Anzeige.ZoomSchritt!=-3)throw new Exception("Grundeinstellungen-Datei"); werte.WegX=280; GrundDaten.Speichern(werte,grund); if(GrundDaten.Laden(grund).WegX!=280 || !File.Exists(grund+".bak"))throw new Exception("Grundeinstellungen-Sicherung");
  using(var form=new Form1()) {
   Setzen(form,"StartMerken",(Action<string>)(p=>{}));Setzen(form,"SpeicherWahl",(Func<SaveFileDialog,DialogResult>)(d=>{d.FileName=projekt;return DialogResult.OK;}));
   Aufruf(form,"RahmenAkt",300.0,200.0,10.0,true);Aufruf(form,"WerkstueckNeu",null,EventArgs.Empty);
   if(((List<GerberLinie>)Lesen(form,"Soll")).Count!=0 || !((ToolStripMenuItem)Lesen(form,"MenuEdit")).Checked)throw new Exception("Neu nicht leer/editierbar");
   var bild=(ZeichenFeld)Lesen(form,"Bild");bild.Size=new Size(1000,650);using var leer=new Bitmap(1000,650);bild.DrawToBitmap(leer,bild.ClientRectangle);
   bild.WerkzeugWahl("Linie");Klick(bild,Ort(bild,10,20));Klick(bild,Ort(bild,50,20));Aufruf(bild,"ProcessCmdKey",new Message(),Keys.Escape);
   if(File.Exists(projekt))throw new Exception("Unbenanntes Werkstück vorzeitig gespeichert"); Aufruf(form,"ManuellSpeichern",false);
   if(!File.Exists(projekt) || ProjektDatei.Laden(projekt).Quelle!="" || ProjektDatei.Laden(projekt).Koordinaten.Count!=2)throw new Exception("Freies Werkstück nicht gespeichert");
  }
  Console.WriteLine("Neu ohne Gerber, X300/Y200, veränderbarer Rahmen, Grenzen/Werkzeugradius, Raster, mm-Mauswerte, Zoom und freies Werkstückspeichern geprüft.");
 }
}
