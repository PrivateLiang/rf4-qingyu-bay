Shader "Hidden/Qingyu/HarbourSky" {
    Properties { _Exposure ("Light",Float)=1 }
    SubShader {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Out { float4 pos : SV_POSITION; float3 ray:TEXCOORD0; };
            Out vert(float4 p:POSITION) {
                Out o;
                o.pos=UnityObjectToClipPos(p);
                o.ray=p.xyz;
                return o;
            }
            float _Exposure;
            float hash(float2 p){
                float3 r=frac(float3(p.xy,p.x)*.1031);
                r+=dot(r,r.yzx+33.33);
                return frac((r.x+r.y)*r.z);
            }
            float n(float2 q){
                float2 p=floor(q),t=frac(q);
                float2 u=t*t*(3-2*t);
                return lerp(lerp(hash(p),hash(p+float2(1,0)),u.x),
                    lerp(hash(p+float2(0,1)),hash(p+1),u.x),u.y);
            }
            float veil(float2 q){
                float a=.55,f=0;
                for(int j=0;j<6;j++){
                    f+=a*n(q);
                    q=mul(float2x2(1.736,-1.092,1.092,1.736),q)+4.17;
                    a*=.47;
                }
                return f;
            }
            half4 frag(Out i):SV_Target{
                float3 d=normalize(i.ray);
                float elev=saturate(d.y);
                float2 q=d.xz/(elev+.073);
                float overcast=saturate((1-_Exposure)*1.55);
                float3 high=lerp(float3(.032,.122,.271),float3(.15,.178,.211),overcast);
                float3 haze=float3(.61,.714,.795);
                float3 blue=lerp(haze,high,1-pow(1-elev,3.4));
                float cloud=veil(q*1.31+float2(21.31,-34.04));
                float wisp=veil((q+cloud)*float2(1.824,4.2)+5.07);
                float den=cloud*.77+.23*wisp+overcast*.24;
                float fluff=smoothstep(.475,.65,den)*smoothstep(0,.15,elev);
                float3 peak=lerp(float3(1.035,1.021,.992),float3(.49,.564,.637),smoothstep(.55,.735,den));
                float3 outp=lerp(blue,peak,fluff);
                return half4(outp*_Exposure*_Exposure,1);
            }
            ENDCG
        }
    }
}
