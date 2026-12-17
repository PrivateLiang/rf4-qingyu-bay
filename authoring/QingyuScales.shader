Shader "Qingyu/Scales"
{
    Properties { _MainTex ("Pigment", 2D) = "white"{} }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow
        #pragma target 3.0
        sampler2D _MainTex;
        float4 _MainTex_TexelSize;
        half relief(float2 p) {
            return dot(tex2D(_MainTex,p).rgb,half3(.26,.65,.09));
        }
        struct Input { float2 uv_MainTex; fixed4 color : COLOR; };
        void surf(Input IN,inout SurfaceOutputStandard o) {
            fixed4 s=tex2D(_MainTex,IN.uv_MainTex);
            half r=dot(s.rgb,half3(.26,.65,.09));
            half3 ventral=lerp(half3(.35,.26,.21),half3(.72,.71,.575),saturate(.48h+r*.6h));
            o.Albedo=lerp(ventral,s.rgb,IN.color.r);
            // Use the specimen's own fin rays and scale ridges. Suppress the
            // relief on the blind side, at the silhouette and under minification.
            float2 t=_MainTex_TexelSize.xy;
            float2 uv=IN.uv_MainTex;
            half2 slope=half2(relief(uv-t.xy*float2(1,0))-relief(uv+t.xy*float2(1,0)),
                              relief(uv-t.xy*float2(0,1))-relief(uv+t.xy*float2(0,1)));
            half fade=saturate(1.23h-.16h*length(fwidth(uv)/t))*saturate(s.a*3-1.95h)*IN.color.r;
            o.Normal=normalize(half3(slope*(.42h*fade),1));
            o.Metallic=.035h+IN.color.r*.061h;
            o.Smoothness=saturate(.42h+.146h*IN.color.g+.195h*r+.076h*length(slope)*fade);
        }
        ENDCG
    }
    FallBack "Standard"
}
