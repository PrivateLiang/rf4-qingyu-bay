using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using static UnityEngine.Mathf;

public static partial class QingyuArt
{
    // Shapes are in metres. Sweep parallel rings, preserving seams only at
    // sharp angles. Packed meshes carry no game behaviours or colliders.
    const int Milk=0xf7f3df, InkBlue=0x16445d, Cobalt=0x18578c, Brick=0xa03720,
        Copper=0xc07748, Brass=0xf3be62, Nickel=0xdae3e6, Iron=0x373b40, Oak=0xb47840;
    static void Wheel(Surface m,Func<float,float,Vector3> at,Func<float,float,int> tint,int n=48,int layers=15,float corner=57f,bool blend=false)
    {
        int start=m.pts.Count;
        float Unit(int i)=>2*PI*(i%n)/n;
        for(int j=0;j<layers;j++)for(int i=0;i<n;i++){
            float a=Unit(i), b=Unit(i+1), f=(float)j/layers,g=(float)(j+1)/layers;
            m.Quad(at(a,f),at(a,g),at(b,g),at(b,f),tint(a,(f+g)*.5f));
            if(blend) {
                int last=m.cols.Count-4;
                m.cols[last]=C(tint(a,f));m.cols[last+1]=C(tint(a,g));
                m.cols[last+2]=C(tint(b,g));m.cols[last+3]=C(tint(b,f));
            }
        }
        m.Fair(start,corner);
    }

    static void Turn(Surface m,Vector3 c,int dye,int finish,params (float r,float h)[] rings)
    {
        int stop=rings.Length-1;
        Vector3 At(float a,float t) {
            var v=rings[RoundToInt(stop*t)]; float r=Max(v.r,.00005f);
            return c+V(r*Cos(a),v.h,r*Sin(a));
        }
        m.finish=finish;
        Wheel(m,At,(a,t)=>dye,56,stop,48);
    }

    static void Pulp(Surface m,Vector3 mid,Vector3 size,int tone,int n=28,int h=14,float twist=0)
    {
        float v=Cos(twist),s=Sin(twist);
        Wheel(m,(a,t)=>{
            float b=(t-.5f)*3.14f;
            Vector3 p=V(Cos(b)*Cos(a)*size.x,Sin(b)*size.y,Cos(b)*Sin(a)*size.z)*.5f;
            return mid+V(v*p.x+s*p.z,p.y,v*p.z-s*p.x);
        },(a,t)=>tone,n,h);
    }
    static int Dye(int a,int b,float t){
        Color32 c=Color32.Lerp(C(a),C(b),Clamp01(t));
        return (c.r<<16)|(c.g<<8)|c.b;
    }
    // A tube swept along a planar path: the local binormal stays fixed
    // even at the inflection point of a kettle handle or rim.
    static void Sweep(Surface m,Func<float,Vector3> line,Vector3 axis,float radius,int dye,int count=40,int sides=10)
    {
        int start=m.pts.Count;
        Vector3 At(int k,int j){
            float t=(float)k/count;
            // A #16 eyelet advances less than Unity's normalization epsilon
            // per sample. Scale the derivative before normalizing it.
            Vector3 perp=Vector3.Cross((line(t+.0005f)-line(t-.0005f))*1000f,axis).normalized;
            float a=(j%sides)*2*PI/sides;
            return line(t)+radius*(perp*Cos(a)+axis*Sin(a));
        }
        for(int i=0;i<count;i++)for(int j=0;j<sides;j++)
            m.Quad(At(i,j),At(i+1,j),At(i+1,j+1),At(i,j+1),dye);
        m.Fair(start,68);
    }
    static void Rim(Surface m,Vector3 c,float r,float wire,int dye,int n=64)
        =>Sweep(m,t=>c+V(Cos(t*2*PI)*r,0,Sin(t*2*PI)*r),Vector3.up,wire,dye,n,8);

    static void Dish(Surface m,float top,bool deep=false)
    {
        float y=deep?.069f:.019f;
        Turn(m,Vector3.zero,Milk,Enamel,(0,.003f),(.041f,.003f),(.042f,0),(.046f,0),(.047f,.004f),
            (.051f,.005f),(top*.67f,y*.23f),(top*.885f,y*.73f),(top,y),(top-.001f,y+.003f),(top-.005f,y+.003f),
            (top*.848f,y*.74f),(top*.641f,y*.25f),(.041f,.011f),(0,.011f));
        Rim(m,V(0,y+.002f,0),top-.001f,.00195f,InkBlue);
        Rim(m,V(0,y+.003f,0),top-.005f,.00055f,Cobalt);
        Rim(m,V(0,y*.783f,0),top*.912f,.00078f,Cobalt);
        Rim(m,V(0,.003f,0),.046f,.0008f,InkBlue);
    }
    static void Plait(Surface m,Vector3 c,float size,float phase)
    {
        m.finish=Plaster;
        Wheel(m,(a,t)=>{
            float y=1.2f*t;
            float curl=a*17+3.6f*t+phase;
            float pleat=(.085f*Sin(curl)+.023f*Sin(2*curl+.5f))*t*t;
            float r=.57f*Pow(Max(.00005f,Sin((.129f+.871f*t)*PI)),.87f);
            r+=pleat+.008f*Cos(5*a)+.089f*Pow(t,9);
            y+=pleat*.587f-.24f*Pow(t,15);
            return c+size*V(Cos(a)*r,.618f*y,Sin(a)*r);
        },(a,t)=>Dye(0xd5a566,0xffebc1,.87f-.3f*Sin(a*17+3.6f*t+phase)*t*t-.23f*Cos(a*4.6f)*t),102,21);
        m.Cone(c,.003f,.0001f,size*.252f,0xeab676,28);
    }
    static void Dumpling(Surface m,Vector3 c,float angle)
    {
        var rot=Quaternion.Euler(0,angle,0);
        Vector3 At(float u,float a){
            float x=Cos(u*PI),w=Sin(u*PI)*.014f,z=Cos(a);
            float brim=Max(0,Sin(a)-.62f);
            float y=Max(-.0081f,Sin(a)*w+.024f*brim);
            return c+rot*V(.031f*x,y,.012f*x*x+w*z*(1-2*brim)+brim*.0058f*Sin(42*u));
        }
        m.finish=Plaster;
        int l=m.pts.Count;
        for(int i=0;i<40;i++)for(int j=0;j<28;j++){
            float a=(j%28)*PI/14,b=((j+1)%28)*PI/14;
            float x=i*.025f;
            m.Quad(At(x,a),At(x,b),At((i+1)*.025f,b),At((i+1)*.025f,a),
                Dye(0xd4ab73,0xfff0c9,.67f+Sin(a)*.25f+Sin(42*x)*.09f));
        }
        m.Fair(l,68);
    }

    static void Broth(Surface m)
    {
        Dish(m,.094f,true);
        m.finish=Enamel;
        m.Cone(V(0,.057f,0),.002f,.08f,.08f,0xc98e45,64);
        var rand=new System.Random(86);
        float U()=> (float)rand.NextDouble();
        for(int i=0;i<139;i++){
            float a=i*2.399963f+U()*.344f,r=.073f*Sqrt((i+.7f)/139);
            Vector3 p=V(r*Cos(a),.059f+U()*.002f,r*Sin(a));
            if(U()<.127f){
                m.finish=Plaster;
                Pulp(m,p,V(.011f+.006f*U(),.009f,.011f),0xf4d699,14,7,a);
            }else if(i%4==0) {
                m.finish=Enamel;
                Rim(m,p,.0029f,.0011f,i%3==0?0xcade74:0x699441,10);
            }else{
                m.finish=Grass;
                m.Block(p,V(.007f,.0035f,.003f),i%5==1?0xdc4c27:0x36572e,250*U(),2,8);
            }
        }
        foreach(float angle in new[]{.2f,2.82f,4.45f}){
            var turn=Quaternion.Euler(0,angle*Rad2Deg,0);
            var c=turn*V(.045f,.062f,.001f);
            m.finish=Enamel;
            for(int i=0;i<10;i++){
                float h=.357f*i;
                float r=.014f-.00071f*i;
                Pulp(m,c+turn*V(.013f*Cos(h),.0016f*Sin(h),.013f*Sin(h)),
                    V(r,r*.77f,.0079f),i%2==0?0xe16e42:0xf5a462,17,8,angle-h);
            }
        }
    }
    static void Apple(Surface m,Vector3 c,float scale,float variation)
    {
        m.finish=Enamel;
        Vector3 At(float a,float t){
            float beta=(t-.5f)*3.14158f;
            float r=.045f*Cos(beta)*(.94f+.11f*Sin(beta)+.041f*Pow(Abs(Sin(beta)),2)*Sin(5*a+.6f));
            float y=.041f*Sin(beta)-.010f*Pow(t,15)+.005f*Pow(1-t,12);
            return c+scale*V(Cos(a)*r,y,Sin(a)*r);
        }
        int Tint(float a,float t) {
            float blush=(.4f+.6f*Cos(a+variation))*Pow(t,3)+.42f*Pow(1-t,8);
            float streak=.022f*Sin(33*a+2.5f*t)+.024f*Sin(63*a+1.6f*t)+.065f*Cos(5*a-.57f)+.15f*PerlinNoise(4*Cos(a)+14,6*t+Sin(a));
            return Dye(0x95121c,0xffa733,.17f+.16f*Sin(a+variation)+blush+streak);
        }
        int start=m.cols.Count;
        Wheel(m,At,Tint,108,32);
        for(int j=0;j<32;j++)for(int i=0;i<108;i++)for(int k=0;k<4;k++){
            float a=((i+(k>=2?1:0))%108)*PI/54;
            float t=(j+(k==1||k==2?1:0))/32f;
            m.cols[start+4*(j*108+i)+k]=C(Tint(a,t));
        }
        for(int i=0;i<270;i++){
            float a=2.399963f*i,t=.11f+Repeat(.2717f*i,.76f);
            Vector3 p=At(a,t),n=(p-c).normalized;
            m.Tri(p+V(.0004f,0,0),p+V(0,.00045f,0)+n*.00028f,p-V(.0003f,0,0),0xe9b773);
        }
        var twig=c+scale*V(.007f,.05f,0);
        m.finish=Timber;
        m.Tube(c+Vector3.up*(scale*.026f),twig,.0017f,0x775135,10,.00115f);
        m.finish=Grass;
        for(int j=0;j<10;j++){
            Vector3 P(int n,int side){
                float u=n*.1f;
                return twig+V(.04f*u,-.0027f+.004f*Sin(PI*u)-.004f*Abs(side)*Sin(PI*u),.012f*side*Sin(PI*u));
            }
            for(int s=-1;s<=1;s+=2){
                var p=P(j,0);var q=P(j+1,0);var r=P(j+1,s);var z=P(j,s);
                m.Quad(p,q,r,z,0x52612c);m.Quad(z,r,q,p,0x709338);
            }
        }
    }
    static void Galley(Surface m,string key)
    {
        if(key=="soup"){ Broth(m);return; }
        if(key=="apple"){
            Apple(m,V(-.035f,0,.019f),1,.5f);
            Apple(m,V(.046f,0,.015f),.88f,3.27f);
            Apple(m,V(.003f,0,-.045f),.91f,6.1f);
            return;
        }
        if(key=="dumpling") {
            Dish(m,.116f);
            for(int j=0;j<7;j++){
                float a=j*PI*2/7;
                Dumpling(m,V(.077f*Sin(a),.022f,.077f*Cos(a)),a*Rad2Deg);
            }
            Dumpling(m,V(0,.021f,-.025f),20);
            Dumpling(m,V(.001f,.021f,.011f),209);
            return;
        }
        if(key=="bun"){
            m.finish=Timber;
            Turn(m,Vector3.zero,0xbd8849,Timber,(0,0),(.105f,0),(.106f,.002f),(.106f,.043f),(.103f,.044f),(.102f,.042f),(.102f,.008f),(0,.008f));
            for(int i=-9;i<=9;i++){
                float w=2*Sqrt(.0102f-.0001f*i*i);
                m.Block(V(0,.010f,.01f*i),V(w,.003f,.0094f),i%2==0?0xdfa45c:0xf4c283);
            }
            Rim(m,Vector3.up*.038f,.106f,.002f,0xe7b571);
            Rim(m,Vector3.up*.006f,.106f,.002f,0x93552b);
            for(int i=0;i<3;i++){
                float a=i*2*PI/3;
                Plait(m,V(.055f*Cos(a),.011f,.055f*Sin(a)),.078f,i);
            }
            return;
        }
        if(key=="egg"){
            Dish(m,.081f);
            for(int i=0;i<2;i++){
                float x=i==0?-.027f:.027f;
                Wheel(m,(a,t)=>{
                    float b=(t-.5f)*3.14156f,r=.022f*(1-.161f*Sin(b))*Cos(b);
                    return V(x+r*Cos(a),.042f+.03f*Sin(b),r*Sin(a));
                },(a,t)=>Dye(0x682612,0xe6ad6c,.44f+.18f*Sin(4*a+5*t)+.13f*Cos(a*7+t)+.19f*t));
                for(int k=0;k<11;k++){
                    float y=.236f+.049f*k,a=k*(.67f+2*i);
                    Vector3 P(float b,float h){
                        float d=(h-.5f)*PI,r=.0221f*(1-.161f*Sin(d))*Cos(d);
                        return V(x+r*Cos(b),.042f+.03f*Sin(d),r*Sin(b));
                    }
                    var last=P(a,y);
                    for(int u=1;u<12;u++) {
                        var cur=P(a+u*.081f,y+.017f*u+.011f*Sin(3*u));
                        m.Tube(last,cur,.00039f,0x793116,4);last=cur;
                    }
                }
            }
            return;
        }
        if(key=="cake") {
            Dish(m,.102f);
            m.finish=Plaster;
            for(int j=0;j<4;j++){
                var v=V(.014f*Sin(8*j),.022f+.0185f*j,.018f*Cos(5*j));
                Turn(m,v+Vector3.down*.009f,0xd0782a,Plaster,(0,0),(.056f,0),(.062f,.004f),(.063f,.011f),(.059f,.016f),(.046f,.019f),(0,.021f));
                for(int i=0;i<84;i++){
                    float a=i*2.4f, r=.056f*Sqrt((i+1)/84f);
                    Pulp(m,v+V(Cos(a)*r,.012f-.0034f*r/.056f,r*Sin(a)),V(.009f,.003f,.007f),i%4==0?0xb45e27:0xe39635,8,4,a);
                }
            }
            return;
        }
        Mug(m,key);
    }
    static void Mug(Surface m,string kind)
    {
        bool tea=kind=="tea",cocoa=kind=="cocoa";
        int dye=tea?0xe8eddb:cocoa?0x9e3823:0x1a626b;
        int edge=tea?InkBlue:cocoa?0xfbce91:Milk;
        Turn(m,Vector3.zero,dye,Enamel,(0,0),(.034f,0),(.036f,.003f),(.037f,.005f),(.044f,.093f),(.045f,.096f),(.044f,.097f),(.042f,.097f),(.041f,.094f),(.04f,.085f),(0,.085f));
        Rim(m,V(0,.096f,0),.044f,.00185f,edge);
        Rim(m,V(0,.008f,0),.0375f,.00061f,edge);
        Rim(m,V(0,.082f,0),.0433f,.00067f,edge);
        m.finish=Enamel;
        Sweep(m,t=>V(.0365f+.032f*Sin(PI*t)+.0036f*t,.048f-.03f*Cos(PI*t),0),Vector3.forward,.0057f,dye);
        m.Cone(Vector3.up*.085f,.002f,.041f,.0413f,tea?0xaf8421:cocoa?0x603117:0x2a1710,48);
        for(int i=0;i<21;i++){
            float a=2.4f*i;
            if(tea){
                float r=.03f*Sin(i*13.5f);
                Pulp(m,V(r*Cos(a),.08694f,r*Sin(a)),V(.008f,.00054f,.0024f),i%2==0?0x536222:0x8b7e19,10,4,a);
            }else{
                Pulp(m,V(.038f*Cos(a),.08698f,.038f*Sin(a)),V(.003f,.0016f,.004f),cocoa?0xb77a43:0x996535,10,6,a);
            }
        }
        Crest(m,V(0,.046f,.0406f),.015f,edge);
    }
    static void Crest(Surface m,Vector3 c,float r,int shade)
    {
        // Curved enamel medallion with a skiff, mast and two waves.
        Vector3 P(float u,float v)=>c+r*V(u,v, .01f+.075f*v-.183f*u*u);
        void Edge(float u,float v,float x,float y)=>m.Tube(P(u,v),P(x,y),r*.043f,shade,6);
        Edge(-.8f,.035f,.8f,.035f);Edge(-.8f,.035f,-.53f,-.24f);
        Edge(.8f,.035f,.51f,-.24f);Edge(-.51f,-.24f,.51f,-.24f);
        Edge(.12f,.04f,.12f,.94f);Edge(.12f,.94f,-.59f,.2f);
        Edge(.12f,.73f,.55f,.22f);
        for(int i=-8;i<8;i++) Edge(.1f*i,-.46f+.086f*Sin(i),.1f*i+.1f,-.46f+.086f*Sin(i+1));
    }
    static readonly string[] Meals={"bun","dumpling","soup","apple","egg","cake","tea","coffee","cocoa"};
    static string Stem(string key)=>"Quay"+char.ToUpperInvariant(key[0])+key.Substring(1);
    static Material ProduceFinishes()
    {
        var shader=Shader.Find("Qingyu/Merchandise");
        if(!shader||ShaderUtil.ShaderHasError(shader))throw new Exception("Counter shader");
        const int edge=1024;
        var tex=new Texture2D(edge,edge,TextureFormat.RGBA32,true,true){anisoLevel=12,wrapMode=TextureWrapMode.Repeat};
        var pixels=new Color32[edge*edge];
        var h=new float[edge*edge];
        var r=new System.Random(1044);
        float Noise(float x,float y,int size) {
            float X=x*size+71,Y=y*size+61;
            return Lerp(Lerp(PerlinNoise(X,Y),PerlinNoise(X-size,Y),x),
                        Lerp(PerlinNoise(X,Y-size),PerlinNoise(X-size,Y-size),x),y);
        }
        for(int j=0;j<h.Length;j++){
            float x=(j%edge)/(float)edge,y=(j/edge)/(float)edge;
            float coarse=Noise(x,y,10)*.36f+Noise(x,y,48)*.32f+Noise(x,y,136)*.32f;
            h[j]=Clamp01(.5f+(coarse-.5f)*1.19f+.15f*((float)r.NextDouble()-.5f));
        }
        float T(int x,int y)=>h[(x&1023)+edge*(y&1023)];
        for(int i=0;i<h.Length;i++){
            int x=i%edge,y=i/edge;
            pixels[i]=new Color(.5f+2.8f*(T(x-1,y)-T(x+1,y)),.5f+2.8f*(T(x,y-1)-T(x,y+1)),h[i],(float)r.NextDouble());
        }
        tex.SetPixels32(pixels);tex.Apply(true);
        EditorUtility.CompressTexture(tex,TextureFormat.BC7,TextureCompressionQuality.Best);
        tex.Apply(false,false);
        var mat=new Material(shader);
        mat.SetTexture("_Detail",Save("ShopGrain",tex));
        Save("GoodsSurface",mat);
        // Resolve the persisted BC7 resource before the first render as well
        // as the following renders. No pending import should affect lighting.
        AssetDatabase.SaveAssets();
        const ImportAssetOptions sync=ImportAssetOptions.ForceUpdate|ImportAssetOptions.ForceSynchronousImport;
        AssetDatabase.ImportAsset(D+"ShopGrain.asset",sync);
        AssetDatabase.ImportAsset(D+"GoodsSurface.mat",sync);
        var finish=AssetDatabase.LoadAssetAtPath<Material>(D+"GoodsSurface.mat");
        if(!finish.GetTexture("_Detail"))throw new Exception("missing grain");
        return finish;
    }

    // Neutral studio reflection for the baked inventory photos only. Do
    // not serialize it in the material or change the water's probe setup.
    static Cubemap Softbox() {
        const int size=96;
        var sky=new Cubemap(size,TextureFormat.RGBAHalf,true);
        var directions=new[]{Vector3.right,Vector3.left,Vector3.up,Vector3.down,Vector3.forward,Vector3.back};
        for(int side=0;side<6;side++) {
            var f=directions[side];
            var v=side==2?Vector3.forward:side==3?Vector3.back:Vector3.down;
            var u=Vector3.Cross(v,f);
            var pixels=new Color[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++) {
                var r=(f+u*((x+.5f)*2/size-1)+v*((y+.5f)*2/size-1)).normalized;
                var c=Color.Lerp(new Color(.023f,.028f,.031f),new Color(.26f,.3f,.37f),Clamp01(r.y*.57f+.54f));
                float a=Atan2(r.x,r.z);
                float bar=Exp(-Pow(Abs(a-1.08f)*8,4))*Clamp01(1.5f-2*Abs(r.y-.19f));
                float sideLamp=Exp(-Pow(Abs(a+1.98f)*4,4))*Clamp01(1.62f-2.5f*Abs(r.y-.05f));
                float upper=Exp(-Pow(Abs(r.y-.68f)*7,4))*Clamp01(2f-Abs(a-.2f)*1.22f);
                pixels[y*size+x]=c+new Color(1,.958f,.894f)*(bar*3.4f+upper*2.25f)+new Color(.75f,.85f,1)*sideLamp*1.92f;
            }
            sky.SetPixels(pixels,(CubemapFace)side);
        }
        sky.Apply(true,false);
        return sky;
    }
    static void Merchandise(bool proofs)
    {
        var probe=Softbox();
        var prev=RenderSettings.customReflectionTexture;
        var mode=RenderSettings.defaultReflectionMode;
        try{
            RenderSettings.defaultReflectionMode=UnityEngine.Rendering.DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture=probe;
            ShootGoods(proofs);
        } finally {
            RenderSettings.customReflectionTexture=prev;
            RenderSettings.defaultReflectionMode=mode;
            Object.DestroyImmediate(probe);
        }
    }

    static void ShootGoods(bool proofs)
    {
        var coating=ProduceFinishes();
        foreach(var key in Meals.Concat(Chandler).Concat(Poles).Concat(Winches).Concat(Drums).Concat(Lines).Concat(Ends).Concat(Lures).Concat(LiveBaits)){
            var m=new Surface();
            if(Poles.Contains(key))Rod(m,key);
            else if(Winches.Contains(key)||Drums.Contains(key))Winch(m,key);
            else if(Lines.Contains(key))LineTin(m,key);
            else if(Ends.Contains(key))Terminal(m,key);
            else if(Lures.Contains(key))Tackle(m,key);
            else if(LiveBaits.Contains(key))Bait(m,key);
            else if(Meals.Contains(key))Galley(m,key);
            else if(key=="pliers")Pliers(m);
            else if(key=="kettle"||key=="pot"||key=="pan")Cookware(m,key);
            else Supplies(m,key);
            var name=Stem(key);
            var obj=G(name);
            var bounds=new Bounds(m.pts[0],Vector3.zero);
            foreach(var p in m.pts)bounds.Encapsulate(p);
            for(int i=0;i<m.pts.Count;i++)m.pts[i]-=bounds.center;
            // An icon import can rebind an existing project mesh and clear
            // the renderer bounds. Keep the studio copy entirely in memory.
            var mesh=m.Mesh(name,false);
            var filter=obj.AddComponent<MeshFilter>();
            filter.sharedMesh=mesh;
            obj.AddComponent<MeshRenderer>().sharedMaterial=coating;
            Vector3 view=V(.51f,key=="soup"||key=="dumpling"?1.31f:.67f,1).normalized;
            if(Poles.Contains(key))view=V(.02f,.08f,1).normalized;
            if(Winches.Contains(key))view=V(.83f,.34f,1).normalized;
            if(key=="low")view=V(.64f,.87f,1).normalized;
            if(Drums.Contains(key))view=V(.91f,.55f,1).normalized;
            if(Lines.Contains(key))view=V(.57f,.61f,1).normalized;
            if(Ends.Contains(key))view=V(.068f,.117f,1).normalized;
            if(Lures.Contains(key))view=V(.15f,.18f,1).normalized;
            if(key=="mix")view=V(.33f,.21f,1).normalized;
            if(LiveBaits.Contains(key))view=V(.18f,.14f,1).normalized;
            if(key=="pliers")view=V(.25f,.18f,1).normalized;
            if(key=="pan")view=V(.89f,.98f,.74f).normalized;
            if(key=="kettle")view=V(.23f,.48f,1).normalized;
            var orientation=Quaternion.LookRotation(-view);
            var inverse=Quaternion.Inverse(orientation);
            const float margin=.337f;
            Vector2 left=Vector2.one*float.MinValue,right=Vector2.one*float.MaxValue;
            float near=0;
            foreach(var point in m.pts) {
                var q=inverse*point;
                var p=new Vector2(q.x,q.y);
                left=Vector2.Max(left,p-Vector2.one*(margin*q.z));
                right=Vector2.Min(right,p+Vector2.one*(margin*q.z));
                near=Max(near,.005f-q.z);
            }
            var gap=left-right;
            var distance=Max(near,Max(gap.x,gap.y)*.5f/margin);
            var target=orientation*(Vector3)((left+right)*.5f);
            Snap(name+"Icon",target+view*distance,target,43,512,512,true);
            if(proofs)Snap(name+"Quarter",V(.03f,.28f,1).normalized*bounds.size.magnitude*1.25f,Vector3.zero,43,600,600,true);
            Debug.Log("STOCK "+key+" verts="+m.pts.Count+" size="+bounds.size);
            Save(name,mesh);
            filter.sharedMesh=AssetDatabase.LoadAssetAtPath<Mesh>(D+name+".asset");
            if(!filter.sharedMesh||filter.sharedMesh.vertexCount!=m.pts.Count||filter.sharedMesh.bounds.size.sqrMagnitude<=0)
                throw new Exception("invalid studio import "+name);
            Prefab(obj);
        }
    }
    public static void StockStudy()
    {
        prefabs.Clear();Directory.CreateDirectory("Preview");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        paint=AssetDatabase.LoadAssetAtPath<Material>(D+"Satin.mat");
        if(!paint) Finishes(Shader.Find("Qingyu/Coast"));
        KeyLight();
        Merchandise(true);
        Debug.Log("QINGYU_STOCK_OK");
    }
}
