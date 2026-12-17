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
    static readonly System.Random dice=new System.Random(17321);
    static float Pick(float a=0,float b=1)=>Lerp(a,b,(float)dice.NextDouble());
    static Vector3 Here(float u,float h,float v)=>V(u+chart.waterRects[0].x,h,v+chart.waterRects[0].z);
    static float Y(float u,float v)=>Ground(u+chart.waterRects[0].x,v+chart.waterRects[0].z);
    static void Hull(Transform root,Vector3 p,Vector3 size,float angle=0,float pitch=0) {
        var obj=G("Solid",root,p);obj.layer=13;
        obj.transform.localRotation=Quaternion.Euler(pitch,angle,0);
        obj.AddComponent<BoxCollider>().size=size;
    }
    static void Harbour()
    {
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var b=chart.waterRects[0];
        var root=G("Qingyu",null,V(b.x,0,b.z)).transform;
        foreach(var p in chart.pointsOfInterest)
            G(p.id,root,V(p.position[0]-b.x,p.position[1],p.position[2]-b.z));
        Bottom(root);
        Piers(root); Village(root); Uplands(root);
        Garage(root);QuayLighting(root);
        G("Land",root,root.Find("landing").localPosition);
        if(!EditorSceneManager.SaveScene(scene,D+Island+".unity"))throw new Exception("scene");
    }
    static void Piers(Transform root)
    {
        int number=0;
        foreach(var box in chart.waterRuntime.dryRects) {
            float x=box.x-chart.waterRects[0].x,z=box.z-chart.waterRects[0].z,sx=box.sx,sz=box.sz;
            var r=G("Wharf"+(++number),root,V(x,0,z));
            var m=new Surface(Timber);
            Hull(r.transform,V(0,.386f,0),V(sx,.328f,sz));
            int rows=CeilToInt(sz/.219f),cols=CeilToInt(sx/4.8f);
            float width=sz/rows,span=sx/cols;
            for(int i=0;i<rows;i++)for(int j=0;j<cols;j++) {
                float bx=-sx*.5f+(j+.5f)*span,bz=-sz*.5f+(i+.5f)*width;
                int tint=Blend(0x999080,0xddd7ca,Pick());
                float deck=.548f+number*.00039f;
                m.Block(V(bx,deck-.056f,bz),V(span-.008f,.112f,width-.008f),tint);
                m.finish=Steel;
                foreach(int end in new[]{-1,1}){
                    float dx=end*(span*.5f-.083f);
                    var nail=V(bx+dx,deck+.0013f,bz+.024f*end*Cos(i*43+j*27));
                    Vector3 Rim(int k)=>nail+V(Cos(k*PI/3),0,Sin(k*PI/3))*.0118f;
                    for(int b=0;b<6;b++)
                        m.Tri(nail+Vector3.up*.0021f,Rim(b+1),Rim(b),b<3?0x716351:0x554b41);
                }
                m.finish=Timber;
            }
            for(int ix=0;ix<=cols;ix++) {
                float bx=Lerp(.184f-sx/2,sx/2-.184f,(float)ix/cols);
                m.Block(V(bx,.311f,0),V(.23f,.246f,sz),0x8f8273);
                int count=CeilToInt(sz/4);
                for(int iz=0;iz<=count;iz++) {
                    float bz=Lerp(.21f-sz/2,sz/2-.21f,(float)iz/count);
                    float low=Clamp(Y(x+bx,z+bz)-.27f,-11,-.25f);
                    m.Cone(V(bx,low,bz),.372f-low,.182f,.168f,0x746557,10);
                    m.finish=Mussels;
                    m.Cone(V(bx,-.64f,bz),.81f,.193f,.181f,0xa0a19a,10);
                    m.finish=Timber;
                }
            }
            m.Put(r,paint);
        }
        WorkingDock(root);
    }
    static void WorkingDock(Transform root)
    {
        var m=new Surface(Timber);
        foreach(var p in new[]{V(-17.96f,0,-3.08f),V(-17.96f,0,2.01f),V(17.97f,0,2),
            V(-5.72f,0,9.1f),V(5.72f,0,9.1f),V(8.1f,0,9.71f),V(8.1f,0,3.44f),
            V(-1.86f,0,4.18f),V(-1.86f,0,6.1f),V(2.71f,0,-17),V(-2.71f,0,-17),
            V(-226,0,93.58f),V(-230,0,93.58f),V(102.43f,0,41.43f),V(105.5f,0,41.43f)})
        {
            m.finish=Timber;m.Cone(p,.968f,.136f,.126f,0x8a7761);
            m.finish=Steel;
            m.Cone(p+V(0,.84f,0),.1f,.134f,.134f,0x3a4143);
            m.Cone(p+V(0,.969f,0),.019f,.128f,.128f,0xb3afa6);
            m.finish=Canvas;
            for(int i=0;i<3;i++)
                m.Cone(p+V(0,.694f+i*.033f,0),.029f,.159f,.15f,0xe1be8e);
            Hull(root,p+V(0,.733f,0),V(.25f,.45f,.25f));
        }
        foreach(float x in new[]{-17.6f,-11.81f,-6.72f,5.52f,12.51f,16.2f}) {
            m.finish=Rubber;
            var p=V(x,.18f,2.59f);
            for(int i=0;i<20;i++){
                Vector3 F(int j)=>p+Quaternion.Euler(0,0,18*j)*V(.301f,0,0);
                m.Tube(F(i),F(i+1),.101f,0x2a2926);
            }
            m.finish=Canvas;
            m.Tube(p+V(0,.297f,0),p+V(.11f,.425f,-.227f),.016f,0x9c8452);
        }
        m.finish=Canvas;
        m.Coil(V(8.51f,.568f,8.695f),.302f,5,0xd0ab7a);
        m.Coil(V(-12.3f,.567f,1.718f),.383f,4,0xc9aa89);
        m.Cord(V(-1.86f,.809f,4.18f),V(-1.86f,.809f,6.1f),.019f,.098f,0xf0bd81);
        m.Put(G("Moorings",root),paint);
    }
}
