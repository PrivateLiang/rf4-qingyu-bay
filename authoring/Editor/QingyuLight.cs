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
    static readonly List<(float x,float z,float a)> homes=new List<(float,float,float)>();
    static void Settlement(Transform root)
    {
        homes.Clear();
        int j=0;
        // Small groups facing seaward along the edge of the village.
        void Cluster(float start,int count,int side){
            for(int i=0;i<count;i++) {
                float u=start+i*11.49f+1.74f*Sin(i*1.37f+side+start*.03f);
                float bearing=-Atan2(Road(u+3)-Road(u-3),6)*Rad2Deg;
                float s=side*(10.68f+Pick(-.54f,2.97f));
                float x=u+s*Sin(bearing*Deg2Rad),z=Road(u)+s*Cos(bearing*Deg2Rad);
                if(TrackDistance(x,z)<7.91f || Y(x,z)<.3f || Abs(x)<5.3f&&side==1)continue;
                if(homes.Any(q=>Abs(q.x-x)<9&&Abs(q.z-z)<8))continue;
                float y=Y(x,z);
                if(Max(Abs(Y(x+3,z)-y),Abs(Y(x,z+3)-y))>1.92f)continue;
                float theta=bearing+Pick(-8,8)+(side==1?180:0);
                homes.Add((x,z,theta));
                House(root,"Cottage_"+(++j),V(x,y,z),theta,(i+side)%3!=0,
                    new[]{0x684732,0x346057,0x783928,0x415a63}[j%4]);
            }
        }
        Cluster(-50,10,-1);
        Cluster(-43,9,1);
        Cluster(-182,4,-1);
        Cluster(85,5,-1);
        Cluster(185,4,-1);
        Cluster(226,4,1);
        // Utility poles, ceramic insulators, sagging service lines.
        var m=new Surface(Cement);
        Vector3 prev=default;
        for(int i=-11;i<=11;i++){
            float x=24*i+10;
            float z=Road(x)-6.13f;
            if(TrackDistance(x,z)<4)continue;
            var u=V(x,Y(x,z),z);var top=u+V(0,6.18f,0);
            m.finish=Cement;
            m.Cone(u-Vector3.up*.15f,6.78f,.136f,.074f,0xe6ded1,10);
            Hull(root,u+Vector3.up*3,V(.22f,6.3f,.22f));
            m.finish=Steel;
            m.Block(top,V(.077f,.082f,1.61f),0x54575b);
            for(int e=-1;e<=1;e++){
                var p=top+V(0,.033f,.629f*e);
                m.finish=Enamel;
                m.Cone(p,.168f,.066f,.042f,0x474d48,8);
                if(prev!=default) {
                    m.finish=Rubber;
                    m.Cord(prev+V(0,.178f,.629f*e),p+V(0,.16f,0),.013f,.552f,0x272726,10,4);
                }
            }
            prev=top;
        }
        m.Put(G("ServiceRoad",root),paint);
    }

    static void QuayLighting(Transform root)
    {
        // The adapter activates these light definitions through RF4's
        // WeatherLamplight. No directional light or baked time of day.
        var fixtures=G("OFCM_Lamps",root);
        fixtures.SetActive(false);
        void Lamp(string label,Vector3 point,float radius,float strength,int tint){
            var lamp=G(label,fixtures.transform,point).AddComponent<Light>();
            lamp.type=LightType.Point;
            lamp.range=radius;lamp.intensity=strength;
            lamp.color=C(tint,255);
            lamp.shadows=LightShadows.None;
            lamp.lightmapBakeType=LightmapBakeType.Realtime;
        }
        foreach(var p in chart.pointsOfInterest.Where(p=>p.kind=="shop"||p.kind=="market"||p.kind=="workshop")){
            Vector3 a=root.Find(p.id).localPosition;
            Lamp("Desk_"+p.id,a+V(0,1.674f,-.266f),2.36f,1.12f,0xffdfb2);
            Lamp("Porch_"+p.id,a+V(0,2.37f,1.34f),5.12f,1.19f,0xffd295);
        }
        var m=new Surface(Steel);
        int id=0;
        foreach(var stand in new[]{V(-1.86f,0,6.1f),V(8.1f,0,9.71f),V(-2.71f,0,-17),
                 V(-17.96f,0,2.01f),V(17.97f,0,2),V(-230,0,93.58f),V(105.5f,0,41.43f)}){
            m.finish=Steel;
            const int iron=0x394749;
            m.Cone(stand+V(0,.965f,0),1.761f,.056f,.039f,iron,10);
            m.Cone(stand+V(0,2.69f,0),.136f,.061f,.17f,iron,12);
            m.finish=Opal;
            m.Cone(stand+V(0,2.81f,0),.319f,.146f,.168f,0xffd499,12);
            m.finish=Steel;
            m.Cone(stand+V(0,3.128f,0),.164f,.243f,.051f,iron,12);
            for(int j=0;j<4;j++) {
                var v=Quaternion.Euler(0,j*90,0)*V(0,0,.15f);
                m.Tube(stand+V(0,2.811f,0)+v,stand+V(0,3.146f,0)+v*1.19f,.014f,iron,6);
            }
            Lamp("Jetty_"+(++id),stand+V(0,2.93f,0),6.28f,1.564f,0xffd396);
        }
        m.Put(G("HarbourLanterns",root),paint);
        Lamp("Beacon",V(-15.4f,9.1f,-.47f),7.4f,1.61f,0xffdfb6);
    }

    static void Beacon(Transform root)
    {
        var shape=G("HarbourLight",root,V(-15.4f,.55f,-.47f));
        for(int yaw=0;yaw<180;yaw+=45) {
            Hull(shape.transform,V(0,.232f,0),V(1.248f,.464f,2.978f),yaw);
            Hull(shape.transform,V(0,1.592f,0),V(1.058f,2.306f,2.54f),yaw);
        }
        Hull(shape.transform,V(0,5.11f,0),V(1.639f,4.82f,1.639f));
        var m=new Surface(Cement);
        const int white=0xfff8e5, red=0xa62b1b, black=0x25383a;
        m.Cone(Vector3.zero,.466f,1.62f,1.56f,0xd8c9b3,24);
        for(int j=0;j<5;j++){
            m.finish=Plaster;
            m.Cone(V(0,.46f+1.361f*j,0),1.366f,1.384f-.101f*j,1.283f-.101f*j,j%2==0?white:red,32);
            m.finish=Enamel;
            if(j>0){
                m.Bevel(V(0,.897f+1.361f*j,1.319f-.101f*j),V(.328f,.556f,.151f),.051f,white);
                m.Block(V(0,.897f+1.361f*j,1.377f-.101f*j),V(.227f,.41f,.057f),black);
            }
        }
        m.finish=Granite;
        m.Cone(V(0,7.216f,0),.301f,.886f,1.487f,0xe8e8db,24);
        m.finish=Enamel;m.Cone(V(0,7.517f,0),.136f,1.498f,1.498f,red,32);
        var lamp=new Surface();
        lamp.Cone(V(0,7.721f,0),1.572f,.712f,.712f,0xffe2a3,24);
        lamp.Put(G("Lens",shape.transform),lit);
        m.Cone(V(0,7.616f,0),.21f,.841f,.841f,black,24);
        m.Cone(V(0,9.148f,0),.17f,.824f,1.011f,black,24);
        m.Cone(V(0,9.315f,0),.649f,1.025f,.115f,red,24);
        m.Cone(V(0,9.95f,0),.941f,.057f,.017f,black);
        for(int i=0;i<24;i++) {
            Vector3 P(int j,float y,float r)=>Quaternion.Euler(0,15*j,0)*V(0,y,r);
            if(i%2==0)m.Tube(P(i,7.622f,1.46f),P(i,8.64f,1.46f),.026f,black);
            if(i%3==0)m.Tube(P(i,7.733f,.72f),P(i,9.21f,.72f),.045f,black);
            foreach(float h in new[]{8.17f,8.64f})m.Tube(P(i,h,1.46f),P(i+1,h,1.46f),.022f,black,6);
        }
        m.Block(V(1.324f,1.494f,0),V(.162f,2.221f,.946f),black);
        m.Block(V(1.419f,1.476f,0),V(.068f,2.059f,.857f),0x416665);
        m.Put(shape,paint);
    }
}
