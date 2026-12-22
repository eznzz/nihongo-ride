using System;
using System.Collections.Generic;
using NihongoRide.Core;
using UnityEngine;

namespace NihongoRide.Runtime
{
    // Tests generated geometry, collider, and one real parked AE86 on a newly
    // generated turnout. Synthetic terrain sampler, NOT the finished mountain landscape.
    public sealed class VariableTurnoutProbe : MonoBehaviour
    {
        [SerializeField] Material asphalt;
        [SerializeField] GameObject prefab;
        readonly List<Mesh> meshes=new List<Mesh>();
        readonly HashSet<Collider> roads=new HashSet<Collider>();
        SerpentineRoute route;
        TurnoutLayout layout;
        TurnoutProfile pocket;
        VehicleChassis chassis;
        GameObject car;
        Vector3 spawn;
        float maxGap,maxNormal,maxUV,maxEdgeError,maxRayError,minArea=float.PositiveInfinity;
        float elapsed,hold,minMargin,drift;
        int rays;
        bool done;
        public void SetTargets(Material material,GameObject vehicle){asphalt=material;prefab=vehicle;}

        void Start()
        {
            try
            {
                if(asphalt==null||prefab==null)throw new InvalidOperationException("Technical asphalt and AE86 physics prefab required.");
                route=new SerpentineRoute(new[]{
                    SerpentineElement.Straight(80),SerpentineElement.Turn(65,Math.PI/4,12),
                    SerpentineElement.Straight(260),SerpentineElement.Turn(70,-Math.PI/2,16),
                    SerpentineElement.Straight(280),SerpentineElement.Turn(65,Math.PI/4,12),
                    SerpentineElement.Straight(320)});
                // Small naturally varying cut/fill request on the mathematical plane;
                // production will query the same shared terrain sampler used by tiles.
                layout=TurnoutLayout.Generate(route,2026,(x,z)=>.62*Math.Sin(x/50)+.3*Math.Cos(z/80));
                if(layout.Count<4)throw new InvalidOperationException("Too few generated turnouts.");
                BuildAndCheck();
                Spawn();
            }
            catch(Exception e){Finish(false,e.ToString());}
        }
        static Vector3 Point(MountainRoadStation s,double offset)
        { var p=s.Point(offset);return new Vector3((float)p.x,(float)p.y,(float)p.z); }

        void BuildAndCheck()
        {
            using(var stream=new SerpentineRoadStream(route,transform,asphalt,layout))
            {
                Mesh previous=null;
                for(int chunk=0;chunk<stream.ChunkCount;chunk++)
                {
                    var mesh=stream.BuildMesh(chunk);meshes.Add(mesh);
                    var go=new GameObject(mesh.name);go.transform.SetParent(transform,false);
                    go.AddComponent<MeshFilter>().sharedMesh=mesh;
                    go.AddComponent<MeshRenderer>().sharedMaterial=asphalt;
                    var col=go.AddComponent<MeshCollider>();col.sharedMesh=mesh;roads.Add(col);
                    var v=mesh.vertices;var uv=mesh.uv;var n=mesh.normals;var tri=mesh.triangles;
                    var b=stream.Bounds(chunk);
                    for(int i=0;i<v.Length;i++)
                        if(b.DistanceSquared(v[i].x,v[i].z)>1e-8)throw new InvalidOperationException("Spatial bounds missed turnout vertex.");
                    for(int r=0;r<=40;r++)
                    {
                        double s=uv[r*5+2].y;
                        var p=route.Sample(Math.Min(route.Length,s));
                        int i=r*5;
                        maxEdgeError=Mathf.Max(maxEdgeError,Vector3.Distance(v[i],Point(p,-layout.ShoulderEdge(s,-1))));
                        maxEdgeError=Mathf.Max(maxEdgeError,Vector3.Distance(v[i+1],Point(p,-layout.PavedEdge(s,-1))));
                        maxEdgeError=Mathf.Max(maxEdgeError,Vector3.Distance(v[i+3],Point(p,layout.PavedEdge(s,1))));
                        maxEdgeError=Mathf.Max(maxEdgeError,Vector3.Distance(v[i+4],Point(p,layout.ShoulderEdge(s,1))));
                    }
                    for(int i=0;i<tri.Length;i+=3)
                        minArea=Mathf.Min(minArea,Vector3.Cross(v[tri[i+1]]-v[tri[i]],v[tri[i+2]]-v[tri[i]]).y*.5f);
                    if(previous!=null)
                    {
                        var pv=previous.vertices;var pu=previous.uv;var pn=previous.normals;
                        for(int c=0;c<5;c++)
                        {
                            int i=pv.Length-5+c;
                            maxGap=Mathf.Max(maxGap,Vector3.Distance(pv[i],v[c]));
                            maxNormal=Mathf.Max(maxNormal,Vector3.Angle(pn[i],n[c]));
                            maxUV=Mathf.Max(maxUV,Vector2.Distance(pu[i],uv[c]));
                        }
                    }
                    previous=mesh;
                }
            }
            if(!(minArea>.001f&&maxGap<.001f&&maxNormal<.1f&&maxUV<.001f&&maxEdgeError<.003f))
                throw new InvalidOperationException("Mesh bounds/seam/winding/edge gates failed.");
            Physics.SyncTransforms();
            for(int i=0;i<layout.Count;i++)
            {
                var p=layout[i]; 
                for(int j=0;j<=12;j++)
                {
                    double s=p.Start+(p.End-p.Start)*j/12;
                    var st=route.Sample(s);
                    Ray(st,p.Side*(MountainRoad.LaneWidth-.4));
                    Ray(st,p.Side*(layout.PavedEdge(s,p.Side)-.15));
                    Ray(st,p.Side*(layout.ShoulderEdge(s,p.Side)-.15));
                    Ray(st,-p.Side*3);
                }
            }
            if(maxRayError>.03f)throw new InvalidOperationException("Road collider height error.");
        }
        void Ray(MountainRoadStation st,double o)
        {
            var p=transform.TransformPoint(Point(st,o));
            if(!Physics.Raycast(p+Vector3.up*5,Vector3.down,out var hit,10)||!roads.Contains(hit.collider))
                throw new InvalidOperationException("Missing turnout collider at "+st.Distance);
            rays++;maxRayError=Mathf.Max(maxRayError,Mathf.Abs(hit.point.y-p.y));
        }
        void Spawn()
        {
            pocket=layout[1];
            for(int i=2;i<layout.Count;i++)if(layout[i].Width<pocket.Width)pocket=layout[i];
            var st=route.Sample(pocket.ParkStation);
            spawn=transform.TransformPoint(Point(st,pocket.ParkOffset)+Vector3.up*.08f);
            Quaternion rot=transform.rotation*Quaternion.Euler(0,(float)(st.Heading*Mathf.Rad2Deg)+(pocket.Side==1?180:0),0);
            car=Instantiate(prefab,spawn,rot,transform);car.name="AE86 in generated turnout";
            chassis=car.GetComponent<VehicleChassis>();
            if(chassis==null||chassis.WheelCount!=4||chassis.Body==null)throw new InvalidOperationException("Invalid physics vehicle.");
            var drive=car.GetComponent<AE86DriveController>();
            if(drive!=null){drive.KeyboardInput=false;drive.enabled=false;}
            chassis.Park();Physics.SyncTransforms();
            var view=Camera.main;
            if(view!=null)
            {
                view.transform.position=spawn+rot*new Vector3(-7,4,-9);
                view.transform.LookAt(spawn+rot*Vector3.forward*3);
            }
        }
        void FixedUpdate()
        {
            if(done||chassis==null)return;
            elapsed+=Time.fixedDeltaTime;
            if(elapsed<1.5f)return;
            var st=route.Sample(pocket.ParkStation);
            var centre=Point(st,0);
            var across=new Vector3((float)Math.Cos(st.Heading),0,-(float)Math.Sin(st.Heading));
            var forward=new Vector3((float)Math.Sin(st.Heading),0,(float)Math.Cos(st.Heading));
            float low=float.PositiveInfinity,high=float.NegativeInfinity,lengthExtent=0;
            foreach(var r in car.GetComponentsInChildren<Renderer>(true))
            {
                if(!r.enabled||!r.gameObject.activeInHierarchy)continue;
                var b=r.localBounds;
                for(int i=0;i<8;i++)
                {
                    var p=b.center+Vector3.Scale(b.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1));
                    var q=transform.InverseTransformPoint(r.transform.TransformPoint(p))-centre;
                    float o=Vector3.Dot(q,across)*pocket.Side;
                    low=Mathf.Min(low,o);high=Mathf.Max(high,o);
                    lengthExtent=Mathf.Max(lengthExtent,Mathf.Abs(Vector3.Dot(q,forward)));
                }
            }
            minMargin=Mathf.Min(low-(float)MountainRoad.LaneWidth,(float)(MountainRoad.LaneWidth+pocket.Width)-high);
            int contacts=0;bool wheelBounds=true;
            for(int i=0;i<4;i++)
            {
                var wheel=chassis.GetWheelCollider(i);
                if(wheel.GetGroundHit(out var hit)&&roads.Contains(hit.collider))
                {
                    contacts++;
                    float o=Vector3.Dot(transform.InverseTransformPoint(hit.point)-centre,across)*pocket.Side;
                    wheelBounds&=o>MountainRoad.LaneWidth&&o<MountainRoad.LaneWidth+pocket.Width;
                }
                wheelBounds&=wheel.brakeTorque>0&&Mathf.Abs(wheel.motorTorque)<.01f;
            }
            var rb=chassis.Body;var d=rb.position-spawn;d.y=0;drift=d.magnitude;
            bool stable=contacts==4&&wheelBounds&&chassis.Parked&&minMargin>.25f&&!float.IsInfinity(minMargin)&&
                pocket.FullLength*.5-lengthExtent>1&&rb.linearVelocity.magnitude<.05f&&
                rb.angularVelocity.magnitude<.06f&&drift<.1f;
            hold=stable?hold+Time.fixedDeltaTime:0;
            if(hold>=1||elapsed>=8)
                Finish(hold>=1,$"Grounded wheels: {contacts}/4; parked: {chassis.Parked}; wheel bounds: {wheelBounds}; lateral margin m: {minMargin:F4}; drift m: {drift:F4}; hold s: {hold:F2}");
        }
        void Finish(bool pass,string reason)
        {
            if(done)return;done=true;
            string profiles="";
            if(layout!=null)for(int i=0;i<layout.Count;i++)
            {
                var p=layout[i];
                profiles+=$"\nPocket {i}: station {p.Start:F1}, side {p.Side}, width {p.Width:F2}, plateau {p.FullLength:F1}, tapers {p.Entry:F1}/{p.Exit:F1}";
            }
            string report=$"Turnouts: {layout?.Count}; selected width m: {pocket.Width:F2}; rays: {rays}; max collider height error m: {maxRayError:F6}\n"+
                $"Max seam gap m: {maxGap:F6}; normal angle deg: {maxNormal:F5}; UV gap: {maxUV:F6}; edge error m: {maxEdgeError:F6}; min projected triangle area m²: {minArea:F5}"+
                profiles+"\n"+reason;
            if(pass)Debug.Log("VARIABLE TURNOUT TEST PASSED\n"+report,this);
            else Debug.LogError("VARIABLE TURNOUT TEST FAILED\n"+report,this);
        }
        void OnDestroy(){foreach(var mesh in meshes)if(mesh!=null)Destroy(mesh);}
    }
}
