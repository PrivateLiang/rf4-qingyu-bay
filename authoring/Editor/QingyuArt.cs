// Project-local editor generator. No game or third-party art is needed.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using static UnityEngine.Mathf;

public static partial class QingyuArt
{
    const string D="Assets/Qingyu/";
    const string Island="level_qingyu_bay";
    const int honey=0xe5ab58, ash=0x3a5154, pine=0x1e5656, rust=0xba5138, cream=0xffedbb, gold=0xffc052, light=0xff883d;
    static readonly List<string> prefabs=new List<string>();
    static Material paint,lit,shore;
    static GameObject G(string n, Transform t=null, Vector3 pos=default)
    {
        var o=new GameObject(n);
        o.transform.SetParent(t,false); o.transform.localPosition=pos;
        return o;
    }
    static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
    static Color32 C(int rgb,byte gloss=45)=>new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,gloss);
    static readonly HashSet<string> meshIds=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    static T Save<T>(string id,T obj) where T:Object
    {
        var path=D+id+(obj is Material?".mat":obj is AnimationClip?".anim":".asset");
        if(obj is Mesh && !meshIds.Add(path)) throw new InvalidOperationException("Mesh storage key recycled: "+path);
        AssetDatabase.CreateAsset(obj,path); return obj;
    }
    static void Prefab(GameObject o)
    {
        string path=D+o.name+".prefab";
        if(!PrefabUtility.SaveAsPrefabAsset(o,path)) throw new Exception(path);
        prefabs.Add(path); Object.DestroyImmediate(o);
    }
    partial class Surface
    {
        internal readonly List<Vector3> pts=new List<Vector3>();
        internal readonly List<Color32> cols=new List<Color32>();
        internal readonly List<int> idx=new List<int>();
        public void Pt(Vector3 v,Color32 c){pts.Add(v);cols.Add(c);}
        public void Tri(Vector3 a,Vector3 b,Vector3 c,int tone){
            int start=pts.Count;Pt(a,C(tone));Pt(b,C(tone));Pt(c,C(tone));
            Project(start,a,b,c);idx.AddRange(new[]{start,start+1,start+2});
        }
        public void Quad(Vector3 a, Vector3 b, Vector3 c,Vector3 d,int tone){
            int j=pts.Count; foreach(var p in new[]{a,b,c,d})Pt(p,C(tone));
            Project(j,a,b,c);idx.AddRange(new[]{j,j+1,j+2,j,j+2,j+3});
        }
        public void Block(Vector3 center,Vector3 size,int tone,float yaw=0,float roll=0,float pitch=0)
        {
            int start=pts.Count;
            var r=Quaternion.Euler(pitch,yaw,roll);
            Vector3 P(int x,int y,int z)=>center+r*Vector3.Scale(size*.5f,V(x,y,z));
            foreach(int h in new[]{-1,1}) {
                Quad(P(-1,h,-h),P(-1,h,h),P(1,h,h),P(1,h,-h),tone);
                Quad(P(h,-1,-h),P(h,1,-h),P(h,1,h),P(h,-1,h),tone);
                Quad(P(-h,-1,h),P(h,-1,h),P(h,1,h),P(-h,1,h),tone);
            }
            if(finish==Timber) WoodCut(start,center,size,Quaternion.Inverse(r));
        }
        public void Cone(Vector3 basePoint,float y,float a,float b,int tone,int n=12,float wobble=0)
        {
            Vector3 R(int i,float rad,float offset) {
                var angle=i*2*PI/n; rad*=1+wobble*Sin(3*angle+.7f);
                return basePoint+V(Cos(angle)*rad,offset,Sin(angle)*rad);
            }
            for(int i=0;i<n;i++){
                var u=R(i,a,0);var v=R(i+1,a,0);var w=R(i,b,y);var z=R(i+1,b,y);
                if(b>0){Quad(u,w,z,v,tone);Tri(basePoint+Vector3.up*y,z,w,tone);}
                else Tri(u,w,v,tone);
            }
        }
        public Mesh Mesh(string id,bool persist=true)
        {
            var m=new Mesh{name=id};
            if(pts.Count>65535)m.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(pts);m.SetTriangles(idx,0);m.SetColors(cols);
            m.RecalculateNormals();Normals(m);
            if(mapping.Count==pts.Count){m.SetUVs(0,mapping);m.RecalculateTangents();}
            m.RecalculateBounds();return persist?Save(id,m):m;
        }
        public void Put(GameObject o,Material mat,string assetId=null){
            o.AddComponent<MeshFilter>().sharedMesh=Mesh(assetId??o.name);
            o.AddComponent<MeshRenderer>().sharedMaterial=mat;
        }
    }
    [Serializable] class Box {
        public float x,z,sx,sz,depthM,radius;
        public bool Has(float u,float v) => Abs(x-u)<=sx/2 && Abs(z-v)<=sz/2;
        public float Distance(float u,float v) => Sqrt((u-x)*(u-x)+(v-z)*(v-z));
    }
    [Serializable] class Basin {
        public Box[] zones,islands,dryRects;
        public Depot transport;
    }
    [Serializable] class Facade {
        public int colour;
        public string subtitle,facet;
        public bool thatch;
    }
    [Serializable] class Pier {
        public string id,kind,displayName;
        public Facade frontage;
        public float[] position;
    }
    [Serializable] class Chart {
        public Basin waterRuntime;
        public Box[] waterRects;
        public Pier[] pointsOfInterest;
    }
    static Chart chart;
    // All geometry is in metres. Use one sampled field for the collider,
    // visible banks, paper contours, props and the server depth grid.
    static float[,] elevation;
    static float halfSpan;
    static float Ground(float x,float z){
        var b=chart.waterRects[0];
        float u=Clamp(((x-b.x)/halfSpan+1)*128,0,256),v=Clamp(((z-b.z)/halfSpan+1)*128,0,256);
        int i=Min(255,(int)u),j=Min(255,(int)v);
        u-=i;v-=j;
        float a=elevation[j,i],d=elevation[j+1,i+1];
        return u<=v?(1-v)*a+(v-u)*elevation[j+1,i]+u*d:(1-u)*a+(u-v)*elevation[j,i+1]+v*d;
    }
    static int Blend(int a,int b,float t) {
        var c=Color32.Lerp(C(a),C(b),t);return (c.r<<16)|(c.g<<8)|c.b;
    }
    [Serializable] class DepthField {
        public float x, z, step;
        public int width, height;
        public string depthCM;
    }

    static void Bottom(Transform root) {
        var rect=chart.waterRects[0];
        float half=rect.sx/2+16;
        var td=new TerrainData {heightmapResolution=257,size=V(half*2,100,half*2)};
        var heights=new float[257,257];
        for(int i=0;i<=256;i++)for(int j=0;j<=256;j++)
            heights[i,j]=(32+Bed(rect.x+half*(j/128f-1),rect.z+half*(i/128f-1)))/100;
        td.SetHeights(0,0,heights);
        // Export the actual quantized terrain samples, not the three zone means.
        // Row zero is the southern (-Z) edge. Positive depths are below water.
        int n=td.heightmapResolution;
        var saved=td.GetHeights(0,0,n,n);
        using(var memory=new MemoryStream())using(var writer=new BinaryWriter(memory)) {
            for(int z=0;z<n;z++)for(int x=0;x<n;x++)
                writer.Write(checked((short)RoundToInt(100f*(32f-saved[z,x]*td.size.y))));
            var grid=new DepthField{x=rect.x-half,z=rect.z-half,width=n,height=n,
                step=td.size.x/(n-1),depthCM=Convert.ToBase64String(memory.ToArray())};
            File.WriteAllText("Build/bathymetry.json",JsonUtility.ToJson(grid));
        }
        elevation=new float[n,n];halfSpan=half;
        for(int j=0;j<n;j++) for(int i=0;i<n;i++) elevation[j,i]=saved[j,i]*td.size.y-32;
        var floor=Terrain.CreateTerrainGameObject(Save("Basin",td));
        floor.name="Basin";floor.layer=13;
        floor.transform.SetParent(root,false);
        floor.transform.localPosition=V(-half,-32,-half);
        var terrain=floor.GetComponent<Terrain>();
        terrain.drawHeightmap=false;terrain.drawTreesAndFoliage=false;
        terrain.allowAutoConnect=false;
        // The terrain collider and SampleHeight use the authored field. The
        // textured surface is a separate renderer, never a second collider.
        var bed=new Surface();
        for(int j=0;j<n;j++)for(int i=0;i<n;i++){
            float x=half*(i/128f-1),z=half*(j/128f-1),h=elevation[j,i];
            bed.Pt(V(x,h,z),Soil(x,z,h));
            if(i==0||j==0)continue;
            int q=j*n+i;
            bed.idx.AddRange(new[]{q-n-1,q-1,q,q-n-1,q,q-n});
        }
        var floorSkin=G("Foreshore",root);
        var mesh=bed.Mesh("Foreshore");
        mesh.SetUVs(0,bed.pts.Select(p=>new Vector2(p.x,p.z)).ToList());
        // Signed distances to the two roads. Interpolate before taking the
        // absolute value so even a lane narrower than one terrain cell
        // has stable verges, wheel paths and exposed aggregate.
        mesh.SetUVs(1,bed.pts.Select(p=>new Vector2(p.z-Road(p.x),p.z-Climb(p.x))).ToList());
        mesh.RecalculateTangents();EditorUtility.SetDirty(mesh);
        floorSkin.AddComponent<MeshFilter>().sharedMesh=mesh;
        floorSkin.AddComponent<MeshRenderer>().sharedMaterial=shore;
    }
    static void Tackle()
    {
        var f=new Surface();
        f.Cone(V(0,-.082f,0),.062f,.0007f,.0008f,ash,20);
        for(int i=0;i<18;i++) {
            float R(int k)=>.001f+.007f*Pow(Max(0,Sin(k*PI/18)),.69f)*(1.3f-k*.034f);
            f.Cone(V(0,-.020f+.002f*i,0),.002f,R(i),R(i+1),
                i<5?0x125566:i==5||i==7?gold:i<13?0x003545:i<15?cream:light,32);
        }
        for(int i=0;i<8;i++)f.Cone(V(0,.016f+.007f*i,0),.007f,.0014f,.0014f,
            i%2==0?0x272137:0xff5e31,20);
        f.Cone(V(0,.072f,0),.011f,.0014f,.001f,0xc5ff3e,20);
        var o=G("Glow"); f.Put(o,paint); Prefab(o);
        var e=new Surface();e.Cone(V(0,.072f,0),.011f,.00147f,.0011f,0xe6ff62,20);
        o=G("Tip"); e.Put(o,lit); Prefab(o);

        var spoon=new Surface();
        spoon.Cone(V(0,-.021f,0),.051f,.00048f,.00048f,ash);
        for(int i=0;i<10;i++)spoon.Cone(V(0,-.018f+.002f*i,0),.002f,.0027f,.0027f,i%2==0?gold:rust,24);
        Vector3 Blade(float t,float angle) => V(.004f+.006f*Sin(t*PI)*Cos(angle)+.005f*(1-t),-.008f+t*.031f,.0016f*Sin(t*PI)*Sin(angle));
        for(int i=0;i<20;i++)for(int j=0;j<20;j++){
            float t=i*.05f,a=j*PI*.1f;
            spoon.Quad(Blade(t,a), Blade(t+.05f,a), Blade(t+.05f,a+PI*.1f), Blade(t,a+PI*.1f),
                i<3?light:i==6||i==16?pine:j>10?0xd3ecda:gold);
        }
        for(int j=0;j<3;j++){
            var r=Quaternion.Euler(0,120*j,0);
            spoon.Block(r*V(.003f,-.027f,0),V(.007f,.00069f,.0007f),ash,120*j);
            spoon.Block(r*V(.006f,-.023f,0),V(.00065f,.008f,.00068f),ash,120*j,12);
        }
        spoon.Block(V(0,-.024f,0),V(.00065f,.009f,.00065f),ash);
        o=G("Spinner");spoon.Put(o,paint);Prefab(o);
    }
    static void Snap(string file, Vector3 from,Vector3 focus,float fov,int w,int h,bool icon=false)
    {
        var camera=G("Studio").AddComponent<Camera>();
        camera.transform.position=from;camera.transform.LookAt(focus);
        camera.backgroundColor=icon?Color.clear:RenderSettings.fogColor;
        camera.clearFlags=icon?CameraClearFlags.SolidColor:CameraClearFlags.Skybox;camera.fieldOfView=fov;
        camera.nearClipPlane=icon?.003f:.19f;
        camera.farClipPlane=icon?8:1150;
        bool print=!icon&&seaProof;
        int scale=print?2:1;
        var rt=new RenderTexture(w*scale,h*scale,24,RenderTextureFormat.ARGB32) {antiAliasing=print?1:4};
        camera.targetTexture=rt; var prev=RenderTexture.active;
        if(!icon&&seaProof)Seascape(camera);
        else camera.Render();
        var reduced=print?RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGB32):null;
        if(print)Graphics.Blit(rt,reduced);
        RenderTexture.active=print?reduced:rt;
        var image=new Texture2D(w,h,TextureFormat.RGBA32,false);
        image.ReadPixels(new Rect(0,0,w,h),0,0);image.Apply();
        Directory.CreateDirectory("Preview");File.WriteAllBytes("Preview/"+file+".png",image.EncodeToPNG());
        camera.targetTexture=null;RenderTexture.active=prev;rt.Release();Object.DestroyImmediate(rt);
        if(print)RenderTexture.ReleaseTemporary(reduced);
        Object.DestroyImmediate(camera.gameObject);
        if(icon) {
            var pixels=image.GetPixels32();
            if(pixels.Count(c=>c.a>128)<1100)throw new Exception(file+" render is empty");
            if(file.StartsWith("Quay",StringComparison.Ordinal)&&
                pixels.Count(c=>c.a>220&&Math.Max(c.r,Math.Max(c.g,c.b))>=92)<90)
                throw new Exception(file+" has no lit surface");
            if(file.EndsWith("Quarter"))Object.DestroyImmediate(image);
            else {Save(file,image);prefabs.Add(D+file+".asset");}
        } else if (file=="Qingyu") {
            Save("IslandCard",image);
            prefabs.Add(D+"IslandCard.asset");
        } else Object.DestroyImmediate(image);
    }
    // Unity may reimport a material as soon as another asset is created.
    // Serialize the switch on the first write, before any reimport.
    static Material Finish(string name,Shader shader,string property) {
        var material=new Material(shader);
        material.SetFloat(property,1);
        return Save(name,material);
    }
    public static void Build()
    {
        // 25034 uses a linear scene and an sRGB render target. Compiling a
        // gamma bundle here applies the display transform twice in the client.
        if(PlayerSettings.colorSpace!=ColorSpace.Linear)
            PlayerSettings.colorSpace=ColorSpace.Linear;
        if(QualitySettings.activeColorSpace!=ColorSpace.Linear)
            throw new Exception("Reopen the art project in Linear colour space.");
        Debug.Log("QINGYU_COLOUR "+QualitySettings.activeColorSpace);
        meshIds.Clear();prefabs.Clear();Directory.CreateDirectory("Preview");
        var shader=Shader.Find("Qingyu/Coast"); if(!shader||ShaderUtil.ShaderHasError(shader))throw new Exception("Coast");
        Finishes(shader);
        chart=JsonUtility.FromJson<Chart>(File.ReadAllText("Build/water.json"));
        Harbour();DrawChart(); AssetDatabase.SaveAssets();
        Portfolio();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        KeyLight();
        Merchandise(false);
        ProduceFish();
        AssetDatabase.SaveAssets();
        Bundles();
    }
    static void ProduceFish()
    {
        var fill=G("PreviewFill").AddComponent<Light>();
        fill.type=LightType.Directional;fill.color=new Color(.91f,.96f,1);
        fill.transform.rotation=Quaternion.Euler(19,74,0);fill.intensity=.646f;
        var species=JsonUtility.FromJson<School>(File.ReadAllText("Build/fish.json")).fish;
        foreach(var form in species) Fish(form);
        Tackle();
        foreach(var id in new[]{"Glow","Spinner"}.Concat(species.Select(f=>f.id+"_m"))){
            var o=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(D+id+".prefab"));
            bool icon=id=="Glow"||id=="Spinner";
            if(icon)o.transform.rotation=Quaternion.Euler(0,0,-32);
            if(icon)Snap(id+"Icon",V(0,0,id=="Glow"?.22f:.092f),Vector3.zero,43,384,384,true);
            else {
                var form=species.Single(f=>f.id+"_m"==id);
                if(form.flat)o.transform.rotation=Quaternion.Euler(0,0,90);
                var mid=o.GetComponent<SkinnedMeshRenderer>().sharedMesh.bounds.center;
                mid=o.transform.TransformPoint(mid);
                Snap(id+"Icon",mid+V(-1.88f,.021f,0),mid,22,768,428,true);
                Snap(id+"Quarter",mid+V(-1.2f,.32f,.894f),mid,29,889,502,true);
            }
            Object.DestroyImmediate(o);
        }
        foreach(var pigments in inks.Values)Object.DestroyImmediate(pigments.plate);
        inks.Clear();
    }
    public static void FishStudy(){
        Finishes(Shader.Find("Qingyu/Coast"));
        KeyLight();
        ProduceFish();
        Debug.Log("QINGYU_SCHOOLS_OK");
    }
    static void Bundles(){
        Directory.CreateDirectory("Build");
        var mf=BuildPipeline.BuildAssetBundles("Build",new[]{
            new AssetBundleBuild{assetBundleName="qingyu.bundle",assetNames=prefabs.ToArray()},
            new AssetBundleBuild{assetBundleName="bay.bundle",assetNames=new[]{D+Island+".unity"}}
        },BuildAssetBundleOptions.ChunkBasedCompression|BuildAssetBundleOptions.StrictMode,BuildTarget.StandaloneWindows64);
        if(!mf)throw new Exception("bundles");
        foreach(var name in new[]{"qingyu.bundle","bay.bundle"}) {
            if(mf.GetAllDependencies(name).Length!=0)throw new Exception("unexpected dependency");
            var b=AssetBundle.LoadFromFile(Path.GetFullPath("Build/"+name));
            if(!b)throw new Exception(name);
            try {
                if(name=="bay.bundle") {
                    if(!b.GetAllScenePaths().Single().EndsWith(Island+".unity"))throw new Exception("scene");
                } else {
                    foreach(var path in prefabs) {
                        var obj=b.LoadAsset(path);
                        if(!obj)throw new Exception("asset "+path);
                        if(obj is GameObject article && article.name.StartsWith("Quay",StringComparison.Ordinal)){
                            var mesh=article.GetComponent<MeshFilter>()?.sharedMesh;
                            var material=article.GetComponent<Renderer>()?.sharedMaterial;
                            if(!mesh||mesh.vertexCount<12||mesh.bounds.size.sqrMagnitude<=0||
                               !material||!material.shader||!material.shader.isSupported)
                                throw new Exception("incomplete merchandise "+path);
                        }
                        if(obj is GameObject go && go.name.EndsWith("_m")){
                            var anim=go.GetComponent<Animation>();
                            foreach(var id in new[]{"idle","swim","dart","shake","hold"})
                                if(!anim.GetClip(go.name.Substring(0,go.name.Length-2)+"_"+id) || anim.GetClip(go.name.Substring(0,go.name.Length-2)+"_"+id).length<=0)throw new Exception("clip "+id);
                            if(go.GetComponent<SkinnedMeshRenderer>().bones.Length!=6)throw new Exception("skin");
                            var physical=go.GetComponent<CapsuleCollider>();
                            if (!physical || physical.direction!=2 || physical.isTrigger || !go.transform.Find("Joint0/HookUpper"))
                                throw new Exception("missing physical fish rig");
                        }
                    }
                }
            } finally {b.Unload(true);}
        }
        var scene=EditorSceneManager.OpenScene(D+Island+".unity");
        var land=scene.GetRootGameObjects().Single().transform.Find("Land");
        Physics.SyncTransforms();
        CheckScene(scene);
        CheckRoutes(land.position);
        if(!Physics.Raycast(land.position,Vector3.down,out var hit,.4f) || Abs(hit.point.y-.55f)>.01f ||
            Physics.Raycast(land.position+Vector3.up,Vector3.forward,23))throw new Exception("spawn or forward cast");
        Debug.Log("QINGYU_OK assets="+prefabs.Count+" spawn="+land.position+" surface="+hit.point.y);
    }
}
