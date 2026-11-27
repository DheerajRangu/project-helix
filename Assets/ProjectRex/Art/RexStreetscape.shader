Shader "Project REX/Weathered Streetscape"
{
    Properties
    {
        _Plaster ("Paint and mineral grain", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_Plaster); SAMPLER(sampler_Plaster);
            struct Input { float4 vertex: POSITION; float3 normal: NORMAL; half4 paint: COLOR; };
            struct Output { float4 clip: SV_POSITION; float3 world: TEXCOORD0; half3 normal: TEXCOORD1; half4 paint: COLOR; half fog: TEXCOORD2; };
            Output Vert(Input i)
            {
                Output o;
                o.world=TransformObjectToWorld(i.vertex.xyz);
                o.clip=TransformWorldToHClip(o.world);
                o.normal=TransformObjectToWorldNormal(i.normal);
                o.paint=i.paint;
                o.fog=ComputeFogFactor(o.clip.z);
                return o;
            }
            half4 Frag(Output i): SV_Target
            {
                half3 n=normalize(i.normal);
                half3 tint=i.paint.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                    tint=SRGBToLinear(tint);
                #endif
                float2 coordinate=abs(n.y)>.72h?i.world.xz:abs(n.x)>.7h?i.world.zy:i.world.xy;
                half grain=SAMPLE_TEXTURE2D(_Plaster,sampler_Plaster,coordinate*.43).r;
                half rough=lerp(.69h,1.19h,grain);
                half specularity=i.paint.a;
                rough=lerp(rough,1,saturate(specularity*2));
                Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
                half3 viewer=GetWorldSpaceNormalizeViewDir(i.world);
                half3 diffuse=max(half3(.17,.165,.16),SampleSH(n))+sun.color*saturate(dot(n,sun.direction))*sun.shadowAttenuation;
                half spec=pow(saturate(dot(n,normalize(viewer+sun.direction))),28)*sun.shadowAttenuation;
                half rim=pow(1-saturate(dot(n,viewer)),3);
                half3 color=tint*rough*diffuse+specularity*(spec*sun.color+rim*half3(.13,.20,.23));
                return half4(MixFog(color,i.fog),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
