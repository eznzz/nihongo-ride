using System;
using System.Collections;
using System.Collections.Generic;
using NihongoRide.Core;
using UnityEngine;

namespace NihongoRide.Runtime
{
    // Geometry acceptance only. Draws an indexed hairpin on one shared
    // mountain surface; no final atmosphere, vegetation, ride or Web profiling.
    public sealed class WorldMountainProbe : MonoBehaviour
    {
        [SerializeField] Material asphalt;
        [SerializeField] bool experimentalRelief;
        [SerializeField] bool broadRoadsideBlend=false;
        [SerializeField] bool coupledRoadsideBlend=true;
        public void EnableExperimentalRelief(){experimentalRelief=true;}
        struct TileEntry
        {
            public WorldTerrainTile Data;
            public MeshCollider Collider;
            public Vector3[] Vertices,Normals;
        }
        readonly Dictionary<(long,long),TileEntry> tiles=new Dictionary<(long,long),TileEntry>();
        readonly Dictionary<long,MeshCollider> roadColliders=new Dictionary<long,MeshCollider>();
        readonly List<Mesh> meshes=new List<Mesh>();
        EndlessSerpentine road;
        WorldMountainSurface surface;
        Material soil,shoulder;
        double originX,originZ,focusX,focusY,focusZ;
        long tx,tz,targetIndex=-1;
        int vertices,triangles,rays,wideRays,coverageRays,roadChunks,seamSamples;
        float maxSeam,maxNormal,minClearance=float.PositiveInfinity,maxClearance,maxSlope;
        bool done;
        public void SetTargets(Material material){asphalt=material;}

        TurnoutLayout Layout(EndlessRegion region)
        {
            // Approved initial pocket; other indexed layouts will be generated
            // against a road-only terrain sampler in the next integration.
            if(region.Index==0)return new TurnoutLayout(region.LocalRoute,
                new[]{new TurnoutProfile(8,16,32,16,3.2,-1)});
            if(region.Index==targetIndex)
            {
                double first=region.LocalRoute.Element(0).Length;
                return new TurnoutLayout(region.LocalRoute,
                    new[]{new TurnoutProfile(first-109,30,40,31,6,-1)});
            }
            return null;
        }
        void Initialize()
        {
            if(asphalt==null)throw new InvalidOperationException("Technical asphalt material required.");
            road=new EndlessSerpentine(2026);
            if(experimentalRelief)
            {
                var raw=new EndlessSerpentine(2026,16);
                var natural=new NaturalMountainHeight(2026);
                var targets=new Dictionary<double,double>();
                Func<double,double> naturalTarget=s=>{
                    if(!targets.TryGetValue(s,out double y)){var q=raw.Sample(s);y=natural.Height(q.X,q.Z);targets.Add(s,y);}
                    return y;
                };
                var baseline=new BalancedRouteElevation(naturalTarget);
                var detail=new SmoothedRouteElevation(naturalTarget,1536,4096);
                var profile=new ElevationDetailBlend(baseline.Sample,detail.Sample,.75);
                // Precompute only the finite probe's needed profile samples lazily.
                var heights=new Dictionary<double,(double height,double grade)>();
                Func<double,(double height,double grade)> elevation=s=>{
                    if(!heights.TryGetValue(s,out var v)){var q=profile.Sample(s);v=(q.height,q.grade);heights.Add(s,v);}
                    return v;
                };
                road=new EndlessSerpentine(2026,4,elevation);
                var controls=new RegionalReliefControls(raw,natural,s=>elevation(s).height);
                var windows=new Dictionary<long,MountainReliefField>();
                surface=new WorldMountainSurface(2026,road,Layout,4,(x,z)=>{
                    long band=(long)Math.Floor(z/880);
                    if(!windows.TryGetValue(band,out var field))
                    {field=controls.BuildWindow(band*880+440,442);windows.Add(band,field);}
                    return field.Height(natural.Height(x,z),x,z);
                },broadRoadsideBlend,coupledRoadsideBlend);
            }
            else surface=new WorldMountainSurface(2026,road,Layout);
            EndlessRegion target=null;
            for(int i=1;i<16;i++)
            {
                var r=road.GetRegion(i);
                if(r.Shape=="switchback"){target=r;break;}
            }
            if(target==null)throw new InvalidOperationException("No switchback in the diagnostic seed.");
            targetIndex=target.Index;
            int turn=0;
            while(turn<target.LocalRoute.Count&&Math.Abs(target.LocalRoute.Element(turn).TurnAngle)<3)turn++;
            if(turn>=target.LocalRoute.Count)throw new InvalidOperationException("Switchback missing a true hairpin.");
            var focus=target.Sample(target.LocalRoute.Start(turn)+target.LocalRoute.Element(turn).Length*.5);
            focusX=focus.X;focusY=focus.Y;focusZ=focus.Z;
            tx=(long)Math.Floor(focusX/WorldTerrainTile.Metres);tz=(long)Math.Floor(focusZ/WorldTerrainTile.Metres);
            originX=tx*64d;originZ=tz*64d;
            soil=new Material(asphalt){name="Diagnostic mountain soil"};
            soil.SetColor("_BaseColor",new Color(.25f,.31f,.20f));soil.SetFloat("_Smoothness",.05f);
            shoulder=new Material(asphalt){name="Diagnostic road thickness"};
            shoulder.SetColor("_BaseColor",new Color(.25f,.22f,.19f));shoulder.SetFloat("_Smoothness",.05f);
            var view=Camera.main;
            if(view!=null)
            {
                var p=ScenePoint(focusX,focusY,focusZ);
                double y=Math.Max(focusY+45,surface.Height(focusX-32,focusZ+24)+12);
                view.transform.position=ScenePoint(focusX-32,y,focusZ+24);
                view.transform.LookAt(p+new Vector3(8,0,-12));
                view.farClipPlane=125;
            }
        }
        Vector3 ScenePoint(double x,double y,double z)
            => transform.TransformPoint(new Vector3((float)(x-originX),(float)y,(float)(z-originZ)));
        void AddTile(long x,long z)
        {
            var data=new WorldTerrainTile(surface,x,z,2);
            var mesh=WorldTerrainMesh.Build(data);meshes.Add(mesh);
            var go=new GameObject(mesh.name);go.transform.SetParent(transform,false);
            go.transform.localPosition=new Vector3((float)(data.X-originX),0,(float)(data.Z-originZ));
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial=soil;
            var col=go.AddComponent<MeshCollider>();col.sharedMesh=mesh;
            tiles.Add((x,z),new TileEntry{Data=data,Collider=col,Vertices=mesh.vertices,Normals=mesh.normals});
            vertices+=mesh.vertexCount;triangles+=data.Rows*data.Rows*2;
            for(int i=0;i<data.Heights.Length;i++)
                maxSlope=Mathf.Max(maxSlope,(float)Math.Sqrt(data.GradientX[i]*data.GradientX[i]+data.GradientZ[i]*data.GradientZ[i]));
        }

        // Yield between tiles to avoid baking the whole diagnostic in one frame.
        IEnumerator Start()
        {
            try {Initialize();}
            catch(Exception e){Finish(false,e.ToString());}
            if(done)yield break;
            for(long z=tz-2;z<=tz+2;z++)for(long x=tx-2;x<=tx+2;x++)
            {
                try {AddTile(x,z);}
                catch(Exception e){Finish(false,e.ToString());}
                if(done)yield break;
                yield return null;
            }
            try {BuildRoad();CheckSeams();Physics.SyncTransforms();CheckSupport();CheckCoverage();Finish(true,"All shared mountain geometry gates passed.");
#if UNITY_EDITOR
                try { ReportSlopeHotspots(); } catch(Exception e) { Debug.LogError("Slope diagnostics failed: "+e,this); }
#endif
            }
            catch(Exception e){Finish(false,e.ToString());}
        }
        bool Within(double x,double z,double margin=0)
            => x>=(tx-2)*64d+margin&&x<=(tx+3)*64d-margin&&
                z>=(tz-2)*64d+margin&&z<=(tz+3)*64d-margin;
        void BuildRoad()
        {
            double minX=(tx-2)*64d,maxX=(tx+3)*64d,minZ=(tz-2)*64d,maxZ=(tz+3)*64d;
            var range=EndlessSerpentine.RegionRange((minZ+maxZ)*.5,(maxZ-minZ)*.5+12);
            for(long i=range.first;i<=range.last;i++)
            {
                var region=road.GetRegion(i);
                var parent=new GameObject("Road region "+i);parent.transform.SetParent(transform,false);
                parent.transform.localPosition=new Vector3((float)(region.StartX-originX),0,(float)(region.StartZ-originZ));
                using(var stream=new SerpentineRoadStream(region.LocalRoute,parent.transform,asphalt,Layout(region)))
                for(int c=0;c<EndlessRegion.Chunks;c++)
                {
                    var b=region.Chunk(c);
                    if(b.MaxX<minX||b.MinX>maxX||b.MaxZ<minZ||b.MinZ>maxZ)continue;
                    var mesh=stream.BuildMesh(c);meshes.Add(mesh);
                    var go=new GameObject(mesh.name);go.transform.SetParent(parent.transform,false);
                    go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=asphalt;
                    var col=go.AddComponent<MeshCollider>();col.sharedMesh=mesh;roadColliders.Add(b.Id,col);roadChunks++;
                    var skirt=WorldTerrainMesh.ShoulderSkirt(mesh,surface,region.StartX,region.StartZ);meshes.Add(skirt);
                    var side=new GameObject(skirt.name);side.transform.SetParent(parent.transform,false);
                    side.AddComponent<MeshFilter>().sharedMesh=skirt;side.AddComponent<MeshRenderer>().sharedMaterial=shoulder;
                }
            }
        }

        void Compare(TileEntry a,int i,TileEntry b,int j)
        {
            // Mathematical coordinates/normals plus actual float mesh vertex seam.
            var av=a.Vertices[i];var bv=b.Vertices[j];
            maxSeam=Mathf.Max(maxSeam,Vector3.Distance(a.Collider.transform.TransformPoint(av),b.Collider.transform.TransformPoint(bv)));
            maxNormal=Mathf.Max(maxNormal,Vector3.Angle(a.Normals[i],b.Normals[j]));
            seamSamples++;
        }
        void CheckSeams()
        {
            foreach(var pair in tiles)
            {
                var a=pair.Value;var d=a.Data;
                bool right=tiles.TryGetValue((pair.Key.Item1+1,pair.Key.Item2),out var b);
                bool up=tiles.TryGetValue((pair.Key.Item1,pair.Key.Item2+1),out var c);
                for(int i=0;i<=d.Rows;i++)
                {
                    if(right)Compare(a,d.Index(d.Rows,i),b,b.Data.Index(0,i));
                    if(up)Compare(a,d.Index(i,d.Rows),c,c.Data.Index(i,0));
                }
            }
            if(maxSeam>.001f||maxNormal>.1f||seamSamples<1000)
                throw new InvalidOperationException("Terrain seam gate failed.");
        }
        bool HitTerrain(double x,double z,out RaycastHit hit)
        {
            long a=(long)Math.Floor(x/64),b=(long)Math.Floor(z/64);
            hit=default;
            var ray=new Ray(ScenePoint(x,400,z),Vector3.down);
            if(tiles.TryGetValue((a,b),out var tile)&&tile.Collider.Raycast(ray,out hit,600))return true;
            // Exact shared edges can be owned by either adjacent collider.
            for(long dz=-1;dz<=1;dz++)for(long dx=-1;dx<=1;dx++)
                if((dx!=0||dz!=0)&&tiles.TryGetValue((a+dx,b+dz),out tile)&&tile.Collider.Raycast(ray,out hit,600))return true;
            return false;
        }
        void CheckSupport()
        {
            foreach(var pair in roadColliders)
            {
                long id=pair.Key;var region=road.GetRegion(id/EndlessRegion.Chunks);
                int chunk=(int)(id%EndlessRegion.Chunks);
                var layout=Layout(region);
                for(double s=chunk*80+1;s<(chunk+1)*80;s+=4)
                {
                    var p=region.Sample(s);
                    double left=layout==null?4.25:layout.ShoulderEdge(s,-1);
                    double right=layout==null?4.25:layout.ShoulderEdge(s,1);
                    foreach(double o in new[]{-left+.2,-1.625,0,1.625,right-.2})
                    {
                        var q=p.Point(o);
                        if(!Within(q.x,q.z,3))continue;
                        var ray=new Ray(ScenePoint(q.x,400,q.z),Vector3.down);
                        if(!pair.Value.Raycast(ray,out var upper,600)||!HitTerrain(q.x,q.z,out var lower))
                            throw new InvalidOperationException("Missing loaded road/terrain support at station "+p.Distance);
                        float gap=upper.point.y-lower.point.y;
                        minClearance=Mathf.Min(minClearance,gap);maxClearance=Mathf.Max(maxClearance,gap);rays++;
                        if(o<-4.25&&left>9.25)wideRays++;
                        if(gap<.012f||gap>.32f)throw new InvalidOperationException("Terrain intersects or fails to support road at station "+p.Distance+"; gap "+gap);
                    }
                }
            }
            if(rays<100||wideRays<1)throw new InvalidOperationException("Insufficient road/wide-turnout support ray coverage.");
        }
        void CheckCoverage()
        {
            for(int i=0;i<16;i++)
            {
                double h=i*Math.PI/8;
                foreach(double distance in new[]{25d,75d,120d})
                {
                    double x=focusX+Math.Sin(h)*distance,z=focusZ+Math.Cos(h)*distance;
                    if(!HitTerrain(x,z,out _))throw new InvalidOperationException("Missing surrounding terrain at azimuth "+i);
                    coverageRays++;
                }
            }
        }
        void Finish(bool pass,string reason)
        {
            if(done)return;done=true;
            string report=$"Experimental relief: {experimentalRelief}; broad roadside blend: {experimentalRelief&&broadRoadsideBlend&&!coupledRoadsideBlend}; coupled roadside blend: {experimentalRelief&&coupledRoadsideBlend}\nTerrain tiles: {tiles.Count}; vertices: {vertices}; triangles: {triangles}; road chunks: {roadChunks}\n"+
                $"Seam samples: {seamSamples}; max world gap m: {maxSeam:F6}; normal angle deg: {maxNormal:F5}\n"+
                $"Road support rays: {rays}; wide-turnout rays: {wideRays}; min/max underlay gap m: {minClearance:F4}/{maxClearance:F4}; 360 degree coverage rays: {coverageRays}\n"+
                $"Max sampled slope rise/run: {maxSlope:F3}; peak terrain indexes: {surface?.PeakIndexes}\n"+reason;
            if(pass)Debug.Log("WORLD MOUNTAIN TERRAIN TEST PASSED\n"+report,this);
            else Debug.LogError("WORLD MOUNTAIN TERRAIN TEST FAILED\n"+report,this);
        }
#if UNITY_EDITOR
        readonly List<(double x,double y,double z,double gx,double gz,double slope)> hotspots =
            new List<(double,double,double,double,double,double)>();
        void ReportSlopeHotspots()
        {
            var samples=new List<(double x,double y,double z,double gx,double gz,double slope)>();
            foreach(var entry in tiles.Values)
            {
                var d=entry.Data;
                for(int z=0;z<=d.Rows;z++)for(int x=0;x<=d.Rows;x++)
                {
                    int i=d.Index(x,z);
                    double gx=d.GradientX[i],gz=d.GradientZ[i];
                    samples.Add((d.X+x*d.Step,d.Heights[i],d.Z+z*d.Step,gx,gz,Math.Sqrt(gx*gx+gz*gz)));
                }
            }
            samples.Sort((a,b)=>b.slope.CompareTo(a.slope));
            hotspots.Clear();
            foreach(var p in samples)
            {
                if(hotspots.Exists(q=>(q.x-p.x)*(q.x-p.x)+(q.z-p.z)*(q.z-p.z)<16))continue;
                hotspots.Add(p);if(hotspots.Count==20)break;
            }
            var report=new System.Text.StringBuilder("WORLD MOUNTAIN SLOPE HOTSPOTS (editor only)\n");
            foreach(var p in hotspots)
            {
                double gap=double.PositiveInfinity,station=0,roadY=0,angle=0;
                long regionId=-1;
                var range=EndlessSerpentine.RegionRange(p.z,100);
                for(long id=range.first;id<=range.last;id++)
                {
                    var r=road.GetRegion(id);var layout=Layout(r);
                    for(double local=0;local<=EndlessRegion.StationLength;local+=1)
                    {
                        var st=r.Sample(local);
                        double dx=p.x-st.X,dz=p.z-st.Z;
                        double off=dx*Math.Cos(st.Heading)-dz*Math.Sin(st.Heading);
                        double edge=layout==null?4.25:layout.ShoulderEdge(local,off<0?-1:1);
                        double along=dx*Math.Sin(st.Heading)+dz*Math.Cos(st.Heading);
                        double outside=Math.Max(0,Math.Abs(off)-edge);
                        double distance=Math.Sqrt(along*along+outside*outside);
                        if(distance>=gap)continue;
                        gap=distance;station=st.Distance;roadY=st.Y+st.Crossfall*Math.Max(-edge,Math.Min(edge,off));
                        regionId=id;angle=0;
                        for(int e=0;e<r.LocalRoute.Count;e++)
                            if(local>=r.LocalRoute.Start(e)&&local<=r.LocalRoute.Start(e)+r.LocalRoute.Element(e).Length)
                            {angle=r.LocalRoute.Element(e).TurnAngle*180/Math.PI;break;}
                    }
                }
                report.AppendLine(FormattableString.Invariant(
                    $"x={p.x:F2} z={p.z:F2} y={p.y:F3} natural={surface.NaturalHeight(p.x,p.z):F3} rise/run={p.slope:F3} deg={Math.Atan(p.slope)*180/Math.PI:F2} gx={p.gx:F3} gz={p.gz:F3} edgeGapApprox={gap:F2} region={regionId} station={station:F1} roadY={roadY:F3} elementTurnDeg={angle:F1}"));
            }
            Debug.Log(report.ToString(),this);
            ReportHairpinBranches();
            if(experimentalRelief){ReportTransitionContributions();ReportSlopeZones(samples);}
        }
        void ReportSlopeZones(List<(double x,double y,double z,double gx,double gz,double slope)> samples)
        {
            // Cache road samples once; avoid expensive elevation evaluations per vertex.
            var lines=new List<(double x,double z,double sin,double cos,double left,double right)>();
            var ids=new HashSet<long>();
            foreach(var p in samples)
            {
                var range=EndlessSerpentine.RegionRange(p.z,100);
                for(long id=range.first;id<=range.last;id++)ids.Add(id);
            }
            foreach(long id in ids)
            {
                var r=road.GetRegion(id);var layout=Layout(r);
                for(double s=0;s<=EndlessRegion.StationLength;s+=1)
                {
                    var q=r.Sample(s);
                    lines.Add((q.X,q.Z,Math.Sin(q.Heading),Math.Cos(q.Heading),
                        layout==null?4.25:layout.ShoulderEdge(s,-1),
                        layout==null?4.25:layout.ShoulderEdge(s,1)));
                }
            }
            var seen=new HashSet<(double,double)>();
            var count=new int[4];var violations=new int[4];
            var sum=new double[4];var max=new double[4];var excess=new double[4];
            var worst=new (double x,double z,double gap,double limit)[4];
            foreach(var p in samples)
            {
                if(!seen.Add((p.x,p.z)))continue;
                double gap2=100*100;
                foreach(var q in lines)
                {
                    double dx=p.x-q.x,dz=p.z-q.z;
                    if(Math.Abs(dx)>111||Math.Abs(dz)>111)continue;
                    double off=dx*q.cos-dz*q.sin,along=dx*q.sin+dz*q.cos;
                    double outside=Math.Max(0,Math.Abs(off)-(off<0?q.left:q.right));
                    gap2=Math.Min(gap2,along*along+outside*outside);
                }
                double gap=Math.Sqrt(gap2);
                int zone=gap<10?0:gap<40?1:gap<80?2:3;
                double angle=Math.Atan(p.slope)*180/Math.PI;
                double limit=TerrainSlopePolicy.LimitDegrees(gap);
                count[zone]++;sum[zone]+=angle;max[zone]=Math.Max(max[zone],angle);
                if(angle>limit)
                {
                    violations[zone]++;
                    if(angle-limit>excess[zone])
                    {excess[zone]=angle-limit;worst[zone]=(p.x,p.z,gap,limit);}
                }
            }
            var report=new System.Text.StringBuilder("WORLD MOUNTAIN SLOPE ZONES (editor only; unique grid vertices; approximate shoulder distance)\n");
            string[] names={"0-10m","10-40m","40-80m","80m+"};
            for(int i=0;i<4;i++)
            {
                var w=worst[i];
                report.AppendLine(FormattableString.Invariant(
                    $"zone={names[i]} samples={count[i]} violations={violations[i]} percent={(count[i]==0?0:100.0*violations[i]/count[i]):F2} meanDeg={(count[i]==0?0:sum[i]/count[i]):F2} maxDeg={max[i]:F2} maxExcessDeg={excess[i]:F2} worstX={w.x:F2} worstZ={w.z:F2} gap={w.gap:F2} limitDeg={w.limit:F2}"));
            }
            Debug.Log(report.ToString(),this);
        }
        void ReportTransitionContributions()
        {
            var report=new System.Text.StringBuilder("CORRECTED RELIEF TRANSITION CONTRIBUTIONS (editor only)\n");
            foreach(var p in hotspots)
            {
                var c=surface.Inspect(p.x,p.z);
                var a=surface.Inspect(p.x-.25,p.z);var b=surface.Inspect(p.x+.25,p.z);
                var d=surface.Inspect(p.x,p.z-.25);var e=surface.Inspect(p.x,p.z+.25);
                double bgx=(b.background-a.background)/.5,bgz=(e.background-d.background)/.5;
                double blendx=(b.blend-a.blend)/.5,blendz=(e.blend-d.blend)/.5;
                double finalx=(b.height-a.height)/.5,finalz=(e.height-d.height)/.5;
                double bg=Math.Sqrt(bgx*bgx+bgz*bgz),bl=Math.Sqrt(blendx*blendx+blendz*blendz);
                double fin=Math.Sqrt(finalx*finalx+finalz*finalz);
                report.AppendLine(FormattableString.Invariant(
                    $"x={p.x:F2} z={p.z:F2} backgroundY={c.background:F3} blendY={c.blend:F3} supportY={c.support:F3} finalY={c.height:F3} supportWeight={c.coverage:F4} backgroundSlope={bg:F3} blendSlope={bl:F3} finalSlope={fin:F3} blendDeltaGradient=({blendx-bgx:F3},{blendz-bgz:F3}) supportDeltaGradient=({finalx-blendx:F3},{finalz-blendz:F3})"));
            }
            Debug.Log(report.ToString(),this);
        }
        void ReportHairpinBranches()
        {
            var report=new System.Text.StringBuilder("WORLD MOUNTAIN HAIRPIN BRANCHES (editor only)\n");
            var r=road.GetRegion(targetIndex);
            var layout=Layout(r);
            int pairs=0,eligible=0;
            for(int e=1;e<r.LocalRoute.Count-1;e++)
            {
                double angle=Math.Abs(r.LocalRoute.Element(e).TurnAngle)*180/Math.PI;
                if(angle<150)continue;
                double start=r.LocalRoute.Start(e),end=start+r.LocalRoute.Element(e).Length;
                double best=double.PositiveInfinity,bestA=0,bestB=0,bestDy=0;
                int localPairs=0,localEligible=0;
                // Only immediate incoming/outgoing elements of this hairpin.
                for(double a=start-1;a>=r.LocalRoute.Start(e-1)&&a>=start-150;a-=1)
                for(double b=end+1;b<=end+r.LocalRoute.Element(e+1).Length&&b<=end+150;b+=1)
                {
                    var sa=r.Sample(a);var sb=r.Sample(b);
                    double dx=sb.X-sa.X,dz=sb.Z-sa.Z;
                    if(dx*dx+dz*dz>36*36)continue;
                    if(Math.Cos(sa.Heading-sb.Heading)>-.8)continue;
                    double oa=dx*Math.Cos(sa.Heading)-dz*Math.Sin(sa.Heading);
                    double ob=-dx*Math.Cos(sb.Heading)+dz*Math.Sin(sb.Heading);
                    double wa=layout==null?4.25:layout.ShoulderEdge(a,oa<0?-1:1);
                    double wb=layout==null?4.25:layout.ShoulderEdge(b,ob<0?-1:1);
                    var pa=sa.Point(oa<0?-wa:wa);var pb=sb.Point(ob<0?-wb:wb);
                    double ex=pa.x-pb.x,ez=pa.z-pb.z;
                    double gap=Math.Sqrt(ex*ex+ez*ez),dy=pb.y-pa.y;
                    if(gap<best){best=gap;bestA=a;bestB=b;bestDy=dy;}
                    if(gap<=15){localPairs++;if(gap>0&&TerrainSlopePolicy.AllowsWall(true,Math.Min(180,angle),gap,dy))localEligible++;}
                }
                pairs+=localPairs;eligible+=localEligible;
                report.AppendLine(FormattableString.Invariant($"region={r.Index} hairpinElement={e} turnDeg={angle:F2} minSampledEdgeGap={best:F3} localA={bestA:F1} localB={bestB:F1} edgeHeightDelta={bestDy:F3} closePairs={localPairs} policyCandidatePairs={localEligible}"));
            }
            report.AppendLine($"Total close sampled pairs={pairs}; preliminary wall candidates={eligible}. No wall authorization or geometry change.");
            Debug.Log(report.ToString(),this);
        }
        void OnDrawGizmos()
        {
            foreach(var p in hotspots)
            {
                Gizmos.color=p.slope>1?Color.red:Color.yellow;
                var pos=ScenePoint(p.x,p.y+.5,p.z);
                Gizmos.DrawWireSphere(pos,1.2f);
                Gizmos.DrawLine(pos,pos+Vector3.up*4);
            }
        }
#endif
        void OnDestroy()
        {
            foreach(var mesh in meshes)if(mesh!=null)Destroy(mesh);
            if(soil!=null)Destroy(soil);if(shoulder!=null)Destroy(shoulder);
        }
    }
}
