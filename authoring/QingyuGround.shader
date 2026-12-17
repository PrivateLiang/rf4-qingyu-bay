Shader "Qingyu/Coastline"
{
    Properties
    {
        _Faces ("Surfaces", 2DArray) = "" {}
        _Grain ("Grain", 2DArray) = "" {}
        _OfcmRain ("Rain", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow vertex:vert
        #pragma target 3.5
        #pragma require 2darray
        #include "UnityCG.cginc"
        UNITY_DECLARE_TEX2DARRAY(_Faces);
        UNITY_DECLARE_TEX2DARRAY(_Grain);
        half _OfcmRain;
        struct Input { float3 worldPos; float3 slope; float2 crossTrack; fixed4 color : COLOR; };
        void vert(inout appdata_full v,out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input,o);
            o.slope=abs(v.normal);
            o.crossTrack=v.texcoord1.xy;
        }
        void surf(Input IN,inout SurfaceOutputStandard o)
        {
            float2 p=IN.worldPos.xz;
            half3 macro=UNITY_SAMPLE_TEX2DARRAY(_Faces,float3(p*.026,18)).rgb;
            half t=macro.g-.186;
            half rock=saturate(smoothstep(.077h,.285h,1-saturate(IN.slope.y)+t*.088h)+IN.color.r*.82h);
            half grass=saturate(IN.color.g+t*.52h);
            // The coast road is worn aggregate, the ridge track compacted
            // sand. Use signed bends baked at the physical terrain vertices;
            // an edge follows the actual cut, not a repeating painted tile.
            float2 edge=abs(IN.crossTrack);
            float hillRoute=smoothstep(-1.2,1.2,edge.x-edge.y);
            float width=min(edge.x,edge.y);
            float shoulder=lerp(2.80,2.06,hillRoute);
            float ripple=.15*sin(p.x*.76+p.y*.32)+.16*cos(p.y*1.36+p.x*1.54);
            float fringe=width+ripple+t*.48;
            half faded=smoothstep(.12,.52,IN.color.b);
            half road=faded*(1-smoothstep(shoulder+.4,shoulder+1.43,fringe));
            half verge=smoothstep(shoulder-.86,shoulder+.83,fringe);
            float side=lerp(IN.crossTrack.x,IN.crossTrack.y,hillRoute);
            float arc=abs(side+.17*sin(.169*p.x+.28*p.y)+.051*sin(.63*p.x));
            float tyre=1-smoothstep(.08,.31,abs(arc-.78));
            tyre*=1-smoothstep(.03,.42,t+.06*cos(p.x*.7));
            half wet=saturate(_OfcmRain+.92h*(1-smoothstep(.05h,.48h,IN.worldPos.y+t*.16h)));
            float3 sandUV=float3(p*.37,1);
            float3 pasture=float3(p*.296,2);
            float3 weights=pow(IN.slope,4);
            weights/=max(.001,dot(weights,1));
            float3 stone=float3(p*.221,0);
            float3 cliffA=float3(IN.worldPos.zy*.214,0);
            float3 cliffB=float3(IN.worldPos.xy*.219,0);
            // Two different cuts of the same scree. Rotate relief with the
            // second cut; both are sampled with continuous derivatives.
            float2 bend=.123*float2(sin(p.x*1.09+p.y*.73),cos(1.34*p.y-p.x*.72));
            float3 lane=float3((p+bend)*.68,15);
            float3 chip=float3(float2(.8*p.x-.6*p.y,.6*p.x+.8*p.y)*.951+.47,15);
            half second=smoothstep(.035,.362,macro.b+.091*sin(p.y*1.94+p.x*1.13));
            half3 sand=UNITY_SAMPLE_TEX2DARRAY(_Faces,sandUV).rgb;
            half3 lawn=UNITY_SAMPLE_TEX2DARRAY(_Faces,pasture).rgb;
            half3 crag=weights.x*UNITY_SAMPLE_TEX2DARRAY(_Faces,cliffA).rgb + weights.y*UNITY_SAMPLE_TEX2DARRAY(_Faces,stone).rgb + weights.z*UNITY_SAMPLE_TEX2DARRAY(_Faces,cliffB).rgb;
            half3 asphalt=UNITY_SAMPLE_TEX2DARRAY(_Faces,lane).rgb;
            asphalt=lerp(asphalt,UNITY_SAMPLE_TEX2DARRAY(_Faces,chip).rgb,second);
            half3 chips=UNITY_SAMPLE_TEX2DARRAY(_Grain,chip).rgb;
            chips.xy=mul(half2x2(.8,.6,-.6,.8),chips.xy-.5)+.5;
            half3 albedo=lerp(lerp(sand,lawn*half3(.79,.89,.67),grass),crag*half3(.72,.79,.87),rock);
            half3 wetRocks=UNITY_SAMPLE_TEX2DARRAY(_Faces,float3(p*.72,16)).rgb;
            albedo=lerp(albedo,wetRocks,IN.color.a*(.5h+rock*.5h));
            // Coarse joints belong to the quay, not to every metre of
            // carriageway. Break up repeated fissures using compacted fines.
            float3 dustUV=float3(float2(p.x*.53-p.y*.36,p.y*.53+p.x*.36)+bend*.24,18);
            half3 dust=UNITY_SAMPLE_TEX2DARRAY(_Faces,dustUV).rgb;
            half3 fines=UNITY_SAMPLE_TEX2DARRAY(_Grain,dustUV).xyz;
            fines.xy=mul(half2x2(.827,.562,-.562,.827),fines.xy-.5)+.5;
            half3 gravel=dust*half3(.68h,.813h,.944h);
            half3 baseCourse=lerp(max(asphalt,half3(.045h,.047h,.048h)),gravel,.126h+hillRoute*.68h);
            half3 wheel=lerp(baseCourse*half3(.991h,1,1.054h),gravel,.21h+.51h*hillRoute);
            half3 laneColour=lerp(baseCourse,wheel*.77h,tyre);
            albedo=lerp(albedo,lerp(laneColour,gravel,verge),road);
            half3 laneNormal=lerp(UNITY_SAMPLE_TEX2DARRAY(_Grain,lane).xyz,chips,second);
            laneNormal=lerp(laneNormal,fines,max(verge,.106h+hillRoute*.64h));
            laneNormal.xy=lerp(laneNormal.xy,.5,.17h+.31h*tyre);
            half3 grain=lerp(lerp(lerp(
                UNITY_SAMPLE_TEX2DARRAY(_Grain,sandUV).xyz,
                UNITY_SAMPLE_TEX2DARRAY(_Grain,pasture).xyz,grass),
                weights.y*UNITY_SAMPLE_TEX2DARRAY(_Grain,stone).xyz+weights.x*UNITY_SAMPLE_TEX2DARRAY(_Grain,cliffA).xyz+weights.z*UNITY_SAMPLE_TEX2DARRAY(_Grain,cliffB).xyz,rock),
                laneNormal,road);
            o.Normal=normalize(half3((grain.xy-.5h)*1.56h,1));
            o.Albedo=albedo*lerp(clamp(.765h+macro,.59h,1.18h),clamp(.948h+.23h*(macro.g-.185h),.87h,1.08h),road)*(1-.3h*wet);
            o.Smoothness=grain.z+wet*.315h+tyre*road*(.035h+.074h*wet);
            o.Metallic=.01h;
        }
        ENDCG
    }
    FallBack "Standard"
}
