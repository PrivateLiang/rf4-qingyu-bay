using System;
using System.Linq;
using UnityEngine;
using static UnityEngine.Mathf;

public static partial class QingyuArt
{
    static readonly string[] Lines={"mono","mono2","braid","cord","fluoro","wire"};
    static readonly string[] Ends={"hook","fine","marine","leader","trail","swivel","shock","dropper"};
    static readonly string[] Lures={"blink","jig","shad","bob","pear","seasink","basket","bell","floatcast","mix","net"};

    // Raised numbers and tide lines are geometry, including the lettering
    // on reels of line. They stay sharp on a rotated close-up.
    static void GaugeMark(Surface m,int number,Vector3 mid,float size,int colour)
    {
        string figures=number.ToString();
        const string alphabet="0123456789";
        foreach(int index in Enumerable.Range(0,figures.Length)){
            int bits=new[]{63,6,91,79,102,109,125,7,127,111}[alphabet.IndexOf(figures[index])];
            for(int bit=0;bit<7;bit++){
                if((bits&(1<<bit))==0)continue;
                int x=new[]{0,1,1,0,-1,-1,0}[bit];
                int y=new[]{2,1,-1,-2,-1,1,0}[bit];
                var p=mid+V(((figures.Length-1)*.5f-index)*3.47f-x,y,0)*size;
                m.Block(p,(x==0?V(1.9f,.39f,.08f):V(.39f,1.8f,.08f))*size,colour);
            }
        }
    }
    static void LineTin(Surface m,string key)
    {
        int i=Array.IndexOf(Lines,key);
        int ink=new[]{0x173852,0x245568,0x123d34,Carbon,0x384f73,0x702e24}[i];
        int colour=new[]{0xef9538,0x95dddb,0x95c95e,Brass,0xf1efe2,0xe9ae74}[i];
        int thread=new[]{0xaed2d4,0xc3d4dc,0x297a68,0x42574a,0xe0dcca,0x898d8c}[i];
        int label=new[]{7,5,20,120,4,0}[i];
        float height=i==3?.0197f:i==5?.0081f:.012f;
        var z=Vector3.forward;
        var c=Vector3.zero;
        var rand=new System.Random(311+i);
        Bore(m,c,z,Carbon,12,(-height-.0034f,0),(-height-.0034f,.041f),(-height-.0014f,.0434f),
            (-height,.0434f),(-height,.029f),(height,.029f),(height,.0434f),
            (height+.0014f,.0434f),(height+.0034f,.041f),(height+.0034f,0));
        Band(m,-z*height,z*height,.03782f,thread,i==5?10:12,64);
        for(int n=0;n<35;n++){
            float x=Lerp(-height,height,n/35f);
            Band(m,z*x,z*(x+height*.038f),.03796f,Dye(thread,Iron,.14f*(float)rand.NextDouble()),i==5?10:12,44);
        }
        var front=z*(height+.00345f);
        Band(m,front-z*.00016f,front,.0401f,colour,9,72);
        Band(m,front,front+z*.00012f,.03881f,ink,9,72);
        m.finish=9;
        for(int j=0;j<3;j++){
            int r=j;
            Vector3 Curve(float t)=>front+V((t-.5f)*.056f,-.014f-r*.00294f+.00154f*Sin(PI*4*t),.00032f);
            Sweep(m,Curve,z,.00048f,j==0?colour:Milk,52,6);
        }
        if(label!=0) GaugeMark(m,label,front+V(0,.005f,.00034f),.0051f,Milk);
        else {
            for(int n=0;n<3;n++) {
                float span=.008f+.0033f*n;
                Sweep(m,t=>front+V(Cos(t*2*PI)*span,.005f+Sin(t*2*PI)*span,.00047f),z,.00075f,Milk);
            }
        }
        for(int n=0;n<48;n++){
            float a=(n-24)*PI/81;
            var p=front+V(Sin(a),Cos(a),0)*.0354f;
            m.Block(p+z*.00031f,V(.00048f,n%6==0?.00331f:.0017f,.00018f),colour,0,-a*Rad2Deg);
        }
        for(int n=0;n<2;n++)m.Block(front+V(0,-.0267f-n*.0027f,.00031f),
            V(n==0?.021f:.016f,.00073f,.00012f),n==0?colour:Nickel);
    }

    static void Eyelet(Surface m,Vector3 p,float r,int ink,float angle=0,float wire=.00048f) {
        var q=Quaternion.Euler(0,angle,0);
        m.finish=10;
        Sweep(m,t=>p+q*V(Cos(t*2*PI),Sin(t*2*PI),0)*r,q*Vector3.forward,wire,ink,30,8);
    }
    static void FishHook(Surface m,int ink,float scale,Vector3 centre,Quaternion rotate,int variant=0) {
        int first=m.pts.Count;
        float top=variant==1?.0052f:.008f,rad=variant==2?.00444f:.0036f;
        Vector3 Arc(float a)=>V(-Cos(a)*rad,-.004f-Sin(a)*rad,0);
        m.finish=10;
        float thickness=variant==2?.00058f:.00039f;
        var left=V(-rad,top,0);
        Band(m,left,Arc(0),thickness,ink,10,14);
        Eyelet(m,left+Vector3.up*.00122f,.00124f,ink,18,thickness);
        float end=PI+(variant==2?.42f:.21f);
        Sweep(m,t=>Arc(t*end),Vector3.forward,thickness,ink,36,12);
        var v=V(-.0015f,variant==1?.004f:.006f,.00063f);
        Band(m,Arc(end),Arc(end)+v,thickness,ink,10,16,.000012f);
        Band(m,Arc(end)+v*.56f,Arc(end)+v*.31f+V(-.00089f,0,0),
            .00026f,ink,10,9,.00003f);
        for(int i=first;i<m.pts.Count;i++)m.pts[i]*=scale;
        m.Pose(first,rotate,centre);
    }
    static void Clip(Surface m,Vector3 origin,float scale,int hue,float rot=0) {
        var first=m.pts.Count;
        m.finish=10;
        var y=Vector3.up;
        var z=Vector3.forward;
        Pulp(m,Vector3.zero,V(.0048f,.007f,.0048f),hue,21,9);
        foreach(int side in new[]{-1,1}) {
            Band(m,y*(.00197f*side),y*(.00261f*side),.0021f,Nickel,10,18);
            Eyelet(m,y*(.0048f*side),.00212f,hue,side==1?17:54);
        }
        Eyelet(m,-y*.00935f,.0035f,Nickel,0);
        m.Tube(V(-.0035f,-.00935f,0),V(-.00274f,-.023f,0),.00048f,hue,9);
        Sweep(m,t=>V(-.00274f*Cos(t*PI),-.023f-.0042f*Sin(t*PI),0),z,.00048f,hue);
        m.Tube(V(.00274f,-.023f,0),V(-.00278f,-.014f,0),.00048f,hue,9);
        m.Tube(V(.0035f,-.00935f,0),V(0,-.02f,0),.00048f,hue,9);
        for(int i=first;i<m.pts.Count;i++)m.pts[i]*=scale;
        m.Pose(first,Quaternion.Euler(0,0,rot),origin);
    }
    static void OffshoreTrace(Surface m,bool shock)
    {
        // Each turn has its own radius and depth. Leave the two ends clear for the crimps.
        float turns=shock?4:2;
        int braid=shock?0x6aa7a2:0xd6e6dc;
        int binding=shock?0xe6a456:0x579eb0;
        float gap=shock?.33f:.59f;
        float Phase(float t)=>gap+t*(turns*2*PI-2*gap);
        Vector3 Wind(float t) {
            float a=Phase(t),r=.036f+.005f*t+.0006f*Sin(2*a);
            return V(Sin(a)*r,Cos(a)*r*(shock?1:.74f),.005f*t);
        }
        m.finish=10;
        Sweep(m,Wind,Vector3.forward,.00064f,braid,(int)(turns*116),10);
        // Striped bindings at the shoulders hold the coil in a packet.
        foreach(int sign in new[]{-1,1}){
            var p=V(.0385f*sign,0,.0025f);
            var y=Vector3.up;
            Band(m,p-y*.0031f,p+y*.0031f,.0045f,binding,10,22);
            for(int i=-1;i<=1;i+=2)
                Band(m,p+y*(i*.00243f-.0003f),p+y*(i*.00243f+.0003f),.0046f,Carbon,10,22);
        }
        for(int tip=0;tip<2;tip++){
            var p=Wind(tip);
            var dir=V(tip==0?-1:1,.32f,0).normalized;
            Band(m,p,p+dir*.008f,.00063f,braid);
            Band(m,p+dir*.001f,p+dir*.006f,.00136f,Pewter,10,16);
            for(int j=0;j<3;j++)
                Band(m,p+dir*(.0014f+j*.0017f),p+dir*(.002f+j*.0017f),.00142f,Nickel);
            var end=p+dir*.010f;
            Eyelet(m,end,.00234f,Nickel,0,.00052f);
            if(!shock && tip==1) Clip(m,end+dir*.0062f,.68f,Pewter,-60);
        }
        m.Pose(0,Quaternion.Euler(7,0,shock?39:124),Vector3.zero);
    }

    static void Terminal(Surface m,string key)
    {
        if(key=="shock"||key=="dropper") {OffshoreTrace(m,key=="shock");return;}
        int i=Array.IndexOf(Ends,key);
        if(i<=2){
            int shade=new[]{0xae8141,0xb6bac2,0x4b535e}[i];
            for(int j=-1;j<2;j++){
                FishHook(m,shade,i==2?1.61f:i==1?.81f:1,V(j*(i==2?.0205f:.0113f),j*.0036f,0),
                    Quaternion.Euler(0,16*j,18),i);
            }
        } else if(i==5)Clip(m,Vector3.zero,1,Pewter,36);
        else {
            bool steel=i==3;
            int tone=steel?Pewter:0xc9dddc;
            int loops=steel?1:3;
            m.finish=10;
            Vector3 Loop(float t){
                float phase=-.28f-t*(2*PI*loops-.56f);
                return V(.033f*Sin(phase),.034f*Cos(phase),.003f*t);
            }
            Sweep(m,Loop,Vector3.forward,.00051f,tone,loops*74,9);
            Band(m,Loop(1),Loop(1)+V(.0056f,-.0016f,0),.00097f,Carbon);
            Band(m,Loop(0),Loop(0)+V(-.0056f,-.0016f,0),.00097f,Carbon);
            Eyelet(m,Loop(0)+V(-.0084f,-.0033f,0),.0038f,Nickel,0);
            Clip(m,Loop(1)+V(.0108f,-.0044f,0),.77f,Pewter,54);
            m.Pose(0,Quaternion.Euler(3,0,138),Vector3.zero);
        }
    }
}
