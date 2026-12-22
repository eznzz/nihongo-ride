using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using NihongoRide.Core;
namespace NihongoRide.Editor
{
    public static class ElevationEndurance
    {
        [MenuItem("Nihongo Ride/Validate selected elevation profile")]
        public static void Run()
        {
            int[] seeds={2026,42,1983,777,12345};
            const int length=40000,step=8;
            var report=new StringBuilder("SELECTED ELEVATION VALIDATION (sampled)\n");
            Directory.CreateDirectory("local-reports");
            string path="local-reports/elevation-validation.txt";
            File.WriteAllText(path,report.ToString());
            try
            {
                for(int k=0;k<seeds.Length;k++)
                {
                    int seed=seeds[k];
                    var route=new EndlessSerpentine(seed);
                    var natural=new NaturalMountainHeight(seed);
                    var cache=new Dictionary<double,double>();
                    Func<double,double> target=s=>{
                        if(!cache.TryGetValue(s,out double y)){var p=route.Sample(s);y=natural.Height(p.X,p.Z);cache.Add(s,y);}
                        return y;
                    };
                    var baseline=new BalancedRouteElevation(target);
                    var detail=new SmoothedRouteElevation(target,1536,4096);
                    var profile=new ElevationDetailBlend(baseline.Sample,detail.Sample,.75);
                    double maxGrade=0,maxRate=0,maxError=0,sum=0,min=double.PositiveInfinity,max=double.NegativeInfinity;
                    int violations=0,count=0,first=-1;
                    for(int s=0;s<=length;s+=step)
                    {
                        if(s%256==0&&EditorUtility.DisplayCancelableProgressBar("Elevation validation",
                            $"Seed {seed}: {s/1000.0:F1}/{length/1000} km",(k+(float)s/length)/seeds.Length))
                            throw new OperationCanceledException();
                        var v=profile.Sample(s);
                        double g=Math.Abs(v.grade),r=Math.Abs(v.gradeRate),e=Math.Abs(v.height-target(s));
                        maxGrade=Math.Max(maxGrade,g);maxRate=Math.Max(maxRate,r);
                        maxError=Math.Max(maxError,e);sum+=e*e;count++;
                        min=Math.Min(min,v.height);max=Math.Max(max,v.height);
                        if(g>.08||r>.001){violations++;if(first<0)first=s;}
                    }
                    string line=FormattableString.Invariant($"Seed {seed}: {length/1000} km; heights {min:F2}..{max:F2} m; max grade {maxGrade*100:F3}%; max rate {maxRate*100:F5} pp/m; RMS mismatch {Math.Sqrt(sum/count):F2} m; max mismatch {maxError:F2} m; violations {violations}; first violation station {first}; cached targets {cache.Count}");
                    report.AppendLine(line);File.AppendAllText(path,line+Environment.NewLine);
                    Debug.Log(line);
                }
                File.AppendAllText(path,"COMPLETE"+Environment.NewLine);
                Debug.Log("Elevation validation complete. See "+path);
            }
            catch(OperationCanceledException){File.AppendAllText(path,"CANCELLED"+Environment.NewLine);Debug.Log("Elevation validation cancelled; completed seed reports retained.");}
            finally{EditorUtility.ClearProgressBar();}
        }
    }
}
