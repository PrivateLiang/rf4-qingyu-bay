Shader "Qingyu/Merchandise"
{
    Properties { _Detail ("Surface fleck and fibre", 2D) = "gray" {} }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 300
        CGPROGRAM
        #pragma target 3.5
        #pragma surface surf Standard fullforwardshadows addshadow vertex:vert
        #include "UnityCG.cginc"

        sampler2D _Detail;
        struct Input { float3 local; float3 normal; float layer; fixed4 color:COLOR; };
        void vert(inout appdata_full v,out Input o){
            UNITY_INITIALIZE_OUTPUT(Input,o);
            o.local=v.vertex.xyz;
            o.normal=v.normal;
            o.layer=v.texcoord.z;
        }

        // Align the grain to the object, not the preview camera. Planar
        // weights are shared by adjacent faces, including the UV seam.
        half4 field(float3 p,float3 w){
            return tex2D(_Detail,p.xy).rgba*w.z+
                tex2D(_Detail,p.yz).rgba*w.x+tex2D(_Detail,p.zx).rgba*w.y;
        }
        void surf(Input i,inout SurfaceOutputStandard o){
            float3 w=i.normal*i.normal; w*=w; w/=max(.001,dot(w,1));
            float3 p=i.local;
            half4 fine=field(p*9.37,w);
            half4 grain=field(p*float3(1.7,1.7,1.7)+.23,w);
            half3 tint=GammaToLinearSpace(i.color.rgb);
            half variation=(fine.b-.5)*.84+(fine.a-.5)*.32+(grain.b-.5)*.45;
            half relief=.13h;
            half shine=.32h;
            half spec=0;
            int tag=(int)round(i.layer);
            if(tag==10||tag==14){
                spec=tag==10?.66h:.39h;
                shine=tag==10?.58h:.41h;
                variation*=.24h;
                relief=.115h;
            } else if(tag==9||tag==12) {
                shine=tag==9?.395h:.59h;
                relief=.06h;
                variation*=.23h;
            } else if(tag==4) {
                half4 cut=field(p*float3(1.35,16.83,4.7),w);
                variation+=.82h*(cut.b-.5h)+.18h*(cut.a-.5h);
                shine=.28h;
            } else if(tag==6 || tag==1) {
                relief=tag==6?.30h:.53h;
                shine=.18h;
                variation+=.7h*(fine.b-.5h)+.36h*(grain.a-.5h);
            } else if(tag==11) {
                shine=.19h;
            }
            o.Normal=normalize(half3((fine.rg*2-1)*relief,1));
            o.Albedo=saturate(tint*(.86h+variation));
            o.Metallic=spec;
            o.Smoothness=saturate(shine+variation*.12h);
        }
        ENDCG
    }
    FallBack "Standard"
}
