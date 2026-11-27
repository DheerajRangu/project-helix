Shader "Helix/Urban Surface"
{
    Properties
    {
        _BaseColor("Tint", Color) = (1,1,1,1)
        _BaseMap("Surface tile", 2D) = "white" {}
        _BumpMap("Surface normal", 2D) = "bump" {}
        [Toggle(_HELIX_SCANNED_SURFACE)] _ScannedSurface("Use packed surface map", Float) = 0
        _SurfaceMap("Packed ambient occlusion, roughness, metallic", 2D) = "white" {}
        _TileMeters("Tile width and height in metres", Vector) = (2,2,0,0)
        _Smoothness("Smoothness", Range(0,1)) = .2
        _Weathering("Weathering", Range(0,1)) = 0
        _DampPatches("Damp patches", Range(0,1)) = 0
        [HideInInspector] _Cull("Cull", Float) = 2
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
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma shader_feature_local_fragment _HELIX_SCANNED_SURFACE
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            TEXTURE2D(_SurfaceMap); SAMPLER(sampler_SurfaceMap);
            half _HelixDamp;
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float4 _TileMeters;
                half _Smoothness;
                half _Weathering;
                half _DampPatches;
            CBUFFER_END

            struct Attributes
            {
                float4 position : POSITION;
                float3 normal : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                float4 shadow : TEXCOORD2;
                half fog : TEXCOORD3;
                half3 vertexLighting : TEXCOORD4;
            };

            Varyings Vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings output;
                VertexPositionInputs p = GetVertexPositionInputs(input.position.xyz);
                output.position = p.positionCS;
                output.world = p.positionWS;
                output.normal = TransformObjectToWorldNormal(input.normal);
                output.shadow = GetShadowCoord(p);
                output.fog = ComputeFogFactor(p.positionCS.z);
                output.vertexLighting = VertexLighting(p.positionWS, output.normal);
                return output;
            }

            float SurfaceHash(float2 cell)
            {
                float3 q = frac(cell.xyx * float3(.1031, .11369, .13787));
                q += dot(q, q.yzx + 19.19);
                return frac((q.x + q.y) * q.z);
            }

            float SurfaceNoise(float2 p)
            {
                float2 cell = floor(p), f = frac(p);
                f = f*f*(3-2*f);
                float low = lerp(SurfaceHash(cell), SurfaceHash(cell + float2(1,0)), f.x);
                float high = lerp(SurfaceHash(cell + float2(0,1)), SurfaceHash(cell + 1), f.x);
                return lerp(low, high, f.y);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half3 normal = normalize(input.normal);
                // The generated surfaces are axis-aligned, so use one world projection per face.
                half3 tangent = abs(normal.x) > .7h ? half3(0,0,1) : half3(1,0,0);
                half3 bitangent = cross(normal, tangent);
                float2 uv = float2(dot(input.world, tangent), dot(input.world, bitangent)) / _TileMeters.xy;
                half3 sampled = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv));
                InputData lighting = (InputData)0;
                lighting.positionWS = input.world;
                lighting.normalWS = normalize(tangent * sampled.x + bitangent * sampled.y + normal * sampled.z);
                lighting.viewDirectionWS = SafeNormalize(GetWorldSpaceViewDir(input.world));
                lighting.shadowCoord = input.shadow;
                lighting.bakedGI = SampleSH(lighting.normalWS);
                lighting.vertexLighting = input.vertexLighting;
                lighting.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.position);
                lighting.shadowMask = 1;

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = _BaseColor.rgb * SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).rgb;
                surface.smoothness = _Smoothness;
                surface.occlusion = 1;
                #if defined(_HELIX_SCANNED_SURFACE)
                half3 arm = SAMPLE_TEXTURE2D(_SurfaceMap, sampler_SurfaceMap, uv).rgb;
                surface.occlusion = lerp(1, arm.r, .65h);
                surface.smoothness = 1 - arm.g;
                surface.metallic = arm.b;
                #endif
                UNITY_BRANCH if (_Weathering > .001h || _DampPatches > .001h)
                {
                    float2 position = float2(dot(input.world, tangent), dot(input.world, bitangent));
                    half isGround = saturate(normal.y);
                    half broad = SurfaceNoise(position * float2(.34, lerp(.18, .49, isGround)));
                    half fine = SurfaceNoise(position * float2(2.8, lerp(.46, 1.7, isGround)) + 27);
                    half grime = smoothstep(.39h, .80h, broad*.72h + fine*.28h);
                    half damp = smoothstep(.52h,.83h,broad*.80h + fine*.20h) * _DampPatches * _HelixDamp * isGround;
                    surface.albedo *= (1 - grime * _Weathering * .26h) * (1 - damp * .27h);
                    surface.smoothness = lerp(surface.smoothness, .73h, damp*.66h);
                }
                surface.alpha = 1;
                half4 color = UniversalFragmentPBR(lighting, surface);
                return half4(MixFog(color.rgb, input.fog), 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
