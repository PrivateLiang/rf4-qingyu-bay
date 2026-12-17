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
    // Local coordinates: the harbour stem faces north (+Z).
    static float Gauss(float x,float c,float r)=>Exp(-((x-c)*(x-c))/(r*r));
    static float Ease(float x)=>SmoothStep(0,1,x);
    static float Coast(float u) {
        float w=Ease((Abs(u)-19)/37);
        return -16+w*(89*Gauss(u,-226,56)+106*Gauss(u,224,58)+32*Gauss(u,105,38)
            +15*Gauss(u,-61,22)+8*Gauss(u,-277,32)+7*Sin(u*.044f)+3*Sin(.125f*u));
    }
    static float Road(float u)=>Coast(u)-17;
    static float RouteHeight(float u)=>.86f+Ease((Abs(u)-17)/37)*(1-.63f*Gauss(u,-228,24)-.66f*Gauss(u,104,25))*(1.18f+1.86f*Pow(Sin(u*.019f),2)
        +4.56f*Gauss(u,184,33)+1.56f*Gauss(u,-136,29));
    static float Climb(float u){
        return Road(u) - 131*Ease(1-Abs(u+3)/175f);
    }
    static float Pass(float u)=>RouteHeight(u)+16*Ease(1-Abs(u+3)/175f);
    static float TrackDistance(float u,float v) {
        float d=Abs(v-Road(u));
        if(Abs(u+3)<175)d=Min(d,Abs(v-Climb(u)));
        return d;
    }
    static float Bed(float x,float z) {
        var box=chart.waterRects[0];
        float u=x-box.x,v=z-box.z;
        float coast=Coast(u),d=v-coast;
        float broad=PerlinNoise(.014f*x,.016f*z)-.5f;
        float rock=PerlinNoise(.066f*x,.067f*z)-.5f;
        float fine=PerlinNoise(.19f*x,.184f*z)-.5f;
        float swash=d+Ease((Abs(u)-22)/28)*(rock*5+fine*1.45f+2.1f*Sin(.288f*u));
        float depth=0,weight=0;
        foreach(var b in chart.waterRuntime.zones){
            float t=Ease(.5f-(Abs(x-b.x)-b.sx*.5f)/47)*Ease(.5f-(Abs(z-b.z)-b.sz*.5f)/47);
            weight+=t;depth+=t*b.depthM;
        }
        float ramp=Max(0,swash);
        float inlet=.24f*Gauss(u,0,32)+.14f+.31f*Gauss(u,205,72)+.11f*Gauss(u,-197,35);
        float channel=Gauss(u-13*Sin(v*.044f),3,11);
        float basin=depth/Max(.001f,weight)+broad*3.23f+rock*1.12f+fine*.33f+1.9f*channel-1.47f*Gauss(u,32,12);
        float h=-Min(Max(1.1f,basin),ramp*inlet);
        if(swash<0) {
            float inland=-swash;
            float hills=Ease((inland-18)/114);
            float ridge=17+21*Gauss(u,-90,81)+11*Sin(u*.035f+v*.012f)
                +11*Gauss(u,193,51)+23*broad+5.9f*rock+2.4f*fine;
            h=Min(5,inland*(.081f+.26f*Gauss(u,220,82)+.07f*Gauss(u,-224,47)))+hills*Max(4,ridge);
            float centre=Ease((40-Abs(u))/22);
            h=Lerp(h,Min(.85f,inland*.106f),centre*Ease((46-inland)/20));
            h=Lerp(h,RouteHeight(u),Ease((14-Abs(v-Road(u)))/8));
            if(Abs(u+3)<175)h=Lerp(h,Pass(u),Ease((39-Abs(v-Climb(u)))/32));
        }
        // Grade the approaches into the mesh, including the ramps' underwater
        // run-out. There is no disconnected invisible footpath on a cliff.
        foreach(var pier in new[]{(-228f,72f),(104f,4f),(0f,-23.5f)}){
            float approach=pier.Item2-v;
            if(Abs(u-pier.Item1)>9 || approach>14 || approach< -10)continue;
            float a=Ease((9-Abs(u-pier.Item1))/5)*Ease((14-approach)/8)*Ease((approach+10)/7);
            float grade=.533f+(RouteHeight(u)-.533f)*Ease((approach-.4f)/Max(5,pier.Item2-Road(u)-1.5f))-.18f*Max(0,-approach-1);
            h=Lerp(h,grade,a);
        }
        foreach(var r in chart.waterRuntime.islands) {
            float distance=r.Distance(x,z);
            if(distance>r.radius+38)continue;
            float angle=Atan2(z-r.z,x-r.x);
            float edge=r.radius-distance+Max(1.4f,2.7f+rock*4+fine*.92f
                +r.radius*(.06f*Cos(3*angle)+.092f*Sin(5*angle)));
            float shelf=Min(edge*.63f,Min(16,r.radius*.37f)+1.7f*broad+2*rock+fine);
            h=Max(h,shelf);
        }
        return Clamp(h,-30,67);
    }

    static Color32 Soil(float x,float z,float y){
        float rural=PerlinNoise(.063f*x,.034f*z);
        float cliff=Ease((Abs(x)-130)/50f)*Ease((y-.2f)/4);
        float road=Ease((5.58f-TrackDistance(x,z))/3.1f)*Ease((289-Abs(x))/8);
        float rock=Max(cliff*.39f, Ease((y-32)/17)*rural);
        float grass=Ease((y-.29f-rural*.94f)/2)*(1-rock);
        return new Color(rock,grass,road,y<.32f?.78f:0);
    }
}
