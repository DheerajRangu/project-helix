Shader "Helix/Metropolitan terrain"
{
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            half _HelixNight;
            struct V { float3 p:POSITION; float3 n:NORMAL; half4 tint:COLOR; };
            struct F { float4 p:SV_POSITION; float3 world:TEXCOORD0; half3 n:TEXCOORD1; half3 tint:TEXCOORD2; half fog:TEXCOORD3; };
            F Vert(V v)
            {
                F o;
                o.world=TransformObjectToWorld(v.p);
                o.p=TransformWorldToHClip(o.world);
                o.n=TransformObjectToWorldNormal(v.n);
                o.tint=v.tint.rgb;
                o.fog=ComputeFogFactor(o.p.z);
                return o;
            }
            half4 Frag(F i):SV_Target
            {
                Light sun=GetMainLight();
                half detail=1-smoothstep(40,210,distance(_WorldSpaceCameraPos,i.world));
                half grain=1-.07h*detail*(1-sin(dot(i.world.xz,float2(2.23,1.83)))*
                    sin(dot(i.world.xz,float2(-3.04,2.94))));
                half sunAngle=saturate(dot(normalize(i.n),sun.direction));
                half3 lighting=lerp(half3(.42,.45,.48),half3(.20,.26,.37),_HelixNight)
                    + sunAngle*sun.color*.64h*(1-_HelixNight);
                return half4(MixFog(i.tint*grain*lighting,i.fog),1);
            }
            ENDHLSL
        }
    }
}
