using System;
using System.Linq;
using UnityEngine;
using static UnityEngine.Mathf;

public static partial class QingyuArt
{
    static void Dart(Surface m,bool soft,bool heavy)
    {
        var z=Vector3.forward;
        var y=Vector3.up;
        int back=soft?0x304846:heavy?0x245674:0xa22c22;
        float length=soft?.087f:heavy?.107f:.052f;
        float width=heavy?.0108f:soft?.0067f:.0118f;
        float Width(float t)=>width*Pow(Max(0,Sin(PI*t)),.49f)*Lerp(.53f,1.39f,t);
        Vector3 P(float a,float t) {
            float x=Cos(a)*Width(t);
            float w=soft?.73f:heavy?.47f:.28f;
            float curve=soft?.016f*Pow(1-t,3):heavy?.003f*Sin(t*PI):0;
            return V(x+curve,length*t,Width(t)*Sin(a)*w);
        }
        int pattern(float a,float t) {
            float side=Cos(a);
            if(side<-.52f)return Dye(back,0x182437,Clamp01(-side-.52f));
            if(side<-.31f)return heavy?0x33769b:soft?0x839562:0xf3552b;
            if(side>.61f)return Milk;
            if(heavy&&Frac(t*6+side*.32f)<.18f)return 0x91afbe;
            return Dye(soft?0xbadbaf:Nickel,Milk,t*.66f);
        }
        float Frac(float v)=>v-Floor(v);
        m.finish=soft?12:10;
        Wheel(m,P,pattern,42,48);
        for(int k=0;k<2;k++){
            int s=k*2-1;
            var p=P(PI*s*.5f,.846f);
            foreach(var disc in new[]{(.0028f,Brass),(.00217f,Night),(.00065f,Snow)}){
                p+=z*s*.0003f;
                if(disc.Item2==Snow)p+=V(.0006f,.001f,0);
                Pulp(m,p,V(disc.Item1*2,disc.Item1*2,.00135f),disc.Item2,17,8);
            }
            for(int n=1;n<6;n++){
                float t=.152f+n*.091f;
                var side=P(s*2.15f,t);
                m.finish=9;
                Pulp(m,side,V(.0026f,.0028f,.00138f),heavy?InkBlue:Iron,10,6);
            }
        }
        if(soft){
            var tail=V(.016f,.002f,0);
            m.finish=12;
            Pulp(m,tail,V(.014f,.009f,.0039f),0xf5c451,24,12,-.41f);
            for(int n=0;n<12;n++) {
                float t=.11f+n*.017f;
                var a=P(0,t);var b=P(PI,t);
                var mid=(a+b)/2;
                m.Tube(mid-y*.0007f,mid+y*.0007f,Width(t)*1.017f,0xa5a965,18);
            }
        }else{
            Eyelet(m,V(0,length+.0025f,0),.0041f,Nickel,0,.0007f);
            Eyelet(m,V(0,-.0021f,0),.0043f,Nickel,24,.00068f);
            Eyelet(m,V(0,-.0069f,0),.00392f,Carbon,-46,.00065f);
            for(int n=0;n<3;n++){
                var pose=Quaternion.Euler(0,n*120,0);
                float k=heavy?1.42f:1;
                FishHook(m,n==1?Pewter:Iron,k,V(0,-.0102f,0)+pose*V(.0036f,-.0092f,0)*k,pose);
            }
        }
        m.Pose(0,Quaternion.Euler(0,0,48),Vector3.zero);
    }

    static void Buoy(Surface m,bool clear){
        var axis=Vector3.up;
        Bore(m,Vector3.zero,axis,clear?0xbad8d9:0xf9eacf,12,(-.054f,.0015f),(-.052f,.006f),
            (-.05f,.009f),(-.039f,.0118f),(-.027f,.0119f),(-.011f,.0097f),(.015f,.002f));
        if(!clear){
            Band(m,axis*-.051f,axis*-.113f,.00133f,Carbon,10,24,.00083f);
            Eyelet(m,axis*-.115f,.00155f,Nickel);
            Band(m,axis*-.012f,axis*.016f,.00997f,Brick,9,38,.00233f);
            Band(m,axis*-.016f,axis*-.012f,.01053f,Carbon,9,42,.00998f);
            for(int i=0;i<5;i++)
                Band(m,axis*(.0158f+.019f*i),axis*(.03485f+.019f*i),.0017f,
                    new[]{Carbon,0xf43914,0xf9d656,Carbon,0xff4528}[i],12,18);
        } else {
            Band(m,axis*-.051f,axis*-.061f,.0035f,Nickel);
            Band(m,axis*.015f,axis*.111f,.0024f,0x87bcc4,12,22,.00131f);
            Band(m,axis*.1f,axis*.112f,.00154f,0xff5427,12);
        }
        m.Pose(0,Quaternion.Euler(0,0,42),Vector3.zero);
    }
    static void Plumb(Surface m,bool heavy) {
        var y=Vector3.up;
        var z=Vector3.forward;
        var c=Vector3.zero;
        int dark=heavy?0x536065:0x414644;
        float k=heavy?1.26f:.62f;
        Bore(m,c,y,dark,14,(-.024f,0),(-.023f,.005f),(-.019f,.008f),(-.016f,.01f),
            (heavy?.006f:-.011f,.0105f),(.012f,heavy?.0098f:.0044f),(.018f,.003f),(.019f,0));
        Eyelet(m,y*.0214f,.00361f,Nickel,0,.00086f);
        m.finish=14;
        if(heavy){
            m.Bevel(V(0,-.003f,.00924f),V(.0146f,.014f,.002f),.00091f,dark);
            GaugeMark(m,200,V(0,-.003f,.01033f),.00137f,Nickel);
        }else{
            GaugeMark(m,5,V(0,-.01398f,.01055f),.00245f,Pewter);
        }
        for(int i=0;i<m.pts.Count;i++)m.pts[i]*=k;
        m.Pose(0,Quaternion.Euler(0,0,23),c);
    }
    static void Sieve(Surface m){
        m.finish=10;
        int ink=0x414739;
        float r=.0167f;
        for(int j=0;j<=7;j++){
            float y=.0072f*j;
            Rim(m,V(0,y,0),r,j==0||j==7?.00085f:.00034f,ink,42);
        }
        for(int j=0;j<14;j++){
            float u=PI*j/7;
            var p=V(Cos(u),0,Sin(u))*r;
            m.Tube(p,p+V(0,.0504f,0),.00049f,ink,7);
            m.Tube(p,Vector3.zero,.00049f,ink,7);
        }
        m.finish=14;
        m.Bevel(V(0,.0252f,-.0168f),V(.0168f,.051f,.0058f),.002f,0x383d36);
        GaugeMark(m,5,V(0,.025f,-.0136f),.00382f,Nickel);
        foreach(int s in new[]{-1,1})m.Tube(V(.0167f*s,.05f,0),V(0,.064f,0),.00051f,Pewter,8);
        Eyelet(m,V(0,.067f,0),.0031f,Nickel,0,.00061f);
        m.Pose(0,Quaternion.Euler(-30,37,42),Vector3.zero);
    }
    static void Bells(Surface m) {
        int green=0x44734c;
        m.finish=9;
        foreach(int side in new[]{-1,1}){
            var pivot=V(.005f*side,-.007f,0);
            m.Bevel(pivot,V(.0051f,.026f,.013f),.0023f,green,0,-side*14);
            var head=V(.0113f*side,.018f,0);
            m.finish=10;
            var stem=V(.0041f*side,0,0);
            Sweep(m,t=>Vector3.Lerp(stem,head,t)+V(Cos(t*36),0,Sin(t*36))*.0021f,
                Vector3.forward,.00052f,Nickel,113,7);
            Pulp(m,head,Vector3.one*.0205f,Nickel,42,24);
            Rim(m,head,.0103f,.00068f,Pewter);
            foreach(float t in new[]{-.64f,.64f}) {
                Pulp(m,head+V(.006f*t,.004f,.00863f),Vector3.one*.00272f,Night,13,7);
            }
        }
        Band(m,V(0,-.007f,-.007f),V(0,-.007f,.007f),.004f,Pewter);
        m.Pose(0,Quaternion.Euler(0,0,20),Vector3.zero);
    }

    static void Landing(Surface m) {
        var y=Vector3.up;
        Band(m,-y*.88f,Vector3.zero,.017f,Carbon,13,24,.012f);
        for(int n=0;n<3;n++) Band(m,y*(-.86f+.315f*n),y*(-.816f+.315f*n),.0178f,InkBlue);
        Band(m,-y*.89f,-y*.86f,.0182f,SoftGrip,11);
        Band(m,-y*.055f,y*.061f,.025f,Iron,10);
        Band(m,-y*.071f,-y*.055f,.024f,Copper);
        Vector3 P(float a,float t) {
            float width=1-.26f*t-.65f*t*t*t;
            return V(.242f*Cos(a)*width,.281f+.247f*Sin(a)*width,.294f*t+.085f*t*Sin(a));
        }
        m.finish=10;
        Sweep(m,t=>P(t*PI*2,0),Vector3.forward,.0105f,Nickel,91);
        for(int i=0;i<42;i++) {
            for(int s=0;s<2;s++){
                var p=P(i*2*PI/42,0);
                for(int n=1;n<=16;n++){
                    var q=P((i+n*(s==0?.5f:-.5f))*2*PI/42,n/16f);
                    m.Tube(p,q,.00162f,n%4==0?0x37635e:0x1d3130,4);
                    p=q;
                }
            }
        }
        for(int i=0;i<21;i++)m.Tube(P(i*PI/21,1),P(i*PI/21+PI,1),.0013f,0x1d3130,5);
        m.Pose(0,Quaternion.Euler(15,-20,38),Vector3.zero);
    }

    static void MixParcel(Surface m) {
        // Crimped top, folded gussets and a grain motif on a kraft pouch.
        float A(float x)=>Sign(x)*Pow(Abs(x),.41f);
        float R(float t)=>1-Pow(Abs(2*t-1),3)*.81f;
        m.finish=11;
        Wheel(m,(a,t)=>V(.066f*A(Cos(a))*(1+.05f*t),.175f*t,.032f*A(Sin(a))*R(t)),
            (a,t)=>t>.70f?0x235044:t<.17f?0x923d20:t<.19f?Milk:0xd6ab72,54,32);
        foreach(float end in new[]{0,.175f}){
            m.Bevel(V(0,end,0),V(.143f,.012f,.0128f),.003f,end==0?Brick:0x264639);
            for(int j=0;j<4;j++) m.Block(V(0,end-.0046f+.003f*j,.0066f),V(.137f,.0016f,.0007f),
                end==0?0xb74a29:0x385548);
        }
        for(int j=0;j<3;j++){
            float tilt=(j-1)*.36f;
            var start=V(.014f*(j-1),.048f,.03255f);
            var rot=Quaternion.Euler(0,0,-tilt*Rad2Deg);
            Vector3 P(float x,float y)=>start+rot*V(x,y,-.0022f*Pow((y-.037f)/.042f,2));
            m.Tube(start,P(0,.061f),.0012f,0x704521,8);
            for(int row=0;row<5;row++)foreach(int side in new[]{-1,1}){
                int a=m.pts.Count;
                m.finish=11;
                Pulp(m,Vector3.zero,V(.0069f,.0148f,.0059f),0x966129,13,9);
                m.Pose(a,rot*Quaternion.Euler(0,0,-side*41),P(.0046f*side,.023f+row*.0089f));
            }
        }
    }
    static void Tackle(Surface m,string name)
    {
        switch(name) {
            case "blink":case "jig":case "shad":Dart(m,name=="shad",name=="jig");break;
            case "bob":case "floatcast":Buoy(m,name=="floatcast");break;
            case "pear":case "seasink":Plumb(m,name=="seasink");break;
            case "basket":Sieve(m);break;
            case "bell":Bells(m);break;
            case "net":Landing(m);break;
            case "mix":MixParcel(m);break;
            default: throw new Exception(name);
        }
    }
}
