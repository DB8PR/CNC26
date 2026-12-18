using System;
using System.Linq;
using System.IO;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using CNC26.App;
static class HilfePruefung {
 const BindingFlags F=BindingFlags.NonPublic|BindingFlags.Instance;
 static object Get(object o,string n)=>o.GetType().GetField(n,F).GetValue(o);
 static object Ruf(object o,string n,params object[] a)=>o.GetType().GetMethod(n,F).Invoke(o,a);
 public static void Pruefen() {
  var suche=new HilfeSuche();if(suche.Suchen("").Count<30)throw new Exception("Hilfesammlung unvollständig");
  void Treffer(string frage,string teil) {var liste=suche.Suchen(frage);if(liste.Count==0 || !liste[0].Titel.Contains(teil,StringComparison.OrdinalIgnoreCase))throw new Exception("Hilfesuche: "+frage+" => "+string.Join(";",liste.Take(3).Select(t=>t.Titel)));}
  Treffer("Wie entferne ich einen Haltesteg?","entferne");
  Treffer("Wie ändere ich die Rasterweite mit F5?","Raster");
  Treffer("Wie kopiere ich Teile?","kopiere");
  Treffer("Wie verschiebe ich die Ansicht mit Strg LM?","Hand");
  Treffer("Wie löse ich eine Gruppe auf?","löse");
  Treffer("geschwindigkeit einstellen","Geschwindigkeit einstellen");
  Treffer("Wo ändere ich die Maschinengeschwindigkeit?","Geschwindigkeit einstellen");
  Treffer("Was ist ein Trockenlauf?","Bildschirmvorschau");
  if(suche.Suchen("Quantenbananenxyz").Count!=0)throw new Exception("Unbekannte Frage bekommt erfundene Zuordnung");
  var fallback=new HilfeSuche(Path.Combine(Environment.CurrentDirectory,".pruefung","gibtesnicht.json"));
  if(fallback.Suchen("").Count!=suche.Suchen("").Count)throw new Exception("Hilfe ohne externe Datei fehlt");
  var schlecht=Path.Combine(Environment.CurrentDirectory,".pruefung","Hilfe-Defekt.json");File.WriteAllText(schlecht,"{kaputt");
  var ersatz=new HilfeSuche(schlecht);if(!ersatz.Hinweis.Contains("nicht lesbar") || ersatz.Suchen("").Count<30)throw new Exception("Defekte Hilfedatei");
  using(var h=new FormHilfe()) {
   h.Size=new Size(1000,670);h.StartPosition=FormStartPosition.Manual;h.Location=new Point(-2500,-2500);h.ShowInTaskbar=false;h.Show();Application.DoEvents();var eingabe=(TextBox)Get(h,"Frage");eingabe.Text="Wie entferne ich einen Haltesteg?";Ruf(h,"AntwortenSuchen");
   var antwort=(RichTextBox)Get(h,"Antwort");if(!antwort.Text.Contains("LM anklicken"))throw new Exception("Hilfeantwort nicht angezeigt");
   using var bm=new Bitmap(h.Width,h.Height);h.DrawToBitmap(bm,new Rectangle(0,0,h.Width,h.Height));bm.Save(@".pruefung\Hilfe.png");
   eingabe.Text="Quantenbananenxyz";Ruf(h,"AntwortenSuchen");if(!antwort.Text.Contains("noch keine passende Antwort"))throw new Exception("Leersuche nicht erklärt");
  }
  using(var f=new Form1()) {
   var hilfe=f.MainMenuStrip.Items.OfType<ToolStripMenuItem>().Single(t=>t.Text.Replace("&","")=="Hilfe");
   var faq=hilfe.DropDownItems.OfType<ToolStripMenuItem>().Single(t=>t.Text.Contains("Fragen und Antworten"));if(faq.ShortcutKeys!=Keys.F1)throw new Exception("F1-Hilfe fehlt");
  }
  Console.WriteLine("Kostenlose Hilfe geprüft: 30 Themen, Fragensuche, unbekannte Frage, eingebettete Reserve, defekte Datei, Fenster und F1-Menü.");
 }
}
