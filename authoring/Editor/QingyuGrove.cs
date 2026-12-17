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
    class Cuttings
    {
        List<Vector3> v=new List<Vector3>(), normals=new List<Vector3>();
        List<Vector2> uv=new List<Vector2>();
        List<int> triangles=new List<int>();
        List<Color32> colours=new List<Color32>();
        public int count;
        public void Plant(Vector3 p,float h,float w,float yaw,int family,bool bush,bool far)
        {
            // Inset each source crown, keeping the trunk on the same axis as the collider.
            float a,b;
            if(bush){a=(family+.022f)*.25f;b=(family+.976f)*.25f;}
            else {
                a=family==0?.006f:family==1?.36f:.669f;
                b=family==0?.338f:family==1?.652f:.999f;
            }
            // One draw of the landscape RNG per plant, regardless of the amount of detail.
            float seed=Pick();
            var tone=bush?Color.Lerp(new Color(.59f,.688f,.52f),new Color(.96f,.91f,.75f),seed):
                Color.Lerp(new Color(.64f,.723f,.635f),new Color(.967f,.966f,.898f),seed);
            int planes=bush?2:far?2:3;
            for(int j=0;j<planes;j++) {
                var r=Quaternion.Euler(0,yaw+j*(180f/planes),0);
                float sign=j%2==0?1:-1;
                float yawNoise=Sin(seed*31+j*17);
                float crownHeight=h*(j==0?1:bush?.88f+.13f*yawNoise:.966f+.032f*yawNoise);
                int columns=far?1:2;
                int rows=far||bush?1:2;
                for(int row=0;row<=rows;row++) {
                    float rise=row/(float)rows;
                    for(int col=0;col<=columns;col++) {
                        float side=col*2f/columns-1;
                        float outness=Abs(side);
                        // Bow the crown edges out. A tuft starts narrow at soil level,
                        // and each sheet fans towards the light at a different angle.
                        float bend=bush?(.105f+outness*.115f)*rise:outness*.128f*(.7f+.3f*rise);
                        float width=w*(bush?.73f+.47f*rise:1.045f+.088f*yawNoise);
                        float x=.5f*side*width+(family==0&&!bush?-.029f*w:0);
                        float up=rise*crownHeight*(1-.04f*outness*(1+yawNoise));
                        int t=v.Count;
                        v.Add(p+r*V(x,up,sign*bend*w));
                        uv.Add(new Vector2(Lerp(b,a,(side+1)*.5f),Lerp(.005f,.997f,rise)));
                        // Normals describe a soft volume instead of the face of the card.
                        normals.Add((r*V(.285f*side,.89f+rise*.11f,.112f*sign*rise)).normalized);
                        var c=tone*Lerp(bush?.38f:.63f,.98f+.08f*outness,rise);
                        c.a=rise*(bush?.53f:1);
                        colours.Add(c);
                        if(col==0||row==0)continue;
                        int q=t-columns-1;
                        triangles.AddRange(new[]{q-1,t-1,t,q-1,t,q});
                    }
                }
            }
            count++;
        }
        public Renderer Batch(Transform t,string name,Material mat)
        {
            var m=new Mesh(){name=name};
            if(v.Count>65535)m.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(v);m.SetTriangles(triangles,0);
            m.SetUVs(0,uv);m.SetNormals(normals);m.SetColors(colours);
            m.RecalculateBounds();
            var o=G(name,t);
            o.AddComponent<MeshFilter>().sharedMesh=Save(name,m);
            var renderer=o.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=mat;
            return renderer;
        }
    }
    static Material Leaves(string art,float threshold) {
        var path="Assets/Biome/"+art+".png";
        var importer=(TextureImporter)AssetImporter.GetAtPath(path);
        importer.alphaIsTransparency=true;
        importer.textureCompression=TextureImporterCompression.CompressedHQ;
        importer.mipmapEnabled=true;importer.mipMapsPreserveCoverage=true;
        importer.alphaTestReferenceValue=threshold;
        importer.wrapMode=TextureWrapMode.Clamp;importer.anisoLevel=3;
        importer.maxTextureSize=4096;importer.npotScale=TextureImporterNPOTScale.None;
        importer.SaveAndReimport();
        var material=new Material(Shader.Find("Qingyu/Boughs")){enableInstancing=true};
        material.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        material.SetFloat("_Cutoff",threshold);
        return Save(art,material);
    }
    static bool Blocked(float x,float z,float pad) {
        if(TrackDistance(x,z)<5.23f+pad||Abs(x)<18&&z<2&&z>-39) return true;
        if(homes.Any(q=>Abs(q.x-x)<4.8f+pad&&Abs(q.z-z)<4.65f+pad))return true;
        return chart.waterRuntime.dryRects.Any(b=>Abs(b.x-x-chart.waterRects[0].x)<b.sx/2+pad+1&&
            Abs(b.z-z-chart.waterRects[0].z)<b.sz/2+pad+1);
    }
    static void Uplands(Transform root) {
        var wood=Leaves("Taiga",.418f);
        var reeds=Leaves("Shore",.35f);
        int trees=0,shoreline=0,rocks=0,groups=0;
        var candidate=new List<Vector3>();
        for(int i=0;i<10;i++)for(int j=0;j<10;j++){
            candidate.Clear();
            var tall=new Cuttings();var grass=new Cuttings();
            var bank=new Surface(Granite);var treeskin=new Surface(Timber);
            for(int k=0;k<966;k++){
                float x=(i+Pick()-5)*64,z=(j+Pick()-5)*64;
                float y=Y(x,z);
                if(y<-.9f||Blocked(x,z,.12f))continue;
                float q=PerlinNoise(x*.057f+7.013f,z*.041f-18.81f);
                bool island=z>96;
                if(k<151&&y>1.19f&&q>(island?.179f:.271f)&&!Blocked(x,z,1.45f)) {
                    float height=Pick(5.74f,12.5f)*Lerp(.62f,1,Ease(y/9));
                    var p=V(x,y-.313f,z);
                    if(candidate.Any(c=>(c-p).sqrMagnitude<7.343f))continue;
                    candidate.Add(p);
                    int family=Pick()<.7f||island?2:Pick()<.4f?0:1;
                    tall.Plant(p,height,height*Pick(.431f,.616f),Pick(0,180),family,false,y>14.5f);
                    if(TrackDistance(x,z)<42||island) {
                        treeskin.Cone(p,.54f*height,.018f*height,.009f*height,0xaf7d62,6);
                        var trunk=G("Trunk",root,p);
                        trunk.layer=13;
                        var c=trunk.AddComponent<CapsuleCollider>();
                        c.radius=height*.017f;c.center=V(0,2,0);c.height=4.5f;
                    }
                    trees++;
                } else if((y<1.36f&&Pick()>.682f||k%19==0)&&q>.407f&&TrackDistance(x,z)>6.9f) {
                    float size=Pick(.169f,Min(2.342f,.712f+y*.38f));
                    if(y<.71f&&x>105) size+=Pick(.41f,1.5f);
                    if(Blocked(x,z,size))continue;
                    Stone(root,bank,V(x,y,z),size,rocks++);
                } else if(y>.032f&&q>.294f) {
                    int f=y<.4f?1:Pick()<.36f?3:2;
                    float height=(f==1?1.258f:f==3?1.573f:.913f)*Pick(.365f,1.17f);
                    grass.Plant(V(x,y-.136f,z),height,height*.763f,Pick(0,180),f,true,false);
                    shoreline++;
                }
            }
            string key=i+"_"+j;
            if(tall.count>0)tall.Batch(root,"Pines"+key,wood);
            if(grass.count>0){
                var cut=grass.Batch(root,"Bushes"+key,reeds);
                var group=cut.gameObject.AddComponent<LODGroup>();
                group.SetLODs(new[]{new LOD(.155f,new[]{cut})});
                group.RecalculateBounds();
            }
            if(bank.pts.Count>0)bank.Put(G("Stone"+key,root),paint);
            if(treeskin.pts.Count>0)treeskin.Put(G("Trunks"+key,root),paint);
            if(grass.count+tall.count>0)groups++;
        }
        Debug.Log($"CANOPY_OK pines={trees} ground={shoreline} rocks={rocks} occupied={groups}");
    }
    static void Stone(Transform root,Surface m,Vector3 centre,float r,int id)
    {
        if(r<.056f)return;
        if(r>1.413f && centre.y>-.46f)
            Hull(root,centre,V(1.403f*r,1.112f*r,1.305f*r));
        int tone=Blend(0x898b88,0xe9e0d8,Pick());
        float sy=Pick(.41f,.85f),sx=Pick(.762f,1.136f),phase=Pick(0,PI);
        int count=r>.757f?9:6;
        Vector3 P(int i,int j) {
            float a=(i%count)*2*PI/count+phase;
            float b=r*(j==0?.823f:j==1?1:.62f)*(.92f+.178f*Sin(a*3+j));
            return centre+V(b*sx*Cos(a),sy*r*(j==0?-1.53f:j==1?.341f+.187f*Sin(a+phase):.844f+.193f*Cos(a)),b*Sin(a));
        }
        for(int i=0;i<count;i++){
            m.finish=centre.y<.22f?Mussels:Granite;
            m.Quad(P(i,0),P(i,1),P(i+1,1),P(i+1,0),tone);
            m.finish=Granite;
            m.Quad(P(i,1),P(i,2),P(i+1,2),P(i+1,1),tone);
            m.Tri(P(i,2),centre+V(0,sy*r,0),P(i+1,2),tone);
        }
    }
}
