using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using CNC26.Core;
static class ProjektPruefung {
 public static void Pruefen() {
  var ordner=Path.Combine(Environment.CurrentDirectory,".pruefung","ProjektFaelle",Guid.NewGuid().ToString("N"));Directory.CreateDirectory(ordner);
  var quelle=Path.Combine(ordner,"Quelle.Mill");
  var original=File.ReadAllBytes(@"E:\OneDrive - JGU\onedrive\! IMB Projekte\IMB CNC Maschine\CNC Fräsmaschine\XGerber\FräsT1 100x80+KQD.Mill");File.WriteAllBytes(quelle,original);
  var daten=new WerkstueckDaten {Format="CNC26",Version=1,Quelle=quelle,QuelleUtc=File.GetLastWriteTimeUtc(quelle),QuelleHash=ProjektDatei.Hash(original),Original=original,Koordinaten=GerberLeser.Lesen(System.Text.Encoding.Latin1.GetString(original)),FraeserD=3.2,VorschauTempo=12.5};
  daten.Koordinaten[1].X1+=0.123;daten.Koordinaten[1].Korrektur=FraesSeite.Innen;
  var pfad=quelle+".cnc26";var hash=ProjektDatei.Speichern(pfad,daten,"");
  string gelesen="";var neu=ProjektDatei.Laden(pfad,ref gelesen);
  if(gelesen!=hash || neu.FraeserD!=3.2 || neu.VorschauTempo!=12.5 || neu.Koordinaten[1].X1!=daten.Koordinaten[1].X1 || neu.Koordinaten[1].Korrektur!=FraesSeite.Innen || !neu.Original.SequenceEqual(original)) throw new Exception("Projekt-Rundlauf");
  if(!File.ReadAllBytes(quelle).SequenceEqual(original))throw new Exception("Original wurde verändert");
  var vorher=neu.Koordinaten[1].X1;neu.Koordinaten[1].X1+=2;
  hash=ProjektDatei.Speichern(pfad,neu,hash);
  if(ProjektDatei.Laden(pfad+".bak").Koordinaten[1].X1!=vorher)throw new Exception("Sicherung nicht erhalten");
  var fremd=File.ReadAllText(pfad)+"\n";File.WriteAllText(pfad,fremd);
  bool abgewiesen=false;try {ProjektDatei.Speichern(pfad,neu,hash);}catch(IOException){abgewiesen=true;}
  if(!abgewiesen || File.ReadAllText(pfad)!=fremd)throw new Exception("Speicherkonflikt nicht geschützt");
  File.SetLastWriteTimeUtc(quelle,daten.QuelleUtc.AddMinutes(5));if(ProjektDatei.QuellenStand(daten)!="")throw new Exception("Nur Datum löst Quellwechsel aus");
  File.AppendAllText(quelle,"\nG04 Test*\n");File.SetLastWriteTimeUtc(quelle,daten.QuelleUtc.AddMinutes(10));
  if(!ProjektDatei.QuellenStand(daten).Contains("neuer"))throw new Exception("Neue Quelle nicht erkannt");
  File.SetLastWriteTimeUtc(quelle,daten.QuelleUtc.AddMinutes(-10));
  if(!ProjektDatei.QuellenStand(daten).Contains("nicht neuer"))throw new Exception("Geänderte ältere Quelle nicht erkannt");
  File.Move(quelle,quelle+".weg");if(!ProjektDatei.QuellenStand(daten).Contains("fehlt"))throw new Exception("Fehlende Quelle");
  if(!ProjektDatei.Laden(pfad).Original.SequenceEqual(original))throw new Exception("Projekt nicht eigenständig");
  hash=ProjektDatei.DateiHash(pfad);var altInhalt=File.ReadAllBytes(pfad);
  using(var sperre=new FileStream(pfad+".lock",FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None)) {
   abgewiesen=false;try {ProjektDatei.Speichern(pfad,neu,hash);}catch(IOException){abgewiesen=true;}
   if(!abgewiesen || !File.ReadAllBytes(pfad).SequenceEqual(altInhalt))throw new Exception("Paralleler Schreibzugriff");
  }
  var defekt=Path.Combine(ordner,"falscheVersion.cnc26");File.WriteAllText(defekt,"{\"Format\":\"CNC26\",\"Version\":999}");
  abgewiesen=false;try{ProjektDatei.Laden(defekt);}catch(InvalidDataException){abgewiesen=true;}if(!abgewiesen)throw new Exception("Versionsprüfung");
  Console.WriteLine("Projekt geprüft: alle Koordinaten/Seiten/Parameter, Originalerhalt, Sicherung, Schreibkonflikt, Sperre, Quellenvergleich und Start ohne Quelle.");
 }
}
