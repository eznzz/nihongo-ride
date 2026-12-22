using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using NihongoRide.Core;
namespace NihongoRide.Editor
{
    public static class ElevationComparison
    {
        [MenuItem("Nihongo Ride/Compare elevation profiles")]
        public static void Run()
        {
            const int seed=2026, length=20000, step=8;
            try {
            var route=new EndlessSerpentine(seed);
            var natural=new NaturalMountainHeight(seed);
            var heights=new System.Collections.Generic.Dictionary<double,double>();
            Func<double,double> target=s=>{
                if(!heights.TryGetValue(s,out double y)){var p=route.Sample(s);y=natural.Height(p.X,p.Z);heights.Add(s,y);}
                return y;
            };
            var anchors=new CoherentElevationProfile(seed,i=>{var p=route.Sample(i*640d);return(p.X,p.Z);});
            var broad=new SmoothedRouteElevation(target);
            var balanced=new BalancedRouteElevation(target);
            var report=new StringBuilder("ELEVATION COMPARISON (sampled, not a proof)\n");
            var csv=new StringBuilder("station,natural,original,anchors,broad,balanced\n");
            Measure("Anchors",anchors.Sample,target,report,length,step);
            Measure("Broad",broad.Sample,target,report,length,step);
            Measure("Balanced",balanced.Sample,target,report,length,step);
            // Reuse deterministic target samples across candidate filters.
            var cache=new System.Collections.Generic.Dictionary<double,double>();
            Func<double,double> cached=s=>{if(!cache.TryGetValue(s,out double y)){y=target(s);cache.Add(s,y);}return y;};
            var baseline=new BalancedRouteElevation(cached);
            foreach(double radius in new[]{1024d,1536d,2048d})
            {
                var local=new SmoothedRouteElevation(cached,radius,4096);
                foreach(double weight in new[]{.25,.5,.75,1.0})
                {
                    var candidate=new ElevationDetailBlend(baseline.Sample,local.Sample,weight);
                    Measure(FormattableString.Invariant($"Detail R{radius:F0} W{weight:F2}"),candidate.Sample,target,report,length,step);
                }
            }
            for(int s=0;s<=length;s+=step)
            {
                if(s%256==0&&EditorUtility.DisplayCancelableProgressBar("Elevation comparison","Writing CSV",(float)s/length))throw new OperationCanceledException();
                csv.AppendLine(FormattableString.Invariant($"{s},{target(s):F4},{route.Sample(s).Y:F4},{anchors.Sample(s).height:F4},{broad.Sample(s).height:F4},{balanced.Sample(s).height:F4}"));
            }
            Directory.CreateDirectory("local-reports");
            File.WriteAllText("local-reports/elevation-comparison.txt",report.ToString());
            File.WriteAllText("local-reports/elevation-comparison.csv",csv.ToString());
            Debug.Log(report.ToString());
            } catch(OperationCanceledException) { Debug.Log("Elevation comparison cancelled."); }
            finally { EditorUtility.ClearProgressBar(); }
        }
        static void Measure(string name,Func<double,(double height,double grade,double gradeRate)> sample,
            Func<double,double> target,StringBuilder report,int length,int step)
        {
            double min=double.PositiveInfinity,max=double.NegativeInfinity,grade=0,rate=0,error=0,worst=0,climb=0,descent=0,run=0,longest=0;
            int sign=0,changes=0,violations=0,count=0;
            for(int s=0;s<=length;s+=step)
            {
                if(s%256==0&&EditorUtility.DisplayCancelableProgressBar("Elevation comparison",name,(float)s/length))throw new OperationCanceledException();
                var v=sample(s);double e=Math.Abs(v.height-target(s));
                min=Math.Min(min,v.height);max=Math.Max(max,v.height);
                grade=Math.Max(grade,Math.Abs(v.grade));rate=Math.Max(rate,Math.Abs(v.gradeRate));
                error+=e*e;worst=Math.Max(worst,e);count++;
                if(Math.Abs(v.grade)>.08||Math.Abs(v.gradeRate)>.001)violations++;
                int next=v.grade>.002?1:v.grade<-.002?-1:0;
                if(next!=0)
                {
                    if(sign!=0&&next!=sign){changes++;longest=Math.Max(longest,run);run=0;}
                    sign=next;run+=step;
                    if(next>0)climb+=step;else descent+=step;
                }
            }
            longest=Math.Max(longest,run);
            report.AppendLine(FormattableString.Invariant($"{name}: height {min:F2}..{max:F2} m; max grade {grade*100:F3}%; max grade rate {rate*100:F5} pp/m; RMS terrain mismatch {Math.Sqrt(error/count):F2} m; max mismatch {worst:F2} m; uphill sampled {climb:F0} m; downhill sampled {descent:F0} m; reversals {changes}; longest same-sign sampled distance {longest:F0} m; limit violations {violations}"));
        }
    }
}
