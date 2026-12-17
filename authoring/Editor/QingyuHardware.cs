using System;
using UnityEngine;
using static UnityEngine.Mathf;

public static partial class QingyuArt
{
    static readonly string[] Chandler={"pliers","pot","kettle","pan","sandpaper","paint","metal","steel","timber","wood","matches"};

    static void Pliers(Surface m)
    {
        // Offset halves meet only at the hinge. Inset grips and steps
        // on the inner jaw remain discernible in a single material.
        for(int i=-1;i<=1;i+=2){
            m.finish=Steel;
            m.Tube(V(0,0,i*.0005f),V(0,0,i*.0051f),.0103f,Nickel,32);
            m.Bevel(V(.0046f*i,.020f,.001f*i),V(.006f,.036f,.006f),.001f,0xcad2d3,0,-i*2);
            m.Tube(V(.00545f*i,.033f,0),V(.00355f*i,.072f,0),.00384f,Nickel,9,.0015f);
            for(int j=0;j<9;j++)m.Block(V(i*(.0023f-.000025f*j),.050f+j*.00219f,0),V(.0017f,.00072f,.0032f),0x646965);
            Vector3 Arm(float t)=>V(-i*(.007f+.023f*t+.0041f*Sin(PI*t)), -.004f-.097f*t,i*.0011f*(1-t));
            Sweep(m,Arm,Vector3.forward,.0044f,0x84898a,31);
            m.finish=Rubber;
            Sweep(m,t=>Arm(.247f+.764f*t),Vector3.forward,.0086f,0x192327,22);
            Sweep(m,t=>Arm(.263f+.735f*t)+V(-i*.0027f,0,0),Vector3.forward,.0074f,0xd84a1d,24);
            for(int k=0;k<9;k++){
                float t=.58f+.044f*k;
                m.Bevel(Arm(t)+V(-i*.002f,0,.0077f),V(.0102f,.0018f,.0017f),.0006f,0x263234,0,-i*16);
            }
            m.Bevel(Arm(.245f),V(.022f,.012f,.015f),.003f,0xcf4117,0,-i*14);
            Pulp(m,Arm(1),V(.018f,.016f,.017f),0x263033,20,9);
        }
        m.finish=Steel;
        m.Tube(V(0,0,-.0057f),V(0,0,.0057f),.0049f,Iron,24);
        m.Tube(V(0,0,-.0062f),V(0,0,.0062f),.00327f,Nickel,6);
        m.Block(V(0,0,.00625f),V(.0035f,.00082f,.0004f),Iron,0,30);
    }
    static void Cookware(Surface m,string key)
    {
        var o=Vector3.zero;
        bool tea=key=="kettle",fry=key=="pan";
        if(fry){
            Turn(m,o,0x3a3b3e,Zinc,(0,0),(.103f,0),(.112f,.003f),(.119f,.011f),(.136f,.051f),(.137f,.053f),(.134f,.055f),(.131f,.053f),(.116f,.018f),(.106f,.007f),(0,.007f));
            m.finish=Steel; Rim(m,Vector3.up*.052f,.135f,.002f,0xb1b4ab);
            Rim(m,Vector3.up*.002f,.108f,.0018f,0x929391);
            for(int i=-1;i<=1;i+=2){
                m.Tube(V(i*.016f,.035f,.124f),V(i*.010f,.039f,.157f),.006f,Nickel);
                m.Tube(V(i*.016f,.035f,.125f),V(i*.016f,.035f,.119f),.005f,0xc4c5c2,17);
            }
            m.Bevel(V(0,.039f,.159f),V(.033f,.02f,.032f),.005f,0xbcbcb7,0,0,-9);
            m.finish=Timber;
            m.Bevel(V(0,.054f,.242f),V(.032f,.025f,.148f),.011f,0xb17a49,0,0,-11);
            m.finish=Steel;
            for(int i=-1;i<=1;i+=2)
                m.Tube(V(0,.067f+i*.005f,.252f+i*.032f),V(0,.07f+i*.005f,.252f+i*.032f),.0032f,Nickel,16);
            Rim(m,V(0,.068f,.321f),.011f,.0025f,Nickel);
            return;
        }
        int dye=tea?0xe6d8b1:0x496762;
        if(tea) {
            Turn(m,o,dye,Enamel,(0,0),(.085f,0),(.095f,.006f),(.101f,.015f),(.105f,.051f),
                (.104f,.084f),(.10f,.102f),(.089f,.12f),(.067f,.143f),(.062f,.153f),(0,.153f));
            Turn(m,V(0,.154f,0),InkBlue,Enamel,(0,0),(.066f,0),(.068f,.002f),(.067f,.005f),(.059f,.005f),(.054f,.009f),(.041f,.013f),(.019f,.015f),(0,.015f));
            m.Tube(V(.077f,.05f,0),V(.133f,.108f,0),.03f,dye,29,.018f);
            m.Tube(V(.129f,.099f,0),V(.165f,.152f,0),.0185f,dye,29,.013f);
            m.Tube(V(.165f,.152f,0),V(.168f,.156f,0),.0156f,InkBlue,30);
            m.Tube(V(.168f,.156f,0),V(.1685f,.1566f,0),.012f,0x161a14,30);
            Crest(m,V(0,.065f,.106f),.028f,Brick);
            Rim(m,Vector3.up*.014f,.101f,.002f,InkBlue);
            Rim(m,Vector3.up*.115f,.093f,.0013f,Brick);
        }else{
            Turn(m,o,dye,Enamel,(0,0),(.097f,0),(.106f,.007f),(.108f,.012f),(.114f,.117f),(.112f,.12f),(0,.12f));
            Turn(m,V(0,.12f,0),Nickel,Steel,(0,0),(.115f,0),(.117f,.003f),(.115f,.006f),(.108f,.006f),(.104f,.011f),(.076f,.016f),(.02f,.019f),(0,.019f));
            Rim(m,Vector3.up*.009f,.107f,.002f,Nickel);
            Rim(m,Vector3.up*.11f,.114f,.0013f,Brass);
            Crest(m,V(0,.061f,.111f),.03f,Milk);
        }
        m.finish=Rubber;
        var knob=V(0,tea?.167f:.137f,0);
        m.Tube(knob,knob+Vector3.up*.016f,.008f,Iron,16,.013f);
        Pulp(m,knob+Vector3.up*.017f,V(.038f,.017f,.038f),0x2c2621);
        Vector3 cross=tea?Vector3.forward:Vector3.right;
        float h=tea?.119f:.093f;
        m.finish=Steel;
        for(int i=-1;i<=1;i+=2){
            var p=V(0,h,0)+cross*(i*(tea?.091f:.111f));
            m.Tube(p-cross*.008f*i,p+cross*.01f*i,.011f,Nickel,24,.009f);
            m.Tube(p+cross*.01f*i,p+cross*.013f*i,.0061f,Brass,12);
        }
        Vector3 Handle(float t)=>Vector3.up*(h+.135f*Sin(t*PI))+cross*(tea?.099f:.119f)*Cos(t*PI);
        var axis=tea?Vector3.right:Vector3.forward;
        Sweep(m,Handle,axis,.0038f,Nickel,56);
        m.finish=Timber;
        Sweep(m,t=>Handle(.331f+.338f*t),axis,.011f,0xb47b42);
    }

    static void Tin(Surface m,Vector3 p,int dye)
    {
        Turn(m,p,Nickel,Steel,(0,0),(.023f,0),(.024f,.002f),(.024f,.045f),(.023f,.048f),(0,.048f));
        Turn(m,p,dye,Enamel,(.024f,.004f),(.0244f,.005f),(.0244f,.043f),(.024f,.044f));
        Rim(m,p+Vector3.up*.048f,.0214f,.0017f,Nickel);
        m.Cone(p+Vector3.up*.0479f,.0012f,.0187f,.0187f,dye,32);
        Crest(m,p+V(0,.023f,.0245f),.0082f,Milk);
    }
    static void Supplies(Surface m,string kind)
    {
        if(kind=="paint"){
            Tin(m,V(-.025f,0,.026f),Brick);
            Tin(m,V(.025f,0,.026f),0x226092);
            Tin(m,V(0,0,-.02f),0xe09624);
            Tin(m,V(0,.049f,.012f),0x366c60);
        }else if(kind=="steel"){
            m.finish=Steel;
            for(int k=0;k<13;k++)
                Rim(m,V(.0015f*Sin(k),k*.00169f,.001f*Cos(k)),.055f+k*.00029f,.00142f,0xcdcec9,60);
            for(int k=0;k<3;k++){
                float a=2*PI*k/3;
                var p=V(.057f*Cos(a),.011f,.057f*Sin(a));
                Vector3 Link(float t)=>p+V(.009f*Cos(a)*Cos(t),.014f*Sin(t),.009f*Sin(a)*Cos(t));
                Sweep(m,t=>Link(t*2*PI),V(-Sin(a),0,Cos(a)),.00187f,Copper,25,8);
            }
            m.Tube(V(.056f,.003f,0),V(.062f,.002f,.046f),.0014f,Nickel,11);
            m.Tube(V(.062f,.002f,.046f),V(.046f,.001f,.092f),.0014f,Nickel,11);
        }else if(kind=="timber"||kind=="wood"){
            bool fuel=kind=="wood";
            float width=fuel?.044f:.022f, length=fuel?.34f:.18f;
            m.finish=Timber;
            for(int j=0;j<3;j++)for(int i=0;i<4;i++){
                var p=V((i-1.5f)*width,j*width,.014f*Sin(5*j+i));
                int tint=Dye(fuel?0x73452b:0xce9c69,fuel?0xb3885a:0xffebbf,(Sin(i+5*j)+1)*.5f);
                if(fuel){
                    m.Tube(p-Vector3.forward*length*.5f,p+Vector3.forward*length*.5f,width*.49f,tint,8,width*.46f);
                    m.Tube(p+Vector3.forward*length*.5f,p+Vector3.forward*(length*.5f+.0009f),width*.41f,0xd5a66f,9);
                }else m.Bevel(p,V(width*.978f,width*.98f,length),.001f,tint);
            }
            m.finish=Canvas;
            for(int j=-1;j<=1;j+=2){
                float z=j*length*.27f,y=width,r=width*.19f;
                foreach(int k in new[]{-1,1}){
                    m.Bevel(V(0,y+k*1.5f*width,z),V(width*4.09f,r*.58f,r*1.6f),r*.22f,fuel?0x96764f:0x145449);
                    m.Bevel(V(k*2*width,y,z),V(r*.58f,width*3.01f,r*1.6f),r*.22f,fuel?0x96764f:0x145449);
                }
            }
        }else if(kind=="matches"){
            m.finish=Canvas;
            m.Bevel(Vector3.zero,V(.054f,.017f,.034f),.0008f,0x923525);
            m.Block(V(0,.0087f,0),V(.051f,.00071f,.031f),Milk);
            m.Block(V(0,.0091f,0),V(.049f,.00041f,.029f),0x14596e);
            m.Block(V(0,0,.0172f),V(.052f,.015f,.0007f),0x663529);
            m.finish=Timber;
            m.Block(V(.021f,-.006f,0),V(.049f,.003f,.031f),0xeec798);
            m.Block(V(.045f,0,0),V(.001f,.014f,.031f),0xe7c8a2);
            for(int u=-1;u<=1;u+=2)m.Block(V(.021f,0,.0149f*u),V(.049f,.014f,.0012f),0xd19d61);
            for(int i=-5;i<=5;i++){
                var p=V(.0203f,-.002f+.002f*Sin(5*i),i*.00252f);
                m.Block(p,V(.042f,.00188f,.00192f),0xf4d2a1,0,i*3);
                Pulp(m,p+V(.0214f,.00091f*i,0),V(.003f,.0024f,.0027f),0x76221d,10,6);
            }
            m.Tube(V(-.013f,.0096f,0),V(.013f,.0096f,0),.001f,Milk);
            m.Tube(V(.004f,.0097f,-.011f),V(.004f,.0097f,0),.00081f,Milk);
            m.Tube(V(-.009f,.0097f,-.002f),V(.004f,.0097f,-.011f),.00081f,Milk);
        }else {
            bool paper=kind=="sandpaper";
            for(int j=0;j<5;j++){
                m.finish=paper?Sand:Steel;
                m.Bevel(V(.007f*Sin(2*j),j*.0021f,0),V(.15f,.002f,.11f),.00056f,
                    paper?(j%2==1?0x914526:0x494844):0xe6b457,j*6-11);
            }
            m.finish=Canvas;
            m.Block(V(-.028f,.006f,0),V(.033f,.009f,.139f),Milk,3);
            m.Block(V(-.028f,.011f,0),V(.027f,.001f,.132f),paper?0xb54620:0x225966,3);
            for(int i=0;i<3;i++)
                m.Block(V(-.028f,.0117f,.035f+.008f*i),V(.021f,.0007f,.003f),Milk,3);
        }
    }
}
