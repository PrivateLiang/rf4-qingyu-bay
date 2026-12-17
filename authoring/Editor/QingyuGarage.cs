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
    [Serializable] class Depot { public Vehicle[] vehicles; }
    [Serializable] class Vehicle { public string node,kind; public float x,z,yaw; }

    static void Garage(Transform root)
    {
        var map=chart.waterRects[0];
        foreach(var plan in chart.waterRuntime.transport.vehicles)
        {
            bool boat=plan.kind=="skiff";
            float y=boat?-.08f:Ground(plan.x,plan.z)+.548f;
            var go=G(plan.node,root,V(plan.x-map.x,y,plan.z-map.z));
            go.transform.localRotation=Quaternion.Euler(0,plan.yaw,0);
            if(boat)Launch(go.transform);else QuadBike(go.transform);
            RunningLights(go.transform,boat);
            // Native controllers are attached before activation by the client.
            go.SetActive(false);
        }
    }

    // Lamp transforms are part of the model. Only the runtime knows about
    // drivers, weather, quality settings and the active light registry.
    static void RunningLights(Transform rig,bool skiff)
    {
        var lights=G("OFCM_DriveLamps",rig);
        lights.SetActive(false);
        void Bulb(string key,Vector3 where,int color,float power,float range,float spread=0,float tilt=0,float yaw=0)
        {
            var node=G(key,lights.transform,where);
            node.transform.localRotation=Quaternion.Euler(tilt,yaw,0);
            var source=node.AddComponent<Light>();
            source.type=spread>0?LightType.Spot:LightType.Point;
            source.range=range;source.color=C(color,255);source.intensity=power;
            source.shadows=LightShadows.None;
            source.lightmapBakeType=LightmapBakeType.Realtime;
            if(spread>0) {
                source.spotAngle=spread;
                source.innerSpotAngle=spread*.55f;
            }
        }
        var lens=new Surface(Opal);
        if(skiff) {
            for(int i=-2;i<=2;i++)
                lens.Block(V(.045f*i,.867f,2.2355f),V(.04f,.042f,.004f),0xffefd0);
            foreach(int side in new[]{-1,1})
                lens.Cone(V(side*.68f,.752f,1.227f),.064f,.0525f,.0505f,side<0?0xff2116:0x05ee66,12);
            Bulb("Dock",V(0,.863f,2.331f),0xffefcf,2.21f,28,46,8);
            Bulb("Port",V(-.727f,.851f,1.227f),0xff3b23,.94f,1.523f);
            Bulb("Starboard",V(.727f,.851f,1.227f),0x0ede7e,.91f,1.523f);
            Bulb("Footwell",V(-.303f,.772f,-.391f),0xffcc8b,.74f,1.73f);
        } else {
            foreach(int side in new[]{-1,1})
                Bulb(side<0?"Left":"Right",V(.245f*side,.144f,1.112f),0xffedca,1.14f,26,48,5.1f,side*8.2f);
            foreach(int side in new[]{-1,1})
                lens.Tube(V(side*.245f,.143f,1.076f),V(side*.245f,.144f,1.08f),.071f,0xffedca,16,.07f);
            lens.Block(V(0,.182f,-1.103f),V(.207f,.054f,.005f),0xf52713);
            Bulb("Stop",V(0,.173f,-1.154f),0xf52713,1.36f,1.882f);
        }
        lens.Put(lights,paint,rig.name+"_RunningLenses");
    }

    // Hand-lofted sections, +Z forward, +X starboard. The skin and hardware
    // are decorative; no collider, Rigidbody or driver script in the data pack.
    static void Loft(Surface m,int colour,params Vector3[][] curves) {
        for(int j=1;j<curves.Length;j++) {
            var a=curves[j-1]; var b=curves[j];
            for(int i=1;i<a.Length;i++)m.Quad(a[i-1],b[i-1],b[i],a[i],colour);
        }
    }

    static void Tire(Transform rig,int j)
    {
        float side=j%2==0?-1:1;
        var o=G("Wheel"+j,rig,V(side*.55f,-.21f,j<2?.68f:-.68f));
        var m=new Surface(Rubber);
        const int N=40;
        Vector3 P(int i,float u,float r)=>Quaternion.AngleAxis(i*360f/N,Vector3.right)*V(u,r,0);
        var profile=new[]{(-.112f,.166f),(-.126f,.201f),(-.13f,.255f),(-.112f,.295f),
            (-.086f,.318f),(0,.321f),(.086f,.318f),(.112f,.295f),(.13f,.255f),(.126f,.201f),(.112f,.166f)};
        for(int i=0;i<N;i++){
            for(int k=1;k<profile.Length;k++){
                var a=profile[k-1];var b=profile[k];
                m.Quad(P(i,a.Item1,a.Item2),P(i+1,a.Item1,a.Item2),P(i+1,b.Item1,b.Item2),P(i,b.Item1,b.Item2),
                    k==2||k==9?0x27272a:0x202024);
            }
            if(i%2==0)foreach(int h in new[]{1,-1}){
                float a=(i+h*.28f)*360f/N;
                var q=Quaternion.Euler(a,0,0);
                int begin=m.pts.Count;
                m.Block(V(.049f*h,.32f,0),V(.122f,.033f,.044f),0x292928,h*25);
                m.Block(V(.105f*h,.303f,.018f),V(.056f,.039f,.053f),0x262625,0,-h*34);
                for(int n=begin;n<m.pts.Count;n++)m.pts[n]=q*m.pts[n];
            }
        }
        m.finish=Steel;
        m.Tube(V(-.088f,0,0),V(.088f,0,0),.176f,0x34373b,24);
        m.Tube(V(-.128f,0,0),V(.128f,0,0),.053f,0xa5a79f,18);
        for(int i=0;i<N;i++){
            m.Tube(P(i,.102f*side,.164f),P(i+1,.102f*side,.164f),.012f,0x909593,5);
            if(i%5>0)continue;
            m.Tube(P(i,.107f*side,.054f),P(i+2,.096f*side,.159f),.021f,0x787d80,5,.013f);
            m.Tube(P(i,.123f*side,.04f),P(i,.134f*side,.04f),.008f,0x42464a,6);
        }
        m.Put(o,paint);
    }

    static void QuadBike(Transform rig)
    {
        const int red=0x963725, frame=0x22272a, iron=0x66696b, edge=0xb6b8ae, rubber=0x232324;
        G("Seat",rig,V(0,-.291f,-.16f));
        for(int j=0;j<4;j++)Tire(rig,j);
        var m=new Surface(Steel);
        m.Block(V(0,-.13f,0),V(.52f,.22f,1.62f),frame);
        m.Block(V(0,.015f,.015f),V(.48f,.31f,.71f),iron);
        for(int j=0;j<8;j++)m.Block(V(0,j*.025f-.07f,.024f),V(.51f,.011f,.46f),0x373b39);
        foreach(int h in new[]{1,-1}) {
            m.Block(V(.43f*h,-.183f,-.018f),V(.371f,.048f,.695f),frame);
            for(int n=0;n<9;n++)m.Block(V(h*.436f,-.152f,.264f-n*.072f),V(.334f,.014f,.02f),iron);
            m.Tube(V(h*.24f,-.103f,.165f),V(h*.242f,.214f,-.41f),.025f,frame);
            m.Tube(V(h*.25f,.138f,.291f),V(h*.25f,-.111f,-.28f),.023f,frame);
            foreach(int t in new[]{-1,1})
            {
                m.Tube(V(.192f*h,-.129f,t*.49f),V(.5f*h,-.21f,t*.68f),.029f,frame);
                m.Tube(V(.192f*h,-.13f,t*.8f),V(.5f*h,-.21f,t*.68f),.023f,frame);
                m.Tube(V(.238f*h,.15f,t*.68f),V(.448f*h,-.21f,t*.68f),.035f,edge);
                for(int j=0;j<8;j++) {
                    var p=V((.262f+j*.021f)*h,.098f-j*.036f,t*.68f);
                    m.Tube(p,p+V(h*.009f,-.016f,0),.047f,0xb16829);
                }
                Guard(m,h,t,red);
                // Cargo rack and rounded brush guards.
                m.finish=Steel;
                m.Tube(V(h*.298f,.29f,t*.615f),V(h*.298f,.29f,t*.949f),.019f,frame);
                m.Tube(V(h*.268f,-.144f,t*.791f),V(h*.268f,.057f,t*1.072f),.022f,frame);
                m.Tube(V(h*.244f,.065f,t*1.066f),V(h*.354f,.04f,t*1.088f),.02f,frame);
                m.Tube(V(h*.354f,.04f,t*1.088f),V(h*.358f,.197f,t*1.081f),.02f,frame);
                m.Tube(V(h*.32f,.245f,t*.713f),V(h*.32f,.29f,t*.713f),.021f,frame);
            }
            var a=V(h*.245f,.124f,.971f);
            m.Tube(a,a+V(0,.013f,.091f),.107f,frame,15,.093f);
            m.finish=Glass;
            m.Tube(a+V(0,.012f,.084f),a+V(0,.019f,.103f),.08f,0xc2c4b5,16,.072f);
        }
        m.finish=Enamel;
        m.Bevel(V(0,.129f,.686f),V(.751f,.225f,.621f),.057f,red);
        m.Bevel(V(0,.197f,-.679f),V(.74f,.093f,.481f),.057f,red);
        m.Bevel(V(0,.22f,.249f),V(.49f,.23f,.368f),.057f,red,0,0,-16);
        m.finish=Steel;
        m.Bevel(V(0,.079f,.958f),V(.316f,.344f,.107f),.057f,frame);
        for(int i=0;i<8;i++)m.Block(V(0,-.048f+.035f*i,1.016f),V(.236f,.012f,.022f),0x4c5354);
        for(int i=0;i<5;i++)foreach(int t in new[]{1,-1})
            m.Tube(V(-.485f,.297f,t*(.59f+i*.085f)),V(.485f,.297f,t*(.59f+i*.085f)),.012f,frame);
        m.finish=Rubber;
        m.Bevel(V(0,.28f,-.194f),V(.415f,.167f,.711f),.057f,rubber);
        m.Bevel(V(0,.351f,-.404f),V(.395f,.085f,.271f),.057f,0x362e28,0,0,9);
        for(int j=0;j<8;j++)m.Block(V(0,.363f,.108f-j*.061f),V(.414f,.018f,.041f),0x292629);
        m.finish=Steel;
        m.Tube(V(.208f,0,-.524f),V(.213f,.061f,-1.033f),.054f,iron,18);
        m.Tube(V(.213f,.061f,-1.033f),V(.213f,.061f,-1.051f),.035f,frame,12);
        m.Tube(V(0,.231f,.41f),V(0,.504f,.285f),.054f,iron);
        m.finish=Canvas;
        m.Bevel(V(0,.394f,-.774f),V(.723f,.202f,.308f),.072f,0x6e704c);
        foreach(int h in new[]{1,-1})
            m.Bevel(V(.21f*h,.392f,-.774f),V(.047f,.212f,.318f),.022f,0x2e2e22);
        m.finish=Rubber;
        m.Bevel(V(0,.179f,-1.012f),V(.297f,.11f,.138f),.023f,frame);
        m.finish=Glass;
        m.Bevel(V(0,.182f,-1.078f),V(.251f,.073f,.047f),.013f,0xb52213);
        m.Put(rig.gameObject,paint);
        var bars=G("Bars",rig,V(0,.502f,.286f));
        var v=new Surface(Steel);
        v.Bevel(V(0,.086f,.043f),V(.266f,.17f,.133f),.058f,frame,0,0,48);
        Dial(bars.transform,V(0,.158f,-.021f),48,"Patrol");
        foreach(int h in new[]{1,-1}) Grip(v,h);
        v.Put(bars,paint);
    }
    static void Launch(Transform rig)
    {
        G("Seat",rig,V(-.051f,.144f,-.516f));
        const int milk=0xdbd8c3,teal=0x0a525a,edge=0xa3abac,rim=0x252f35,deck=0x91aba6;
        var m=new Surface();
        // z, half beam, bottom, sheer. Strakes run keel to gunwale on both sides.
        var sections=new[]{
            (-2.051f,.726f,-.14f,.561f),(-1.68f,.806f,-.186f,.552f),(-1.24f,.85f,-.211f,.55f),
            (-.61f,.879f,-.249f,.558f),(0,.881f,-.269f,.576f),(.54f,.851f,-.28f,.624f),
            (1.04f,.771f,-.25f,.68f),(1.511f,.623f,-.189f,.748f),(1.86f,.4f,-.066f,.789f),
            (2.087f,.207f,.115f,.818f),(2.219f,.052f,.369f,.835f),(2.24f,.006f,.511f,.84f)};
        Vector3 Side(int j,int s,int k) {
            var (z,b,low,top)=sections[j];
            var u=new[]{0,.8f,.846f,.917f,.951f,.98f,1,1,.895f,.801f,0};
            var v=new[]{0,.18f,.22f,.51f,.56f,.85f,.94f,1,1,.39f,.39f};
            return V(s*b*u[k],Lerp(low,top,v[k]),z);
        }
        int last=sections.Length-1;
        var strakes=new[]{0x662622,0x702d26,teal,0xb98756,teal,milk,rim,milk,0xc1d4cd,deck};
        foreach(int h in new[]{-1,1}) {
            for(int j=0;j<last;j++)
            {
                m.finish=Enamel;
                for(int k=0;k<10;k++){
                    var a=Side(j,h,k);var b=Side(j,h,k+1);
                    var c=Side(j+1,h,k+1);var d=Side(j+1,h,k);
                    if(h>0)m.Quad(a,b,c,d,strakes[k]);else m.Quad(b,a,d,c,strakes[k]);
                }
                // Thick rub rail and a run of stainless pulpit.
                m.finish=Rubber;m.Tube(Side(j,h,6),Side(j+1,h,6),.035f,rim);
                m.finish=Steel;
                if(j>=5 || j<2){
                    var a=Side(j,h,7);var b=Side(j+1,h,7);
                    float height=j<2?.243f:.299f;
                    if(j%2==1||j==0||j==4)m.Tube(a,a+Vector3.up*height,.015f,edge);
                    m.Tube(a+Vector3.up*height,b+Vector3.up*height,.017f,edge);
                    if(j==1)m.Tube(b,b+Vector3.up*height,.015f,edge);
                }
            }
            m.finish=Enamel;
            for(int k=1;k<=7;k++) {
                var a=Side(0,h,k-1);var b=Side(0,h,k);
                var c=V(0,.538f,-2.051f);
                if(h>0)m.Tri(b,a,c,teal);else m.Tri(a,b,c,teal);
            }
            m.Block(V(.506f*h,.45f,-1.99f),V(.461f,.294f,.144f),milk);
            m.Bevel(V(.588f*h,.418f,-1.16f),V(.258f,.181f,1.47f),.057f,0xc8d6ca);
            m.finish=Timber;
            m.Bevel(V(.58f*h,.529f,-1.16f),V(.256f,.041f,1.476f),.057f,0xb68663);
            m.finish=Steel;
            for(int j=1;j<5;j++) {
                var p=Side(j,h,8);
                m.Tube(p,p+V(.076f*h,.129f,-.055f),.037f,edge,10);
                m.Tube(p+V(.076f*h,.129f,-.055f),p+V(.08f*h,.139f,-.06f),.026f,rim);
            }
            // Cleats, fender lashings and soft vinyl fenders.
            foreach(int j in new[]{1,4,7}) {
                m.finish=Steel;
                var p=Side(j,h,7);
                m.Tube(p,p+V(0,.05f,0),.017f,edge);
                m.Tube(p+V(0,.055f,-.097f),p+V(0,.055f,.097f),.019f,edge);
                p+=V(h*.112f,-.115f,0);
                m.finish=Canvas;
                m.Tube(p,p+V(-h*.112f,.155f,0),.009f,0xc7bb97);
                m.finish=Rubber;
                m.Tube(p,p+V(0,-.062f,0),.033f,teal,12,.089f);
                m.Tube(p+V(0,-.062f,0),p+V(0,-.352f,0),.089f,milk,12);
                m.Tube(p+V(0,-.352f,0),p+V(0,-.431f,0),.089f,teal,12,.029f);
            }
        }
        m.finish=Enamel;
        for(int j=0;j<=5;j++){
            float z=sections[j].Item1;
            float dz=sections[j+1].Item1-z;
            m.Block(V(0,.216f,z+dz*.5f+.004f),V(1.65f*Min(sections[j].Item2,sections[j+1].Item2),.072f,dz),deck);
        }
        for(int j=0;j<16;j++)
            m.Block(V((j-7.5f)*.085f,.258f,-.536f),V(.075f,.014f,2.68f),0xa7b9af);
        // Raised bow casting platform; match native standing deck at +.45.
        for(int j=4;j<10;j++){
            var a=Side(j,1,8);var b=Side(j+1,1,8);
            float y=j<8?.423f:.522f;
            m.Block(V(0,y,(a.z+b.z)*.5f),V((b.x+b.x)*.924f,.053f,b.z-a.z+.004f),milk);
        }
        m.Bevel(V(0,.339f,.018f),V(1.48f,.174f,.048f),.057f,0xc6cfbe);
        m.Bevel(V(0,.456f,.977f),V(.629f,.017f,.704f),.057f,deck);
        m.finish=Steel;
        m.Block(V(0,.47f,1.153f),V(.147f,.019f,.052f),edge);
        m.finish=Enamel;
        m.Bevel(V(0,.335f,-1.368f),V(.817f,.224f,.375f),.057f,milk);
        m.finish=Timber;m.Block(V(0,.493f,-1.368f),V(1.196f,.063f,.43f),0xcc9e76);
        m.finish=Enamel;
        m.Bevel(V(-.3f,.531f,-.128f),V(.43f,.521f,.29f),.057f,milk);
        m.Bevel(V(-.3f,.797f,-.142f),V(.47f,.115f,.322f),.057f,teal,0,0,-9);
        m.finish=Steel;
        var wheel=V(-.3f,.798f,-.429f);
        m.Tube(wheel,wheel+V(0,-.021f,.167f),.035f,rim,14);
        for(int i=0;i<24;i++){
            Vector3 W(int n)=>wheel+Quaternion.Euler(-19,0,n*15)*V(.128f,0,0);
            m.Tube(W(i),W(i+1),.012f,edge);
            if(i%8==0)m.Tube(wheel,W(i),.009f,edge);
        }
        m.finish=Rubber;
        m.Bevel(V(-.258f,.897f,-.242f),V(.322f,.177f,.146f),.057f,0x222829,0,0,52);
        Dial(rig,V(-.259f,.982f,-.301f),52,"Launch");
        m.finish=Canvas;
        m.Coil(V(.469f,.587f,-.839f),.134f,4,0x998565);
        m.Cord(V(.37f,.619f,-.926f),V(.865f,.691f,-.609f),.009f,.084f,0xa2916b);
        m.finish=Rubber;
        m.Cord(V(.156f,.588f,-1.973f),V(.41f,.538f,-1.247f),.012f,.254f,rim);
        m.finish=Steel;
        m.Bevel(V(0,.835f,2.132f),V(.132f,.066f,.082f),.013f,rim);
        m.Bevel(V(0,.873f,2.159f),V(.259f,.072f,.128f),.015f,edge,0,0,8);
        m.finish=Glass;
        for(int i=-2;i<=2;i++)
            m.Block(V(.045f*i,.867f,2.225f),V(.041f,.045f,.018f),0xeee3c4);
        m.finish=Steel;
        for(int i=-3;i<=3;i++)
            m.Block(V(.026f*i,.881f,2.091f),V(.008f,.048f,.013f),0x596669);
        foreach(int side in new[]{-1,1}) {
            var at=V(side*.68f,.692f,1.227f);
            m.finish=Steel;
            m.Cone(at,.059f,.058f,.054f,rim,12);
            m.finish=Glass;
            m.Cone(at+V(0,.058f,0),.068f,.05f,.048f,side<0?0xd63224:0x13946d,12);
            m.finish=Steel;
            m.Cone(at+V(0,.124f,0),.017f,.051f,.043f,edge,12);
        }
        // A folded flotation vest with binding and reflective stripes on the thwart.
        m.finish=Canvas;m.Bevel(V(-.268f,.578f,-1.348f),V(.393f,.124f,.333f),.054f,0xd45321,14);
        for(int j=-1;j<2;j++)m.Bevel(V(-.268f+.088f*j,.58f,-1.348f-.022f*j),
            V(.043f,.132f,.338f),.02f,j==0?0xbbbaa6:0x343734,14);
        m.finish=Enamel;m.Bevel(V(.544f,.443f,-.203f),V(.336f,.371f,.318f),.028f,0xc3cbbd);
        m.Bevel(V(.544f,.63f,-.203f),V(.35f,.056f,.33f),.017f,0x286575);
        m.finish=Steel;
        m.Block(V(.553f,.586f,-.37f),V(.094f,.08f,.027f),edge);
        m.Put(rig.gameObject,paint);
        var t=G("Motor",rig,V(0,.1f,-2.02f));
        var v=new Surface(Steel);
        v.Bevel(V(0,.348f,-.058f),V(.286f,.287f,.238f),.057f,0x45494c);
        v.Tube(V(0,.453f,-.347f),V(0,-.409f,-.413f),.122f,0x333e46,11,.048f);
        v.Block(V(0,-.214f,-.391f),V(.243f,.026f,.396f),0x23242b);
        v.Tube(V(0,-.352f,-.311f),V(0,-.352f,-.634f),.061f,rim,11,.059f);
        for(int j=0;j<3;j++)
            v.Block(V(0,-.352f,-.623f)+Quaternion.AngleAxis(120*j,Vector3.forward)*V(.079f,0,0),
                V(.142f,.074f,.021f),0x939797,8,120*j,18);
        Cowling(v,t.transform);
        v.Put(t,paint);
    }
}
