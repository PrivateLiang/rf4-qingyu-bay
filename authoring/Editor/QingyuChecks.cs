using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;
using static UnityEngine.Mathf;

public static partial class QingyuArt
{
    static void CheckScene(Scene scene) {
        var root=scene.GetRootGameObjects().Single().transform;
        var group=root.Find("OFCM_Lamps");
        var lamps=group.GetComponentsInChildren<Light>(true);
        var allLights=root.GetComponentsInChildren<Light>(true);
        if(allLights.Length!=27 || allLights.Count(p=>p.type==LightType.Spot)!=3||
            allLights.Any(p=>p.gameObject.activeInHierarchy||p.shadows!=LightShadows.None))
            throw new Exception("Unexpected lights on boat or ATV.");
        if(!group||group.gameObject.activeSelf||lamps.Length!=20||
            lamps.Any(p=>p.transform.parent!=group||p.type!=LightType.Point||p.shadows!=LightShadows.None||
                p.transform.childCount!=0||p.range>12||p.intensity>3||p.GetComponents<Component>().Length!=2))
            throw new Exception("Invalid harbour lighting.");
        Debug.Log($"LAMP_OK dormant={lamps.Length} bounds={lamps.Max(l=>l.range)}");
        if(root.GetComponentsInChildren<Camera>(true).Length!=0||
            root.GetComponentsInChildren<Rigidbody>(true).Length!=0||
            root.GetComponentsInChildren<CharacterController>(true).Length!=0)
            throw new Exception("A preview or a controller leaked into the map.");
        var draws=root.GetComponentsInChildren<Renderer>(true);
        if(draws.Any(r=>!r.sharedMaterial||!r.sharedMaterial.shader||
            r.sharedMaterial.shader.name.Contains("Error")||ShaderUtil.ShaderHasError(r.sharedMaterial.shader)))
            throw new Exception("Missing material on the shore.");
        var terrain=root.GetComponentInChildren<TerrainCollider>();
        if(!terrain||root.GetComponentsInChildren<TerrainCollider>(true).Length!=1||!terrain.terrainData)
            throw new Exception("Expected exactly one terrain.");
        foreach(var v in chart.waterRuntime.transport.vehicles){
            var r=root.Find(v.node);
            if(!r||r.gameObject.activeSelf||!r.Find("Seat") || r.GetComponentsInChildren<Collider>(true).Length>0)
                throw new Exception(v.node+" needs a parked visual without collisions.");
            var parts=v.kind=="skiff"?new[]{"Motor"}:new[]{"Wheel0","Wheel1","Wheel2","Wheel3","Bars"};
            if(parts.Any(k=>!r.Find(k)||!r.Find(k).GetComponent<Renderer>()))throw new Exception("Missing parts: "+v.node);
            var needle=r.Find((v.kind=="skiff"?"":"Bars/")+"OFCM_Kph60/Needle");
            if(!needle||!needle.GetComponentInChildren<Renderer>(true)||
                Quaternion.Angle(needle.localRotation,Quaternion.AngleAxis(120,Vector3.forward))>.02f)
                throw new Exception("Invalid speed indicator: "+v.node);
            if(v.kind=="skiff"&&Ground(v.x,v.z)>-1.45f)throw new Exception("Insufficient draft");
            if(v.kind=="atv"&&Abs(Ground(v.x,v.z)-r.position.y+.548f)>.013f)throw new Exception("Parking height");
        }
        var filters=root.GetComponentsInChildren<MeshFilter>(true);
        foreach(var f in filters)if(!f.sharedMesh||f.sharedMesh.vertexCount<3)
            throw new Exception($"Empty mesh after saving {f.transform.parent?.name}/{f.name}");
        int tris=filters.Sum(c=>c.sharedMesh.triangles.Length/3);
        Debug.Log($"SCENE_OK renderers={draws.Length} triangles={tris} colliders={root.GetComponentsInChildren<Collider>(true).Length}");
    }

    static void CheckRoutes(Vector3 spawn)
    {
        var bad=new HashSet<string>();
        int samples=0;
        float grade=0;
        void Route(string id,Func<float,Vector3> coord,float start,float end,float width) {
            Vector3 prev=Vector3.zero;
            for(float i=start;i<=end;i+=.28f) {
                var pos=coord(i);
                var dir=(coord(i+.1f)-pos).normalized;
                var across=Vector3.Cross(Vector3.up,dir);
                Vector3 centre=default;
                foreach(float shift in new[]{0,-width,width}){
                    var origin=pos+across*shift;
                    samples++;
                    if(!Physics.Raycast(origin+Vector3.up*74,Vector3.down,out var hit,92f)){
                        bad.Add("missing "+id+" "+origin);continue;
                    }
                    Vector3 feet=hit.point;
                    if(shift==0)centre=feet;
                    float y=Ground(feet.x,feet.z);
                    if(y<.22f || feet.y>y+.19f || Abs(feet.y-centre.y)>.34f ||
                        Physics.CheckCapsule(feet+Vector3.up*.41f,feet+Vector3.up*1.55f,.241f))
                        bad.Add(id+" obstacle at "+feet+" hit="+hit.transform.parent?.name+"/"+hit.transform.name);
                    if(shift!=0||prev==Vector3.zero)continue;
                    var d=centre-prev;
                    float slope=Abs(d.y)/Max(.1f,V(d.x,0,d.z).magnitude);
                    grade=Max(grade,slope);
                    if(slope>.31f)bad.Add(id+" steep "+centre+" grade="+slope);
                }
                prev=centre;
            }
        }
        Route("shore",x=>Here(x,0,Road(x)),-282,282,.85f);
        Route("pass",x=>Here(x,0,Climb(x)),-178,172,.854f);
        foreach(var pier in new[]{(-228f,72f),(104f,4f),(0f,-23.5f)})
            Route("approach",v=>Here(pier.Item1,0,v),Road(pier.Item1),pier.Item2-.08f,.39f);
        Debug.Log($"ROAD samples={samples} maxSlope={grade:F3} failures={bad.Count}: {string.Join(", ",bad.Take(8))}");
        if(bad.Count>0)throw new Exception("Road failures: "+string.Join(", ",bad.Take(15)));
        var root=SceneManager.GetActiveScene().GetRootGameObjects().Single().transform;
        Ofcm.Authoring.WaterSurvey.Check(root, File.ReadAllText("Build/water.json"), .55f, spawn,
            Here(-228,.55f,72.5f), Here(104,.55f,4.5f));
    }
}
