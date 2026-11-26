Shader "Helix/Facade"
{
    Properties
    {
        [NoScaleOffset] _DaySky ("Remote sky reflection", 2D) = "black" {}
        _BaseColor("Glazing tint", Color) = (.23, .37, .43, 1)
        [HideInInspector] _Cull("Cull", Float) = 2
        [HideInInspector] _ZWrite("Depth write", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex FacadeVertex
            #pragma fragment FacadeFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half fog : TEXCOORD2;
                float4 shadowCoord : TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
            CBUFFER_END
            half _HelixNight;
            TEXTURE2D(_DaySky); SAMPLER(sampler_DaySky);

            Varyings FacadeVertex(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                VertexPositionInputs position = GetVertexPositionInputs(v.positionOS.xyz);
                o.world = position.positionWS;
                o.positionCS = position.positionCS;
                o.normal = TransformObjectToWorldNormal(v.normalOS);
                o.fog = ComputeFogFactor(o.positionCS.z);
                o.shadowCoord = GetShadowCoord(position);
                return o;
            }

            float PaneNoise(float2 cell)
            {
                float3 p = frac(cell.xyx * float3(.1031, .11369, .13787));
                p += dot(p, p.yzx + 19.19);
                return frac((p.x + p.y) * p.z);
            }

            half4 FacadeFragment(Varyings i) : SV_Target
            {
                half3 n = normalize(i.normal);
                float2 p = float2(abs(n.z) > .5 ? i.world.x : i.world.z, i.world.y) / float2(2.8, 3.5);
                float2 uv = frac(p);
                float2 edge = min(uv, 1.0 - uv);
                float2 aa = max(fwidth(p), .001);
                half2 glazed = smoothstep(float2(.035, .11) - aa, float2(.035, .11) + aa, edge);
                half pane = glazed.x * glazed.y * (1.0h - abs(n.y));

                half variation = PaneNoise(floor(p));
                half3 viewDirection = SafeNormalize(GetWorldSpaceViewDir(i.world));
                half3 reflection = reflect(-viewDirection, n);
                half sky = saturate(reflection.y * 1.8h + .54h);
                half3 reflectedColor = lerp(half3(.12h, .145h, .168h), half3(.48h, .60h, .71h), sky);
                float2 panoramaUV = float2(frac(.73 - atan2(reflection.z, reflection.x) / TWO_PI),
                    .5 + asin(clamp(reflection.y, -1, 1)) / PI);
                half3 photographed = min(SAMPLE_TEXTURE2D_LOD(_DaySky, sampler_DaySky, panoramaUV, 3).rgb, 2.0h);
                photographed = photographed * .74h / (1 + photographed * .60h);
                reflectedColor = lerp(reflectedColor, photographed,
                    smoothstep(.07h, .30h, reflection.y) * (1 - _HelixNight) * .78h);
                half grazing = 1.0h - saturate(dot(viewDirection, n));
                half horizon=1-smoothstep(.06h,.30h,abs(reflection.y));
                reflectedColor+=horizon*half3(.075h,.097h,.118h);
                half3 sheet = lerp(_BaseColor.rgb, reflectedColor, .35h + .44h * grazing);
                sheet *= lerp(.70h, 1.15h, variation);
                half blind = step(variation, .32h) * step(uv.y, .27h + variation);
                sheet = lerp(sheet, half3(.32h, .30h, .27h), blind * .52h);

                Light sun = GetMainLight(i.shadowCoord);
                half diffuse = saturate(dot(n, sun.direction)) * sun.shadowAttenuation;
                half3 daylight = half3(.42h, .46h, .51h) + .65h * diffuse * sun.color;
                half3 color = lerp(half3(.11h, .12h, .13h), sheet, pane) * daylight;
                color *= lerp(1.0h, .38h, _HelixNight);
                float2 floorBand = float2(floor(p.x / 4), floor(p.y));
                half occupied = PaneNoise(floorBand + float2(37, 11));
                half lit = smoothstep(.57h, .69h, occupied + (variation - .5h) * .25h) * pane;
                half3 room = lerp(half3(.63h, .37h, .16h), half3(.67h, .71h, .66h), variation);
                color += room * _HelixNight * lit * (.40h + .27h * uv.y);
                return half4(MixFog(color, i.fog), 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
