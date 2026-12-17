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
    const int chalk=0xe4dac4, rail=0x314950;
    static void Roof(Surface m,Vector3 at,float length,float depth,float rise,bool thatch,int tint){
        m.finish=thatch?Reed:TileRoof;
        Vector3 A(float u,float v,int slope) {
            float droop=.094f*Cos(4*u*PI)+.045f*Sin(8*u*PI);
            float h=thatch?rise*Pow(Max(0,1-Pow(v,1.44f)),.64f):rise*(1-v);
            return at+V(u*(length*.5f-v*.067f),h+(thatch?droop:0),v*slope*depth*.5f);
        }
        int steps=thatch?10:2;
        foreach(int s in new[]{-1,1}) {
            float[] course=new float[steps+1];
            for(int j=1;j<=steps;j++)
                course[j]=course[j-1]+Vector3.Distance(A(0,j/(float)steps,s),A(0,(j-1f)/steps,s));
            for(int i=0;i<16;i++)for(int j=0;j<steps;j++){
                float u=(i-8)/8f,v=j/(float)steps,du=.125f,dv=1f/steps;
                var a=A(u,v,s);var b=A(u+du,v,s);
                var c=A(u+du,v+dv,s);var d=A(u,v+dv,s);
                m.Pitch(a,b,c,d,course[j],course[j+1],s,tint);
            }
        }
        // Set the gable in the plane of the wall. A projecting triangular
        // surface UV'd as roof tiles reads like a sealed box from the pier.
        float radius=length*.5f-.421f;
        int crown=thatch?0x9e7650:0x78584a;
        var random=new System.Random(31+Mathf.RoundToInt(length*478+depth*977)+tint);
        float N()=>(float)random.NextDouble();
        Vector3 hip=V(0,thatch?-.265f:-.139f,0);
        for(int side=-1;side<=1;side+=2){
            var mid=at+V(side*radius,-.214f,0);
            for(int j=0;j<steps;j++)foreach(int face in new[]{1,-1}) {
                var a=A(side,j/(float)steps,face);
                var b=A(side,(j+1f)/steps,face);
                var c=a+hip;var d=b+hip;
                var g=c;var k=d;
                g.x=k.x=mid.x;
                m.finish=Masonry;
                if(face*side==1)m.Tri(mid,g,k,0xddd6c4);
                else m.Tri(mid,k,g,0xddd6c4);
                m.finish=Timber;
                m.Tube(g,k,.077f,0x7c5840,6);
                if(face*side==1)m.Quad(c,d,k,g,0x6f5239);else m.Quad(c,g,k,d,0x6f5239);
                m.finish=thatch?Reed:Zinc;
                if(face*side==1)m.Quad(a,b,d,c,tint);else m.Quad(a,c,d,b,tint);
            }
            var frame=mid+V(side*.024f,rise*.342f+.121f,0);
            m.finish=Timber;
            m.Block(frame,V(.047f,.431f,.531f),0x513e32);
            m.Block(frame+V(.026f*side,0,0),V(.036f,.372f,.459f),0x1c211e);
            for(int l=-2;l<3;l++)
                m.Block(frame+V(.052f*side,l*.073f,0),V(.082f,.049f,.447f),0x8a7055,0,side*22);
            m.finish=thatch?Reed:Timber;
            for(int i=0;i<16;i++){
                var a=A((i-8)/8f,1,side);var b=A((i-7)/8f,1,side);
                if(side==1)m.Quad(a,a+hip,b+hip,b,tint);else m.Quad(a,b,b+hip,a+hip,tint);
            }
            if(thatch) {
                // Stagger cut bundles and vary the overhang; the fibres
                // are part of the same mesh and don't add scene objects.
                for(int n=0;n<171;n++) {
                    float t=-1+2*(n+N()*.38f)/171;
                    var p=A(t,1,side)+V(0,-.016f,side*.006f);
                    var q=p+V(N()*.064f-.032f,-.241f-N()*.133f,side*(.021f+N()*.053f));
                    var span=V(.009f+.023f*N(),0,0);
                    int straw=Dye(0xbf9d76,0xe0cca0,N());
                    if(side==1)m.Tri(p-span,q,p+span,straw);
                    else m.Tri(p+span,q,p-span,straw);
                }
            } else {
                // Rolled ends of the upper course at the gutter.
                int count=RoundToInt(length/.231f);
                m.finish=TileRoof;
                for(int i=0;i<count;i++) {
                    var p=A((i+.5f)*2/count-1,1,side);
                    m.Tube(p+V(0,-.003f,side*.044f),p+V(0,.094f,-side*.153f),
                        .067f,Dye(0xa78879,0xc5aa91,N()),8,.058f);
                }
            }
        }
        m.finish=thatch?Reed:Cement;
        int caps=thatch?16:24;
        for(int i=0;i<caps;i++){
            var a=A(i*2f/caps-1,0,1);
            var b=A((i+1)*2f/caps-1,0,1);
            var d=(b-a).normalized;
            m.Tube(a-.024f*d,b+.024f*d,thatch?.144f:.121f,Dye(crown,tint,N()*.76f),10,thatch?.149f:.107f);
        }
        m.finish=Timber;
        m.Block(at-V(0,.19f,0),V(length-.21f,.164f,depth-.17f),0x957355);
    }
    static void House(Transform root,string id,Vector3 p,float yaw,bool thatch,int trim,string sign=null,string byline=null)
    {
        var house=G(id,root,p);
        house.transform.localRotation=Quaternion.Euler(0,yaw,0);
        var m=new Surface(Masonry);
        bool shop=sign!=null;
        float w=shop?5.45f:Pick(5.6f,7.7f);
        float d=shop?4.77f:Pick(4.31f,6.6f);
        float h=shop?2.92f:Pick(2.49f,3.23f);
        float f=d*.5f;
        if(!shop) Foundation(house.transform,f);
        int shadow=0x272a24,white=0xe1dabd,wood=0xa77449;
        float footing=shop?.054f:2.53f;
        Hull(house.transform,V(0,(h-footing)*.5f,-.14f),V(w,h+footing,d-.28f));
        // Recessed service bay. Its back wall and jambs sit behind the
        // original interaction plane, so walking clearance stays the same.
        int stone=thatch?0xe7d7be:0xdcd7cc;
        if(shop) {
            m.Block(V(0,(h-footing)*.5f,-.598f),V(w,h+footing,d-1.196f),stone);
            float c=(w-1.24f)*.5f;
            foreach(int side in new[]{-1,1})
                m.Block(V(side*(.62f+c*.5f),(h-footing)*.5f,f-.612f),V(c,h+footing,1.169f),stone);
            m.Block(V(0,2.41f,f-.526f),V(1.241f,.44f,1.127f),stone);
        } else m.Block(V(0,(h-footing)*.5f,-.139f),V(w,h+footing,d-.276f),stone);
        var style=shop?0:homes.Count;
        m.finish=Granite;
        m.Block(V(0,.136f,0),V(w+.088f,.272f,d+.063f),0xabaaaa);
        m.finish=shop?Timber:Masonry;
        m.Block(V(0,h-.223f,0),V(w+.056f,.446f,d+.093f),trim);
        foreach(int end in new[]{-1,1}){
            m.finish=Masonry;
            m.Block(V(end*(w/2-.176f),h*.5f,f-.131f),V(.361f,h,.371f),0xd2cbbd);
            m.finish=Timber;
            m.Block(V(end*(w/2-.319f),h*.5f,f+.039f),V(.107f,h,.155f),wood);
            var u=end*w*.281f;
            m.Block(V(u,1.489f,f-.099f),V(1.11f,1.21f,.227f),wood);
            m.finish=Glass;
            m.Pane(V(u,1.489f,f+.033f),V(.985f,0,0),1.086f,shop || style%4!=0,0x92b1ba);
            m.finish=Enamel;
            foreach(int j in new[]{-1,0,1})
                m.Block(V(u+j*.461f,1.489f,f+.049f),V(.048f,1.058f,.033f),white);
            m.Block(V(u,1.673f,f+.056f),V(.971f,.044f,.051f),white);
            m.finish=Granite;
            m.Block(V(u,.867f,f+.09f),V(1.321f,.102f,.215f),0xc9c4b8);
            for(int j=0;j<2;j++){
                m.finish=Timber;
                m.Block(V(end*(w/2+.026f),1.51f,(j-.5f)*d*.449f),V(.07f,1.245f,.973f),0x927452);
                m.finish=Glass;
                m.Pane(V(end*(w/2+.079f),1.51f,(j-.5f)*d*.449f),V(0,0,-end*.887f),1.126f,shop||((style+j)%3==1),0x789399);
                m.finish=Enamel;
                m.Block(V(end*(w/2+.088f),1.51f,(j-.5f)*d*.449f),V(.035f,1.128f,.046f),chalk);
            }
        }
        if(shop) {
            ServiceBay(m,house.transform,id,f,trim);
            m.finish=Timber;
            m.Block(V(0,2.53f,f+.195f),V(2.506f,.674f,.152f),0x493626);
            Board(house.transform,V(0,2.53f,f+.273f),2.416f,sign,byline,trim);
            m.finish=Canvas;
            for(int i=0;i<17;i++)m.Block(V(.284f*(i-8),2.066f,f+.593f),V(.287f,.041f,1.084f),
                i%2==0?trim:0xd6cbb3,0,0,14);
        } else {
            m.finish=Timber;
            m.Block(V(0,1.115f,f-.079f),V(1.339f,2.23f,.282f),0x724b32);
            m.Block(V(0,1.082f,f+.087f),V(1.142f,2.164f,.051f),shadow);
            for(int j=0;j<8;j++)m.Block(V(-.47f+j*.133f,1.016f,f+.125f),V(.125f,2.032f,.075f),trim);
            m.finish=Steel;
            m.Tube(V(.318f,1.05f,f+.158f),V(.318f,1.05f,f+.232f),.036f,0xccc2ae);
            Stoop(m,house.transform,f);
        }
        if(!shop) Courtyard(m,house.transform,w,f,style,trim,style%2==0?1:-1);
        Eaves(m,w,h,f,shop,style,trim,thatch);
        Roof(m,V(0,h+.18f,0),w+.856f,d+.933f,thatch?2.106f:1.484f,thatch,thatch?0xf1dfc4:0xe1cab4);
        m.finish=Granite;
        m.Block(V(w*.289f,h+.691f,-.563f),V(.526f,3.787f,.52f),0xb1a190);
        m.finish=Plaster;
        m.Block(V(w*.289f,h+2.656f,-.563f),V(.651f,.172f,.628f),chalk);
        m.Put(house,paint);
    }

    static void Village(Transform root)
    {
        boards.Clear();
        foreach(var p in chart.pointsOfInterest.Where(p=>p.frontage!=null && !string.IsNullOrEmpty(p.frontage.facet))){
            var pos=root.Find(p.id).localPosition;
            var face=p.frontage;
            House(root,"Shop-"+face.facet,V(pos.x,.55f,pos.z-2.387f-.247f),0,face.thatch,
                face.colour,p.displayName,face.subtitle);
        }
        Settlement(root);Beacon(root);FishingGear(root);Waymarks(root);Dockwork(root);
    }
}
