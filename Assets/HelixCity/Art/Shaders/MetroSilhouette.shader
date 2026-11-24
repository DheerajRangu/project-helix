Shader "Helix/Metro silhouette"
{
    Properties { _BaseColor("District color",Color)=(.4,.4,.4,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
            CBUFFER_END
            half _HelixNight;
            struct V {float3 p:POSITION; float3 n:NORMAL;};
            struct F {float4 p:SV_POSITION; half3 n:TEXCOORD0; float3 world:TEXCOORD1; half fog:TEXCOORD2;};
            F Vert(V i)
            {
                F o;
                o.world=TransformObjectToWorld(i.p);
                o.p=TransformWorldToHClip(o.world);
                o.n=TransformObjectToWorldNormal(i.n);
                o.fog=ComputeFogFactor(o.p.z);
                return o;
            }
            half4 Frag(F i):SV_Target
            {
                half3 n=normalize(i.n);
                half3 day=half3(.44,.49,.53)+saturate(dot(n,GetMainLight().direction))*.65h;
                float2 cell=floor(float2(i.world.y/3.6,(abs(n.z)>.5?i.world.x:i.world.z)/7));
                half occupancy=step(.79h,frac(sin(dot(cell,float2(17.3,41.7)))*1458.3));
                half windows=step(.65h,frac(i.world.y/3.6))*(1-abs(n.y))*occupancy;
                half3 color=lerp(_BaseColor.rgb*day,_BaseColor.rgb*half3(.22,.27,.41),_HelixNight)
                    + windows*_HelixNight*half3(.29,.19,.096);
                return half4(MixFog(color,i.fog),1);
            }
            ENDHLSL
        }
    }
}
