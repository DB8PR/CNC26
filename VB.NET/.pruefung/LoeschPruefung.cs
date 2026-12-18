using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Reflection;
using System.Collections.Generic;
using System.Text.Json;
using System.Windows.Forms;
using CNC26.Core;
using CNC26.App;
static class LoeschPruefung {
 const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic;
 static object Ruf(object o,string n,params object[] a)=>o.GetType().GetMethod(n,F).Invoke(o,a);
 static object Get(object o,string n)=>o.GetType().GetField(n,F).GetValue(o);
 static void Set(object o,string n,object v)=>o.GetType().GetField(n,F).SetValue(o,v);
 public static void Pruefen() {
  var w=new List<GerberLinie>();
  void Q(double x,double y,double b) {w.Add(new(){X2=x,Y2=y,Fraesen=false});var p=new[]{(x,y),(x+b,y),(x+b,y+b),(x,y+b),(x,y)};for(int i=1;i<p.Length;i++)w.Add(new(){X1=p[i-1].Item1,Y1=p[i-1].Item2,X2=p[i].Item1,Y2=p[i].Item2,Korrektur=FraesSeite.Mittig});}
  Q(10,10,80);Q(30,30,20);Q(120,20,30);
  var daten=new WerkstueckDaten{Format="CNC26",Version=1,Koordinaten=w,Folge=new(){2,1,3},Gruppen=new(){new(){Teile=new(){1,2}}},Einzeln=new(){3},Stege=new(){new(){Kontur=2,Anteil=.125,Breite=2},new(){Kontur=3,Anteil=.25,Breite=2}}};
  var neu=KonturBearbeitung.Loeschen(daten,new(){1});ProjektDatei.Pruefen(neu);
  if(neu.Koordinaten.Count(l=>l.Fraesen)!=8 || !neu.Folge.SequenceEqual(new[]{1,2}) || neu.Stege[0].Kontur!=1 || neu.Stege[1].Kontur!=2 || neu.Gruppen.Count!=0 || neu.Einzeln[0]!=2 || daten.Koordinaten.Count!=15)throw new Exception("Löschen: Zuordnungen/Originalerhalt");
  var ordner=Path.Combine(Environment.CurrentDirectory,".pruefung","ProjektFaelle",Guid.NewGuid().ToString("N"));Directory.CreateDirectory(ordner);var pfad=Path.Combine(ordner,"Loeschen.cnc26");
  using(var f=new Form1()) {
   Set(f,"StartMerken",(Action<string>)(p=>{}));Ruf(f,"ArbeitUebernehmen",w);
   var s=(WerkstueckDaten)Get(f,"Stand");s.Stege=daten.Stege;s.Gruppen=daten.Gruppen;s.Einzeln=daten.Einzeln;s.Folge=daten.Folge;Ruf(f,"PlanNeu");Ruf(f,"ProjektMerken");
   Set(f,"SpeicherWahl",(Func<SaveFileDialog,DialogResult>)(d=>{d.FileName=pfad;return DialogResult.OK;}));Ruf(f,"ManuellSpeichern",false);
   var vorher=JsonSerializer.Serialize(((List<GerberLinie>)Get(f,"Soll")));
   var edit=(ToolStripMenuItem)f.MainMenuStrip.Items[3];edit.PerformClick();var b=(ZeichenFeld)Get(f,"Bild");Set(b,"Markiert",new HashSet<int>{0,1});
   Ruf(b,"ProcessCmdKey",new Message(),Keys.Delete);
   var gespeichert=ProjektDatei.Laden(pfad);if(gespeichert.Koordinaten.Count(l=>l.Fraesen)!=4 || gespeichert.Stege.Count!=1 || gespeichert.Stege[0].Kontur!=1)throw new Exception("Entf löscht Auswahl nicht vollständig");
   Ruf(b,"ProcessCmdKey",new Message(),Keys.Control|Keys.Z);gespeichert=ProjektDatei.Laden(pfad);
   if(JsonSerializer.Serialize(gespeichert.Koordinaten)!=vorher || gespeichert.Stege.Count!=2 || gespeichert.Gruppen.Count!=1 || !gespeichert.Folge.SequenceEqual(new[]{2,1,3}))throw new Exception("Strg+Z stellt Zusatzdaten nicht wieder her");
   Set(b,"Markiert",new HashSet<int>{0,1,2});Ruf(b,"ProcessCmdKey",new Message(),Keys.Delete);
   if(ProjektDatei.Laden(pfad).Koordinaten.Count!=0 || ((List<GerberLinie>)Get(b,"Linien")).Count!=0)throw new Exception("Letzte Kontur nicht leer gespeichert/angezeigt");
   Ruf(b,"ProcessCmdKey",new Message(),Keys.Control|Keys.Z);
   if(ProjektDatei.Laden(pfad).Koordinaten.Count!=15)throw new Exception("Alle löschen nicht rückgängig");
   Ruf(f,"WerkstueckNeu",null,EventArgs.Empty);Ruf(f,"Rueckgaengig");
   if(((List<GerberLinie>)Get(f,"Soll")).Count!=0)throw new Exception("Rückgängig greift auf vorheriges Werkstück über");
  }
  var grund=Path.Combine(ordner,"Grundeinstellungen.json");
  using(var e=new EinstPanel(grund)) {e.RasterWeiteSetzen(2.5);e.RasterSetzen(false);}
  using(var e=new EinstPanel(grund)) {if(e.RasterWeite()!=2.5 || GrundDaten.Laden(grund).RasterAn)throw new Exception("Raster nicht automatisch dauerhaft gespeichert");}
  using(var e=new EinstPanel(ordner)) {string hinweis="";e.SpeicherHinweis+=t=>hinweis=t;e.RasterWeiteSetzen(3);if(!hinweis.Contains("NICHT gespeichert"))throw new Exception("Raster-Schreibfehler verschwiegen");}
  Console.WriteLine("Entf/Strg+Z geprüft: Einzel-/Mehrfachlöschung, Zuordnungen, Haltestege/Gruppen/Folge, alles löschen, Rückgängig speichern, Werkstückwechsel und Raster-Neustart/Fehler.");
 }
}
