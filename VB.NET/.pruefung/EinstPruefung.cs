using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using CNC26.App;
using CNC26.Core;
using Microsoft.Win32;

static class EinstPruefung {
 const BindingFlags Privat=BindingFlags.Instance|BindingFlags.NonPublic;
 sealed class TestForm : Form1 {
  protected override void OnShown(EventArgs e) {} // Im Test weder das letzte Projekt laden noch COM-Ports öffnen.
 }
 static T Feld<T>(object objekt,string name)=> (T)objekt.GetType().GetField(name,Privat).GetValue(objekt);
 static void Fordern(bool stimmt,string text){if(!stimmt)throw new Exception(text);}
 static void WertSetzen(PropertyGrid grid,string name,object wert){
  var wurzel=grid.SelectedGridItem;
  while(wurzel.Parent!=null)wurzel=wurzel.Parent;
  var eintrag=wurzel.GridItems.Cast<GridItem>().Single(x=>x.PropertyDescriptor?.Name==name);
  var alt=eintrag.Value;
  eintrag.PropertyDescriptor.SetValue(grid.SelectedObject,wert);
  typeof(PropertyGrid).GetMethod("OnPropertyValueChanged",Privat).Invoke(grid,new object[]{new PropertyValueChangedEventArgs(eintrag,alt)});
 }
 static Button Schliessen(EinstPanel panel)=>panel.Controls[0].Controls.OfType<FlowLayoutPanel>().Single().Controls.OfType<Button>().Single(b=>b.Text=="Einstellungen schließen");
 public static void Pruefen(){
  var ordner=Directory.CreateTempSubdirectory("CNC26-Einst-");
  var pfad=Path.Combine(ordner.FullName,"Grundeinstellungen.json");
  var reg=@"Software\Bork\CNC26-Einst-Test-"+Guid.NewGuid().ToString("N");
  try {
   using var panel=new EinstPanel(pfad,reg);
   Fordern(panel.FahrtLesen().G1==35000&&panel.FahrtLesen().G2==35000&&panel.FahrtLesen().G3==35000,"Neue Grundwerte sind nicht durchgehend 35000");
   panel.ProjektWerte(3,42);
   Fordern(!File.Exists(pfad),"Bloßes Laden eines Werkstücks schreibt Einstellungen");
   var grids=Feld<List<PropertyGrid>>(panel,"Felder");
   var zahlen=Feld<List<NumericUpDown>>(panel,"GZahlen");
   Fordern(zahlen.Count==3&&zahlen.All(x=>x.Increment==100),"Geschwindigkeitsfelder fehlen oder falsche Schrittweite");
   panel.ProjektFahrtSetzen(new FahrTempo{G1=60000,G2=45600});
   zahlen[0].UpButton();
   Fordern(panel.FahrtLesen().G1==60100,"G1 wird nicht in 100er-Schritten übernommen");
   using(var neu=new EinstPanel(pfad,reg))Fordern(neu.FahrtLesen().G1==60100&&neu.FahrtLesen().G2==35000,"Registry übernimmt Projektwert einer anderen Achse oder speichert G1 nicht");
   zahlen[0].UpButton();
   Fordern(zahlen[0].Value==60100,"G1 überschreitet die Obergrenze");
   Fordern(panel.ZLesen().Eintauchen==-2m&&panel.ZLesen().Ueberfahrt==10m,"Z-Grundwerte fehlen");
   panel.ProjektZSetzen(new ZWerte{Eintauchen=-3m,Ueberfahrt=12m});
   int zereignis=0;panel.ZNeu+=(werte,hoehe)=>{zereignis++;Fordern(!hoehe,"Tiefe wird als Höhenänderung gemeldet");};
   Feld<NumericUpDown>(panel,"ZTiefe").Value=-3.1m;
   using(var neu=new EinstPanel(pfad,reg))Fordern(neu.ZLesen().Eintauchen==-3.1m&&neu.ZLesen().Ueberfahrt==10m,"Z-Registry übernimmt fremden Projektwert oder speichert Änderung nicht");
   Fordern(zereignis==1,"Z-Änderung wird nicht einmalig gemeldet");
   var werk=Path.Combine(ordner.FullName,"Fahrwerte.cnc26");
   try {
    ProjektDatei.Speichern(werk,new WerkstueckDaten{Format="CNC26",Version=1,Fahrwerte=new FahrTempo{G1=65200,G2=65300,G3=35000}},"");
    panel.ProjektFahrtSetzen(ProjektDatei.Laden(werk).Fahrwerte);
    Fordern(GerProtokoll.FahrwerteBefehl(panel.FahrtLesen())=="G:60100:60100:35000:::","Alte Projektwerte werden nicht auf 60100 begrenzt");
   } finally {File.Delete(werk);}
   var bereich=System.ComponentModel.TypeDescriptor.GetProperties(grids[2].SelectedObject);
   Fordern(!bereich["WegX"].IsBrowsable&&!bereich["WegY"].IsBrowsable&&bereich["MesswegX"].IsReadOnly&&bereich["MesswegY"].IsReadOnly,"X/Y-Verfahrwege sind manuell änderbar oder die alten Vorgaben sind sichtbar");
   Fordern(((Maschinendaten)grids[2].SelectedObject).WerkzeugHub==25&&((Maschinendaten)grids[2].SelectedObject).WerkzeugAbsenkung==20,"Werkzeugwechsel-Vorgaben fehlen");
   WertSetzen(grids[2],"WerkzeugHub",30.5);
   WertSetzen(grids[2],"WerkzeugAbsenkung",18.25);
   var wechselwege=GrundDaten.Laden(pfad);
   Fordern(wechselwege.WerkzeugHub==30.5&&wechselwege.WerkzeugAbsenkung==18.25,"Werkzeugwechselwege werden nicht gespeichert");
   Fordern(!File.ReadAllText(pfad).Contains("MesswegX"),"Messwerte geraten in die Grundeinstellungen");
   WertSetzen(grids[3],"Spindelanlauf",1.0);
   var daten=GrundDaten.Laden(pfad);
   Fordern(daten.FraeserD==2&&daten.VorschauTempo==25,"Autospeichern übernimmt Werkstückwerte");
   WertSetzen(grids[4],"FraeserD",4.0);
   Fordern(GrundDaten.Laden(pfad).FraeserD==4,"Geänderter Fräserdurchmesser nicht gespeichert");
   using var form=new TestForm{StartPosition=FormStartPosition.Manual,Location=new Point(-3000,-3000),ShowInTaskbar=false};
   form.Show();
   Application.DoEvents();
   var eintrag=form.MainMenuStrip.Items.OfType<ToolStripMenuItem>().Single(x=>x.Text=="Einstellungen");
   var zeichnung=form.MainMenuStrip.Items.OfType<ToolStripMenuItem>().Single(x=>x.Text=="Zeichnung");
   var einst=(EinstPanel)typeof(Form1).GetField("EinstWerte",Privat).GetValue(form);
   Fordern(Feld<List<NumericUpDown>>(einst,"GZahlen").All(z=>z.Visible&&z.FindForm()==form),"Zahlenfelder fehlen im Hauptfenster");
   eintrag.PerformClick();
   Fordern(einst.Controls[0].Controls.OfType<FlowLayoutPanel>().Single().Controls.OfType<Button>().All(b=>b.Text!="Laden"),"Alte Laden-Taste ist noch sichtbar");
   Schliessen(einst).PerformClick();
   Fordern(form.Visible&&zeichnung.Checked&&!einst.Visible,"Schließen führt nicht zur Zeichnung zurück");
   eintrag.PerformClick();
   Feld<TabControl>(einst,"Reiter").SelectedIndex=0;
   var grid=Feld<List<PropertyGrid>>(einst,"Felder").Single(x=>x.Visible);
   var esc=Message.Create(grid.Handle,0x100,(IntPtr)Keys.Escape,IntPtr.Zero);
   grid.PreProcessMessage(ref esc);
   Fordern(form.Visible&&zeichnung.Checked&&!einst.Visible,"Esc aus dem Einstellungsraster führt nicht zur Zeichnung zurück");
  } finally {Registry.CurrentUser.DeleteSubKey(reg,false);File.Delete(pfad);File.Delete(pfad+".bak");ordner.Delete();}
  Console.WriteLine("Einstellungen geprüft: Schließen, Esc, Autospeichern, Werkzeugwechselwege und schreibgeschützte X/Y-Messwege.");
 }
}
