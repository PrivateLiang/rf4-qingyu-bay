using System;
using System.Linq;
using UnityEngine;
using static UnityEngine.Mathf;

public static partial class QingyuArt
{
    const int Pewter=0x868e93, Snow=0xf3f2e6, Night=0x141e27;
    // Profile is a meridian of a turned part. Keep little chamfers instead
    // of exaggerating highlights to describe the edge in a small icon.
    static void Bore(Surface m,Vector3 c,Vector3 axis,int colour,int finish,
        params (float h,float r)[] knots) {
        var q=Quaternion.FromToRotation(Vector3.up,axis);
        int n=knots.Length-1;
        Vector3 At(float a,float t) {
            var p=knots[RoundToInt(n*t)];
            float r=Max(p.r,.00001f);
            return c+q*V(Cos(a)*r,p.h,Sin(a)*r);
        }
        m.finish=finish;
        Wheel(m,At,(a,t)=>colour,52,n,45);
    }

    static void Roller(Surface m,Vector3 c,Vector3 axis,int ink,int trim,bool tall) {
        var rot=Quaternion.FromToRotation(Vector3.up,axis);
        Vector3 L(float a,float h,float r)=>c+rot*V(r*Cos(a),h,r*Sin(a));
        Bore(m,c,axis,ink,10,(-.021f,0),(-.021f,.022f),(-.019f,.024f),
            (-.006f,.024f),(-.0055f,.0228f),(-.0055f,.016f),(.013f,.016f),
            (.014f,.0227f),(.015f,.0237f),(.017f,.023f),(.017f,0));
        void Stripe(float f,float l,float r,int col) =>
            Band(m,c+axis*f,c+axis*(f+l),r,col,10,52);
        Stripe(-.0203f,.0018f,.02414f,trim);
        Stripe(-.0082f,.00115f,.02406f,Nickel);
        Stripe(-.006f,.0013f,.02384f,trim);
        Stripe(.014f,.0021f,.02388f,trim);
        Stripe(.01605f,.00062f,.02342f,Nickel);
        Stripe(.017f,.0012f,.0142f,Carbon);
        Stripe(.0182f,.00095f,.0136f,trim);
        Stripe(.019f,.0034f,.012f,Iron);
        Stripe(.0223f,.0012f,.008f,ink);
        m.finish=10;
        Pulp(m,c+axis*.0228f,Vector3.one*.0059f,Nickel,20,10);
        for(int i=0;i<20;i++){
            float a=i*2*PI/20;
            var outward=(L(a,0,1)-c).normalized;
            var r=L(a,-.01334f,.0235f);
            Band(m,r,r+outward*.00066f,.00267f,trim,10,16);
            Band(m,r,r+outward*.00079f,.00232f,Night,11,16);
        }
        for(int i=0;i<8;i++){
            float a=i*PI*.25f;
            var p=L(a,.022f,.0095f);
            Band(m,p,p+axis*.0028f,.00172f,Carbon,11,14,.00157f);
        }
        if(tall){
            for(int i=0;i<26;i++)Stripe(-.00475f+.000693f*i,.00058f,.0186f,i%4==0?0x637b67:0x4e6965);
        } else{
            Stripe(.0005f,.0055f,.01616f,Carbon);
            for(int i=0;i<12;i++) {
                float a=i*PI/6;
                m.Tube(L(a,.0019f,.01623f),L(a,.0048f,.01623f),.00032f,Nickel,6);
            }
        }
    }


    static void Crank(Surface m,Vector3 pin,int accent,int tone,float width,bool pair,bool large)
    {
        var z=Vector3.forward;
        var n=V(.86f,-.51f,0);
        Band(m,pin-z*.015f,pin+z*.008f,.0077f,tone);
        Band(m,pin+z*.006f,pin+z*.009f,.0081f,accent);
        for(int i=0;i<(pair?2:1);i++) {
            var elbow=pin+n*(width*.33f)+z*.02f;
            var end=pin+n*width+z*.021f;
            m.finish=10;
            m.Tube(pin+z*.011f,elbow,.0055f,tone,12,.004f);
            m.Tube(elbow,end,.004f,tone,12,.0034f);
            m.Tube(elbow+z*.0038f,end+z*.0033f,.00065f,accent,9);
            Band(m,end-z*.003f,end+z*.015f,.0043f,Nickel);
            Band(m,end+z*.011f,end+z*.014f,.0052f,accent);
            m.finish=11;
            if(large) {
                Pulp(m,end+z*.027f,V(.029f,.028f,.032f),SoftGrip);
                Band(m,end+z*.041f,end+z*.043f,.0061f,accent);
            } else {
                m.Bevel(end+z*.024f,V(.026f,.0105f,.021f),.004f,SoftGrip,0,29);
                Band(m,end+z*.034f,end+z*.036f,.0034f,Pewter);
            }
            n=-n;
        }
        Band(m,pin+z*.009f,pin+z*.017f,.0068f,tone);
        Band(m,pin+z*.017f,pin+z*.0177f,.0046f,Nickel);
        Band(m,pin+z*.0177f,pin+z*.0179f,.0028f,Carbon,11,6);
    }


    static void Spinning(Surface m,int tone,int trim,bool large) {
        var x=Vector3.right;
        var z=Vector3.forward;
        var c=V(.022f,-.022f,0);
        Roller(m,c+x*.029f,x,tone,trim,large);
        var boss=c+V(-.043f,-.012f,0);
        m.finish=12;
        Pulp(m,boss,V(.078f,.04f,.037f),tone,48,23);
        Pulp(m,boss+V(-.024f,-.009f,0),V(.052f,.024f,.031f),tone,32,15);
        m.finish=10;
        Pulp(m,boss+V(-.035f,-.014f,0),V(.037f,.0142f,.0235f),trim);
        for(int i=0;i<2;i++){
            float side=i==0?1:-1;
            var f=boss+z*.0164f*side;
            Band(m,f-z*side*.003f,f+z*side*.0028f,.0147f,trim);
            Band(m,f,f+z*side*.0036f,.0132f,tone);
            Band(m,f+z*side*.0036f,f+z*side*.005f,.0078f,Nickel);
            for(int j=0;j<3;j++){
                float a=j*PI*2/3;
                var bolt=f+V(Cos(a),Sin(a),0)*.01085f+z*side*.0036f;
                Band(m,bolt,bolt+z*side*.0008f,.0012f,Nickel,10,12);
            }
        }
        // Curved neck and reversible reel seat.
        var baseC=V(-.024f,.054f,0);
        m.finish=12;
        Vector3 Arm(float t)=>Vector3.Lerp(baseC,boss,t)-x*.0108f*Sin(t*PI);
        Sweep(m,Arm,z,.006f,tone,24,14);
        Sweep(m,t=>Arm(t)+z*.00587f,z,.00086f,trim,24,7);
        m.Bevel(baseC,V(.074f,.005f,.0154f),.002f,tone);
        Pulp(m,baseC+V(0,-.003f,0),V(.042f,.010f,.014f),tone);
        Bore(m,c,x,tone,12,(-.021f,0),(-.021f,.012f),(-.013f,.020f),
            (-.007f,.026f),(.003f,.026f),(.005f,.022f),(.005f,0));
        Band(m,c+x*.003f,c+x*.005f,.0255f,trim,10,48);
        var radial=V(0,.775f,-.632f).normalized;
        var ort=Vector3.Cross(x,radial);
        var bridge=c+x*.025f;
        for(int i=-1;i<=1;i+=2) {
            var a=c+radial*i*.023f;
            var b=bridge+radial*i*.034f;
            m.finish=12;
            Sweep(m,t=>Vector3.Lerp(a,b,t)+radial*i*.003f*Sin(t*PI),ort,.00495f,tone,13);
            Band(m,b-radial*i*.004f,b+radial*i*.003f,.0068f,tone);
            Band(m,b+radial*i*.003f,b+radial*i*.004f,.0042f,trim);
            Band(m,b+radial*i*.004f,b+radial*i*.0043f,.0023f,Nickel,10,7);
        }
        m.finish=10;
        Sweep(m,t=>bridge+radial*(.034f*Cos(PI*t))+(.026f*x+.034f*ort)*Sin(PI*t),
            (x*.034f-ort*.026f).normalized,.00088f,Nickel,56,9);
        var guide=bridge-radial*.034f;
        Band(m,guide,guide+ort*.009f,.00467f,Carbon);
        Band(m,guide+ort*.009f,guide+ort*.017f,.00362f,trim);
        Band(m,guide+ort*.017f,guide+ort*.019f,.00467f,Iron);
        Crank(m,boss+z*.031f,trim,tone,.052f,false,large);
    }


    static void SeaWinch(Surface m,int tone,int trim,bool bass,bool deep,bool spare) {
        var z=Vector3.forward;
        var c=Vector3.zero;
        float h=bass?.0132f:deep?.025f:.018f;
        float r=bass?.0163f:deep?.032f:.0265f;
        Bore(m,c,z,trim,10,(-h,0),(-h,r),(-h+.0016f,r),(-h+.0027f,.49f*r),
            (h-.0023f,r*.49f),(h-.0015f,r),(h,r),(h,0));
        for(int i=-1;i<=1;i+=2) {
            Band(m,z*h*i,z*i*(h+.002f),r*.76f,Carbon,13);
            Band(m,z*h*i,z*i*(h+.011f),r*.16f,Nickel);
        }
        if(spare)return;
        for(int i=-1;i<=1;i+=2){
            var axis=z*i;
            var mid=axis*(h+.002f);
            if(bass) {
                // Two separate palm plates, tapered toward the line guide.
                // Leave a broad window between them so the spool stays visible.
                float r0=r+.0055f;
                var plate=mid+axis*.006f;
                Vector3 Wall(float a,float t) {
                    float u=Cos(a),v=-Sin(a),s=Sin(PI*t);
                    var f=.87f+.13f*Pow(Max(0,s),.48f);
                    float x=.008f+.039f*u*f;
                    float y=-.0045f+f*(r0*v*(.87f-.28f*u)+.002f);
                    return plate+V(x,y,.0115f*(t-.5f)+.0015f*s);
                }
                m.finish=12;
                Wheel(m,Wall,(angle,t)=> t<.063f||t>.937f?Pewter:tone,56,12);
                for(int n=0;n<56;n++) {
                    float a=n*PI/28, b=(n+1)*PI/28;
                    m.Tri(plate-z*.00575f,Wall(b,0),Wall(a,0),tone);
                    m.Tri(plate+z*.00575f,Wall(a,1),Wall(b,1),tone);
                }
                m.finish=10;
                for(int vent=0;vent<3;vent++){
                    float x=.024f+.0054f*vent;
                    var p=plate+axis*.0058f+V(x,-.0055f,0);
                    m.Bevel(p,V(.00255f,.013f-.002f*vent,.0015f),.00039f,Night,0,-21);
                }
                Band(m,plate-axis*.003f,plate+axis*.01045f,.01765f,tone,12);
            } else {
                Bore(m,mid,axis,tone,10,(0,0),(0,r+.0065f),(.004f,r+.0065f),
                    (.011f,r+.004f),(.013f,r),(.014f,0));
                Band(m,mid+axis*.0031f,mid+axis*.0047f,r+.0067f,trim,10,64);
            }
            var axle=mid+axis*(bass?.016f:.014f);
            Band(m,axle-axis*.002f,axle+axis*.001f,r*.95f,trim);
            Band(m,axle,axle+axis*.0026f,r*.9f,tone,12);
            Band(m,axle,axle+axis*.0035f,r*.43f,trim);

            for(int n=0;n<6;n++){
                float angle=n*PI/3;
                var screw=axle+V(Cos(angle),Sin(angle),0)*r*.726f;
                Band(m,screw+axis*.0025f,screw+axis*.0037f,.00177f,Nickel,10,16);
                Band(m,screw+axis*.0037f,screw+axis*.00398f,.00107f,Night,11,6);
            }
        }
        foreach(float a in new[]{-.4f,-1.91f,.295f,2.507f,3.29f}){
            var point=V(Cos(a),Sin(a),0)*(r+.0035f);
            Band(m,point-z*(h+.007f),point+z*(h+.007f),.00244f,Nickel,10,18);
        }

        m.finish=10;
        m.Bevel(V(.004f,-r-.008f,0),V(.067f,.005f,.014f),.0016f,Iron);
        m.Bevel(V(.003f,-r-.004f,0),V(.025f,.007f,h*2+.016f),.002f,tone);
        m.Bevel(V(r+.006f,-.005f,0),V(.006f,.011f,.0065f),.002f,Nickel);
        var pin=z*(h+.0235f);
        if(bass) {
            m.finish=12;
            var lead=V(.044f,-.0025f,0);
            m.Bevel(V(.029f,.0062f,0),V(.014f,.006f,.037f),.0024f,tone);
            m.Bevel(V(-.026f,.0053f,0),V(.011f,.009f,.036f),.00328f,SoftGrip,0,24);
            for(int i=-1;i<=1;i+=2){
                Band(m,lead-z*.0205f+Vector3.up*(i*.005f),lead+z*.0205f+Vector3.up*(i*.005f),.0013f,Nickel);
            }
            m.finish=10;
            Sweep(m,t=>lead+V(.002f,.0047f*Cos(2*PI*t),.0033f*Sin(2*PI*t)),Vector3.right,.0014f,trim);
            Band(m,V(.026f,.0087f,-.019f),V(.026f,.0087f,.019f),.00083f,trim);
        }
        for(int i=0;i<5;i++){
            var n=V(Cos(i*PI*.4f),Sin(i*PI*.4f),0);
            Band(m,pin,pin+n*.021f,.00316f,trim,10,8,.00255f);
        }
        Crank(m,pin+z*.004f,trim,tone,bass?.042f:.053f,bass,!bass);
    }

    static void Winch(Surface m,string key) {
        bool spare=Drums.Contains(key);
        int style=Array.IndexOf(spare?Drums:Winches,key);
        var finish=new[]{0x243d53,0x333e44,0x144e53,0x253b52,0x2b3139}[style];
        var accent=new[]{0xce9c4d,0xb65427,0xc4ced6,0x94c6cf,0xe2ad4c}[style];
        if(style>=2)SeaWinch(m,finish,accent,style==2,style==4,spare);
        else if(spare)Roller(m,Vector3.zero,Vector3.right,finish,accent,style==1);
        else Spinning(m,finish,accent,style==1);
        float scale=new[]{.94f,1.02f,.94f,1.06f,1.14f}[style];
        for(int i=0;i<m.pts.Count;i++)m.pts[i]*=scale;
    }
}
