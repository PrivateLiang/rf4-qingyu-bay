using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;
using static UnityEngine.Mathf;

public static partial class QingyuArt
{
    sealed class Sheet
    {
        internal const int n=2048;
        internal readonly Color32[] paper=new Color32[n*n];
        internal const int carbon=0x473a27, tide=0x203c43, red=0x983c28, ink=0x59492e, white=0xf5e5bd, clay=0xb4714a;
        internal const float scale=n/608f;
        internal static int X(float a)=>RoundToInt(n*.5f+a*scale);
        internal static float U(int x)=>(x-n*.5f)/scale;
        internal static int Deep(float d) {
            if(d<2)return Blend(0xe1e0c8,0xb3cdbd,d/2);
            if(d<5)return Blend(0xb3cdbd,0x93babe,(d-2)/3);
            if(d<10)return Blend(0x93babe,0x75a3b5,(d-5)/5);
            if(d<15)return Blend(0x75a3b5,0x527e9e,(d-10)/5);
            if(d<20)return Blend(0x527e9e,0x436780,(d-15)/5);
            return Blend(0x436780,0x2e4965,(d-20)/7);
        }
        internal void Mark(int x,int y,int tone,float a=1) {
            if(x<0||y<0||x>=n||y>=n)return;
            int i=x+n*y;
            paper[i]=Color32.Lerp(paper[i],C(tone,255),a);
        }
        internal void Fill(int x0,int y0,int w,int h,int tone,float a=1){
            for(int j=y0;j<y0+h;j++)for(int i=x0;i<x0+w;i++)Mark(i,j,tone,a);
        }
        internal void Line(int x1,int y1,int x2,int y2,int tone,int r=0,float a=1){
            int l=Max(1,Max(Abs(x2-x1),Abs(y2-y1)));
            for(int i=0;i<=l;i++)
                Fill(x1+RoundToInt((x2-x1)*i/(float)l)-r,y1+RoundToInt((y2-y1)*i/(float)l)-r,1+r*2,1+r*2,tone,a);
        }
        internal void Rect(int x,int y,int w,int h,int tone,int px=1){
            Fill(x,y,w,px,tone); Fill(x,y+h-px,w,px,tone);
            Fill(x,y,px,h,tone); Fill(x+w-px,y,px,h,tone);
        }
        internal void Disc(int x,int y,int r,int tone,float opacity=1){
            for(int j=-r;j<=r;j++)for(int i=-r;i<=r;i++)
                if(i*i+j*j<=r*r)Mark(x+i,y+j,tone,opacity);
        }
        static int Band(float h)=>h>0?1+(int)(h/5):h>-2?0:h>-5?-1:h>-10?-2:h>-15?-3:h>-20?-4:h>-25?-5:-6;
        internal void Coastline(){
            var bands=new int[n];
            for(int j=0;j<n;j++){
                int prior=0;
                for(int i=0;i<n;i++){
                    float x=U(i),z=U(j),h=Y(x,z);
                    int a=Band(h);
                    float grade=(Y(x+.6f,z-.34f)-h);
                    float brush=PerlinNoise(x*.059f,z*.043f);
                    int col=h<=0?Deep(-h):Blend(0xe5d4ae,0x939c64,Ease((h-.37f)/6)*(.77f+.71f*(brush-.51f)));
                    if(h>12)col=Blend(col,0xae976e,(h-12)/40);
                    if(a!=prior||a!=bands[i]){
                        bool coast=(a>0)!=(prior>0)||(a>0)!=(bands[i]>0);
                        col=coast?carbon:Blend(col,h<0?tide:ink,h<0?.574f:.48f);
                    }
                    prior=a;bands[i]=a;
                    paper[j*n+i]=C(Blend(col,grade>0?0x413621:white,Min(.32f,Abs(grade)*.26f)),255);
                }
            }
        }
        internal void Lanes() {
            foreach(bool option in new[]{false,true}) {
                int l=option?-178:-286,r=option?172:286;
                int Yp(int x)=>X(option?Climb(U(x)):Road(U(x)));
                for(int j=0;j<3;j++)for(int x=X(l);x<X(r);x++){
                    int m=Yp(x);
                    if(j==2&&x%15>8)continue;
                    Line(x,m,x+1,Yp(x+1),j==0?ink:j==1?0xe4cda8:0xa37649,j==0?5:j==1?4:0);
                }
            }
            foreach(var p in homes) {
                int x=X(p.x),y=X(p.z);
                Fill(x-10,y-6,22,15,ink);
                Fill(x-8,y-4,18,11,clay);
                Line(x-8,y+1,x+9,y+1,white);
            }
            foreach(var d in chart.waterRuntime.dryRects){
                int x=X(d.x-436-d.sx*.5f),y=X(d.z-392-d.sz*.5f);
                int w=RoundToInt(d.sx*scale),h=RoundToInt(d.sz*scale);
                Fill(x,y,w,h,0xc4a376);
                Rect(x,y,w,h,carbon);
            }
            foreach(var p in chart.pointsOfInterest.Where(o=>o.kind=="shop"||o.kind=="market"||o.kind=="workshop")){
                int x=X(p.position[0]-436),y=X(p.position[2]-392);
                Fill(x-8,y-15,17,14,0x7d4431);
                Line(x-8,y-8,x+8,y-8,white);
            }
            for(int j=0;j<4;j++) {
                int x=X(-112+3*j), y=X(87+12.71f*j);
                Line(x,y,x+163,y-24,carbon);
                for(int i=0;i<14;i++)Disc(x+RoundToInt(i*12.5f),y-RoundToInt(i*1.89f),3,ink);
            }
            var rnd=new System.Random(3249);
            for(int i=0;i<3702;i++){
                int x=rnd.Next(70,n-70),y=rnd.Next(70,n-70);
                float u=U(x),v=U(y);
                if(Y(u,v)<2.85f||TrackDistance(u,v)<10||PerlinNoise(u*.038f,v*.027f)<.466f)continue;
                int tone=0x51592d;
                Line(x,y-4,x,y+4,tone);
                Line(x-3,y-2,x,y+5,tone);
                Line(x+3,y-2,x,y+5,tone);
            }
        }
        internal void Navigation(){
            // The HUD rotates with heading. Omit fixed type, plate borders and
            // folded-paper effects. Keep the full, uninterrupted x/z projection.
            foreach(var p in chart.pointsOfInterest){
                if(p.kind!="shop"&&p.kind!="workshop"&&p.kind!="market")continue;
                int x=X(p.position[0]-436), y=X(p.position[2]-392);
                int fill=p.kind=="workshop"?red:p.kind=="market"?tide:p.id=="office"?0x435135:clay;
                Fill(x-8,y-15,17,14,fill);
                Rect(x-8,y-15,17,14,white,1);
                Line(x-4,y-8,x+4,y-8,white,1);
                Line(x,y-12,x,y-4,white,1);
            }
            foreach(var v in chart.waterRuntime.transport.vehicles)
                Symbol(X(v.x-436),X(v.z-392),v.kind=="skiff"?2:0);
            var chartTex=new Texture2D(n,n,TextureFormat.RGBA32,true){
                wrapMode=TextureWrapMode.Clamp,anisoLevel=4,filterMode=FilterMode.Trilinear};
            chartTex.SetPixels32(paper);chartTex.Apply(true,false);
            File.WriteAllBytes("Preview/Navigation.png",chartTex.EncodeToPNG());
            EditorUtility.CompressTexture(chartTex,TextureFormat.BC7,TextureCompressionQuality.Best);
            Save("Navigation",chartTex);
            prefabs.Add(D+"Navigation.asset");
        }

        static int DockX(float x)=>RoundToInt(346+9.58f*x);
        static int DockY(float z)=>RoundToInt(513+9.58f*z);
        static readonly Dictionary<string,string> abbr=new Dictionary<string,string> {
            {"galley","小灶"},{"office","管理处"},{"market","鱼市"},
            {"netloft","绳网行"},{"boatyard","维修铺"},{"outfit","渔具社"}
        };

        void PortKey(){
            Fill(75,354,543,337,0xeadbb8,.99f);
            Rect(75,354,543,337,carbon,3);
            Rect(83,362,527,321,ink);
            Fill(93,389,506,233,0x9dbfc0);
            Rect(93,389,506,233,ink,1);
            foreach(var d in chart.waterRuntime.dryRects){
                float u=d.x-436,v=d.z-392;
                if(Abs(u)>25)continue;
                int l=DockX(u-d.sx*.5f), r=DockX(u+d.sx*.5f);
                int b=Max(390,DockY(v-d.sz*.5f)),t=DockY(v+d.sz*.5f);
                Fill(l,b,r-l,t-b,0xdac49d);Rect(l,b,r-l,t-b,ink);
            }
            foreach(var p in chart.pointsOfInterest.Where(p=>abbr.ContainsKey(p.id))) {
                int x=DockX(p.position[0]-436),y=DockY(p.position[2]-392);
                Fill(x-25,y-44,51,43,clay);
                Rect(x-25,y-44,51,43,carbon);
                Line(x-25,y-22,x+24,y-22,0xefd2a4,1);
                Fill(x-7,y-10,15,10,white);
                Line(x,y-44,x,424,ink);
            }
            int beam=DockX(-15.4f);
            Disc(beam,509,14,white);Disc(beam,509,11,red);Disc(beam,509,6,white);
            Disc(346,584,6,white);Disc(346,584,4,red);
            foreach(var vessel in chart.waterRuntime.transport.vehicles.Where(v=>v.kind=="skiff"))
                Symbol(DockX(vessel.x-436),DockY(vessel.z-392),2);
            Line(574,631,574,666,ink,1);
            Line(565,649,574,666,ink,2);Line(583,649,574,666,ink);
        }
        internal void Symbol(int a,int b,int icon){
            if(icon==2){
                Disc(a,b,14,white);Disc(a,b,12,tide);
                Line(a,b-8,a,b+5,white,1);
                Line(a-4,b+2,a+4,b+2,white,1);
                Disc(a,b+6,3,white);Disc(a,b+6,1,tide);
                for(int s=-1;s<=1;s+=2) {
                    Line(a,b-8,a+6*s,b-4,white,1);
                    Line(a+6*s,b-4,a+6*s,b-2,white,1);
                }
            } else if(icon==0) {
                Disc(a,b,12,white);Disc(a,b,10,red);
                Line(a-3,b-6,a-3,b+6,white,1);
                Line(a-3,b+6,a+3,b+6,white,1);
                Line(a+3,b+5,a+4,b+1,white,1);
                Line(a-2,b,a+3,b,white,1);
            } else if(icon==3) {
                Disc(a,b,8,white);Disc(a,b,6,red);Disc(a,b,2,white);
            } else {
                Line(a,b,a,b+31,white,2);
                Line(a,b,a,b+31,carbon,1);
                Disc(a,b,3,red);
                for(int i=0;i<25;i++)
                    Line(a+i+2,b+16+i/4,a+i+2,b+31-i/3,red);
            }
        }
        internal void Border(){
            const int b=41;
            for(int i=1;i<10;i++){
                int g=RoundToInt(i*n*.1f);
                Line(b,g,n-b,g,carbon,0,.5f);
                Line(g,b,g,n-b,carbon,0,.5f);
            }
            for(int side=0;side<=1;side++){
                int y=side==0?0:n-b;
                Fill(0,y,n,b,0xe2cea3);Fill(y,0,b,n,0xe2cea3);
                for(int j=0;j<100;j++){
                    int x=RoundToInt(j*n*.01f),colour=j%2==0?carbon:white;
                    if(x<=b||x>=n-b-20)continue;
                    int edge=side==0?b-7:n-b;
                    Fill(x,edge,21,7,colour);Fill(edge,x,7,21,colour);
                }
            }
            foreach(int i in new[]{7,32,40,44})Rect(i,i,n-i*2,n-i*2,carbon,i==7?2:1);
        }
        internal void Labels(Action<string,float,float,int,int,float> t){
            for(int i=0;i<10;i++){
                float s=n*(i+.5f)*.1f;
                foreach(int edge in new[]{20,n-20}){
                    t(((char)(65+i)).ToString(),s,edge,21,carbon,0);
                    t((10-i).ToString(),edge,s,21,carbon,0);
                }
            }
            t("青 屿 港    /    码 头 详 图",342,651,26,carbon,0);
            t("北",544,651,21,ink,0);
            t("村 道    ↓",346,375,19,ink,0);
            foreach(var p in chart.pointsOfInterest.Where(o=>abbr.ContainsKey(o.id)))
                t(abbr[p.id],DockX(p.position[0]-436),410,18,carbon,0);
            t("泊 位",529,578,20,tide,0);
            t("北 栈 桥",238,584,18,tide,0);
            t("灯 塔",150,565,18,tide,0);
            t("岸钓",753,103,22,carbon,0);
            t("泊位",960,103,22,carbon,0);
            t("上岸处",1170,103,22,carbon,0);
            t("四轮车",1386,103,22,carbon,0);
            t("距 离   /   米",1399,253,21,ink,0);
            t("威海  ·  青屿湾",342,238,54,carbon,0);
            t("W E I H A I     /     Q I N G Y U    B A Y",344,177,21,ink,0);
            t("黄 海 北 部      ·      水 深 图",341,112,24,carbon,0);
            t("水 深   /   米",794,253,26,carbon,0);
            int i0=0;
            foreach(int d in new[]{0,2,5,10,15,20,25})
                t(d.ToString(),668+70*i0++,166,22,ink,0);
            t("0",1228,166,21,ink,0);t("50",1396,166,21,ink,0);
            t("100 米",1568,166,21,ink,0);
            t("北",1812,298,28,carbon,0);
            t("N",1812,88,21,ink,0);
            t("青 屿 港",X(-12),X(-66),29,carbon,0);
            t("海 滨 路",X(-112),X(-47),23,carbon,9);
            t("松 林 角",X(-257),X(102),25,tide,9);
            t("月 牙 沙 滩",X(-94),X(24),23,tide,-10);
            t("双 礁 门",X(-192),X(197),25,white,-12);
            t("蛤 蜊 湾",X(86),X(49),23,tide,6);
            t("石 门 崖",X(243),X(99),25,tide,0);
            t("青 屿",X(139),X(172),28,carbon,0);
            t("北 航 道",X(0),X(153),26,white,0);
            t("鲅  鱼  沟",X(30),X(255),34,white,4);
            t("海 带 排",X(-98),X(136),24,tide,9);
            for(int r=0;r<5;r++)for(int c=0;c<8;c++){
                int x=-257+73*c+(r%2==1?17:0),z=40+54*r+((r+c)%3-1)*14;
                if(z>278 || (x>66&&x<126&&z<62) || (x>212&&z<100) || Y(x,z)>-1.2f || (x>-132&&x< -51&&z<146) || Abs(x)<75&&z>235)continue;
                float d=-Y(x,z);
                t(d.ToString("0.#",System.Globalization.CultureInfo.InvariantCulture),X(x),X(z),17,d>11?white:tide,0);
            }
        }
        internal void Legend(){
            foreach(var b in new[]{(75,543),(641,979),(1680,264)}){
                Fill(b.Item1,59,b.Item2,266,0xe5d5af,.98f);
                Rect(b.Item1,59,b.Item2,266,carbon,3);
                Rect(b.Item1+8,67,b.Item2-16,250,ink);
            }
            Line(110,149,581,149,ink);
            for(int i=0;i<7;i++){
                Fill(667+i*70,193,70,29,Deep(new[]{.5f,2.6f,6,11,16,21,26}[i]));
                Rect(667+i*70,193,70,29,carbon);
            }
            for(int i=0;i<10;i++){
                Fill(1228+i*34,197,34,13,i%2==0?carbon:white);
                Rect(1228+i*34,197,34,13,carbon);
            }
            Fill(1228,192,2,33,carbon);Fill(1398,192,2,33,carbon);Fill(1568,192,2,33,carbon);
            const int a=1812,b0=193;
            foreach(int rad in new[]{52,60,64})for(int j=0;j<1000;j++)
                Mark(a+RoundToInt(rad*Cos(j*.00628f)),b0+RoundToInt(rad*Sin(j*.00628f)),ink);
            for(int d=0;d<8;d++){
                int length=d%2==0?88:42;
                float r=d*PI/4;
                for(int j=0;j<length;j++){
                    int x=a+RoundToInt(Sin(r)*j), y=b0+RoundToInt(Cos(r)*j);
                    float width=12*(1-j/(float)length);
                    Line(x,y,x+RoundToInt(width*Cos(r)),y-RoundToInt(width*Sin(r)),d==0?red:carbon);
                }
            }
            Disc(a,b0,8,carbon);Disc(a,b0,5,white);
            Line(669,135,1587,135,ink);
            Symbol(681,86,1);Symbol(899,103,2);Symbol(1104,103,3);Symbol(1314,103,0);
            foreach(var p in chart.pointsOfInterest.Where(o=>o.kind=="dock"&&o.id!="berth"))
                Symbol(X(p.position[0]-436),X(p.position[2]-392),p.id=="landing"?3:1);
            foreach(var v in chart.waterRuntime.transport.vehicles)
                Symbol(X(v.x-436),X(v.z-392),v.kind=="skiff"?2:0);
            PortKey();
        }

        internal Texture2D Aged(){
            var baseMap=new Texture2D(n,n,TextureFormat.RGBA32,false);
            baseMap.SetPixels32(paper);baseMap.Apply();
            var art=Print(n,n,C(white,255),Labels,baseMap);
            Object.DestroyImmediate(baseMap);
            var pix=art.GetPixels32();
            var rng=new System.Random(940);
            for(int j=0;j<n;j++)for(int i=0;i<n;i++){
                float p=(float)(rng.NextDouble()-.5);
                float border=1-Clamp01(Min(Min(i,j),Min(n-i,n-j))/84f);
                float noise=PerlinNoise(i*.0051f,j*.0059f)-.5f;
                float age=.037f+border*border*.326f+.107f*noise;
                int id=j*n+i;
                var col=Color32.Lerp(pix[id],C(0x80431a,255),age);
                int fold=(i+2)%512-2, pleat=(j+2)%512-2;
                if((i>442&&i<n-15&&fold<12)||(j>442&&j<n-15&&pleat<12)){
                    float line=Min(fold,pleat);
                    col=Color32.Lerp(col,C(line<=0?white:0x593719,255),line<=0?.256f:.194f*(1-line/12));
                }
                int dust=RoundToInt(p*12+noise*7);
                pix[id]=new Color32((byte)Clamp(col.r+dust,0,255),(byte)Clamp(col.g+dust,0,255),(byte)Clamp(col.b+dust,0,255),255);
            }
            art.SetPixels32(pix);art.wrapMode=TextureWrapMode.Clamp;art.Apply();
            return art;
        }
    }

    // A folded field chart for the inventory preview. The same water chart
    // drives M, the minimap and both faces, with the reverse printed upright.
    static void Folio(Texture2D map) {
        var pts=new List<Vector3>();
        var uv=new List<Vector2>();
        var tris=new List<int>();
        const float span=.418f;
        Vector3 Paper(float u,float v) {
            float fold=Abs(PingPong(4*u,1)-.5f);
            float height=PingPong(4*u,1)-.5f;
            float flat=SmoothStep(.86f,1,Clamp01(8*fold));
            float curl=.028f*Sin(1.89f*PI*v+.4f)*Sin(.78f*PI*u);
            return V((.5f-u)*.955f,v-.5f+.007f*Sin(PI*u*2),height*flat*.077f+curl)*span;
        }
        for(int p=0;p<4;p++)for(int face=0;face<2;face++) {
            const int nx=10,ny=16;
            int b=pts.Count;
            for(int j=0;j<=ny;j++)for(int i=0;i<=nx;i++) {
                float u=(p+(float)i/nx)*.25f,v=(float)j/ny;
                pts.Add(Paper(u,v)+Vector3.forward*(face==0?.00013f:-.00013f));
                uv.Add(new Vector2(face==0?u:1-u,v));
                if(i==nx||j==ny)continue;
                int k=b+j*(nx+1)+i,l=k+nx+1;
                tris.AddRange(face==0?new[]{k,l,k+1,l,l+1,k+1}:new[]{k,k+1,l,l,k+1,l+1});
            }
        }
        var mesh=new Mesh{name="BayFolio"};
        mesh.SetVertices(pts);
        mesh.SetTriangles(tris,0);
        mesh.SetUVs(0,uv);
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        var ink=new Material(Shader.Find("Standard")){mainTexture=map};
        ink.SetFloat("_Glossiness",.125f);
        var go=G("BayFolio");
        go.AddComponent<MeshFilter>().sharedMesh=Save("BayFolio",mesh);
        go.AddComponent<MeshRenderer>().sharedMaterial=Save("ChartStock",ink);
        Prefab(go);
    }
    static void DrawChart() {
        var sheet=new Sheet();
        sheet.Coastline();
        sheet.Lanes();
        var navigation=new Sheet();
        Array.Copy(sheet.paper,navigation.paper,sheet.paper.Length);
        navigation.Navigation();
        sheet.Border();
        sheet.Legend();
        var map=sheet.Aged();
        File.WriteAllBytes("Preview/Chart.png",map.EncodeToPNG());
        File.WriteAllBytes("Preview/MapProof.jpg",map.EncodeToJPG(91));
        Save("IslandChart",map);prefabs.Add(D+"IslandChart.asset");
        // Keep the compact, titled map silhouette in the inventory grid.
        // Sample the chart directly; the fold is evaluated at icon resolution.
        var icon=new Texture2D(512,512,TextureFormat.RGBA32,true){wrapMode=TextureWrapMode.Clamp};
        for(int j=0;j<512;j++)for(int i=0;i<512;i++){
            int x=i-86;
            int gap=Abs((x+110)%220-110);
            int y=j-38-gap/5;
            Color32 ink=new Color32(0,0,0,0);
            if(x>=0&&x<330&&y>=0&&y<422){
                ink=C(0xd4bb8d,255);
                if(x>8&&x<322&&y>8&&y<412)ink=map.GetPixelBilinear((127+5.5f*x)/2048f,(38+4.5f*y)/2048f);
                if(y>=348&&y<404)ink=map.GetPixelBilinear((105+1.5f*x)/2048f,(167+2f*(y-348))/2048f);
                if(y/2==171||y/2==208||y/2==17)ink=C(0x593719,255);
                if(x<110||x>=220)ink=Color32.Lerp(ink,C(0x49290c,255),.249f);
                if(x%110==0)ink=C(0x835e36,255);
            }
            icon.SetPixel(i,j,ink);
        }
        icon.Apply();
        Save("ChartIcon",icon);prefabs.Add(D+"ChartIcon.asset");
        File.WriteAllBytes("Preview/ChartIcon.png",icon.EncodeToPNG());
        Folio(map);
    }
}
