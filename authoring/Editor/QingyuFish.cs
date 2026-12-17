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
    [Serializable] class School { public Form[] fish; }
    [Serializable] class Form {
        public string id,plate;
        public bool flat,right;
        public int tile;
        public float girth,swimSpeed;
    }
    // Keep the full texture and UV space. Separate specimens by connectivity,
    // not a fixed halfway cut: a rockfish spine can cross a nominal row.
    sealed class Trace {
        public int id,x0,x1,y0,y1,area;
    }
    sealed class Pair {
        public int w,h;
        public int[] mask;
        public Trace[] fish;

        public Pair(Texture2D source) {
            w=source.width;h=source.height;
            var pixels=source.GetPixels32();
            mask=new int[pixels.Length];
            var queue=new int[pixels.Length];
            int id=0;
            var spans=new List<Trace>();
            for(int k=0;k<pixels.Length;k++) {
                if(mask[k]!=0||pixels[k].a<139)continue;
                var s=new Trace{id=++id,x0=w,y0=h};
                int head=0,n=0;
                void Visit(int j) {
                    if(mask[j]!=0 || pixels[j].a<139)return;
                    mask[j]=s.id;queue[n++]=j;
                }
                Visit(k);
                while(head<n) {
                    int j=queue[head++],x=j%w,y=j/w;
                    s.x0=Min(x,s.x0);s.x1=Max(x,s.x1);
                    s.y0=Min(y,s.y0);s.y1=Max(y,s.y1);
                    if(x>0)Visit(j-1);
                    if(x+1<w)Visit(j+1);
                    if(y>0)Visit(j-w);
                    if(y+1<h)Visit(j+w);
                }
                s.area=n;
                if(s.x1-s.x0>w*.62f && s.area>w*h*.019f)spans.Add(s);
            }
            fish=spans.OrderByDescending(s=>s.y0+s.y1).ToArray();
            if(fish.Length!=2)throw new Exception($"Expected two specimens: {source.name} found={fish.Length}");
        }
    }

    class Pigment {
        internal Texture2D plate;
        internal Pair masks;
        internal Material skin;
    }
    static Dictionary<string,Pigment> inks=new Dictionary<string,Pigment>();
    static Pigment Ink(string name) {
        if(inks.TryGetValue(name,out var saved))return saved;
        var plate=Artwork(name);
        plate.name=name;
        var path="Assets/Biome/"+name+".png";
        var importer=(TextureImporter)AssetImporter.GetAtPath(path);
        importer.alphaIsTransparency=true;importer.npotScale=TextureImporterNPOTScale.None;
        importer.maxTextureSize=4096;
        importer.wrapMode=TextureWrapMode.Clamp;
        importer.mipmapEnabled=true;importer.mipmapFilter=TextureImporterMipFilter.KaiserFilter;
        importer.filterMode=FilterMode.Trilinear;importer.anisoLevel=8;importer.mipMapBias=-.18f;
        importer.textureCompression=TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
        var mat=new Material(Shader.Find("Qingyu/Scales"));
        mat.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        saved=new Pigment{plate=plate,masks=new Pair(plate),skin=Save(name+"Scales",mat)};
        inks.Add(name,saved);
        return saved;
    }

    // Trace the largest connected silhouette on each plate. Two continuous
    // sides, joined around the entire perimeter. Thickness is estimated from
    // the interior chamfer field, so fins and caudal forks stay thin.
    static Mesh Sculpt(Form f,Pigment pigment) {
        var plate=pigment.plate;
        var masks=pigment.masks;
        int w=plate.width,h=plate.height;
        if(f.tile<0||f.tile>=masks.fish.Length)throw new Exception("plate "+f.id);
        var trace=masks.fish[f.tile];
        int left=trace.x0,right=trace.x1,low=trace.y0,high=trace.y1;
        float span=right-left;
        if(span<930||high-low<50)throw new Exception(f.id+" resolution");
        Debug.Log($"FISH_ART {f.id} source={w}x{h} coverage={right-left+1}x{high-low+1} pixels={trace.area}");
        const int dx=218;
        int nx=dx+4, ny=CeilToInt(dx*(high-low)/span)+5;
        int Row(int i,int j)=>j*nx+i;
        var alive=new bool[nx*ny];
        Vector2 Pixel(float i,float j)=>new Vector2(f.right?right-(i-2)/dx*span:left+(i-2)/dx*span,low+(j-2)/dx*span);
        for(int j=1;j<ny-1;j++)for(int i=1;i<nx-1;i++) {
            var pixel=Pixel(i+.5f,j+.5f);
            alive[Row(i,j)]=masks.mask[Clamp(RoundToInt(pixel.y),0,h-1)*w+Clamp(RoundToInt(pixel.x),0,w-1)]==trace.id;
        }
        var queue=new Queue<int>();var largest=new List<int>();
        var around=new[]{1,-1,nx,-nx};
        for(int i=0;i<alive.Length;i++){
            if(!alive[i])continue;
            var component=new List<int>();
            alive[i]=false;queue.Enqueue(i);
            while(queue.Count>0){
                var p=queue.Dequeue();
                component.Add(p);
                foreach(var k in around)if(alive[p+k]){
                    alive[p+k]=false;
                    queue.Enqueue(p+k);
                }
            }
            if(component.Count>largest.Count)largest=component;
        }
        if(largest.Count<dx*6)throw new Exception(f.id+" detached");
        foreach(int p in largest)alive[p]=true;
        int first=largest.Min(n=>n%nx),last=largest.Max(n=>n%nx)+1;
        float mouth= (float)largest.Where(n=>n%nx<=first+1).Average(n=>n/nx)+.5f;
        float length=last-first;
        var dist=new float[nx*ny];var edge=new bool[dist.Length];
        for(int j=1;j<ny;j++)for(int i=1;i<nx;i++){
            int p=Row(i,j);
            int n=(alive[p]?1:0)+(alive[p-1]?1:0)+(alive[p-nx]?1:0)+(alive[p-nx-1]?1:0);
            edge[p]=n>0&&n<4;
            dist[p]=n==4?ny:0;
        }
        for(int d=0;d<2;d++) {
            int step=d==0?1:-1;
            for(int j=1;j<ny-1;j++)for(int i=1;i<nx-1;i++){
                int p=d==0?Row(i,j):Row(nx-1-i,ny-1-j);
                dist[p]=Min(dist[p],Min(1+Min(dist[p-step],dist[p-step*nx]),
                    1.414214f+Min(dist[p-step*nx+1],dist[p-step*nx-1])));
            }
        }
        var field=(float[])dist.Clone();
        for(int it=0;it<14;it++){
            for(int j=1;j<ny-1;j++)for(int i=1;i<nx-1;i++){
                int p=Row(i,j);
                field[p]=dist[p]*.324f+.169f*(dist[p-1]+dist[p+nx]+dist[p-nx]+dist[p+1]);
            }
            var temp=dist;dist=field;field=temp;
        }
        float max=dist.Max();
        var mesh=new Mesh(){name=f.id+"Skin"};
        var verts=new List<Vector3>();var uv=new List<Vector2>();
        var faces=new List<int>();var tone=new List<Color32>();
        var keys=new int[nx*ny*2];
        int Vertex(int i,int j,int side) {
            int p=Row(i,j);
            int k=p+((side==0||edge[p])?0:dist.Length);
            if(keys[k]>0)return keys[k]-1;
            int index=verts.Count;
            float x=(i-first)/length,y=(j-mouth)/length;
            float core=(edge[p]?0:dist[p])/max;
            float weight=Pow(Clamp01(core),.797f);
            float bulge=f.girth*weight*(side==0?-1:1);
            var v=V(bulge,y,-x);
            if(f.flat)v=V(v.y,-v.x,v.z);
            verts.Add(v);
            var pix=Pixel(i,j);
            // A cell can be inside even though its outer vertex is over transparent
            // ink. Sample the closest covered texel of this specimen only.
            int px=RoundToInt(pix.x),py=RoundToInt(pix.y);
            if(px<0||py<0||px>=w||py>=h||masks.mask[py*w+px]!=trace.id){
                float best=float.MaxValue;
                int reach=CeilToInt(span/dx)+1;
                for(int b=Max(0,py-reach);b<=Min(h-1,py+reach);b++)
                for(int a=Max(0,px-reach);a<=Min(w-1,px+reach);a++){
                    if(masks.mask[b*w+a]!=trace.id)continue;
                    float r=(a-px)*(a-px)+(b-py)*(b-py);
                    if(r<best){best=r;pix=new Vector2(a,b);}
                }
                if(best==float.MaxValue)throw new Exception("uncovered perimeter "+f.id);
            }
            uv.Add(new Vector2((pix.x+.5f)/plate.width,(pix.y+.5f)/plate.height));
            tone.Add(new Color(f.flat&&side==1?0:1,weight,x,1));
            keys[k]=index+1;
            return index;
        }
        foreach(var p in largest)for(int side=0;side<=1;side++){
            int i=p%nx,j=p/nx;
            int a=Vertex(i,j,side),b=Vertex(i,j+1,side),c=Vertex(i+1,j+1,side),d=Vertex(i+1,j,side);
            if(side==0)faces.AddRange(new[]{a,b,c,a,c,d});
            else faces.AddRange(new[]{a,c,b,a,d,c});
        }
        // Round pixel steps while keeping an exact one-metre reference.
        var neighbours=new List<int>[verts.Count];
        for(int i=0;i<verts.Count;i++)neighbours[i]=new List<int>();
        for(int j=0;j<faces.Count;j+=3)for(int i=0;i<3;i++){
            neighbours[faces[j+i]].Add(faces[j+(i+1)%3]);
            neighbours[faces[j+i]].Add(faces[j+(i+2)%3]);
        }
        var result=verts.ToArray();
        for(int pass=0;pass<4;pass++){
            for(int n=0;n<verts.Count;n++){
                var average=Vector3.zero;
                foreach(int m in neighbours[n])average+=verts[m];
                result[n]=Vector3.Lerp(verts[n],average/neighbours[n].Count,.68f);
            }
            for(int n=0;n<verts.Count;n++)verts[n]=result[n];
        }
        var top=verts.Max(p=>p.z);var size=top-verts.Min(p=>p.z);
        for(int n=0;n<verts.Count;n++){
            var p=verts[n];p.z=(p.z-top)/size;verts[n]=p;
        }
        if(verts.Count>65535)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(verts);mesh.SetUVs(0,uv);mesh.SetTriangles(faces,0);
        mesh.SetColors(tone);mesh.RecalculateBounds();
        mesh.RecalculateNormals();mesh.RecalculateTangents();
        Debug.Log($"SPECIES {f.id} vertices={verts.Count} body={mesh.bounds.size} grip={mouth:F2}");
        return Save(f.id+"Skin",mesh);
    }
    static void Fish(Form f)
    {
        string name=f.id;
        Prefab(G(name));
        var root=G(name+"_m");
        var pigment=Ink(f.plate);
        var mesh=Sculpt(f,pigment);
        var capsule=root.AddComponent<CapsuleCollider>();
        capsule.direction=2;
        capsule.center=V(0,0,-.478f);
        capsule.height=.965f;
        capsule.radius=Clamp(f.girth*1.11f,.038f,.142f);
        const float mouthZ=.474f;
        var bones=new Transform[6];
        var paths=new string[6];
        for(int i=0;i<bones.Length;i++) {
            var p=i==0?root.transform:bones[i-1];
            bones[i]=G("Joint"+i,p,V(0,0,i==0?.265f-mouthZ:-.125f)).transform;
            paths[i]=AnimationUtility.CalculateTransformPath(bones[i],root.transform);
        }
        G("HookUpper",bones[0],V(0,.004f,mouthZ-.265f));
        G("HookLower",bones[0],V(0,-.012f,mouthZ-.276f));
        mesh.bindposes=bones.Select(b=>b.worldToLocalMatrix*root.transform.localToWorldMatrix).ToArray();
        mesh.boneWeights=mesh.vertices.Select(p=>{
            var b=Clamp((.265f-mouthZ-p.z)/.125f,0,4.9999f); int index=FloorToInt(b);
            return new BoneWeight{boneIndex0=index,boneIndex1=index+1,weight0=1-(b-index),weight1=b-index};
        }).ToArray();
        EditorUtility.SetDirty(mesh);
        var skin=root.AddComponent<SkinnedMeshRenderer>();skin.bones=bones;skin.rootBone=bones[0];
        skin.sharedMesh=mesh;skin.sharedMaterial=pigment.skin;skin.localBounds=new Bounds(V(0,0,-.265f),V(1.3f,.7f,1.5f));
        var anim=root.AddComponent<Animation>();anim.playAutomatically=false;
        var clips=new List<AnimationClip>();
        foreach(var entry in new[]{("idle",1.6f,4f),("swim",.73f,10f),("dart",.39f,13f),("shake",.29f,18f),("hold",1f,0f)}) {
            var (id,duration,amplitude)=entry;
            duration/=f.swimSpeed;
            amplitude*=f.girth<.05f&&!f.flat?1.4f:f.flat?.7f:1f;
            var clip=new AnimationClip{name=id,legacy=true,wrapMode=WrapMode.Loop};
            for(int j=0;j<bones.Length;j++){
                var keys=new Keyframe[17];
                for(int n=0;n<keys.Length;n++) {
                    var phase=n/16f;
                    float a=amplitude*(j==0?-.23f:.25f+.157f*j)*Sin(phase*PI*2-j*.88f);
                    keys[n]=new Keyframe(phase*duration,a);
                }
                clip.SetCurve(paths[j],typeof(Transform),f.flat?"localEulerAnglesRaw.x":"localEulerAnglesRaw.y",new AnimationCurve(keys));
            }
            clips.Add(Save(name+"_"+id,clip));
        }
        AnimationUtility.SetAnimationClips(anim,clips.ToArray());
        anim.clip=clips[0];
        Prefab(root);
    }
}
