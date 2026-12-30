using System;
using System.IO;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using CNC26.App;
using CNC26.Core;
class Pruefung {
 [STAThread] static int Main(string[] args) {
  typeof(FensterDaten).GetProperty("Zweig",BindingFlags.Static|BindingFlags.NonPublic)!.SetValue(null,@"Software\Bork\CNC26\Pruefung\Fenster");
  try {
   Environment.SetEnvironmentVariable("CNC26_DATEN",Path.Combine(Path.GetTempPath(),"CNC26Pruefung")); // Echte Einstellungen in %AppData% bleiben unberührt.
   Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
   if(Array.IndexOf(args,"--spindel")>=0){SpindelPruefung.Pruefen();return 0;}
   if(Array.IndexOf(args,"--verbindung")>=0){VerbindungsPruefung.Pruefen();return 0;}
   if(Array.IndexOf(args,"--projektstart")>=0){ProjektStartPruefung.Pruefen();return 0;}
   if(Array.IndexOf(args,"--editor")>=0){EditorPruefung.Pruefen();GruppenPruefung.Pruefen();RasterPruefung.Pruefen();StegPruefung.Pruefen();return 0;}
   if(Array.IndexOf(args,"--dauerfahrt")>=0){DauerHandPruefung.Pruefen();return 0;}
   if(Array.IndexOf(args,"--referenz")>=0){ReferenzPruefung.Pruefen();return 0;}
   if(Array.IndexOf(args,"--automatik")>=0){AutomatikPruefung.Pruefen(args.Length==2?args[1]:null);return 0;}
   if(Array.IndexOf(args,"--hilfe")>=0){HilfePruefung.Pruefen();return 0;}
   if(Array.IndexOf(args,"--einst")>=0){EinstPruefung.Pruefen();return 0;}
   if(Array.IndexOf(args,"--arbeitsfeld")>=0){ArbeitsfeldPruefung.Pruefen();return 0;}
   if(Array.IndexOf(args,"--kopieren")>=0){KopierPruefung.Pruefen();return 0;}
   if(Array.IndexOf(args,"--fehlerprobe")>=0)throw new InvalidOperationException("Absichtliche Fehlerprobe: Testfehler wird abgefangen.");
   Pruefen();
   return 0;
  } catch(Exception fehler) {
   var meldung=DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")+Environment.NewLine+fehler;
   try {Directory.CreateDirectory(".pruefung");File.WriteAllText(Path.Combine(".pruefung","LetzterPrueffehler.txt"),meldung);}catch(Exception protokoll){Console.Error.WriteLine("Prüfprotokoll nicht gespeichert: "+protokoll.Message);}
   Console.Error.WriteLine("Prüfung fehlgeschlagen: "+fehler.Message);
   return 1;
  }
 }
 static System.Collections.Generic.List<GerberLinie> Rechteck(double x,double y,double b,double h) {
  var p=new (double X,double Y)[]{(x,y),(x+b,y),(x+b,y+h),(x,y+h),(x,y)};
  var l=new System.Collections.Generic.List<GerberLinie>();
  l.Add(new GerberLinie{X2=x,Y2=y,Fraesen=false});
  for(int i=0;i<4;i++) l.Add(new GerberLinie{X1=p[i].X,Y1=p[i].Y,X2=p[i+1].X,Y2=p[i+1].Y});
  return l;
 }
 static void Pruefen() { KopierPruefung.Pruefen(); LoeschPruefung.Pruefen(); HilfePruefung.Pruefen(); FolgeAbhangPruefung.Pruefen(); GruppenPruefung.Pruefen(); RasterPruefung.Pruefen(); HandPruefung.Pruefen(); StegPruefung.Pruefen(); FahrPruefung.Pruefen(); FolgePruefung.Pruefen(); ArbeitsfeldPruefung.Pruefen(); ProjektPruefung.Pruefen(); ProjektStartPruefung.Pruefen(); EditorPruefung.Pruefen();
  var daten = GerberLeser.Lesen(File.ReadAllText(@"E:\OneDrive - JGU\onedrive\! IMB Projekte\IMB CNC Maschine\CNC Fräsmaschine\XGerber\FräsT1 100x80+KQD.Mill"));
  var box = Rechteck(0,0,20,10);
  var konturen = KonturPlan.Erkennen(box);
  var aussen = KonturPlan.Berechnen(konturen,2).FindAll(l=>l.Fraesen);
  if(Math.Abs(aussen[0].X1+1)>1e-8 || Math.Abs(aussen[0].Y1+1)>1e-8 || Math.Abs(aussen[0].X2-21)>1e-8) throw new Exception("Außen-Sollwert");
  konturen[0].Seite=FraesSeite.Innen;
  var innen = KonturPlan.Berechnen(konturen,2).FindAll(l=>l.Fraesen);
  if(Math.Abs(innen[0].X1-1)>1e-8 || Math.Abs(innen[0].Y1-1)>1e-8 || Math.Abs(innen[0].X2-19)>1e-8) throw new Exception("Innen-Sollwert");
  var nest = Rechteck(0,0,100,100); nest.AddRange(Rechteck(10,10,80,80)); nest.AddRange(Rechteck(20,20,60,60)); nest.AddRange(Rechteck(30,30,40,40));
  var tiefen = KonturPlan.Erkennen(nest);
  for(int i=0;i<4;i++) if(tiefen[i].Ebene!=i) throw new Exception("Verschachtelung");
  KonturPlan.Berechnen(tiefen,2);
  var rueck = Rechteck(0,0,20,10); rueck.Reverse(); foreach(var l in rueck) (l.X1,l.X2,l.Y1,l.Y2)=(l.X2,l.X1,l.Y2,l.Y1);
  var umkehr = KonturPlan.Erkennen(rueck); KonturPlan.Berechnen(umkehr,2);
  bool gesperrt=false; try { KonturPlan.Berechnen(KonturPlan.Erkennen(Rechteck(0,0,1,1)),2); } catch(InvalidDataException) {gesperrt=true;}
  // Außenkorrektur ist bei kleinen Teilen möglich; Innenkorrektur gezielt prüfen.
  var klein=KonturPlan.Erkennen(Rechteck(0,0,1,1)); klein[0].Seite=FraesSeite.Innen;
  gesperrt=false; try { KonturPlan.Berechnen(klein,2); } catch(InvalidDataException) {gesperrt=true;}
  if(!gesperrt) throw new Exception("Zu kleine Innenkontur akzeptiert");
  var kontakt=Rechteck(0,0,20,20); kontakt.AddRange(Rechteck(20,0,20,20));
  gesperrt=false; try { KonturPlan.Erkennen(kontakt); } catch(InvalidDataException) {gesperrt=true;}
  if(!gesperrt) throw new Exception("Berührung akzeptiert");
  Console.WriteLine("Innen/Außen-Sollwerte, manuelle Seite, vier Ebenen, umgekehrter Umlauf und Grenzfälle geprüft.");
  var farbTest = new Maschinendaten();
  farbTest.Anzeige.Fahrweg.Farbe=Color.FromArgb(12,34,56);
  farbTest.Anzeige.Fahrweg.Kontrast=65;
  farbTest.Anzeige.Fahrweg.Breite=3.5f;
  farbTest.Anzeige.Hintergrund=Color.FromArgb(99,88,77);
  var json=System.Text.Json.JsonSerializer.Serialize(farbTest);
  var neu=System.Text.Json.JsonSerializer.Deserialize<Maschinendaten>(json);
  neu.Pruefen();
  if(neu.Anzeige.Fahrweg.Farbe.ToArgb()!=farbTest.Anzeige.Fahrweg.Farbe.ToArgb() || neu.Anzeige.Fahrweg.Kontrast!=65 || neu.Anzeige.Fahrweg.Breite!=3.5f || neu.Anzeige.Hintergrund.ToArgb()!=farbTest.Anzeige.Hintergrund.ToArgb()) throw new Exception("Farbwerte nicht vollständig gespeichert");
  var alt=System.Text.Json.JsonSerializer.Deserialize<Maschinendaten>("{\"FraeserD\":2}"); alt.Pruefen();
  if(alt.Anzeige.OhneMasch.Farbe.ToArgb()!=Color.Yellow.ToArgb()) throw new Exception("Altbestand nicht kompatibel");
  try { neu.Anzeige.Fahrweg.Kontrast=101; throw new Exception("Ungültiger Kontrast akzeptiert"); } catch(ArgumentException) {}
  Console.WriteLine("Farbe/RGB, Kontrast, Linienstärke, Hintergrund und bestehende Einstellungsdaten geprüft.");
  using var bild = new ZeichenFeld { Size = new Size(1000,650) };
  bild.OriginalSetzen(daten); bild.Anzeigen(KonturPlan.Berechnen(KonturPlan.Erkennen(daten),2)); bild.PositionSetzen(0,0.5);
  using var bitmap = new Bitmap(1000,650); bild.DrawToBitmap(bitmap, bild.ClientRectangle); bitmap.Save(@".pruefung\Vorschau.png");
  var feld=typeof(ZeichenFeld).GetField("GrundBild",BindingFlags.Instance|BindingFlags.NonPublic);
  var puffer=feld.GetValue(bild);
  var zeit=System.Diagnostics.Stopwatch.StartNew();
  for(int i=0;i<80;i++) {bild.PositionSetzen(i%daten.Count,0.5); bild.DrawToBitmap(bitmap,bild.ClientRectangle);}
  if(!Object.ReferenceEquals(puffer,feld.GetValue(bild))) throw new Exception("Hintergrund während Fahrt neu aufgebaut");
  Console.WriteLine($"80 Positionsbilder mit demselben Zeichnungspuffer: {zeit.ElapsedMilliseconds} ms.");
  bild.KonturenZeigen(false); if(feld.GetValue(bild)!=null) throw new Exception("Konturschalter verwirft Puffer nicht");
  bild.DrawToBitmap(bitmap,bild.ClientRectangle);
  bild.WerkzeugSetzen(3); if(feld.GetValue(bild)!=null) throw new Exception("Werkzeugänderung verwirft Puffer nicht");
  bild.DrawToBitmap(bitmap,bild.ClientRectangle);
  bild.AnsichtSetzen(new AnzeigeDaten()); if(feld.GetValue(bild)!=null) throw new Exception("Farbänderung verwirft Puffer nicht");
  bild.DrawToBitmap(bitmap,bild.ClientRectangle);
  bild.Size=new Size(800,500); if(feld.GetValue(bild)!=null) throw new Exception("Größenänderung verwirft Puffer nicht");
  using(var kleiner=new Bitmap(800,500)) bild.DrawToBitmap(kleiner,bild.ClientRectangle);
  Console.WriteLine("Puffer-Wiederverwendung und Neuaufbau bei Konturen, Werkzeug, Farbe und Fenstergröße geprüft.");
  var tempoDaten = new Maschinendaten();
  if(tempoDaten.VorschauTempo!=25) throw new Exception("Standardtempo");
  tempoDaten.VorschauTempo=12.5;
  var tempoNeu=System.Text.Json.JsonSerializer.Deserialize<Maschinendaten>(System.Text.Json.JsonSerializer.Serialize(tempoDaten));
  if(tempoNeu.VorschauTempo!=12.5) throw new Exception("Tempo nicht gespeichert");
  using(var tempoLeiste=new VorschauLeiste()) {
   tempoLeiste.Laden(daten); tempoLeiste.TempoSetzen(0.1); tempoLeiste.TempoSetzen(100);
   try {tempoLeiste.TempoSetzen(0); throw new Exception("Tempo 0 akzeptiert");} catch(ArgumentException) {}
  }
  var steg=new Maschinendaten{FraeserD=4,StegWahl=StegArt.Halb}; if(steg.StegBreite!=2)throw new Exception("Halber Durchmesser"); steg.FraeserD=6;if(steg.StegBreite!=3)throw new Exception("Steg passt sich Durchmesser nicht an");steg.StegWahl=StegArt.Ganz;if(steg.StegBreite!=6)throw new Exception("Ganzer Durchmesser");steg.StegWahl=StegArt.Frei;steg.StegFrei=1.7;var stegNeu=System.Text.Json.JsonSerializer.Deserialize<Maschinendaten>(System.Text.Json.JsonSerializer.Serialize(steg));if(stegNeu.StegBreite!=1.7 || stegNeu.StegWahl!=StegArt.Frei)throw new Exception("Stegeinstellung speichern");
  Console.WriteLine("Vorschautempo: Standard 25 mm/s, Änderung, Grenzen und Speichern/Laden geprüft.");
  using(var einstellungen=new EinstPanel {Size=new Size(1000,600)}) {
   var grids=(System.Collections.Generic.List<PropertyGrid>)typeof(EinstPanel).GetField("Felder",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(einstellungen);
   if(grids.Count!=7) throw new Exception("Einstellungsraster fehlen");
   var erwartet=new int[]{2,9,4,3,4,7,1};
   for(int i=0;i<grids.Count;i++) {
    var attr=new Attribute[grids[i].BrowsableAttributes.Count]; grids[i].BrowsableAttributes.CopyTo(attr,0);
    int anzahl=System.ComponentModel.TypeDescriptor.GetProperties(grids[i].SelectedObject,attr).Count;
    if(anzahl!=erwartet[i]) throw new Exception($"Reiter {i}: {anzahl} statt {erwartet[i]} Felder");
   }
   if(!Object.ReferenceEquals(grids[0].SelectedObject,grids[6].SelectedObject)) throw new Exception("Getrennte Datenstämme");
   using var einstellBild=new Bitmap(1000,600); einstellungen.DrawToBitmap(einstellBild,einstellungen.ClientRectangle); einstellBild.Save(@".pruefung\Einstellungen.png");
   Console.WriteLine("Sieben Einstellungsreiter, zugehörige Felder und gemeinsamer Datenstamm geprüft.");
  }
  using var leiste = new VorschauLeiste(); leiste.Laden(daten);
  Func<string,ToolStripButton> taste = n => (ToolStripButton)typeof(VorschauLeiste).GetProperty(n,BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public).GetValue(leiste);
  var start = taste("StartTaste"); var pause = taste("PauseTaste"); var stop = taste("StopTaste");
  if(!start.Enabled || pause.Enabled) throw new Exception("Bereit-Zustand");
  start.PerformClick(); if(start.Enabled || !pause.Enabled) throw new Exception("Start-Zustand");
  pause.PerformClick(); if(!start.Enabled || pause.Enabled) throw new Exception("Pause-Zustand");
  start.PerformClick(); stop.PerformClick(); if(!start.Enabled || pause.Enabled) throw new Exception("Stopp-Zustand");
  leiste.Laden(new()); if(start.Enabled || stop.Enabled) throw new Exception("Leere Vorschau");
  var werkzeug = new Maschinendaten(); if(werkzeug.FraeserD != 2) throw new Exception("Standarddurchmesser");
  try { werkzeug.FraeserD=0; throw new Exception("Null akzeptiert"); } catch(ArgumentException) {}
  Console.WriteLine("Zeichnung gerendert; Start/Pause/Fortsetzen/Stopp/Dateiwechsel und Werkzeugdurchmesser geprüft.");
 }
}
