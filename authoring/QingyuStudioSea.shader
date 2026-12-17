Shader "Hidden/Qingyu/PrintSea" {
    Properties { _Mirror ("Mirror",2D)="gray" {} }
    SubShader {
        Tags { "Queue"="Transparent-50" "RenderType"="Transparent" }
        Pass {
            Tags { "LightMode"="ForwardBase" }
            Cull Off ZWrite Off
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "AutoLight.cginc"
            sampler2D _Mirror;
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
            struct In { float4 vertex:POSITION; float2 uv1:TEXCOORD1; };
            struct Out {
                float4 pos:SV_POSITION;
                float3 worldP:TEXCOORD0;
                float4 screen:TEXCOORD1;
                SHADOW_COORDS(2)
                UNITY_FOG_COORDS(3)
            };
            Out vert(In v) {
                Out o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.worldP=mul(unity_ObjectToWorld,v.vertex).xyz;
                o.screen=ComputeScreenPos(o.pos);
                TRANSFER_SHADOW(o);
                UNITY_TRANSFER_FOG(o,o.pos);
                return o;
            }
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
            float h(float2 q){
                float2 v=float2(q.x+.37*q.y,q.y-.37*q.x);
                float swell=n(v*float2(.49,1.3));
                float2 t=v+float2(.41*swell,.23*n(v*1.45));
                return swell*.41+n(t*float2(2.02,4.71))*.081+
                    n((v.yx+t*.18)*float2(16.5,6.2))*.017+
                    n(t*float2(14.8,31.2))*.006;
            }
            half4 frag(Out i):SV_Target {
                float2 uv=i.screen.xy/i.screen.w;
                float z=LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_PROJ(_CameraDepthTexture,UNITY_PROJ_COORD(i.screen)));
                float2 q=i.worldP.xz;
                float3 view=normalize(_WorldSpaceCameraPos-i.worldP);
                float s=1-saturate(view.y);
                float ampl=.023+.09*saturate(35/i.screen.w);
                float stride=clamp(.0022*i.screen.w,.023,.174);
                float2 dx=(float2(h(q+float2(stride,0)),h(q+float2(0,stride)))-h(q))/stride;
                float3 normal=normalize(float3(-dx.x*ampl,1,-dx.y*ampl));
                float2 m=normal.xz*float2(.104,.19)*min(1,27/i.screen.w);
                float3 mirror=tex2D(_Mirror,saturate(uv+m)).rgb;
                float3 light=_WorldSpaceLightPos0.xyz;
                float3 glint=pow(saturate(dot(normal,normalize(light+view))),521)*_LightColor0.rgb;
                float wave=n(q*.287)*.16+n(q*.061)*.23+n(q*.015+7)*.61;
                float depth=max(z-i.screen.w,0)*view.y;
                float3 body=lerp(float3(.021,.141,.135),float3(.004,.039,.063),saturate(wave*.812+.28));
                half a=SHADOW_ATTENUATION(i);
                float3 sea=body*(_LightColor0.rgb*(.11+.75*a)+UNITY_LIGHTMODEL_AMBIENT.rgb*.25);
                float slope=saturate(dot(view,normal));
                sea=lerp(sea,mirror,.094+.85*pow(1-slope,3.6));
                sea*=.88+.12*saturate(depth*2.5);
                float contact=1-smoothstep(.008,.139+wave*.07,depth);
                sea+=a*glint*1.6+contact*(_LightColor0.rgb*(.07+.18*a))*n(q*15);
                UNITY_APPLY_FOG(i.fogCoord,sea);
                return half4(sea,1);
            }
            ENDCG
        }
    }
}
