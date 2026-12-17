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
    // Index 9+ is reserved for manufactured finishes and hardware.
    const int Granite=0,Sand=1,Grass=2,Masonry=3,Timber=4,Reed=5,Plaster=6,
        Cement=7,Pebbles=8,Enamel=9,Steel=10,Rubber=11,Glass=12,Canvas=13,Zinc=14,Asphalt=15,Mussels=16,TileRoof=17,Track=18,Opal=19;
    static readonly float[] Tile={3.3f,3,3.5f,2.4f,1.53f,1.76f,2.1f,3,1.7f,.7f,.65f,.32f,1,.42f,2.3f,2.7f,.68f,2.4f,2.7f};
    static Texture2D Artwork(string file)
    {
        var t=new Texture2D(2,2,TextureFormat.RGBA32,false);
        if (!t.LoadImage(File.ReadAllBytes("Assets/Biome/"+file+".png"))) throw new Exception(file);
        return t;
    }

    // BC7 is block-based. The source is 608 px across, so 38, 19 and 9 px
    // mips have partial blocks. Packing those levels as a single unpadded
    // chain produced zero blocks on the road, hills and house walls.
    static void Finishes(Shader shader)
    {
        const int d=608;
        // Source cells are 627² before border bleed. Use one physical UV
        // scale per finish; repeating metalwork has a shorter period.
        var stone=Artwork("Harbour");var metal=Artwork("Workshop");
        var cottages=Artwork("Joinery");var beach=Artwork("Littoral");
        var jetty=Artwork("Breakwater");
        (Texture2D source,int columns,int cell) Sheet(int finish)=>finish switch {
            Timber=>(cottages,2,0),Masonry=>(cottages,2,1),Reed=>(cottages,2,2),TileRoof=>(cottages,2,3),
            Granite=>(beach,2,0),Sand=>(beach,2,1),Grass=>(beach,2,2),Pebbles=>(beach,2,3),
            Cement=>(jetty,2,0),Asphalt=>(jetty,2,1),Mussels=>(jetty,2,2),Track=>(jetty,2,3),
            Plaster=>(stone,3,6),
            _=>(metal,3,finish-(finish<Glass?9:10))
        };
        var faces=new Texture2DArray(d,d,Tile.Length,TextureFormat.BC7,true,false);
        var normals=new Texture2DArray(d,d,Tile.Length,TextureFormat.BC7,true,true);
        faces.filterMode=normals.filterMode=FilterMode.Trilinear;
        faces.anisoLevel=normals.anisoLevel=8;
        faces.mipMapBias=normals.mipMapBias=-.16f;
        var gloss=new float[]{.18f,.139f,.13f,.16f,.23f,.106f,.11f,.17f,.24f,.51f,.61f,.21f,.82f,.15f,.39f,.168f,.51f,.23f,.142f};
        var relief=new float[]{2.1f,1.4f,1.43f,2.25f,1.43f,1.82f,1,1.18f,2.16f,.027f,.021f,.082f,.01f,.34f,1.17f,1.23f,2.36f,1.39f,1.54f};
        var greys=new float[d,d];
        int W(int x)=>(x+d)%d;
        for(int k=0;k<Tile.Length;k++)
        {
            var (src,columns,l)=Sheet(k);
            float trim=columns==3?.035f:.0155f;
            Color Read(float a,float b)=>src.GetPixelBilinear((l%columns+a)/columns,(columns-1-l/columns+b)/columns);
            var colour=new Color32[d*d];var bump=new Color32[d*d];
            for(int y=0;y<d;y++)for(int x=0;x<d;x++)
            {
                var c=new Color(1,1,1,1);
                if(k!=Glass) {
                    float u=trim+(1-trim*2)*(x+.5f)/d,v=trim+(1-trim*2)*(y+.5f)/d;
                    float wx=.5f*SmoothStep(0,1,(Abs(u-.5f)+trim-.46f)/.04f);
                    float wy=.5f*SmoothStep(0,1,(Abs(v-.5f)+trim-.46f)/.04f);
                    Color Row(float at)=>wx>0?Color.Lerp(Read(u,at),Read(1-u,at),wx):Read(u,at);
                    c=wy>0?Color.Lerp(Row(v),Row(1-v),wy):Row(v);
                } else {
                    float q=PerlinNoise(x*.79f,y*.81f);
                    greys[x,y]=q;
                    c*=.945f+.055f*q;
                }
                if(k>=Enamel && k<=Canvas && k!=Glass){
                    float scale=k==Rubber?4.03f:k==Canvas?2.27f:k==Steel?1.31f:1.067f;
                    c*=scale;
                }
                c.a=1;colour[x+y*d]=c;
                if(k!=Glass)greys[x,y]=c.grayscale;
            }
            for(int y=0;y<d;y++)for(int x=0;x<d;x++)
            {
                var dx=greys[W(x-1),y]-greys[W(x+1),y];
                var dy=greys[x,W(y-1)]-greys[x,W(y+1)];
                float r=relief[k]*.5f;
                bump[x+y*d]=new Color(.5f+dx*r,.5f+dy*r,gloss[k]+(greys[x,y]-.5f)*.13f,
                    k==Steel?.87f:k==Enamel?.13f:k==Glass?.37f:0);
            }
            Ofcm.Authoring.WaterTextures.WriteSlice(faces,k,colour);
            Ofcm.Authoring.WaterTextures.WriteSlice(normals,k,bump);
        }
        Object.DestroyImmediate(stone);Object.DestroyImmediate(metal);
        Object.DestroyImmediate(cottages);Object.DestroyImmediate(beach);Object.DestroyImmediate(jetty);
        faces.Apply(false,true);normals.Apply(false,true);
        Debug.Log($"HARBOUR_OK layers={faces.depth} resolution={d} format={faces.format} levels={faces.mipmapCount}");
        Save("Inlet",faces);Save("Relief",normals);
        var deckPath="Assets/Biome/Deckwood.png";
        var wood=(TextureImporter)AssetImporter.GetAtPath(deckPath);
        wood.npotScale=TextureImporterNPOTScale.None;
        wood.mipmapEnabled=true;wood.mipmapFilter=TextureImporterMipFilter.KaiserFilter;
        wood.wrapMode=TextureWrapMode.Mirror;
        wood.filterMode=FilterMode.Trilinear;
        wood.anisoLevel=12;wood.mipMapBias=-.23f;
        wood.textureCompression=TextureImporterCompression.CompressedHQ;
        wood.SaveAndReimport();
        var fibre=AssetDatabase.LoadAssetAtPath<Texture2D>(deckPath);
        Debug.Log($"DECK {fibre.width}x{fibre.height} format={fibre.format} levels={fibre.mipmapCount}");
        Material Make(string name,float glow)
        {
            var m=new Material(shader){enableInstancing=true};
            m.SetTexture("_Faces",faces);m.SetTexture("_Grain",normals);
            m.SetTexture("_Pine",fibre);
            m.SetFloat("_Glow",glow);
            return Save(name,m);
        }
        paint=Make("Satin",0);lit=Make("Lights",1);
        var coast=Shader.Find("Qingyu/Coastline");
        if(!coast||ShaderUtil.ShaderHasError(coast))throw new Exception("Coastline");
        shader=coast;
        var land=new Material(shader);
        land.SetTexture("_Faces",faces);land.SetTexture("_Grain",normals);
        shore=Save("ForeshoreSurface",land);
    }
    partial class Surface
    {
        internal int finish=Enamel;
        readonly List<Vector3> mapping=new List<Vector3>();
        public Surface(int material=Enamel)=>finish=material;
        readonly Dictionary<int,Vector3> smooth=new Dictionary<int,Vector3>();
        public void Bevel(Vector3 center, Vector3 size,float radius,int colour,float yaw=0,float roll=0,float pitch=0)
        {
            var half=size*.5f;
            float r=Min(radius,.93f*Min(half.x,Min(half.y,half.z)));
            var rot=Quaternion.Euler(pitch,yaw,roll);
            var inner=half-Vector3.one*r;
            // Offset the planes around a box core by the length of the corner radius.
            // Parameterise each corner from all three faces with continuous normals.
            var steps=new[]{-1,-.46f,-.00001f,.00001f,.46f,1};
            for(int axis=0;axis<3;axis++)foreach(int h in new[]{-1,1})
            {
                (Vector3 p,Vector3 n) Vertex(int i,int j) {
                    var u=Vector3.zero;
                    u[axis]=h;
                    u[(axis+1)%3]=steps[i]*h;
                    u[(axis+2)%3]=steps[j];
                    var corner=V(Sign(u.x)*inner.x,Sign(u.y)*inner.y,Sign(u.z)*inner.z);
                    return (center+rot*(corner+r*u.normalized),rot*u.normalized);
                }
                for(int i=0;i<5;i++)for(int j=0;j<5;j++){
                    var a=Vertex(i,j);var b=Vertex(i+1,j);var c=Vertex(i+1,j+1);var d=Vertex(i,j+1);
                    int start=pts.Count;
                    Quad(a.p,b.p,c.p,d.p,colour);
                    smooth[start]=a.n;smooth[start+1]=b.n;
                    smooth[start+2]=c.n;smooth[start+3]=d.n;
                }
            }
        }

        public void Cord(Vector3 a,Vector3 b,float r,float droop,int tint,int segments=12,int sides=6) {
            var p=a;
            for(int i=1;i<=segments;i++){
                float k=(float)i/segments;
                var q=Vector3.Lerp(a,b,k)-Vector3.up*(4*k*(1-k)*droop);
                Tube(p,q,r,tint,sides);
                p=q;
            }
        }

        public void Coil(Vector3 centre, float size,int count,int tint) {
            Vector3 P(float j){
                float t=j/(18*count);
                float a=2*PI*j/18;
                return centre+V(size*Cos(a)*(1-.35f*t),.014f*Sin(3*a)+j*.0012f,size*.85f*Sin(a)*(1-.25f*t));
            }
            for(int j=0;j<18*count;j++)Tube(P(j),P(j+1),size*.061f,tint,6);
        }

        public void Pane(Vector3 c,Vector3 right,float height,bool lit,int tint)
        {
            finish=Glass;
            var up=Vector3.up*height*.5f;
            var side=right*.5f;
            Quad(c-side-up,c+side-up,c+side+up,c-side+up,tint);
            int z=lit?20:21;
            int n=mapping.Count-4;
            mapping[n]=V(0,0,z);mapping[n+1]=V(1,0,z);
            mapping[n+2]=V(1,1,z);mapping[n+3]=V(0,1,z);
        }

        // Average the adjoining shell normals without rounding the panel returns.
        // The UV seams and the colour break of the painted stripe stay independent.
        // Unity discards vectors shorter than 1e-5 in Vector3.normalized.
        // A 1 mm x 1 mm face has a cross product of 1e-6. Normalise the
        // unscaled area explicitly so the small hardware keeps its lighting.
        static Vector3 UnitFace(Vector3 area)
        {
            float d=area.sqrMagnitude;
            return d>1e-28f ? area/Sqrt(d) : Vector3.zero;
        }
        public void Fair(int start,float crease=48) {
            var faces=new Dictionary<Vector3,List<int>>();
            float limit=Cos(crease*Deg2Rad);
            var raw=new Vector3[(pts.Count-start)/4];
            for(int j=start;j<pts.Count;j+=4){
                raw[(j-start)/4]=UnitFace(Vector3.Cross(pts[j+2]-pts[j],pts[j+3]-pts[j+1]));
                for(int k=j;k<j+4;k++){
                    if(!faces.TryGetValue(pts[k],out var pool))faces.Add(pts[k],pool=new List<int>(4));
                    pool.Add(k);
                }
            }
            foreach(var group in faces.Values)foreach(int k in group){
                var dir=raw[(k-start)/4];
                var total=Vector3.zero;
                foreach(int other in group){
                    var n=raw[(other-start)/4];
                    if(Vector3.Dot(dir,n)>=limit)total+=n;
                }
                if(total.sqrMagnitude>1e-12f)smooth[k]=total.normalized;
            }
        }

        public void Normals(Mesh mesh) {
            if(smooth.Count==0)return;
            var n=mesh.normals;
            foreach(var pair in smooth)n[pair.Key]=pair.Value;
            mesh.normals=n;
        }
        // Local grain follows the longest edge even on rotated lintels.
        // Stagger the cut without consuming the placement RNG.
        void WoodCut(int start,Vector3 center,Vector3 size,Quaternion inverse)
        {
            float ox=Repeat(17.371f*center.x+3.105f*center.y-5.11f*center.z,7);
            float oy=Repeat(7.11f*center.x-19.4f*center.y+8.33f*center.z,9);
            int along=size.x>=size.z&&size.x>=size.y?0:size.z>=size.y?2:1;
            for(int i=start;i<pts.Count;i+=4) {
                var n=inverse*Vector3.Cross(pts[i+1]-pts[i],pts[i+2]-pts[i]).normalized;
                int axis=Abs(n.x)>.6f?0:Abs(n.z)>.6f?2:1;
                int u=axis==along?(axis+1)%3:along;
                int v=3-axis-u;
                for(int j=i;j<i+4;j++){
                    Vector3 p=inverse*(pts[j]-center)/Tile[Timber];
                    mapping[j]=V(ox+p[u],oy+p[v],Timber);
                }
            }
        }

        public void Pitch(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float ridge,float bottom,int side,int tint)
        {
            int n=pts.Count;
            if(side==1)Quad(a,d,c,b,tint);else Quad(a,b,c,d,tint);
            for(int i=0;i<4;i++) {
                float y=(side==1?i==0||i==3:i<=1)?ridge:bottom;
                mapping[n+i]=V(pts[n+i].x/Tile[finish],-y/Tile[finish],finish);
            }
        }

        void Project(int start,Vector3 a,Vector3 b,Vector3 c)
        {
            Vector3 n=UnitFace(Vector3.Cross(b-a,c-a));
            int axis=Abs(n.y)>.65f?1:Abs(n.z)>Abs(n.x)?2:0;
            for(int j=start;j<pts.Count;j++) {
                Vector3 p=pts[j]/Tile[finish==Opal?Glass:finish];
                mapping.Add(V(axis==0?p.z:p.x,axis==1?p.z:p.y,finish));
            }
        }
        public void Tube(Vector3 a,Vector3 b,float r,int tint,int sides=7,float end=-1)
        {
            if((b-a).sqrMagnitude<1e-8f)return;
            if(end<0)end=r;
            var rot=Quaternion.FromToRotation(Vector3.up,b-a);
            Vector3 Ring(int i)=>rot*V(Cos(i*PI*2/sides),0,Sin(i*PI*2/sides));
            for(int i=0;i<sides;i++){
                var e=Ring(i);var f=Ring(i+1);
                Quad(a+r*e,b+end*e,b+end*f,a+r*f,tint);
                Tri(b,b+end*f,b+end*e,tint);
                Tri(a,a+r*e,a+r*f,tint);
            }
        }
    }
}
