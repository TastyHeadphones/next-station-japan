#if UNITY_EDITOR
// For an isolated copy of the project only. Invoke in the Shiosai assembly
// so this editor audit uses the same clothing, props and seats as the player.
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;

namespace Shiosai
{
    public static class SeatClearance
    {
        // A separating interval along the carriage proves two meshes are
        // disjoint, even when a post projects across a sleeve in the image.
        static (float lo,float hi) Extents(Commuter person)
        {
            float lo=float.PositiveInfinity,hi=float.NegativeInfinity;
            foreach(var filter in person.Body.GetComponentsInChildren<MeshFilter>())
            {
                var mesh=filter.sharedMesh;
                if(!mesh || filter.name=="Contact" || !filter.GetComponent<MeshRenderer>().enabled)continue;
                using var data=UnityEditor.MeshUtility.AcquireReadOnlyMeshData(mesh);
                using var vertices=new NativeArray<Vector3>(mesh.vertexCount,Allocator.Temp);
                data[0].GetVertices(vertices);
                var local=filter.transform.localToWorldMatrix;
                foreach(var vertex in vertices)
                {
                    float z=local.MultiplyPoint3x4(vertex).z;
                    lo=Mathf.Min(lo,z);
                    hi=Mathf.Max(hi,z);
                }
            }
            if(!(lo<hi))throw new System.Exception("No visible passenger geometry");
            return (lo,hi);
        }

        public static void Measure()
        {
            var shell=System.IO.File.ReadAllText(System.IO.Path.Combine(Application.dataPath,"Scripts/Tokyo/ShowaTrain.cs"));
            foreach(var fragment in new[]{"line.Door(a-1)+.7f","line.Door(a)-.7f","span*.5f-.103f",
                "Post(1.994f),.022f","Post(.774f),new(s*1.345f,.774f,b),.023f"})
                if(!shell.Contains(fragment))throw new System.Exception("Review rail dimensions in ShowaTrain before measuring");
            var network=new TokyoNetwork(false);
            var root=new GameObject("Seat check");
            Geometry.Tailor=new PassengerTailor();
            var person=new Commuter(root.transform,0,0);
            person.InSaloon(true);
            bool clear=true;
            foreach(string code in new[]{"M","T","C","I"})
            {
                var line=network.Line(code);
                float post=float.PositiveInfinity,pair=float.PositiveInfinity;
                int seats=0;
                for(int car=0;car<line.Cars;car++)
                {
                    int count=TokyoPassengers.Count(line,car);
                    var places=new List<(float x,float lo,float hi)>();
                    for(int i=0;i<count;i++)
                    {
                        var seat=TokyoPassengers.Seat(line,car,i);
                        TokyoPassengers.Prepare(person,line,car,i,count);
                        float lo=float.PositiveInfinity,hi=float.NegativeInfinity;
                        for(int t=0;t<8;t++)
                        {
                            person.PoseAt(seat,seat.x>0?-90:90,true,false,t*1.75,i,0);
                            var sample=Extents(person);
                            lo=Mathf.Min(lo,sample.lo);
                            hi=Mathf.Max(hi,sample.hi);
                        }
                        int bay=0;
                        while(bay<line.Doors && line.Centre(car)+line.Door(bay)<seat.z)bay++;
                        if(bay==0 || bay==line.Doors)throw new System.Exception("Unexpected end seat");
                        // ShowaTrain.Shell and Bay. Start 70 cm from door centre,
                        // move in 103 mm, then include the 23 mm horizontal rail.
                        float trim=.700f+.103f+.023f;
                        float start=line.Centre(car)+line.Door(bay-1)+trim;
                        float end=line.Centre(car)+line.Door(bay)-trim;
                        post=Mathf.Min(post,Mathf.Min(lo-start,end-hi));
                        foreach(var other in places)
                            if(other.x*seat.x>0)pair=Mathf.Min(pair,Mathf.Max(other.lo-hi,lo-other.hi));
                        places.Add((seat.x,lo,hi));
                        seats++;
                    }
                }
                Debug.Log($"[Clearance] {code} seats={seats} post={post:F4} m sameSide={pair:F4} m");
                clear &= post>0 && pair>0 && !float.IsInfinity(pair) && seats==line.Cars*3;
            }
            Object.DestroyImmediate(root);
            if(!clear)throw new System.Exception("Inspect rail or seat separation in 3D");
            Debug.Log("[Clearance] PASS "+Application.version);
        }
    }
}
#endif
