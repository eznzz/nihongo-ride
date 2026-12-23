using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using NihongoRide.Core;
namespace NihongoRide.Editor
{
    public static class ReliefComparison
    {
        [MenuItem("Nihongo Ride/Compare corrected mountain relief")]
        public static void Run()
        {
            const int seed=2026, regions=16;
            var road=new EndlessSerpentine(seed,16);
            var natural=new NaturalMountainHeight(seed);
            var targets=new Dictionary<double,double>();
            Func<double,double> target=s=>{
                if(!targets.TryGetValue(s,out double y)){var p=road.Sample(s);y=natural.Height(p.X,p.Z);targets.Add(s,y);}
                return y;
            };
            var baseline=new BalancedRouteElevation(target);
            var detail=new SmoothedRouteElevation(target,1536,4096);
            var profile=new ElevationDetailBlend(baseline.Sample,detail.Sample,.75);
            var controls=new RegionalReliefControls(road,natural,s=>profile.Sample(s).height);
            Directory.CreateDirectory("local-reports");
            string path="local-reports/relief-comparison.txt";
            File.WriteAllText(path,"EXPERIMENTAL RELIEF COMPARISON seed 2026; 20.48 km; radius 256 m\n");
            double sum0=0,sum1=0,max0=0,max1=0,slope0=0,slope1=0,seam=0,seamGradient=0,hairpinSlope=0;
            int count=0,grid=0,hairpins=0;
            try
            {
                for(int i=0;i<regions;i++)
                {
                    if(EditorUtility.DisplayCancelableProgressBar("Relief comparison",$"Region {i+1}/{regions}",(float)i/regions))
                        throw new OperationCanceledException();
                    var region=road.GetRegion(i);
                    double z0=region.StartZ;
                    var field=controls.BuildWindow(z0+440,442);
                    Func<double,double,double> height=(x,z)=>field.Height(natural.Height(x,z),x,z);
                    for(int s=0;s<1280;s+=8)
                    {
                        var p=region.Sample(s);
                        double y=profile.Sample(region.StartStation+s).height;
                        double a=Math.Abs(natural.Height(p.X,p.Z)-y),b=Math.Abs(height(p.X,p.Z)-y);
                        sum0+=a*a;sum1+=b*b;max0=Math.Max(max0,a);max1=Math.Max(max1,b);count++;
                    }
                    double xmin=double.PositiveInfinity,xmax=double.NegativeInfinity;
                    for(int s=0;s<=1280;s+=8){var p=region.Sample(s);xmin=Math.Min(xmin,p.X);xmax=Math.Max(xmax,p.X);}
                    bool hairpin=region.Shape=="switchback";if(hairpin)hairpins++;
                    for(double z=z0;z<=z0+880;z+=8)
                    for(double x=xmin-128;x<=xmax+128;x+=8)
                    {
                        double a=Slope(natural.Height,x,z),b=Slope(height,x,z);
                        slope0=Math.Max(slope0,a);slope1=Math.Max(slope1,b);
                        if(hairpin)hairpinSlope=Math.Max(hairpinSlope,b);
                        grid++;
                    }
                    if(i+1<regions)
                    {
                        var next=controls.BuildWindow(z0+1320,442);
                        double z=z0+880;
                        for(double x=-400;x<=400;x+=8)
                        {
                            seam=Math.Max(seam,Math.Abs(field.Correction(x,z)-next.Correction(x,z)));
                            double g0=(field.Correction(x,z+.25)-field.Correction(x,z-.25))/.5;
                            double g1=(next.Correction(x,z+.25)-next.Correction(x,z-.25))/.5;
                            seamGradient=Math.Max(seamGradient,Math.Abs(g0-g1));
                        }
                    }
                    File.AppendAllText(path,FormattableString.Invariant($"Region {i}: {region.Shape}; cumulative RMS {Math.Sqrt(sum0/count):F3} -> {Math.Sqrt(sum1/count):F3} m; max mismatch {max0:F3} -> {max1:F3} m\n"));
                }
                string result=FormattableString.Invariant($"COMPLETE; road samples {count}; grid samples {grid}; RMS {Math.Sqrt(sum0/count):F3} -> {Math.Sqrt(sum1/count):F3} m; max mismatch {max0:F3} -> {max1:F3} m; max slope degrees {Degrees(slope0):F3} -> {Degrees(slope1):F3}; switchback regions {hairpins}; switchback grid max slope {Degrees(hairpinSlope):F3} deg; seam height {seam:E3} m; seam gradient {seamGradient:E3}; peak control regions {controls.Peak}; peak road regions {road.Peak}; diagnostic target cache {targets.Count}");
                File.AppendAllText(path,result+Environment.NewLine);Debug.Log(result);
            }
            catch(OperationCanceledException){File.AppendAllText(path,"CANCELLED\n");}
            finally{EditorUtility.ClearProgressBar();}
        }
        static double Slope(Func<double,double,double> h,double x,double z)
        {
            double dx=(h(x+.25,z)-h(x-.25,z))/.5,dz=(h(x,z+.25)-h(x,z-.25))/.5;
            return Math.Sqrt(dx*dx+dz*dz);
        }
        static double Degrees(double slope)=>Math.Atan(slope)*180/Math.PI;
    }
}
