using System;
using System.Linq;
using UnityEngine;
using static UnityEngine.Mathf;

public static partial class QingyuArt
{
    // Align the entrance rather than the centre of a sloping building plot.
    static void Foundation(Transform house,float f) {
        var origin=house.localPosition;
        float top=-100f;
        foreach(float x in new[]{-.93f,0,.93f})foreach(float z in new[]{f-.05f,f+.37f,f+.82f}) {
            Vector3 p=origin+house.localRotation*V(x,0,z);
            top=Max(top,Y(p.x,p.z));
        }
        origin.y=top+.044f;
        house.localPosition=origin;
    }

    static void Stoop(Surface m,Transform house,float f) {
        var p=house.localPosition;
        float Delta(float x,float z) {
            var q=p+house.localRotation*V(x,0,f+z);
            return Y(q.x,q.z)-p.y;
        }
        for(int i=0;i<6;i++){
            float z=.292f+i*.319f, surface=.179f-i*.159f;
            var rise=Delta(0,z);
            if(i>0 && (surface<rise+.032f || TrackDistance(p.x,p.z)<f+z+3.77f))break;
            var baseY=Min(Min(Delta(-.897f,z),Delta(.897f,z)),rise)-.305f;
            Vector3 at=V(0,(baseY+surface)*.5f,f+z);
            Vector3 size=V(1.731f+.076f*i,surface-baseY,.329f);
            m.finish=Granite;
            m.Block(at,size,0xaeafa4);
            m.finish=Cement;
            m.Block(V(0,surface+.018f,f+z),V(size.x+.034f,.036f,.342f),0xccc3ae);
            Hull(house,at+V(0,.018f,0),size+V(.02f,.036f,0));
        }
    }

    // Household details are baked into the cottage renderer. The same house
    // seed always yields the same yard, without consuming the forest RNG.
    static void Courtyard(Surface m,Transform house,float w,float f,int style,int trim,int down)
    {
        var rnd=new System.Random(style*31337+7);
        float Next()=> (float)rnd.NextDouble();
        var origin=house.localPosition;
        var orientation=house.localRotation;
        float GroundAt(float x,float z)
        {
            var pos=origin+orientation*V(x,0,z);
            return Y(pos.x,pos.z)-origin.y;
        }
        bool Clear(float x,float z) {
            var p=origin+orientation*V(x,0,z);
            // The shore road has overhead services on its southern side.
            if(TrackDistance(p.x,p.z)<4.35f || Abs(p.x)<4.2f&&p.z<-10&&p.z>-44)return false;
            float pole=24*Round((p.x-10)/24)+10;
            if(Abs(p.x-pole)<.66f&&Abs(p.z-Road(pole)+6.13f)<.85f)return false;
            return !chart.waterRuntime.dryRects.Any(b=>Abs(p.x+chart.waterRects[0].x-b.x)<b.sx/2+1
                && Abs(p.z+chart.waterRects[0].z-b.z)<b.sz/2+1);
        }
        // Painted enamel house number plate beside the timber door.
        int wall=Dye(0x8b8074,0xc8bdab,Next());
        float radius=w*.5f;
        if(style%3!=0) {
            m.finish=Enamel;
            float x=-down*.903f;
            m.Block(V(x,1.76f,f+.154f),V(.286f,.21f,.031f),0x294f69);
            // Bright baked enamel strokes on the blue address panel.
            int[] glyph={63,6,91,79,102,109,125,7,127,111};
            for(int i=0;i<2;i++){
                int segments=glyph[i==0?style/10:style%10];
                for(int k=0;k<7;k++) {
                    if((segments&(1<<k))==0)continue;
                    bool upright=k!=0&&k!=3&&k!=6;
                    float u=i==0?.046f:-.046f;
                    u+=k==1||k==2?-.027f:k==4||k==5?.027f:0;
                    float v=k==0?.055f:k==3?-.055f:k==6?0:k==1||k==5?.028f:-.028f;
                    m.Block(V(x+u,1.76f+v,f+.173f),upright?V(.011f,.052f,.008f):V(.055f,.011f,.008f),0xefe8d4);
                }
            }
        }
        int activity=style%5;
        for(int j=0;j<2;j++)
        {
            int side=j==0?down:-down;
            float a=side*(1.18f+Next()*.24f),b=side*(radius+.36f);
            float mid=(a+b)*.5f, span=Abs(a-b);
            float front=f+1.21f+.49f*Next();
            if(!Clear(a,front)||!Clear(mid,front)||!Clear(b,front)||
                !Clear(a,f+.62f)||!Clear(b,f+.62f))continue;
            float aY=GroundAt(a,front),bY=GroundAt(b,front),midY=GroundAt(mid,front);
            float hi=Max(Max(aY,bY),midY);
            float lo=Min(Min(aY,bY),midY);
            if(hi>.48f||lo<-.88f||hi-lo>.5f) continue;
            var at=V(mid,hi,front);
            if(j!=0||hi-lo>.2f) {
                if(j!=0 && style%3==1)continue;
                YardWall(m,house,at,span,hi-lo,wall,style+2*j);
                continue;
            }
            switch(activity) {
                case 0: DryingNet(m,house,at,span);break;
                case 1: LeanTo(m,house,at,span,trim);break;
                case 2: YardWall(m,house,at,span,.22f,wall,style);break;
                case 3: TimberStack(m,house,at,span);break;
                case 4: DryingNet(m,house,at,span);break;
            }
        }
    }

    static void YardWall(Surface m,Transform house,Vector3 at,float span,float drop,int tint,int kind) {
        float h=.45f+.133f*(kind%3);
        float y0=-drop-.24f;
        m.finish=Masonry;
        m.Block(at+V(0,(h+y0)*.5f,0),V(span,h-y0,.336f),tint);
        m.finish=Granite;
        int caps=CeilToInt(span/.562f);
        float d=span/caps;
        for(int i=0;i<caps;i++){
            float x=(i+.5f)*d-span*.5f;
            m.Block(at+V(x,h+.049f,0),V(d-.011f,.109f,.411f),
                Dye(0xbdbaab,0xe0d5bd,(i*37+kind*5)%17/17f),i%3-1);
        }
        foreach(int e in new[]{-1,1}){
            var p=at+V(e*(span-.217f)*.5f,0,0);
            m.Block(p+V(0,(h+y0+.23f)*.5f,0),V(.29f,h-y0+.23f,.398f),0x9d988c);
            m.Block(p+V(0,h+.26f,0),V(.37f,.078f,.46f),0xc6c3b2);
        }
        Hull(house,at+V(0,(h+y0+.124f)*.5f,0),V(span,h-y0+.124f,.351f));
    }

    static void DryingNet(Surface m,Transform house,Vector3 at,float span) {
        float w=span*.46f;
        m.finish=Timber;
        foreach(int e in new[]{-1,1}) {
            var p=at+V(e*w,0,0);
            m.Cone(p-Vector3.up*.51f,2.47f,.057f,.039f,0x86694d,9);
            m.finish=Canvas;
            for(int n=0;n<3;n++)
                m.Cone(p+V(0,1.779f+n*.027f,0),.026f,.056f,.058f,0xe4cca5,9);
            m.finish=Timber;
        }
        Vector3 Net(float u,float v)=>at+V((2*u-1)*w,1.8f-.16f*Sin(PI*u)-v*(1.15f+.19f*Cos(PI*3*u)),.046f*Cos(20*u+v*.781f));
        for(int i=0;i<16;i++){
            float a=i/16f,b=(i+1)/16f;
            m.finish=Canvas;
            m.Tube(Net(a,0),Net(b,0),.013f,0xf3d6a1,5);
            if(i%2==0) {
                m.finish=Enamel;
                m.Tube(Net(a+.009f,0),Net(a+.045f,0),.039f,i%4==0?0xc47233:0xd6bc7b,8);
            }
            m.finish=Canvas;
            for(int j=0;j<8;j++) {
                float c=j/8f,d=(j+1)/8f;
                m.Tube(Net(a,c),Net(b,d),.0056f,0x417568,3);
                m.Tube(Net(b,c),Net(a,d),.0056f,0x658a79,3);
            }
        }
        Hull(house,at+V(0,.935f,0),V(span,1.94f,.13f));
    }

    static void TimberStack(Surface m,Transform house,Vector3 at,float span){
        m.finish=Granite;
        m.Block(at-V(0,.13f,0),V(span,.4f,.858f),0xb9b6aa);
        int count=FloorToInt(span/.166f);
        for(int j=0;j<4;j++)
        for(int i=0;i<count-j;i++){
            float x=.16f*(i-(count-j-1)*.5f);
            var p=at+V(x,.152f+j*.139f,.39f+.051f*Sin(32*i+4.2f*j));
            m.finish=Timber;
            m.Tube(p-Vector3.forward*.713f,p,.081f,Dye(0x67442b,0x94683c,(i+7*j)%5*.24f),8);
            m.finish=Plaster;
            m.Tube(p,p+Vector3.forward*.012f,.067f,Dye(0xb4804f,0xefcd93,(3*i+j)%7*.145f),8);
        }
        Hull(house,at+V(0,.169f,0),V(span,.983f,.84f));
    }

    static void LeanTo(Surface m,Transform house,Vector3 at,float span,int paintwork){
        float l=span*.457f;
        m.finish=Timber;
        foreach(int e in new[]{-1,1}){
            var p=at+V(e*l,0,0);
            m.Block(p+V(0,.742f,0),V(.114f,2.58f,.114f),0x865636);
            m.Tube(p+V(0,1.526f,0),p+V(-e*.352f,1.974f,0),.041f,0xb89565,5);
        }
        m.Block(at+V(0,1.95f,0),V(span,.112f,.143f),0x8a6944);
        m.finish=Zinc;
        m.Block(at+V(0,2.152f,-.74f),V(span+.203f,.048f,2.147f),0x93a3a3,0,0,10);
        for(float t=-l;t<l;t+=.155f)
            m.Block(at+V(t,2.185f,-.74f),V(.036f,.036f,2.147f),0xa7b5b3,0,0,10);
        m.finish=Enamel;
        m.Block(at+V(0,1.991f,.314f),V(span+.203f,.105f,.059f),paintwork);
        TimberStack(m,house,at-V(0,0,.497f),span*.79f);
        foreach(int e in new[]{-1,1})Hull(house,at+V(e*l,.817f,0),V(.123f,2.45f,.123f));
    }
}
