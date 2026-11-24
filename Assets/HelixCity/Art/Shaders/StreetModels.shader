Shader "Helix/Street Models"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct InVertex { float4 pos:POSITION; float3 normal:NORMAL; half4 color:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct OutVertex { float4 clip:SV_POSITION; float3 world:TEXCOORD0; half3 normal:TEXCOORD1; half4 paint:COLOR; half fog:TEXCOORD2; };
            OutVertex vert(InVertex v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                OutVertex o;
                o.world=TransformObjectToWorld(v.pos.xyz);
                o.clip=TransformWorldToHClip(o.world);
                o.normal=TransformObjectToWorldNormal(v.normal);
                o.paint=v.color;
                o.fog=ComputeFogFactor(o.clip.z);
                return o;
            }
            half4 frag(OutVertex i):SV_Target
            {
                Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
                half3 base=i.paint.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                    base=SRGBToLinear(base);
                #endif
                half3 n=normalize(i.normal);
                half3 view=GetWorldSpaceNormalizeViewDir(i.world);
                half3 illumination=max(half3(.1,.115,.13),SampleSH(n))+sun.color*(saturate(dot(n,sun.direction))*sun.shadowAttenuation);
                half rim=pow(1-saturate(dot(n,view)),3);
                half spec=pow(saturate(dot(n,normalize(view+sun.direction))),28)*sun.shadowAttenuation;
                half3 rgb=base*illumination+(spec*sun.color+rim*half3(.17,.25,.29))*i.paint.a;
                return half4(MixFog(rgb,i.fog),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
