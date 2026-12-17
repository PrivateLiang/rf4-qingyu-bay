using System;
using System.Linq;
using UnityEngine;
using static UnityEngine.Mathf;

public static partial class QingyuArt
{
    static readonly string[] Poles={"spin","spn2","cast","feed","sea","boat","pole"};
    static readonly string[] Winches={"reel","reel3","low","troll","heavy"};
    static readonly string[] Drums={"spool","reel3spool","lowspool","trollspool","heavyspool"};
    const int Carbon=0x20262f, SoftGrip=0x252428, Cork=0xd9ac75;

    static void Band(Surface m,Vector3 a,Vector3 b,float r,int hue,int finish=10,int sides=32,float end=-1)
    {
        m.finish=finish;
        if(end<0)end=r;
        var rot=Quaternion.FromToRotation(Vector3.up,b-a);
        Wheel(m,(theta,t)=>Vector3.Lerp(a,b,t)+rot*V(Cos(theta),0,Sin(theta))*Lerp(r,end,t),
              (_,t)=>hue,sides,1);
        Vector3 Rad(int k)=>rot*V(Cos((k%sides)*2*PI/sides),0,Sin((k%sides)*2*PI/sides));
        for(int i=0;i<sides;i++){
            var p=Rad(i);var q=Rad(i+1);
            if(r>0)m.Tri(a,a+p*r,a+q*r,hue);
            if(end>0)m.Tri(b,b+q*end,b+p*end,hue);
        }
    }
    partial class Surface {
        public void Pose(int start,Quaternion q,Vector3 shift) {
            for(int i=start;i<pts.Count;i++) {
                pts[i]=q*pts[i]+shift;
                if(smooth.TryGetValue(i,out var n))smooth[i]=q*n;
            }
        }
    }
    // Roll a section around Z. The preview is an independent display
    // assembly. Neither preview nor art joints control the fishing rig.
    static void Rod(Surface m,string key) {
        int k=Array.IndexOf(Poles,key);
        bool trigger=k==2, sea=k==4||k==5, tele=k==6;
        int inlay=new[]{0x0f5373,0x853523,0x207869,0x53477b,0x185785,0xa43024,0x26547e}[k];
        int pin=new[]{Brass,Copper,Nickel,Brass,Nickel,Brass,0x9fe3dc}[k];

        int blank=sea?0x263846:k==1?0x382e35:0x253240;
        float length=new[]{.9f,.9f,.9f,1.03f,1.29f,1.07f,1.12f}[k];
        int sections=tele?1:k==3?3:2;
        float thick=tele?.0119f:sea?.0097f:k==3?.0071f:.0053f;
        float h=sea?.018f:.0147f;
        for(int j=0;j<sections;j++) {
            var origin=V((j-(sections-1)*.5f)*(sea?.067f:.051f),0,0);
            Vector3 P(float u,float x=0,float z=0)=>origin+V(x,u*length,z);
            float T(float u)=>Lerp(thick,tele?.0071f:sea?.0021f:.00112f,(u+j)/sections);
            void Sleeve(float at,float span,float r,int tone,int finish=10,float end=-1)
                => Band(m,P(at),P(at+span),r,tone,finish,28,end);
            void Stripe(float from,float to,int tone,int edge){
                Sleeve(from,to-from,T(from)+.00042f,tone,12,T(to)+.00042f);
                foreach(float at in new[]{from,to-.0015f})Sleeve(at,.00155f,T(at)+.00053f,edge);
            }
            Sleeve(.001f,.999f,T(0),blank,13,T(1));
            if(j==0) {
                float butt=tele?1.08f*h:h;
                int grip=k==0||k==3?Cork:SoftGrip;
                Sleeve(0,.008f,butt*.87f,SoftGrip,11,butt);
                Sleeve(.008f,.014f,butt,SoftGrip,11);
                Sleeve(.022f,.008f,butt,pin);
                Sleeve(.03f,.0022f,butt,InkBlue);
                float lower=sea?.24f:tele?.22f:trigger?.166f:.194f;
                float g=tele?.217f:k==0||trigger?.075f:lower-.035f;
                Sleeve(.032f,g,butt*.985f,grip,grip==Cork?4:11,butt*.87f);
                if(grip==Cork){
                    var noise=new System.Random(9173+k);
                    for(int i=1;i<g/.013f;i++){
                        float u=i*.013f/g, s=butt*Lerp(.986f,.873f,u);
                        Sleeve(.032f+g*u,.0012f,s,0xae794e,4);
                    }
                    for(int i=0;i<230;i++){
                        float a=(float)noise.NextDouble()*2*PI,u=(float)noise.NextDouble();
                        float b=.0008f+(float)noise.NextDouble()*.002f, t=.032f+g*u;
                        var p=P(t)+V(Cos(a),0,Sin(a))*butt*Lerp(.981f,.865f,u);
                        var delta=V(-Sin(a),0,Cos(a))*b;
                        m.Tube(p-delta,p+delta,.00022f,i%5==0?0x835330:0xac7641,4);
                    }
                }
                if(trigger||k==0){
                    Sleeve(.11f,lower-.11f,thick+.001f,inlay,12);
                    Sleeve(.109f,.004f,h*.82f,pin);
                }
                if(!tele) {
                    Sleeve(lower,.026f,h*.93f,grip,11);
                    Sleeve(lower+.026f,.091f,h*.76f,Iron,13);
                    Sleeve(lower+.022f,.006f,h*.97f,pin);
                    m.finish=10;
                    m.Bevel(P(lower+.072f,h*.675f),V(.008f,.08f*length,.012f),.002f,Carbon);
                    foreach(float at in new[]{lower+.032f,lower+.102f}){
                        Sleeve(at,.014f,h*.86f,Nickel);
                        Sleeve(at,.007f,h*.87f,inlay);
                    }
                    if(trigger) {
                        m.finish=11;
                        Sweep(m,t=>P(lower+.048f-.017f*t*t,-h*.59f-.025f*t),Vector3.forward,
                            .0048f,0x303238,15);
                    }
                    for(int r=0;r<12;r++) Sleeve(lower+.116f+.002f*r,.001f,h*.76f,Iron);
                    float upper=lower+.14f;
                    Sleeve(upper-.004f,.017f,h*.9f,Carbon);
                    float grip2=sea?.131f:.053f;
                    Sleeve(upper+.013f,grip2,h*.915f,grip,grip==Cork?4:11,h*.77f);
                    Sleeve(upper+.013f+grip2,.008f,h*.78f,pin,10,T(upper)+.0008f);
                }
                float label=tele?.249f:sea?.551f:.41f;
                Stripe(label,label+.16f,inlay,pin);
                for(int i=0;i<3;i++) Stripe(label+.171f+.019f*i,label+.18f+.019f*i,pin,inlay);
                for(int i=0;i<3;i++){
                    float at=label+.032f+i*.032f;
                    float rad=T(at)+.0006f;
                    Vector3 Flank(float a,float t)=>P(at+t,Sin(a)*rad,Cos(a)*rad);
                    for(int q=-12;q<12;q++){
                        float a=q*.1f,b=(q+1)*.1f;
                        float A(float d)=>.004f*Sin(d*2.6f+i);
                        m.Quad(Flank(a,A(a)),Flank(b,A(b)),Flank(b,A(b)+.004f),Flank(a,A(a)+.004f),pin);
                    }
                }
            } else Stripe(.001f,.038f,inlay,pin);
            if(tele) {
                for(int i=0;i<6;i++){
                    Stripe(.757f+i*.036f,.772f+i*.036f, i%2==0?inlay:Nickel,pin);
                }
                Sleeve(.978f,.025f,T(1)*1.1f,Iron);
                Sleeve(1,.023f,T(1)*.775f,Brick,11);
                continue;
            }
            if(j<sections-1)Stripe(.962f,.999f,inlay,pin);
            if(k==3&&j==2) {
                Sleeve(.731f,.269f,.0024f,0xf5c550,12,.00125f);
                for(int i=0;i<5;i++)Sleeve(.734f+i*.046f,.018f,.00252f-.0002f*i,i%2==0?0xf7531f:Carbon,12);
            }

            float[] stations=j==0?(sea?new[]{.78f,.928f}:new[]{.702f,.931f}):
                j==sections-1?new[]{.14f,.347f,.535f,.697f,.832f,.935f,.994f}:new[]{.157f,.458f,.716f,.915f};
            foreach(float u in stations){
                float p=(j+u)/sections;
                bool top=u>.99f;
                float r=sea?Lerp(.013f,.0062f,p):Lerp(trigger?.0115f:.019f,.0042f,p);
                float x=T(u)+r*(top?1.27f:sea||trigger?1.45f:2.13f);
                var ring=P(u,x);
                Stripe(u-.024f,u,inlay,pin);
                m.finish=10;
                Rim(m,ring,r,sea?.0016f:.00112f,Nickel,28);
                Rim(m,ring,r-.0011f,.00094f,Carbon,28);
                foreach(int sign in new[]{-1,1}) {
                    var to=ring+V(-r*.56f,0,sign*r*.81f);
                    m.Tube(P(u-.021f,T(u)),to,.00111f,Nickel,9);
                    if(sea&&!top)m.Tube(P(u+.019f,T(u)),to,.00111f,Nickel,9);
                }
            }
        }
        m.Pose(0,Quaternion.Euler(0,0,44)*Quaternion.Euler(0,-27,0),Vector3.zero);
    }
}
