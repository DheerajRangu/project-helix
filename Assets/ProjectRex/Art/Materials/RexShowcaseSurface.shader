Shader "Project REX/Bazaar PBR"
{
    Properties
    {
        [MainTexture] _BaseMap ("Weathered surface atlas", 2D) = "white" {}
        [Normal] _BumpMap ("Tangent normals", 2D) = "bump" {}
        _SurfaceMap ("Metallic, occlusion and smoothness", 2D) = "white" {}
        [HideInInspector] _BaseColor ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _AutoFinish ("Rickshaw paint finish", Float) = 0
        [HideInInspector] _WetOnly ("Monsoon-only surface", Float) = 0
        [HideInInspector] _Cull ("Cull", Float) = 2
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
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);    SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap);    SAMPLER(sampler_BumpMap);
            TEXTURE2D(_SurfaceMap); SAMPLER(sampler_SurfaceMap);
            half _HelixNight, _HelixDamp, _WetOnly, _AutoFinish;

            struct Attributes
            {
                float4 position : POSITION;
                float3 normal : NORMAL;
                float4 tangent : TANGENT;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 clip : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half4 tangent : TEXCOORD2;
                float2 uv : TEXCOORD3;
                half fog : TEXCOORD4;
                half3 vertexLight : TEXCOORD5;
            };

            Varyings Vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings output;
                VertexPositionInputs positions = GetVertexPositionInputs(input.position.xyz);
                VertexNormalInputs normals = GetVertexNormalInputs(input.normal,input.tangent);
                output.clip = positions.positionCS;
                output.world = positions.positionWS;
                output.normal = normals.normalWS;
                output.tangent = half4(normals.tangentWS,input.tangent.w*GetOddNegativeScale());
                output.uv = input.uv;
                output.fog = ComputeFogFactor(output.clip.z);
                output.vertexLight = VertexLighting(output.world,output.normal);
                return output;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                if (_WetOnly > .5h) clip(_HelixDamp - .37h);
                half4 packed = SAMPLE_TEXTURE2D(_SurfaceMap, sampler_SurfaceMap, i.uv);
                half3 normal = normalize(i.normal);
                half3 tangent = normalize(i.tangent.xyz);
                half3 bitangent = cross(normal,tangent) * i.tangent.w;
                half3 bump = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap,sampler_BumpMap,i.uv));
                bump = normalize(half3(bump.xy * .74h,bump.z));

                InputData input = (InputData)0;
                input.positionWS = i.world;
                input.normalWS = normalize(tangent*bump.x+bitangent*bump.y+normal*bump.z);
                input.viewDirectionWS = SafeNormalize(GetWorldSpaceViewDir(i.world));
                input.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.clip);
                input.shadowCoord = TransformWorldToShadowCoord(i.world);
                input.bakedGI = SampleSH(input.normalWS);
                input.vertexLighting = i.vertexLight;
                input.shadowMask = 1;

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb;
                surface.metallic = packed.r;
                surface.occlusion = packed.g;
                surface.smoothness = packed.a;
                surface.alpha = 1;
                float2 tile = floor(i.uv*float2(8,4));
                float slot = tile.x+8*tile.y;
                if (_AutoFinish > .5h && (slot == 1 || slot == 30 || slot == 9))
                {
                    half3 paint = slot == 1 ? half3(.016h,.20h,.074h) : slot == 30 ? half3(.73h,.42h,.034h) : half3(.024h,.037h,.048h);
                    surface.albedo = lerp(paint,surface.albedo,.08h);
                    surface.smoothness = slot == 9 ? .82h : .66h;
                    surface.metallic = slot == 9 ? .17h : .30h;
                    input.normalWS = normalize(lerp(normal,input.normalWS,.16h));
                }
                if (slot == 23) surface.emission = surface.albedo*(_HelixNight*3.3h+.04h);
                if (slot == 10)
                {
                    // Some shaded panes carry a dim warm interior fill at night.
                    float hash = frac(sin(dot(floor(i.world.xyz*float3(.3,.44,.3)),float3(17.3,49.9,11.5)))*13426.19);
                    surface.emission = half3(.22h,.116h,.054h)*_HelixNight*step(.66,hash);
                }
                if (slot == 6 || slot == 24)
                {
                    half damp = _HelixDamp * (.54h+.46h*cos(i.world.x*1.18+i.world.z*.34));
                    surface.albedo *= 1-damp*.17h;
                    surface.smoothness = lerp(surface.smoothness,.78h,damp);
                }
                if (_WetOnly > .5h)
                {
                    surface.albedo *= .74h;
                    surface.smoothness = lerp(.75h,.94h,_HelixDamp);
                    input.normalWS = normalize(lerp(normal,input.normalWS,.22h));
                }
                half4 color = UniversalFragmentPBR(input,surface);
                return half4(MixFog(color.rgb,i.fog),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
