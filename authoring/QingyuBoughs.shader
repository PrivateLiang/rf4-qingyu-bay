Shader "Qingyu/Boughs"
{
    Properties
    {
        _MainTex ("Crown", 2D) = "white" {}
        _Cutoff ("Clip", Range(0,1)) = .33
        _OfcmRain ("Wet", Range(0,1)) = 0
        _OfcmWind ("Wind", Range(0,120)) = 3
        _OfcmWindXZ ("Wind in world space", Vector) = (2.85,0.92,0,0)
    }
    SubShader
    {
        Tags {"RenderType"="TransparentCutout" "Queue"="AlphaTest" "IgnoreProjector"="True"}
        Cull Off
        CGPROGRAM
        #pragma surface surf Lambert alphatest:_Cutoff addshadow fullforwardshadows vertex:vert
        #pragma target 3.0
        sampler2D _MainTex;
        half _OfcmWind,_OfcmRain;
        float4 _OfcmWindXZ;
        struct Input { float2 uv_MainTex; fixed4 color : COLOR; };
        void vert(inout appdata_full v) {
            float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;
            float wave=sin(p.x*.32+p.z*.415+_Time.y*1.89)+.32*sin(_Time.y*4.01+p.z);
            float2 gust=_OfcmWindXZ.xy/max(1,_OfcmWind);
            float2 shift=gust*(.62+.38*wave)*saturate(_OfcmWind*.085)*.19*v.color.a;
            v.vertex.xyz+=mul((float3x3)unity_WorldToObject,float3(shift.x,0,shift.y));
        }
        void surf(Input IN,inout SurfaceOutput o) {
            fixed4 base=tex2D(_MainTex,IN.uv_MainTex);
            half3 dye=GammaToLinearSpace(IN.color.rgb);
            half3 leaf=base.rgb*dye;
            half luma=dot(leaf,half3(.22,.69,.09));
            o.Albedo=min(leaf,half3(.27,.36,.22))*half3(.83,1,.84)*(1-_OfcmRain*.21h);
            // Suppress the mirror-like grazing response on crossed, two-sided foliage.
            o.Albedo*=.8h+.2h*saturate(luma*6);
            o.Alpha=base.a;
        }
        ENDCG
    }
    FallBack "Transparent/Cutout/VertexLit"
}
