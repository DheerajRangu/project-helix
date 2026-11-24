Shader "Helix/Depth-tested sign"
{
    Properties { _MainTex("Font atlas", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Cull Off
            ZTest LEqual
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            struct Vertex { float3 position : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Pixel { float4 position : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            Pixel Vert(Vertex input)
            {
                Pixel output;
                output.position = TransformObjectToHClip(input.position);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }
            half4 Frag(Pixel input) : SV_Target
            {
                half alpha = SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,input.uv).a * input.color.a;
                clip(alpha - .015h);
                return half4(input.color.rgb, alpha);
            }
            ENDHLSL
        }
    }
}
