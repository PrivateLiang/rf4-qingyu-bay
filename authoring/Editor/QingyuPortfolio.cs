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
    static Light KeyLight(){
        var sun=G("PreviewLight").AddComponent<Light>();
        sun.type=LightType.Directional;sun.intensity=1.21f;
        sun.transform.rotation=Quaternion.Euler(37,-136,0);
        sun.color=new Color(1,.937f,.842f);
        sun.shadows=LightShadows.Soft;
        sun.shadowNormalBias=.24f;sun.shadowBias=.038f;
        RenderSettings.sun=sun;
        RenderSettings.fog=false;
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=new Color(.662f,.712f,.788f);
        RenderSettings.ambientGroundColor=new Color(.367f,.365f,.349f);
        RenderSettings.ambientEquatorColor=new Color(.517f,.532f,.51f);
        QualitySettings.shadows=ShadowQuality.All;
        QualitySettings.shadowDistance=160;
        QualitySettings.shadowResolution=ShadowResolution.VeryHigh;
        return sun;
    }

    // This is a contact sheet rig. It is created only after the last scene
    // save. At runtime the game supplies the sky, waves, time and weather.
    static void Portfolio() {
        var sun=KeyLight();
        RenderSettings.skybox=new Material(Shader.Find("Hidden/Qingyu/HarbourSky"));
        RenderSettings.skybox.SetFloat("_Exposure",1.01f);
        RenderSettings.fogColor=new Color(.728f,.79f,.822f);
        RenderSettings.fogMode=FogMode.ExponentialSquared;
        RenderSettings.fog=true;
        RenderSettings.fogDensity=.00246f;
        var root=GameObject.Find("Qingyu").transform;
        var sea=GameObject.CreatePrimitive(PrimitiveType.Plane);
        sea.transform.position=root.position;
        sea.transform.localScale=V(240,1,240);
        seaProof=sea.GetComponent<Renderer>();
        seaProof.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        seaProof.sharedMaterial=new Material(Shader.Find("Hidden/Qingyu/PrintSea"));
        QualitySettings.shadowDistance=96;
        foreach(var vehicle in chart.waterRuntime.transport.vehicles)root.Find(vehicle.node).gameObject.SetActive(true);
        void Frame(string name,Vector3 a,Vector3 b,float fov=53,int w=1120) =>
            Snap(name,a+root.position,b+root.position,fov,w,w*9/16);
        Frame("Qingyu",V(28,9.87f,28),V(-5,3.1f,-3.8f),38,1920);
        if(ShaderUtil.ShaderHasError(seaProof.sharedMaterial.shader)||ShaderUtil.ShaderHasError(RenderSettings.skybox.shader))throw new Exception("Invalid sea proof");
        Frame("Landing",V(0,2.17f,7.3f),V(-2.67f,2.54f,-5),63);
        Frame("Market",V(-1,2.128f,1.42f),V(6.75f,1.67f,-3.59f),59);
        Frame("Scale",V(6.173f,2.028f,-1.678f),V(6.7f,1.861f,-3.78f),52);
        Frame("Counter",V(-6.45f,1.973f,-1.467f),V(-6.746f,1.96f,-3.66f),57);
        Frame("LaunchBay",V(8.775f,2.157f,4.331f),V(11.312f,.48f,7.2f),58);
        foreach(var shop in chart.pointsOfInterest.Where(p=>p.kind=="shop"||p.kind=="workshop")){
            var spot=root.Find(shop.id).localPosition;
            Frame(shop.id,spot+V(.34f,1.414f,1.664f),spot+V(0,1.113f,-.34f),54,1064);
        }
        Frame("Fibre",V(5.32f,2.104f,7.2f),V(5.32f,.51f,6.77f),52,1332);
        Frame("Ways",V(2.01f,2.016f,3.69f),V(2.96f,2.02f,1.57f),54);
        Frame("Pots",V(-18.447f,2.21f,1.052f),V(-21.37f,1.541f,-3.26f),56);
        Frame("Buoy",V(9.62f,2.01f,3.61f),V(8.145f,1.59f,5.15f),52);
        Frame("Seat",V(7.952f,2.34f,-28.91f),V(4.72f,1.47f,-33.463f),48);
        foreach(var v in chart.waterRuntime.transport.vehicles){
            var chassis=root.Find(v.node);
            bool boat=v.kind=="skiff";
            Vector3 Pivot(Vector3 p)=>chassis.TransformPoint(p)-root.position;
            var dial=chassis.Find((boat?"":"Bars/")+"OFCM_Kph60");
            var focus=dial.position-root.position;
            Frame(boat?"Helm":"Dash",Pivot(chassis.Find("Seat").localPosition+Vector3.up*1.59f),focus,57,1424);
            Frame(boat?"MarineDial":"Dial",focus-dial.forward*.346f,focus,34,1184);
            if(boat)Frame("Stern",Pivot(V(-1.7f,1.32f,-3.82f)),Pivot(V(0,.529f,-1.786f)),51);
        }
        Frame("Pine",V(-228,2.1f,90.85f),V(-151,4,158),56);
        Frame("Hill",V(0,32,-95),V(-45,4,-18),39);
        Frame("Gulf",V(40,136,202),V(0,0,-63),62);
        sun.intensity=.53f;
        sun.color=Color.white;
        RenderSettings.fogColor=new Color(.487f,.543f,.601f);
        RenderSettings.fogDensity=.00417f;
        RenderSettings.skybox.SetFloat("_Exposure",.52f);
        foreach(var mat in new[]{paint,shore})mat.SetFloat("_OfcmRain",.85f);
        Frame("Shower",V(-19,3.76f,14),V(-5,1.754f,-5.1f),57);
        sun.intensity=.04f;
        sun.color=new Color(.63f,.7f,1);
        RenderSettings.ambientIntensity=.05f;
        RenderSettings.ambientSkyColor=new Color(.143f,.168f,.239f);
        RenderSettings.ambientEquatorColor=new Color(.071f,.098f,.149f);
        RenderSettings.ambientGroundColor=new Color(.051f,.062f,.071f);
        RenderSettings.fogColor=new Color(.054f,.091f,.126f);
        RenderSettings.skybox.SetFloat("_Exposure",.032f);
        root.Find("OFCM_Lamps").gameObject.SetActive(true);
        paint.SetFloat("_OfcmDaylight",.04f);
        lit.SetFloat("_OfcmDaylight",.04f);
        foreach(var spec in chart.waterRuntime.transport.vehicles){
            var ride=root.Find(spec.node);
            var lamps=ride.Find("OFCM_DriveLamps");
            lamps.gameObject.SetActive(true);
            bool boat=spec.kind=="skiff";
            var seat=ride.Find("Seat").position-root.position;
            var center=seat+Vector3.up*1.59f;
            Frame(boat?"Homeward":"Headlights",center,center+ride.forward*15+Vector3.down*1.9f,70,1312);
            Frame(boat?"ShoreLights":"LampDetail",seat+ride.forward*4.94f+ride.right*2.981f+Vector3.up*1.781f,
                seat+ride.forward*(boat?1.983f:1.066f)+Vector3.up*.589f,37);
            lamps.gameObject.SetActive(false);
        }
        Frame("Lanterns",V(0,2.17f,7.3f),V(-2.67f,2.54f,-5f),63);
        Frame("Watch",V(9,3.45f,16),V(-8,3,-3),49);
        foreach(var mat in new[]{paint,shore})mat.SetFloat("_OfcmRain",0);
        root.Find("OFCM_Lamps").gameObject.SetActive(false);
        paint.SetFloat("_OfcmDaylight",1);
        lit.SetFloat("_OfcmDaylight",1);
    }

    public static void Survey()
    {
        Directory.CreateDirectory("Preview");
        Finishes(Shader.Find("Qingyu/Coast"));
        chart=JsonUtility.FromJson<Chart>(File.ReadAllText("Build/water.json"));
        Harbour();DrawChart();Portfolio();
        var scene=EditorSceneManager.OpenScene(D+Island+".unity");
        Physics.SyncTransforms();
        CheckScene(scene);
        CheckRoutes(scene.GetRootGameObjects().Single().transform.Find("Land").position);
        Debug.Log("QINGYU_SURVEY");
    }
}
