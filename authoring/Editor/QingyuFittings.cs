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
    // One moulded guard per wheel, indexed relative to its suspension centre.
    static void Guard(Surface m,int h,int t,int paintwork)
    {
        var skin=new[]{(.213f,.392f),(.214f,.456f),(.241f,.489f),(.424f,.492f),
                       (.459f,.481f),(.636f,.478f),(.667f,.464f),(.675f,.439f),
                       (.671f,.414f),(.653f,.399f),(.213f,.392f)};
        int first=m.pts.Count,n=32;
        Vector3 P(float s,int j) {
            var (x,r)=skin[j];
            float a=Lerp(-66f,t==1?51:58,s)*Deg2Rad;
            float crown=.021f*Pow(Abs(Sin(2*a)),2);
            return V(h*(x-.034f*Pow(Abs(s-.5f)*2,4)),
                -.209f+Cos(a)*(r+crown),t*(.68f+Sin(a)*r));
        }
        int cap=0x242c2f;
        for(int i=0;i<n;i++)for(int j=0;j<skin.Length-1;j++){
            float a=i/(float)n,b=(i+1f)/n;
            bool lining=j>=7||j==0;
            int c=lining?cap:j==6&&i>=10&&i<26?0xd1bb95:j==3?0x783527:paintwork;
            m.finish=lining?Rubber:Enamel;
            if(h*t>0)m.Quad(P(a,j),P(b,j),P(b,j+1),P(a,j+1),c);
            else m.Quad(P(a,j+1),P(b,j+1),P(b,j),P(a,j),c);
        }
        m.Fair(first,42);
        m.finish=Rubber;
        for(int j=1;j<skin.Length-2;j++){
            int u=h*t>0?j+1:j,v=h*t>0?j:j+1;
            m.Tri(P(0,0),P(0,u),P(0,v),cap);
            m.Tri(P(1,0),P(1,v),P(1,u),cap);
        }
        foreach(int i in new[]{8,18,28}){
            var v=P(i/(float)n,7);
            m.finish=Steel;
            m.Tube(v,v+Vector3.right*h*.0062f,.0081f,0x9c9990,6);
        }
        var lens=P(.966f,5)+V(-.082f*h,.005f,t*.007f);
        var axis=V(0,.48f,.88f*t);
        m.finish=Rubber;
        m.Tube(lens,lens+axis*.024f,.044f,0x3c3a35,12);
        m.finish=Glass;
        m.Tube(lens+axis*.023f,lens+axis*.034f,.04f,t>0?0xee8f34:0xad2923,12,.034f);
        m.finish=Steel;
    }

    // Numbers and hashes are baked at print resolution. Only the needle pivots at runtime.
    static void Dial(Transform parent,Vector3 at,float pitch,string id)
    {
        var pod=G("OFCM_Kph60",parent,at).transform;
        pod.localRotation=Quaternion.Euler(pitch,0,0);
        var casing=new Surface(Steel);
        casing.Tube(V(0,0,.067f),V(0,0,.009f),.064f,0x222829,40,.073f);
        casing.Tube(V(0,0,.009f),V(0,0,.004f),.073f,0xb4bcbc,48,.071f);
        casing.Tube(V(0,0,.004f),V(0,0,0),.071f,0x242624,48,.069f);
        casing.Put(G(id+" Trim",pod),paint);
        if(!boards.TryGetValue("60 km/h",out var mat)){
            var plate=Print(512,512,C(0x162023,255),t=>{
                for(int i=0;i<=60;i+=10){
                    float a=(i*4-120)*Deg2Rad;
                    t(i.ToString(),256+155*Sin(a),256+155*Cos(a),43,0xf2efe4,0);
                }
                t("km/h",256,180,34,0xdce2df,0);
                t("青 屿",256,102,33,0xffb94c,0);
            });
            var pixels=plate.GetPixels32();
            for(int y=0;y<512;y++)for(int x=0;x<512;x++){
                var p=new Vector2(x-255.5f,y-255.5f);
                float a=Atan2(p.x,p.y)*Rad2Deg+120,r=p.magnitude;
                if(a<-.8f || a>240.8f)continue;
                int n=RoundToInt(a/4);
                float delta=Abs(a-4*n);
                if(r>=239&&r<244||r<238&&r>=(n%10==0?187:n%5==0?201:214)&&delta<(n%5==0?.82f:.45f))
                    pixels[y*512+x]=C(a>199?0xf05227:0xe7e7de,255);
            }
            plate.SetPixels32(pixels);plate.Apply(true,false);
            plate.anisoLevel=8;plate.filterMode=FilterMode.Trilinear;
            mat=new Material(Shader.Find("Standard")){mainTexture=Save("SpeedScale",plate)};
            mat.SetFloat("_Glossiness",.218f);
            boards.Add("60 km/h",Save("QingyuGauge",mat));
        }
        var face=G(id+" Dial",pod,V(0,0,-.0004f));
        var circle=new Vector3[49];var tex=new Vector2[49];var order=new int[144];
        tex[0]=Vector2.one*.5f;
        for(int n=0;n<48;n++){
            float a=PI*n/24;
            circle[n+1]=V(Sin(a),Cos(a),0)*.065f;
            tex[n+1]=tex[0]+new Vector2(Sin(a),Cos(a))*.5f;
            order[3*n+1]=n+1;order[3*n+2]=(n+1)%48+1;
        }
        var dial=new Mesh{vertices=circle,triangles=order,uv=tex};
        dial.RecalculateNormals();dial.RecalculateBounds();
        face.AddComponent<MeshFilter>().sharedMesh=Save(id+"Face",dial);
        face.AddComponent<MeshRenderer>().sharedMaterial=mat;
        var needle=G("Needle",pod,V(0,0,-.0025f));
        var hand=new Surface(Enamel);
        hand.Tube(V(0,-.019f,0),V(0,.058f,0),.0026f,0xff642b,6,.00095f);
        hand.Tube(V(0,0,.0004f),V(0,0,-.005f),.0097f,0x182024,18,.008f);
        hand.Tube(V(0,0,-.005f),V(0,0,-.006f),.0046f,0x9eaaa9,18);
        hand.Put(G(id+" Pointer",needle.transform),paint);
        needle.transform.localRotation=Quaternion.AngleAxis(120,Vector3.forward);
    }

    static void Grip(Surface v,int h) {
        const int chrome=0xb9b9ab, black=0x282825, grip=0x333537, red=0xb54a25;
        var p=V(h*.223f,.097f,-.023f);
        v.finish=Steel;
        var joint=V(h*.111f,.058f,.016f);
        v.Tube(V(h*.052f,.018f,.022f),joint,.0188f,chrome,12,.016f);
        v.Tube(joint,p,.0161f,chrome,14);
        var axis=V(h*.193f,0,-.069f);
        Vector3 At(float f)=>p+axis*f;
        v.finish=Rubber;
        v.Tube(At(.15f),At(1),.0208f,black,16);
        for(int i=0;i<15;i++) {
            float a=.266f+i*.046f;
            v.Tube(At(a),At(a+.026f),.0218f,grip,16);
        }
        v.Tube(At(.177f),At(.227f),.027f,black,16,.032f);
        v.Tube(At(.227f),At(.256f),.032f,black,16,.026f);
        v.Tube(At(.956f),At(1),.0234f,grip,16);
        v.Bevel(p,V(.081f,.071f,.072f),.02f,black,h*13);
        v.Bevel(p+V(-h*.006f,.004f,-.034f),V(.022f,.02f,.016f),.007f,red,h*13,0,14);
        v.Bevel(p+V(h*.009f,.035f,-.006f),V(.027f,.01f,.024f),.003f,0x777365,h*13);
        v.Cord(p+V(0,0,.024f),V(h*.028f,-.174f,.054f),.005f,.052f,0x1f2024);
        v.finish=Steel;
        v.Tube(At(1),At(1.028f),.022f,0x838481,16,.017f);
        v.Tube(At(1.027f),At(1.037f),.009f,black,6);
        var lever=p+V(h*.043f,-.011f,.058f);
        var end=At(.851f)+V(0,-.024f,.077f);
        v.Tube(p+V(h*.008f,0,.031f),lever,.0102f,chrome,9);
        v.Tube(lever,end,.0085f,chrome,10,.0065f);
        v.Tube(end,end+V(h*.012f,0,-.006f),.0118f,chrome,10,.01f);
        var stem=p+V(-h*.016f,.029f,.021f);
        var bend=stem+V(h*.022f,.102f,.035f);
        var back=bend+V(h*.123f,.061f,.006f);
        v.Tube(stem,bend,.0083f,black,10);
        v.Tube(bend,back,.008f,black,10);
        v.finish=Rubber;
        v.Bevel(back,V(.142f,.083f,.052f),.026f,black,h*13,h*6,12);
        v.finish=Glass;
        v.Bevel(back+Quaternion.Euler(12,h*13,h*6)*V(0,0,-.023f),V(.127f,.068f,.013f),.011f,0x96a7a9,h*13,h*6,12);
    }

    static void Cowling(Surface v, Transform swivel) {
        const int marine=0x223c4a, orange=0xb13f20, cap=0x262a2c, seam=0x101419, alloy=0x90918b;
        // Curved cowling with squared-off stern, recessed intake and a grab ridge.
        var stations=new[]{
            (.306f,.10f,.14f,-.304f,.00f),
            (.377f,.16f,.20f,-.307f,.018f),
            (.408f,.177f,.213f,-.31f,.022f),
            (.417f,.185f,.235f,-.31f,.022f),
            (.446f,.19f,.241f,-.31f,.023f),
            (.457f,.192f,.245f,-.31f,.022f),
            (.529f,.197f,.253f,-.31f,.019f),
            (.616f,.194f,.253f,-.31f,.014f),
            (.704f,.184f,.253f,-.316f,.012f),
            (.729f,.184f,.25f,-.317f,.008f),
            (.788f,.16f,.219f,-.305f,.018f),
            (.81f,.109f,.175f,-.284f,.011f),
            (.815f,.09f,.15f,-.284f,.01f)
        };
        var band=new[]{marine,marine,cap,cap,marine,orange,marine,marine,cap,marine,marine,marine};
        const int segments=44;
        Vector3 Cow(int i,int j){
            var (y,w,l,z,t)=stations[i];
            float a=(j%segments)*(2*PI/segments);
            float Raise(float x)=>Sign(x)*Pow(Abs(x),.49f);
            float k=Raise(Sin(a));
            return V(Raise(Cos(a))*w,y-t*k,z+l*k);
        }
        int start=v.pts.Count;
        v.finish=Enamel;
        for(int i=0;i<band.Length;i++)for(int j=0;j<segments;j++)
            v.Quad(Cow(i,j),Cow(i+1,j),Cow(i+1,j+1),Cow(i,j+1),band[i]);
        v.Fair(start,52);
        for(int j=0;j<segments;j++){
            v.Tri(V(0,.815f,-.284f),Cow(band.Length,j+1),Cow(band.Length,j),marine);
            v.Tri(V(0,.306f,-.304f),Cow(0,j),Cow(0,j+1),marine);
        }
        v.finish=Rubber;
        v.Bevel(V(0,.726f,-.568f),V(.244f,.046f,.028f),.014f,seam);
        v.Bevel(V(0,.751f,-.568f),V(.252f,.023f,.043f),.011f,cap);
        for(int j=-4;j<=4;j++)v.Block(V(j*.024f,.726f,-.582f),V(.003f,.034f,.003f),0x333739);
        v.Bevel(V(0,.611f,-.567f),V(.25f,.079f,.029f),.014f,cap);
        Board(swivel,V(0,.611f,-.582f),.234f,"青 屿","QY   30    •    EFI",0x162026,0xeae6d9,180);
        foreach(int h in new[]{-1,1}){
            v.finish=Enamel;
            v.Bevel(V(.191f*h,.62f,-.323f),V(.017f,.127f,.317f),.008f,marine);
            Board(swivel,V(.201f*h,.619f,-.29f),.201f,"30","F O U R   S T R O K E",0x203241,0xeae6d9,90*h);
            for(int j=0;j<6;j++)
                v.Block(V(.2f*h,.575f,-.463f+.009f*j),V(.005f,.051f,.005f),seam,-1,0, -17);
            v.finish=Steel;
            v.Bevel(V(.109f*h,.297f,-.209f),V(.025f,.229f,.133f),.014f,alloy,0,0,18);
            v.Tube(V(.118f*h,.346f,-.214f),V(.137f*h,.346f,-.214f),.025f,cap,12);
            v.Tube(V(.132f*h,.346f,-.214f),V(.143f*h,.346f,-.214f),.014f,alloy,6);
            v.Block(V(h*.153f,.445f,-.452f),V(.049f,.058f,.036f),cap);
        }
        v.finish=Rubber;
        v.Cord(V(.127f,.471f,-.172f),V(.15f,.18f,-.049f),.012f,.052f,cap);
        v.Cord(V(-.113f,.418f,-.145f),V(-.169f,.192f,-.054f),.0077f,.074f,cap);
    }
}
