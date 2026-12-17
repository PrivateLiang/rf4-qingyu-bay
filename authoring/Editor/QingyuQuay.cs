using UnityEngine;
using static UnityEngine.Mathf;

public static partial class QingyuArt
{
    static void Direction(Transform root,string id,Vector3 pos,float yaw,
        params (int way,string title,string legend,int paint)[] panels)
    {
        var stem=G(id,root,pos);
        var holder=stem.transform;
        holder.localRotation=Quaternion.Euler(0,yaw,0);
        var m=new Surface(Timber);
        float top=.829f+panels.Length*.379f;
        m.Block(V(0,top*.5f,0),V(.139f,top,.139f),0xb3875c);
        m.finish=Steel;
        m.Bevel(V(0,.029f,0),V(.367f,.066f,.367f),.013f,0x515750);
        m.Bevel(V(0,.127f,0),V(.162f,.25f,.162f),.018f,0x575b52);
        m.Bevel(V(0,top,0),V(.175f,.058f,.175f),.014f,0x514e42);
        foreach(int x in new[]{-1,1})foreach(int z in new[]{-1,1})
            m.Cone(V(.143f*x,.062f,z*.143f),.021f,.024f,.024f,0x827664,6);
        for(int i=0;i<panels.Length;i++) {
            var panel=panels[i];
            float y=top-.316f-.379f*i;
            var p=V(panel.way*.126f,y,.115f);
            const int face=0xe2cf9d;
            m.finish=Timber;
            m.Bevel(p,V(1.461f,.352f,.086f),.016f,0xad8b53);
            m.finish=Enamel;
            m.Block(p+V(0,0,.048f),V(1.436f,.333f,.014f),panel.paint);
            int dir=panel.way;
            float u=dir==0?.588f:dir*.588f;
            Board(holder,p+V(-.083f*(dir==0?1:dir),0,.057f),1.131f,panel.title,panel.legend,panel.paint);
            var edge=p+V(u,0,.063f);
            var axis=dir==0?Vector3.up:Vector3.right*dir;
            var across=dir==0?Vector3.right:Vector3.up;
            foreach(int sign in new[]{-1,1}){
                m.Tube(edge+axis*.082f,edge+across*(sign*.068f),.013f,face,6);
                var pin=p+V(.69f*sign,0,.056f);
                m.Tube(pin,pin+V(0,0,.008f),.012f,0xb7b5aa,8);
            }
            m.Tube(edge-axis*.078f,edge+axis*.07f,.013f,face,6);
        }
        Hull(holder,V(0,.363f,0),V(.206f,.73f,.21f));
        Hull(holder,V(0,(top+.62f)*.5f,.11f),V(1.642f,top-.79f,.13f));
        m.Put(stem,paint);
    }
    static void Waymarks(Transform root)
    {
        const int sea=0x234951, lake=0x36534c, brick=0x8c412c, indigo=0x314559;
        Direction(root,"QuaysideDirections",V(2.948f,.55f,1.702f),-12,
            (0,"村道 · 停车场","VILLAGE   /   ATV",lake),
            (-1,"渔具 · 地图 · 绳网","TACKLE   /   MAP   /   GEAR",sea),
            (1,"鱼市 · 小灶 · 维修","MARKET   /   GALLEY   /   REPAIR",brick),
            (1,"小艇泊位","BOAT   LANDING",indigo));
        Direction(root,"InlandDirections",V(1.986f,.55f,-19.17f),0,
            (0,"海巡停车场","SHORE   ROAD   /   ATV",indigo),
            (-1,"松林渔排","PINE   PIER    230 M",lake),
            (1,"蛤蜊湾钓台","CLAM   COVE    110 M",sea));
    }
    static void RingRack(Transform root, string id,Vector3 p,float yaw)
    {
        var post=G(id,root,p);
        post.transform.localRotation=Quaternion.Euler(0,yaw,0);
        var t=post.transform;
        var m=new Surface(Timber);
        m.Block(V(0,.805f,0),V(.103f,1.61f,.103f),0x926840);
        m.finish=Enamel;
        m.Bevel(V(0,1.36f,.027f),V(.784f,.209f,.066f),.015f,0xb8734a);
        Board(t,V(0,1.36f,.061f),.733f,"青 屿 港","QINGYU   /   WEIHAI",0x8b371f);
        m.finish=Steel;
        m.Tube(V(0,1.117f,0),V(0,1.117f,.248f),.023f,0x525654,9);
        m.Bevel(V(0,.04f,0),V(.261f,.08f,.261f),.012f,0x534f44);
        Hull(t,V(0,.677f,.073f),V(.612f,1.354f,.224f));
        m.finish=Rubber;
        int start=m.pts.Count;
        Vector3 rim(int k,float r,float z) {
            float a=PI*k/24;
            return V(r*Cos(a),.858f+r*Sin(a),.15f+z);
        }
        Vector3 torus(int i,int j) {
            float a=j*PI/6;
            return rim(i,.277f+.066f*Cos(a),.062f*Sin(a));
        }
        for(int i=0;i<48;i++)for(int j=0;j<12;j++){
            int paintCode=(i+2)%12<4?0xffeed6:0xe85415;
            m.Quad(torus(i,j),torus(i+1,j),torus(i+1,j+1),torus(i,j+1),paintCode);
        }
        m.Fair(start,48);
        m.finish=Canvas;
        for(int k=0;k<48;k++){
            float radius(int i)=>.331f+.033f*(1-Cos(i*PI/6));
            m.Tube(rim(k,radius(k),0),rim(k+1,radius(k+1),0),.009f,0xdebc86,5);
        }
        m.Coil(V(.154f,.016f,.165f),.184f,4,0xbda689);
        m.Put(post,paint);
    }

    // A curved panel with unevenly gathered diamond meshes. Each length of
    // twine is two crossed facets to keep the thin strands light at a distance.
    static void DriftNet(Transform root,string id,Vector3 p,float heading,float span,int yarn)
    {
        var rack=G(id,root,p);
        rack.transform.localRotation=Quaternion.Euler(0,heading,0);
        var m=new Surface(Timber);
        foreach(int side in new[]{1,-1}){
            var foot=V(side*.5f*span,0,0);
            m.Cone(foot,1.695f,.061f,.049f,0xae7d48,10);
            m.Block(foot+V(0,.066f,0),V(.152f,.132f,.155f),0x735138);
        }
        Hull(rack.transform,V(0,.73f,0),V(span+.117f,1.46f,.28f));
        m.finish=Canvas;
        int slices=CeilToInt(span/.096f)*2;
        const int rows=18;
        Vector3 Loop(int i,int k){
            float u=i/(float)slices,w=k/(float)rows;
            float tide=4*u*(1-u);
            float v=1.572f-.246f*tide-w*(1.122f+.077f*Cos(PI*5*u));
            return V(span*(u-.5f),v,.056f+tide*(.029f*Sin(71*u)+w*.096f*Cos(28*u)));
        }

        void Strand(Vector3 a,Vector3 b) {
            var h=Vector3.Cross(b-a,Vector3.forward).normalized*.00264f;
            var z=Vector3.forward*.00264f;
            m.Quad(a-h,b-h,b+h,a+h,yarn);
            m.Quad(a+h,b+h,b-h,a-h,yarn);
            m.Quad(a+z,b+z,b-z,a-z,yarn);
            m.Quad(a-z,b-z,b+z,a+z,yarn);
        }
        for(int i=0;i<slices;i++){
            for(int j=0;j<rows;j++){
                int a=(i+j)&1;
                Strand(Loop(i,j+a),Loop(i+1,j+1-a));
            }
            m.finish=Canvas;
            m.Tube(Loop(i,0),Loop(i+1,0),.016f,0xb99964,6);
            m.Tube(Loop(i,rows),Loop(i+1,rows),.011f,0x524f3a,5);
            if(i%5==1&&i<slices-4){
                var a=Loop(i,0);
                var b=Loop(i+3,0);
                m.finish=Enamel;
                int tint=i%3==1?0xefe5bd:0xdd5a26;
                var c=Vector3.Lerp(a,b,.29f);var d=Vector3.Lerp(a,b,.76f);
                m.Tube(a,c,.018f,tint,9,.054f);
                m.Tube(c,d,.054f,tint,9);
                m.Tube(d,b,.054f,tint,9,.018f);
                m.finish=Zinc;
                m.Tube(Loop(i,rows),Loop(i+1,rows),.022f,0x61594b,6);
            }
            m.finish=Canvas;
        }
        m.Put(rack,paint);
    }

    static void Dockwork(Transform root) {
        RingRack(root,"Rescue_Berth",V(8.184f,.55f,5.064f),121);
        RingRack(root,"Rescue_West",V(-20.176f,.55f,2.139f),146);
        RingRack(root,"Rescue_Clam",V(102.46f,.55f,36.438f),119);
        RingRack(root,"Rescue_Pine",V(-226.115f,.55f,90.23f),-123);
        DriftNet(root,"Mending",V(-22.479f,.55f,-2.54f),8,2.085f,0x315f56);
        DriftNet(root,"Sunning",V(18.061f,.55f,-2.707f),-6,1.532f,0x765630);
        DriftNet(root,"Rack",V(-22.31f,.55f,2.237f),180,2.59f,0x6b795f);
    }
}
