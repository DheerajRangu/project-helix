Shader "Helix/Estuary Sky"
{
    Properties { _Tint ("Horizon", Color) = (.45,.56,.65,1) }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 _Tint;
            float4 _HelixSun;
            float _HelixNight, _HelixCloud;
            struct Vertex { float4 position : SV_POSITION; float3 direction : TEXCOORD0; };
            Vertex vert(float4 p : POSITION)
            {
                Vertex o;
                o.position = TransformObjectToHClip(p.xyz);
                o.direction = p.xyz;
                return o;
            }
            half4 frag(Vertex i) : SV_Target
            {
                float3 ray = normalize(i.direction);
                float elevation = saturate(ray.y);
                float3 daylight = lerp(_Tint.rgb, float3(.092,.25,.44), pow(elevation, .45));
                float twilight = 1 - smoothstep(.08,.7,abs(_HelixSun.y));
                float sunlight = saturate(dot(ray, _HelixSun.xyz));
                daylight += float3(.64,.22,.045) * twilight * pow(sunlight,8);
                float3 sky = lerp(daylight,float3(.027,.05,.102) + .045*(1-elevation),_HelixNight);
                sky = lerp(sky, dot(sky, float3(.2126,.7152,.0722)) * float3(.9,1,1.07), _HelixCloud*.8);
                sky += smoothstep(.9993,.99985,sunlight)*float3(1.8,1.28,.65)*(1-_HelixCloud*.90)*(1-_HelixNight);
                return half4(sky,1);
            }
            ENDHLSL
        }
    }
}
