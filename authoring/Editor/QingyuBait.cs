using System;
using System.Linq;
using UnityEngine;
using static UnityEngine.Mathf;

public static partial class QingyuArt {
    static readonly string[] LiveBaits={"worm","rag","lug","clam","krill","squid","mackerel","herring"};
    static void Worms(Surface m,string key) {
        int tone=key=="worm"?0xa95246:key=="rag"?0x666342:0x703e32;
        int rib=key=="worm"?0xd38270:key=="rag"?0xbf794c:0xc57550;
        int count=key=="worm"?3:2;
        var z=Vector3.forward;
        for(int j=0;j<count;j++){
            int start=m.pts.Count;
            Vector3 Path(float t){
                float a=t*4.97f+j*.44f, w=.014f+.00094f*j;
                return V(w*Cos(a+t*.24f)+.0014f*Sin(12*t),w*2.11f*Sin(a)+.0011f*Cos(t*13),
                    .00084f*Cos(10*t)+.001f*Sin(17*t));
            }
            float Rad(float t){
                float r=key=="lug"?Lerp(.0043f,.0016f,SmoothStep(0,1,InverseLerp(.57f,.76f,t))):key=="rag"?.00281f:.00201f;
                if(key=="worm"&&t>.15f&&t<.32f)r*=1.25f;
                return r*Pow(Max(.000002f,Sin(t*PI)),.19f)*(.958f+.042f*Cos(PI*124*t));
            }
            Vector3 Normal(float t)=>Vector3.Cross(Path(t+.0008f)-Path(t-.0008f),z).normalized;
            m.finish=12;
            Wheel(m,(a,t)=>Path(t)+Rad(t)*(Normal(t)*Cos(a)+z*Sin(a)),(a,t)=>{
                float stripe=.23f*Cos(t*PI*124)+.179f*Cos(a)+.32f;
                if(key=="worm"&&t>.15f&&t<.32f)stripe=.74f;
                return Dye(tone,rib,stripe);
            },14,248,77);
            if(key!="worm")for(int i=3;i<(key=="lug"?37:58);i++){
                float t=i/62f;
                var tangent=Normal(t); var mid=Path(t);
                foreach(int side in new[]{-1,1}) {
                    var p=mid+tangent*side*(Rad(t)+.00137f);
                    m.Tube(mid,p,.00078f,rib,7,.00046f);
                    if(key=="rag"){
                        for(int v=-1;v<=1;v++)
                            m.Tube(p,p+tangent*side*.00178f+V(0,v*.00065f,.00031f),.000187f,0xe8b385,4,.000027f);
                    }
                }
            }
            m.Pose(start,Quaternion.Euler(0,0,33+j*174),V((j-(count-1)*.5f)*.021f,0,j*.0069f));
        }
    }

    static void Shrimps(Surface m) {
        var z=Vector3.forward;
        for(int n=0;n<2;n++) {
            int start=m.pts.Count;
            int shell=n==0?0xb59074:0xaa775e, pale=0xf3d1a8;
            m.finish=12;
            Vector3 Arc(float u)=>V(.028f*(1-Cos(u*1.86f)),-.028f*Sin(u*1.86f),0);
            for(int i=0;i<7;i++) {
                float t=i/7f, w=Lerp(.0113f,.0054f,t);
                int k=m.pts.Count;
                Pulp(m,Vector3.zero,V(w*1.22f,.011f,w),Dye(shell,pale,.33f),26,11);
                Pulp(m,V(0,.0032f,0),V(w*1.13f,.00323f,w*.997f),0xa7634e,20,8);
                m.Pose(k,Quaternion.Euler(0,0,106*t),Arc(t));
                var p=Arc(t);
                for(int s=-1;s<=1;s+=2)
                    m.Tube(p,p+V(.009f,-.0036f,s*.004f),.001f,0xe2b996,7,.00026f);
            }
            for(int i=-1;i<=1;i++){
                int k=m.pts.Count;
                Pulp(m,Vector3.zero,V(.00429f,.0135f,.00273f),i==0?shell:0xcb866a,22,9);
                m.Pose(k,Quaternion.Euler(0,0,108+i*28),Arc(1)+V(0,.0041f*i,0));
            }
            Pulp(m,V(-.0009f,.0109f,0),V(.0159f,.029f,.014f),shell);
            Pulp(m,V(-.0053f,.0113f,0),V(.009f,.029f,.0091f),0x98604d);
            Band(m,V(-.0072f,.019f,0),V(-.011f,.037f,0),.0027f,shell,12,11,.00018f);
            for(int s=-1;s<=1;s+=2) {
                var eye=V(-.002f,.021f,.00474f*s);
                Pulp(m,eye,Vector3.one*.00476f,Night,17,9);
                Pulp(m,eye+V(-.0008f,.00084f,s*.00182f),Vector3.one*.00091f,Milk,10,6);
                Sweep(m,t=>eye+V(-.024f*t-.002f*Sin(t*PI),.034f*Sin(t*PI*.96f),s*t*.005f),z,.00034f,0xb66039);
                for(int i=0;i<5;i++) {
                    var root=V(.003f,.002f+.0035f*i,s*.00242f);
                    Sweep(m,t=>root+V(t*.016f,-.012f*t*t+.004f*t,s*.0049f*t),z,.00051f,pale,9,6);
                }
            }
            m.Pose(start,Quaternion.Euler(0,0,21+n*169),V((n-.5f)*.049f,(n-.5f)*.011f,.017f*n));
        }
    }

    static void ShellBait(Surface m) {
        for(int i=0;i<3;i++) {
            int start=m.pts.Count;
            m.finish=12;
            Wheel(m,(a,t)=>{
                float w=.018f*Pow(Max(.0001f,Sin(t*PI)),.55f)*Lerp(1.2f,.52f,t);
                return V(Cos(a)*w+.0047f*t*t,t*.067f-.034f,Sin(a)*w*.71f);
            },(a,t)=>Dye(Sin(a)>.74f?0x43596a:0x22283a,0x7f8767,.12f*Cos(191*t)+Pow(t,4)*.83f),42,75);
            if(i==2){
                Pulp(m,V(-.001f,-.0064f,.0071f),V(.029f,.049f,.0085f),0xbeaf89,36,16);
                Wheel(m,(a,t)=>{
                    float b=.011f*Pow(Max(.00001f,Sin(PI*t)),.56f);
                    return V((Cos(a)*b+.002f*Sin(9*t)),.044f*t-.029f,.0107f+Sin(a)*b*.53f);
                },(a,t)=>Dye(0x99482b,0xeaa053,.54f+.25f*Sin(a*2)+.12f*Cos(t*38)),36,24,52,true);
                for(int side=-1;side<2;side+=2){
                    Sweep(m,t=>V(.0113f*side*Sin(t*PI),-.025f+.038f*t,.0123f),
                        Vector3.forward,.00124f,0xedb268);
                }
                Pulp(m,V(.0024f,-.016f,.0153f),V(.007f,.010f,.003f),0xedb264);
                for(int j=0;j<12;j++)m.Tube(V(-.0093f,-.011f+j*.00169f,.0143f),V(-.003f,-.013f+j*.00183f,.01478f),.00034f,0xcc7c3b,5);
            }
            m.Pose(start,Quaternion.Euler(0,0,23-22*i),V((i-1)*.026f,(i==1?.015f:0),i*.022f));
        }
    }

    static void Strips(Surface m,string key) {
        bool squid=key=="squid";
        int flesh=squid?0xefe4db:key=="herring"?0xd9aa8d:0xb77661;
        int skin=squid?0xa05859:key=="herring"?0x94a4a3:0x364e5e;
        for(int i=0;i<(squid?6:3);i++){
            int start=m.pts.Count;
            float w=squid?.005f:.012f;
            float length=.067f+.011f*Sin(i*5.23f);
            m.finish=9;
            Wheel(m,(a,t)=>{
                float x=Sign(Cos(a))*Pow(Abs(Cos(a)),.54f);
                float z=Sign(Sin(a))*Pow(Abs(Sin(a)),.28f);
                float width=w*(.43f+.61f*Pow(Max(.0001f,Sin(t*PI*.89f)),.63f));
                float cap=Clamp01(Min(t,1-t)*61);
                return V((x*width+.00045f*Sin(a*9))*cap+.0032f*Sin(i*2+5*t),length*(t-.5f)+.003f*x*cap,
                    z*.003f*cap+.0021f*Sin(i+6*t));
            },(a,t)=>{
                if(Cos(a)>.925f||i==0&&!squid&&Sin(a)>.72f)
                    return Dye(skin,Nickel,.35f+.29f*Sin(t*(squid?90:60)+Cos(a)*4));
                return Dye(flesh,Milk,.18f+.16f*Cos(91*t+5*Abs(Cos(a))));
            },48,104,70,true);
            m.Pose(start,Quaternion.Euler(0,0,15*i-13),V(i*w*1.67f,.018f*Sin(i*4.41f),i*.012f));
        }
    }

    static void Bait(Surface m,string key) {
        if(key=="krill")Shrimps(m);
        else if(key=="clam")ShellBait(m);
        else if(Array.IndexOf(LiveBaits,key)<3)Worms(m,key);
        else Strips(m,key);
    }
}
