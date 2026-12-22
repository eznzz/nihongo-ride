using System;
using System.Collections.Generic;
using UnityEngine;
using NihongoRide.Core;

namespace NihongoRide.Runtime
{
    // Geometry + real parked AE86. No drive input, weather or final menu in this diagnostic.
    public sealed class MountainTurnoutProbe : MonoBehaviour
    {
        [SerializeField] Material asphalt;
        [SerializeField] GameObject prefab;
        readonly List<Mesh> meshes=new List<Mesh>();
        readonly List<GameObject> objects=new List<GameObject>();
        Material shoulder,soil;
        VehicleChassis chassis;
        GameObject car;
        Collider roadCollider, terrainCollider;
        Vector3 spawn;
        float elapsed,hold,minArea=float.PositiveInfinity,maxGap,maxAngle,maxUv,maxRayError;
        int rays;
        bool done;
        public void SetTargets(Material material,GameObject vehicle)
        { asphalt=material; prefab=vehicle; }

        void Start()
        {
            try { BuildAndCheckGeometry(); SpawnVehicle(); }
            catch(Exception ex) { Finish(false,ex.ToString()); }
        }
        Material ColorMaterial(string name,Color color)
        {
            var m=new Material(asphalt){name=name};
            m.SetColor("_BaseColor",color); m.SetFloat("_Smoothness",.1f); return m;
        }
        Collider AddSurface(Mesh mesh,Material[] materials)
        {
            meshes.Add(mesh);
            var go=new GameObject(mesh.name); objects.Add(go);
            go.transform.SetParent(transform,false);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials=materials;
            var col=go.AddComponent<MeshCollider>(); col.sharedMesh=mesh;
            var v=mesh.vertices; var indices=mesh.triangles;
            for(int i=0;i<indices.Length;i+=3)
            {
                var cross=Vector3.Cross(v[indices[i+1]]-v[indices[i]],v[indices[i+2]]-v[indices[i]]);
                minArea=Mathf.Min(minArea,cross.y*.5f);
            }
            return col;
        }
        void Compare(Vector3 a,Vector3 b,Vector3 na,Vector3 nb,Vector2 ua,Vector2 ub)
        {
            maxGap=Mathf.Max(maxGap,Vector3.Distance(a,b));
            maxAngle=Mathf.Max(maxAngle,Vector3.Angle(na,nb));
            maxUv=Mathf.Max(maxUv,Vector2.Distance(ua,ub));
        }
        void Seam(Mesh a,Mesh b,int columns)
        {
            var v=a.vertices; var w=b.vertices; var n=a.normals; var m=b.normals; var u=a.uv; var q=b.uv;
            for(int c=0;c<columns;c++)
            { int last=v.Length-columns+c; Compare(v[last],w[c],n[last],m[c],u[last],q[c]); }
        }
        void BuildAndCheckGeometry()
        {
            if(asphalt==null||prefab==null) throw new InvalidOperationException("Technical asphalt or AE86 physics prefab missing.");
            const int seed=MountainRoad.SeedDefault, rows=MountainRoad.RowsPerChunk, tc=MountainTerrainMesh.ColumnsPerRow;
            var road=new MountainRoad(seed);
            shoulder=ColorMaterial("Diagnostic shoulder",new Color(.39f,.32f,.23f));
            soil=ColorMaterial("Diagnostic terrain",new Color(.24f,.32f,.21f));
            Mesh prevRoad=null,prevTerrain=null;
            // Only first two chunks are needed for the turnout and the unchanged join.
            for(int chunk=0;chunk<2;chunk++)
            {
                var rm=MountainRoadMesh.Build(road,chunk,true);
                var tm=MountainTerrainMesh.Build(road,chunk,seed,true);
                var rc=AddSurface(rm,new[]{asphalt,shoulder}); var sc=AddSurface(tm,new[]{soil});
                if(chunk==0) { roadCollider=rc; terrainCollider=sc; }
                var rv=rm.vertices; var rn=rm.normals; var ru=rm.uv;
                var tv=tm.vertices; var tn=tm.normals; var tu=tm.uv;
                for(int r=0;r<=rows;r++)
                {
                    int left=r*tc+MountainTerrain.Columns-1, right=left+1;
                    int rl=r*MountainRoadMesh.Columns, rr=rl+MountainRoadMesh.Columns-1;
                    Compare(rv[rl],tv[left],rn[rl],tn[left],ru[rl],tu[left]);
                    Compare(rv[rr],tv[right],rn[rr],tn[right],ru[rr],tu[right]);
                    double s=road[chunk*rows+r].Distance;
                    var paved=MountainRoadMesh.Point(road,chunk*rows+r,-MountainTurnout.PavedEdge(s));
                    if(Vector3.Distance(rv[rl+1],paved)>.001f)
                        throw new InvalidOperationException("Incorrect paved edge at station "+s);
                }
                if(prevRoad!=null){ Seam(prevRoad,rm,MountainRoadMesh.Columns); Seam(prevTerrain,tm,tc); }
                prevRoad=rm; prevTerrain=tm;
            }
            Physics.SyncTransforms();
            for(int r=1;r<rows;r++)
            {
                double s=road[r].Distance, edge=MountainTurnout.ShoulderEdge(s), extra=MountainTurnout.ExtraWidth(s);
                Ray(MountainRoadMesh.Point(road,r,-MountainRoad.LaneWidth*.5),-1);
                Ray(MountainRoadMesh.Point(road,r,-edge+.5),-1);
                var join=MountainTerrainMesh.Point(road,r,-1,0,seed,true);
                Ray(join,0);
                Ray(Vector3.Lerp(join,MountainTerrainMesh.Point(road,r,-1,.75,seed,true),.2f),1);
                if(extra>.05) Ray(MountainRoadMesh.Point(road,r,-MountainRoad.LaneWidth-extra*.5),-1);
            }
            if(rays!=187||maxGap>.001f||maxAngle>.1f||maxUv>.001f||maxRayError>.03f||minArea<=.001f)
                throw new InvalidOperationException("Turnout geometry gates failed.");
        }
        void Ray(Vector3 local,int expected)
        {
            var point=transform.TransformPoint(local);
            if(!Physics.Raycast(point+Vector3.up*10,Vector3.down,out var hit,20))
                throw new InvalidOperationException("Missing turnout collider at "+point);
            bool road=hit.collider==roadCollider, terrain=hit.collider==terrainCollider;
            if((expected==-1&&!road)||(expected==1&&!terrain)||(expected==0&&!road&&!terrain))
                throw new InvalidOperationException("Incorrect collider at "+point+": "+hit.collider.name);
            maxRayError=Mathf.Max(maxRayError,Mathf.Abs(hit.point.y-point.y)); rays++;
        }
        void SpawnVehicle()
        {
            var road=new MountainRoad();
            var st=road[(int)(MountainTurnout.ParkDistance/MountainRoad.SampleMetres)];
            var point=st.Point(MountainTurnout.ParkOffset);
            spawn=transform.TransformPoint(new Vector3((float)point.x,(float)point.y+.08f,(float)point.z));
            car=Instantiate(prefab,spawn,transform.rotation*Quaternion.Euler(0,(float)(st.Heading*Mathf.Rad2Deg),0),transform);
            car.name="AE86 parked in turnout";
            chassis=car.GetComponent<VehicleChassis>();
            if(chassis==null||chassis.Body==null||!chassis.isActiveAndEnabled||chassis.WheelCount!=4||chassis.Body.isKinematic)
                throw new InvalidOperationException("Invalid AE86 chassis.");
            var drive=car.GetComponent<AE86DriveController>();
            if(drive!=null) { drive.KeyboardInput=false; drive.enabled=false; }
            chassis.Park(); Physics.SyncTransforms();
        }
        void FixedUpdate()
        {
            if(done||chassis==null) return;
            elapsed+=Time.fixedDeltaTime;
            if(elapsed<1.5f)return;
            var rb=chassis.Body;
            int contacts=0; bool wheelBounds=true;
            float groundError=0;
            for(int i=0;i<4;i++)
            {
                var wheel=chassis.GetWheelCollider(i);
                if(wheel.GetGroundHit(out var hit))
                {
                    var q=transform.InverseTransformPoint(hit.point);
                    if(hit.collider==roadCollider) contacts++;
                    wheelBounds&=q.x<-(float)MountainRoad.LaneWidth && q.x>-(float)MountainTurnout.PavedEdge(q.z);
                    groundError=Mathf.Max(groundError,Mathf.Abs(q.y));
                }
                wheelBounds&=Mathf.Abs(wheel.motorTorque)<.01f&&wheel.brakeTorque>0;
            }
            var drift=rb.position-spawn; drift.y=0;
            float speed=rb.linearVelocity.magnitude, angular=rb.angularVelocity.magnitude;
            float tilt=Vector3.Angle(rb.rotation*Vector3.up,transform.up);
            var renderers=car.GetComponentsInChildren<Renderer>(true);
            Bounds bounds=default; bool hasBounds=false;
            foreach(var renderer in renderers)
                if(renderer.enabled&&renderer.gameObject.activeInHierarchy)
                { if(!hasBounds){bounds=renderer.bounds;hasBounds=true;}else bounds.Encapsulate(renderer.bounds); }
            // Diagnostic root is identity; parking rectangle is in the level, straight approach.
            float laneMargin=hasBounds?-(float)MountainRoad.LaneWidth-bounds.max.x:-1;
            float outerMargin=hasBounds?bounds.min.x+(float)MountainTurnout.PavedEdge(MountainTurnout.ParkDistance):-1;
            float lengthMargin=hasBounds?Mathf.Min(bounds.min.z-(float)MountainTurnout.FullStart,(float)MountainTurnout.FullEnd-bounds.max.z):-1;
            float clearance=float.PositiveInfinity;
            foreach(var box in car.GetComponentsInChildren<BoxCollider>(true))
                if(box.enabled&&box.gameObject.activeInHierarchy) clearance=Mathf.Min(clearance,box.bounds.min.y);
            bool stable=contacts==4&&wheelBounds&&chassis.Parked&&groundError<.01f&&speed<.05f&&angular<.06f
                &&drift.magnitude<.10f&&tilt<2&&clearance>.05f&&!float.IsInfinity(clearance)
                &&laneMargin>.35f&&outerMargin>.35f&&lengthMargin>5;
            hold=stable?hold+Time.fixedDeltaTime:0;
            if(hold>=1||elapsed>=8)
            {
                string report=$"Grounded wheels on turnout: {contacts}/4; parked: {chassis.Parked}; wheel bounds: {wheelBounds}\n"+
                    $"Visual lane margin m: {laneMargin:F4}; outer paved margin m: {outerMargin:F4}; longitudinal margin m: {lengthMargin:F4}\n"+
                    $"Body clearance m: {clearance:F4}; ground error m: {groundError:F6}\n"+
                    $"Speed m/s: {speed:F4}; angular rad/s: {angular:F4}; drift m: {drift.magnitude:F4}; tilt deg: {tilt:F4}; stable hold s: {hold:F2}";
                Finish(hold>=1,report);
            }
        }
        void Finish(bool pass,string reason)
        {
            if(done)return; done=true;
            string report=$"Paved pocket width m: {MountainTurnout.ExtraPavedWidth:F2}; full-width length m: {MountainTurnout.FullEnd-MountainTurnout.FullStart:F0}\n"+
                $"Max road/terrain and chunk gap m: {maxGap:F6}; normal angle deg: {maxAngle:F5}; UV gap: {maxUv:F6}\n"+
                $"Min projected triangle area m²: {minArea:F5}; collider rays: {rays}; max height error m: {maxRayError:F6}\n"+reason;
            if(pass) Debug.Log("MOUNTAIN TURNOUT TEST PASSED\n"+report,this);
            else Debug.LogError("MOUNTAIN TURNOUT TEST FAILED\n"+report,this);
        }
        void OnDestroy()
        {
            if(car!=null)Destroy(car);
            foreach(var go in objects) if(go!=null)Destroy(go);
            foreach(var mesh in meshes) if(mesh!=null)Destroy(mesh);
            if(shoulder!=null)Destroy(shoulder); if(soil!=null)Destroy(soil);
        }
    }
}
