using System;
using System.Linq;
using System.Collections.Generic;
using CNC26.Core;
static class FahrPruefung {
 static double D(double x,double y,double a,double b)=>Math.Sqrt((x-a)*(x-a)+(y-b)*(y-b));
 public static void Pruefen() {
  var w=new List<GerberLinie>{new(){X1=80,Y1=0,X2=20,Y2=60,Fraesen=false}};
  var p=new[]{(20.0,60.0),(60.0,60.0),(60.0,40.0),(20.0,40.0),(20.0,60.0)};
  for(int i=1;i<p.Length;i++)w.Add(new(){X1=p[i-1].Item1,Y1=p[i-1].Item2,X2=p[i].Item1,Y2=p[i].Item2});
  w.Add(new(){X2=90,Y2=20,Fraesen=false});w.Add(new(){X1=90,Y1=20,X2=110,Y2=20});
  var n=FahrPlan.Optimieren(w);
  double kosten=n.Where(l=>!l.Fraesen).Sum(l=>D(l.X1,l.Y1,l.X2,l.Y2));
  double optimal=double.PositiveInfinity;
  foreach(var q in p.Take(4))foreach(double x in new[]{90.0,110.0})optimal=Math.Min(optimal,D(80,0,q.Item1,q.Item2)+D(q.Item1,q.Item2,x,20)+D(x==90?110:90,20,80,0));
  if(Math.Abs(kosten-optimal)>1e-8 || n[0].X2!=60 || n[0].Y2!=40)throw new Exception("Günstigste Ecke/Anfahrt und Weiterfahrt");
  for(int i=1;i<n.Count;i++)if(D(n[i-1].X2,n[i-1].Y2,n[i].X1,n[i].Y1)>1e-8)throw new Exception("Unterbrochener Fahrplan");
  double Schnitt(List<GerberLinie> a)=>a.Where(l=>l.Fraesen).Sum(l=>D(l.X1,l.Y1,l.X2,l.Y2));
  if(Math.Abs(Schnitt(w)-Schnitt(n))>1e-8 || n.Count!=w.Count+1)throw new Exception("Schnittgeometrie verändert");
  var rueck=FahrPlan.Optimieren(new(){new(){Fraesen=false},new(){X1=20,Y1=0,X2=10,Y2=0}});
  if(rueck.Last().Fraesen || rueck.Last().X2!=0 || rueck.Last().Y2!=0 || n.Last().X2!=80 || n.Last().Y2!=0)throw new Exception("Rückfahrt zum jeweiligen Start fehlt");
  Console.WriteLine("Fahrtoptimierung geprüft: global günstigste Ecke bei fester Folge, An-/Weiterfahrt, offene Richtung, durchgehende Wege und unveränderte Schnittlänge.");
 }
}