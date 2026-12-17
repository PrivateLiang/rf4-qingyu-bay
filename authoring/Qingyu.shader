Shader "Qingyu/Coast"
{
    Properties
    {
        _Faces ("Harbour", 2DArray) = "" {}
        _Grain ("Surface", 2DArray) = "" {}
        _Pine ("Salted pine", 2D) = "white" {}
        _OfcmRain ("Rain", Range(0,1)) = 0
        _OfcmDaylight ("Lamp switch", Range(0,1)) = 1
        _Glow ("Lamp", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 300
        CGPROGRAM
        // Use the player's forward/deferred Standard lighting, probes, fog and shadow passes.
        #pragma surface surf Standard fullforwardshadows addshadow vertex:vert
        #pragma target 3.5
        #pragma require 2darray
        #include "UnityCG.cginc"
        UNITY_DECLARE_TEX2DARRAY(_Faces);
        UNITY_DECLARE_TEX2DARRAY(_Grain);
        sampler2D _Pine;
        float4 _Pine_TexelSize;
        half _OfcmRain, _OfcmDaylight, _Glow;
        struct Input { float3 mapped; fixed4 color : COLOR; float3 worldPos; float3 viewDir; };
        void vert(inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input,o);
            o.mapped = v.texcoord.xyz;
        }

        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float3 uvw=IN.mapped;
            // Architectural glass and lamps share the glass slice; use a
            // separate per-face code so a windscreen never becomes a window.
            float pane=uvw.z;
            if(pane>18.5) uvw.z=12;
            half3 albedo=UNITY_SAMPLE_TEX2DARRAY(_Faces,uvw).rgb;
            half4 grain=UNITY_SAMPLE_TEX2DARRAY(_Grain,uvw);
            if(abs(uvw.z-4)<.5) {
                // 800 texels/metre. The second, mirrored cut breaks the
                // repetition of timber knots between neighbouring boards.
                float2 cut=uvw.xy*float2(.796875,1.1953125);
                cut.y+=.066*sin(cut.x*1.48+1.7*cut.y)+.014*sin(2.44*cut.x+cut.y);
                half3 fibre=tex2D(_Pine,cut).rgb;
                half3 relief=tex2D(_Pine,cut+_Pine_TexelSize.xy*float2(0,1)).rgb;
                half groove=dot(fibre-relief,half3(.24,.62,.14));
                grain.rg=lerp(.5h,grain.rg,.6h)+half2(0,groove*.41h);
                grain.b=saturate(grain.b+.12h*groove);
                half3 drift=tex2D(_Pine,float2(cut.x*.81+.48,-cut.y*.72+.42)).rgb;
                half knot=smoothstep(.13,.88,.5+.5*sin(cut.x*2.53+cut.y));
                albedo=lerp(albedo,lerp(fibre,drift,.63h*knot),.79h);
            }
            half3 tint=GammaToLinearSpace(IN.color.rgb);
            half wet=saturate(_OfcmRain + .85h*(1-smoothstep(.03,.29,IN.worldPos.y))*(1-grain.a));
            o.Albedo=albedo*tint*(1-.23h*wet);
            o.Metallic=grain.a;
            o.Smoothness=lerp(grain.b,min(.89h,grain.b+.37h),wet);
            o.Normal=normalize(half3(grain.xy*2-1,1));
            half night=1-smoothstep(.04h,.94h,_OfcmDaylight);
            o.Emission=tint*_Glow*(.035h+2.75h*night);
            if (pane>19.5h) {
                // Recess the linen curtain behind the sash. Project through
                // the pane in tangent space, including in the reflected view.
                half2 uv=IN.mapped.xy;
                half3 eye=normalize(IN.viewDir);
                half2 back=uv-eye.xy*(.105h/max(.32h,abs(eye.z)));
                half fold=sin(86*back.x+1.7*sin(14*back.x+back.y));
                half gap=abs(back.x-.47h+.08h*sin(3.14h*back.y));
                half cloth=smoothstep(.09h,.14h,gap)*(.64h+.17h*fold+.09h*fold*fold);
                half2 edge=min(back,1-back);
                half reveal=smoothstep(-.015h,.095h,min(edge.x,edge.y));
                half light=night*reveal*(pane<20.5h?1:.026h);
                o.Albedo=tint*half3(.55h,.66h,.68h)*(.17h+cloth*.54h)*(.44h+.56h*reveal);
                o.Smoothness=.82h+.06h*wet;
                o.Emission=half3(1,.535h,.209h)*light*(.136h+cloth*.39h)*(.4h+.6h*saturate(back.y));
            } else if (pane>18.5h) {
                o.Emission=tint*(.056h+2.53h*night);
            }
        }
        ENDCG
    }
    FallBack "Standard"
}
