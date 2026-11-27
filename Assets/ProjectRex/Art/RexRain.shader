Shader "Project REX/Rain"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Input { float4 position:POSITION; half4 color:COLOR; float2 uv:TEXCOORD0; };
            struct Output { float4 clip:SV_POSITION; half4 color:COLOR; float2 uv:TEXCOORD0; };
            Output Vert(Input i)
            {
                Output o;
                o.clip=TransformObjectToHClip(i.position.xyz);
                o.uv=i.uv;
                o.color=i.color;
                return o;
            }
            half4 Frag(Output i): SV_Target
            {
                half opacity=saturate(1-4*abs(i.uv.x-.5))*saturate(1-2*abs(i.uv.y-.5));
                return half4(i.color.rgb,i.color.a*opacity*.48);
            }
            ENDHLSL
        }
    }
}
