using UnityEngine;
using static UnityEngine.Mathf;

// Geometry only. The visible counter and stock have no colliders or scripts.
public static partial class QingyuArt
{
    static void Eaves(Surface m,float w,float h,float f,bool shop,int style,int trim,bool thatch)
    {
        int facia=shop?0x6a5140:0x554332;
        m.finish=Timber;
        for(int i=-4;i<=4;i++)
            m.Block(V(i*w*.106f,h-.061f,f+.135f),V(.091f,.113f,.442f),facia);
        if(!thatch) {
            m.finish=Zinc;
            var from=V(-w*.5f,h-.038f,f+.454f);
            var to=from+V(w,0,0);
            m.Tube(from,to,.065f,0x80827c);
            m.Tube(from,from+V(0,-.25f,-.318f),.053f,0x838783);
            m.Tube(from+V(0,-.25f,-.318f),V(from.x,.072f,f+.136f),.048f,0x81897c);
            for(int i=0;i<3;i++)m.Block(V(from.x,.5f+i*.84f,f+.13f),V(.135f,.053f,.124f),0x524d40);
        }
        m.finish=Enamel;
        foreach(var side in new[]{-1,1}){
            float j=side*w*.281f;
            var shade=shop?chalk:style%3==1?0x83a5a1:0xcabf9b;
            m.Block(V(j,1.019f,f+.059f),V(.986f,.042f,.03f),shade);
            if(!shop && style%3==1) {
                for(int e=-1;e<=1;e+=2) {
                    var p=V(j+e*.711f,1.516f,f+.019f);
                    m.finish=Timber;
                    m.Block(p,V(.281f,1.174f,.073f),trim);
                    for(int i=-4;i<=4;i++)
                        m.Block(p+V(0,i*.116f,.042f),V(.216f,.084f,.044f),0x628580,0,0,-17);
                }
            }
        }
        for(int side=shop?-1:1;side<=1;side+=2)
            DoorLamp(m,V(side*(shop?w*.433f:.771f),shop?1.779f:1.93f,f+.089f));
    }

    static void DoorLamp(Surface m,Vector3 p)
    {
        m.finish=Steel;
        m.Block(p,V(.086f,.199f,.05f),0x283530);
        var top=p+V(0,.061f,.205f);
        m.Tube(p+V(0,.061f,0),top,.018f,0x384039);
        m.Cone(top-V(0,.08f,0),.079f,.137f,.044f,0x374e4e,12);
        m.finish=Opal;
        m.Cone(top-V(0,.217f,0),.133f,.049f,.065f,0xffdfac,10);
        m.finish=Steel;
        m.Cone(top-V(0,.235f,0),.031f,.045f,.068f,0x2b3c39,9);
    }

    static void ServiceBay(Surface m,Transform t,string id,float f,int trim)
    {
        bool market=id=="Shop-Market", office=id=="Shop-Office";
        const int worn=0xb38555, dark=0x604937, bone=0xe3d5b5;
        Vector3 P(float x,float y,float z)=>V(x,y,f+z);
        // Timber lining, two jambs, folding sills and a roll-up blind.
        m.finish=Timber;
        m.Block(P(0,1.55f,-1.111f),V(1.242f,1.38f,.14f),0x876850);
        m.Block(P(0,.517f,-.326f),V(1.236f,1.03f,.925f),dark);
        foreach(int side in new[]{-1,1}) {
            m.Block(P(side*.661f,1.109f,.048f),V(.126f,2.216f,.178f),dark);
            m.Block(P(side*.548f,1.874f,-.915f),V(.061f,.762f,.083f),0x896a49);
            m.finish=Steel;
            m.Tube(P(side*2.26f,1.67f,.087f),P(side*2.26f,1.924f,1.113f),.017f,0x434e49);
            m.Tube(P(side*2.26f,1.911f,.077f),P(side*2.26f,1.924f,1.113f),.014f,0x5e695d);
            m.Tube(P(side*.599f,1.498f,.119f),P(side*.599f,2.144f,.119f),.018f,0x6c5f46);
            m.finish=Timber;
        }
        m.Block(P(0,2.159f,.055f),V(1.259f,.11f,.154f),dark);
        m.Block(P(0,1.738f,-.893f),V(1.174f,.044f,.323f),worn);
        m.Block(P(0,1.435f,-.87f),V(1.174f,.052f,.394f),worn);
        m.Block(P(0,1.026f,.16f),V(1.444f,.079f,.594f),worn);
        for(int j=-5;j<=5;j++)m.Block(P(.107f*j,.528f,.162f),V(.103f,.916f,.065f),j%3==0?Blend(trim,0xd7c5a9,.087f):trim);
        m.Block(P(0,.15f,.185f),V(1.24f,.111f,.085f),dark);
        m.finish=Steel;
        m.Tube(P(-2.409f,1.925f,1.112f),P(2.409f,1.925f,1.112f),.021f,0x797469,8);
        m.finish=Canvas;
        for(int i=0;i<17;i++){
            int tint=i%2==0?trim:0xd6cbb3;
            var p=P(.284f*(i-8),1.9f,1.134f);
            m.Block(p,V(.283f,.108f,.019f),tint);
            m.Tri(p-V(.1415f,.053f,0),p+V(0,-.122f,0),p+V(.1415f,-.053f,0),tint);
        }
        m.finish=Opal;
        m.Block(P(0,2.158f,-.518f),V(.722f,.025f,.09f),0xffedc4);
        // Sills, paper Notices and visible merchandise on the back shelving.
        for(int j=0;j<2;j++)for(int k=0;k<10;k++) {
            int colour=new[]{0x457479,0xc58f51,0xb24830,0xd9c08b,0x483e2b}[(k+3*j)%5];
            float h=.14f+.037f*((k+j)%3);
            var at=P((k-4.5f)*.102f,1.466f+.297f*j,-.797f);
            m.finish=Enamel;
            if(office) {
                m.Block(at+V(0,h*.61f,0),V(.096f,h*1.22f,.152f),colour);
                m.Block(at+V(0,.086f,.077f),V(.062f,.048f,.012f),bone);
            } else {
                m.Cone(at,h,.042f,.042f,colour,8);
                m.Cone(at+V(0,h*.38f,0),h*.3f,.043f,.043f,bone,8);
                m.Cone(at+V(0,h,0),.016f,.045f,.045f,0x4e4534,8);
            }
        }
        if(market) MarketCounter(m,t,f);
        else if(office) PilotOffice(m,t,f);
        else if(id=="Shop-Baker") GalleyCounter(m,t,f);
        else if(id=="Shop-Mechanic") RepairCounter(m,t,f);
        else if(id=="Shop-Rigger") RiggerCounter(m,t,f);
        else TackleWindow(m,t,f);
    }

    static void MarketCounter(Surface m,Transform t,float f)
    {
        // Enamel weighing scale with a steel pan.
        var p=V(-.217f,1.071f,f+.235f);
        m.finish=Enamel;
        m.Bevel(p+V(0,.061f,0),V(.361f,.122f,.287f),.024f,0x567765);
        m.Block(p+V(0,.172f,0),V(.14f,.157f,.129f),0xc6ba9d);
        m.finish=Steel;
        m.Cone(p+V(0,.216f,0),.056f,.112f,.183f,0xc9c7ad,16);
        m.finish=Enamel;
        void Dial(float r,float z,int colour) {
            m.Tube(p+V(0,.148f,z),p+V(0,.148f,z+.031f),r,colour,21);
        }
        Dial(.132f,.062f,0x264949); Dial(.119f,.095f,0xf1e6c9);
        for(int i=-5;i<=5;i++) {
            float a=i*.338f;
            m.Block(p+V(.102f*Sin(a),.148f+.102f*Cos(a),.13f),V(.004f,.018f,.004f),0x262e32,0,-a*Rad2Deg);
        }
        m.Tube(p+V(0,.148f,.136f),p+V(-.028f,.24f,.136f),.004f,0x993429);
        m.finish=Enamel;
        var box=V(.329f,1.071f,f+.172f);
        m.Block(box,V(.474f,.022f,.362f),0xb6c2bb);
        foreach(int s in new[]{-1,1}){
            m.Block(box+V(.233f*s,.036f,0),V(.016f,.077f,.361f),0x446975);
            m.Block(box+V(0,.036f,.172f*s),V(.478f,.077f,.016f),0x48777b);
        }
        for(int i=0;i<4;i++){
            var a=box+V(.009f,.079f,(i-1.5f)*.074f);
            m.Tube(a-V(.121f,0,0),a+V(.09f,0,0),.032f,0xbcc2b5,9,.042f);
            m.Tube(a+V(.089f,0,0),a+V(.156f,0,0),.042f,0x425e68,9,.017f);
            m.Tube(a-V(.126f,0,0),a-V(.188f,0,0),.015f,0x9b673e,5,.033f);
        }
        Board(t,V(0,.622f,f+.201f),.853f,"鲜 鱼 收 购","分 拣   ·   过 秤",0x254b4d);
    }

    static void TackleWindow(Surface m,Transform t,float f)
    {
        var p=V(-.391f,1.07f,f+.21f);
        m.finish=Enamel;
        for(int i=0;i<3;i++) {
            var q=p+V(.151f*i,0,0);
            var colour=new[]{0x854229,0x494a53,0x24716e}[i];
            float ht=i==1?.198f:.097f;
            for(int j=0;j<2;j++){
                m.Cone(q+V(0,j*ht*.5f,0),ht*.5f,.062f,.062f,colour,11);
                m.Cone(q+V(0,j*ht*.5f,0),.014f,.067f,.067f,0xefe4c4,11);
            }
            m.Cone(q+V(0,ht,0),.011f,.064f,.064f,0x333836,11);
        }
        var jar=p+V(.734f,0,0);
        m.Cone(jar,.193f,.074f,.09f,0x93704a,12);
        for(int i=-2;i<=2;i++){
            var foot=jar+V(i*.029f,.186f,.012f*Sin(i*3));
            var tip=foot+V(i*.038f,.31f+.043f*Sin(i*2),.007f);
            m.Tube(foot,tip,.005f,0x37312b,6);
            m.Tube(Vector3.Lerp(foot,tip,.277f),Vector3.Lerp(foot,tip,.61f),.018f,i%2==0?0xdf5625:0xeee7b5,8,.013f);
            m.Tube(Vector3.Lerp(foot,tip,.797f),tip,.006f,0xf59a16,6);
        }
        for(int side=-1;side<=1;side+=2){
            var rack=V(side*2.126f,.08f,f+.258f);
            m.finish=Timber;
            m.Block(rack,V(.354f,.113f,.224f),0x896042);
            m.Block(rack+V(0,.854f,0),V(.354f,.058f,.18f),0x896042);
            for(int i=-1;i<=1;i++){
                var a=rack+V(i*.09f,.043f,0);
                var b=a+V(.024f*i,1.638f-.096f*i,.042f);
                m.finish=Rubber;
                m.Tube(a,b,.015f,0x181b1b,6,.0046f);
                m.finish=Timber;
                m.Tube(a,a+V(0,.425f,0),.022f,0xedae60,7);
                m.finish=Steel;
                for(int j=0;j<4;j++){
                    var g=Vector3.Lerp(a,b,.4f+j*.178f);
                    m.Tube(g,g+V(0,.021f,0),.014f,0xaf9a66,6);
                }
            }
        }
        Board(t,V(0,.622f,f+.201f),.853f,"钓 具   饵 料","近 岸   ·   船 钓",0x543b28);
    }

    static void PilotOffice(Surface m,Transform t,float f)
    {
        m.finish=Timber;
        var p=V(.353f,1.123f,f+.207f);
        m.Block(p,V(.326f,.102f,.263f),0x75482d);
        for(int i=0;i<5;i++){
            float x=(i-2)*.054f;
            m.finish=Enamel;
            m.Block(p+V(x,.102f,0),V(.012f,.123f,.216f),0x57655f);
            m.finish=Canvas;
            m.Block(p+V(x-.023f,.116f,0),V(.037f,.171f+.014f*i,.193f),0xd5be92);
        }
        for(int i=0;i<4;i++){
            var v=p+V(-.632f,i*.033f-.041f,0);
            m.Block(v,V(.34f,.031f,.23f),0xdac5a0,7*i-10);
            m.Block(v+V(0,.017f,0),V(.346f,.005f,.234f),i%2==0?0x6d877c:0x39362c,7*i-10);
        }
        m.finish=Enamel;
        var rail=V(-.843f,.734f,f+.129f);
        m.Block(rail,V(.247f,.437f,.069f),0x2a514d);
        for(int i=-1;i<=1;i++)m.Block(rail+V(0,i*.079f,.038f),V(.163f,.016f,.017f),cream);
        Board(t,V(0,.622f,f+.201f),.853f,"海 图 柜 台","青 屿 湾   ·   导 览",0x974631);
        Board(t,V(0,1.906f,f-.726f),1.02f,"威 海    青 屿 湾","W E I H A I",0x203d4c);
    }
    static void RepairCounter(Surface m,Transform t,float f)
    {
        // A bench vice holds a short section of blank while the guides are wrapped.
        m.finish=Rubber;
        m.Block(V(0,1.074f,f+.173f),V(1.06f,.014f,.47f),0x2c453c);
        m.finish=Enamel;
        var p=V(.263f,1.08f,f+.207f);
        m.Cone(p,.041f,.127f,.096f,0x345262,14);
        m.Bevel(p+V(0,.095f,0),V(.156f,.11f,.219f),.023f,0x375967);
        m.Block(p+V(0,.084f,.102f),V(.113f,.06f,.159f),0x2b4242);
        foreach(int s in new[]{1,-1}){
            m.finish=Steel;
            m.Block(p+V(0,.156f,.066f*s),V(.119f,.092f,.056f),0x5a6662);
            m.Block(p+V(0,.182f,.034f*s),V(.125f,.053f,.046f),0x899593);
            m.Tube(p+V(-.102f*s,.026f,0),p+V(-.102f*s,.055f,0),.013f,0x5b5b59,6);
        }
        m.Tube(p+V(0,.083f,.131f),p+V(0,.083f,.231f),.02f,0x858887,10);
        m.Tube(p+V(-.076f,.019f,.224f),p+V(.085f,.154f,.224f),.007f,0xc5c7b9,9);
        var pole=p+V(0,.186f,0);
        m.finish=Enamel;
        m.Tube(pole+V(-.913f,0,0),pole+V(.526f,0,0),.009f,0x252734,12,.011f);
        for(int i=0;i<4;i++){
            var x=pole+V(-.7f+.366f*i,0,0);
            m.Tube(x,x+V(.064f,0,0),.0118f,0xb88845,10);
            m.Tube(x,x+V(.039f,.024f,0),.0026f,0x5e5b4f);
            m.finish=Steel;
            Vector3 Loop(int j)=>x+V(.041f,.029f+.011f*Cos(j*PI/6),.011f*Sin(j*PI/6));
            for(int j=0;j<12;j++)m.Tube(Loop(j),Loop(j+1),.0019f,0xb2b6b5,5);
        }
        m.finish=Timber;
        var tray=p+V(-.499f,0,0);
        m.Block(tray,V(.441f,.035f,.281f),0x8a5e34);
        for(int i=0;i<5;i++){
            var a=tray+V((i-2)*.071f,.023f,-.038f);
            m.finish=Steel;
            m.Cone(a,.007f,.035f,.035f,0xa8a398,12);
            m.Cone(a+Vector3.up*.069f,.007f,.035f,.035f,0xa8a398,12);
            m.finish=Canvas;
            m.Cone(a+Vector3.up*.007f,.064f,.028f,.028f,new[]{0x93402b,0xd59842,0x445e50,0x293249,0x885c36}[i],16);
        }
        Board(t,V(0,.613f,f+.237f),.862f,"保 养  ·  换 件","REEL   SERVICE",0x303e44);
    }
    static void RiggerCounter(Surface m,Transform t,float f)
    {
        const int bone=0xd9b279;
        m.finish=Canvas;
        for(int i=0;i<3;i++)
            m.Coil(V(-.337f,1.077f+i*.036f,f+.113f),.194f,4,i==1?0xab8d4b:bone);
        var anchor=V(.221f,1.07f,f+.159f);
        m.finish=Timber;
        m.Block(anchor,V(.517f,.023f,.337f),0x684831);
        for(int i=0;i<4;i++) {
            var p=anchor+V((i-1.5f)*.113f,.066f,0);
            m.finish=Canvas;
            m.Tube(p-Vector3.forward*.126f,p+Vector3.forward*.126f,.043f,i%2==0?0x3e6360:0xa4a48c,15);
            m.finish=Steel;
            foreach(int j in new[]{1,-1})
                m.Tube(p+Vector3.forward*.069f*j,p+Vector3.forward*.092f*j,.045f,0xb7a47c,14);
        }
        m.finish=Canvas;
        for(int i=0;i<9;i++) {
            float X(float u)=>1.824f+.422f*u;
            Vector3 Net(float u,float y)=>V(X(u),1.662f-1.19f*y,f+.178f+.097f*y+.045f*Sin(7*y+u));
            float x=(i-4)*.25f;
            foreach(float side in new[]{-1,1}){
                float a=Max(-1,x-.9f),b=Min(1,x+.9f);
                m.Tube(Net(a,.5f+(a-x)*side/1.8f),Net(b,.5f+(b-x)*side/1.8f),.0045f,0xb59567,4);
            }
            if(i%2==0){
                m.Tube(Net(x,0),Net(x,1),.008f,bone);
                m.Cone(Net(x,0),.073f,.046f,.036f,0xd29752);
            }
        }
        Board(t,V(0,.613f,f+.237f),.88f,"绳 索  ·  物 料","COASTAL   SUPPLY",0x385765);
    }
    static void GalleyCounter(Surface m,Transform t,float f)
    {
        m.finish=Timber;
        var centre=V(-.223f,1.066f,f+.154f);
        for(int n=0;n<3;n++) {
            var q=centre+V(0,n*.087f,0);
            m.Cone(q,.084f,.184f,.185f,0xdcae6d,28);
            foreach(float h in new[]{.011f,.068f})
                m.Cone(q+Vector3.up*h,.008f,.188f,.188f,0x865b30,28);
        }
        m.Cone(centre+Vector3.up*.244f,.018f,.19f,.193f,0xa27741,28);
        for(int i=0;i<7;i++) {
            float a=PI*i/3;
            var b=centre+V(i==6?0:.11f*Cos(a),.262f,i==6?0:.11f*Sin(a));
            Bun(m,b);
        }
        m.finish=Enamel;
        for(int j=0;j<3;j++){
            var tea=V(.17f+j*.124f,1.068f,f+.167f);
            m.Cone(tea,.092f,.047f,.051f,0xece0c3,18);
            m.Cone(tea+Vector3.up*.087f,.009f,.053f,.053f,0x235664,18);
            m.Cone(tea+Vector3.up*.093f,.004f,.048f,.048f,0x856031,18);
        }
        Board(t,V(0,.613f,f+.237f),.88f,"海 鲜  ·  茶 点","BREAKFAST   &   TEA",0x983c27);
    }
    static void Bun(Surface m,Vector3 a)
    {
        m.finish=Plaster;
        m.Cone(a,.025f,.034f,.048f,0xffe5ad,16);
        m.Cone(a+Vector3.up*.025f,.025f,.048f,.026f,0xffebc1,16);
        m.Cone(a+Vector3.up*.05f,.006f,.023f,.012f,0xfadbaa,11);
    }
}
