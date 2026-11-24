Shader "Helix/Estuary Water"
{
    Properties { _BaseColor("Deep water",Color)=(.03,.13,.18,1) _ShoreMap("Baked shore distances",2D)="black" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Varyings { float4 position:SV_POSITION; float3 world:TEXCOORD0; };
            float4 _BaseColor, _HelixSun;
            float _HelixNight, _HelixWaterQuality;
            TEXTURE2D(_ShoreMap); SAMPLER(sampler_ShoreMap);
            Varyings vert(float4 p:POSITION)
            {
                Varyings o; o.world=TransformObjectToWorld(p.xyz);
                o.position=TransformWorldToHClip(o.world); return o;
            }
            half4 frag(Varyings i):SV_Target
            {
                float2 p=i.world.xz;
                float t=_Time.y;
                float a=cos(dot(p,float2(.13,.23))+t*.85 + 1.8*sin(p.x*.024+p.y*.013));
                float b=cos(dot(p,float2(-.41,.18))-t*1.27+1.4*sin(p.x*.058-p.y*.026));
                float c=0;
                if (_HelixWaterQuality > .5)
                    c=cos(dot(p,float2(.32,-.52))+t*1.75+sin(p.x*.17+p.y*.07));
                float3 eye=normalize(_WorldSpaceCameraPos-i.world);
                float detail=1-smoothstep(135,1050,distance(_WorldSpaceCameraPos,i.world));
                float3 n=normalize(float3((.019*a-.029*b+.011*c)*detail,1,
                    (.029*a+.017*b-.017*c)*detail));
                float fresnel=pow(1-saturate(dot(n,eye)),4);
                float coast=(SAMPLE_TEXTURE2D(_ShoreMap,sampler_ShoreMap,p/3000+.5).r-.5)*100;
                float shoreMask=1-smoothstep(1450,1499,max(abs(p.x),abs(p.y)));
                float foam=shoreMask*(1-smoothstep(1,9,abs(coast+1)))*saturate(.35+.26*a+.17*b);
                float shallows=shoreMask*(1-smoothstep(0,36,abs(coast)));
                float sparkle=pow(saturate(dot(reflect(-_HelixSun.xyz,n),eye)),71);
                float3 color=lerp(_BaseColor.rgb,float3(.29,.41,.49),fresnel)*(1-.68*_HelixNight);
                color += float3(.047,.097,.074)*shallows*(1-.64*_HelixNight);
                // Compute depth from the interpolated world point. The horizon uses a
                // single large surface whose vertices can lie behind the near plane.
                float fog=ComputeFogFactor(TransformWorldToHClip(i.world).z);
                return half4(MixFog(color+foam*.22+sparkle*float3(.9,.63,.35),fog),1);
            }
            ENDHLSL
        }
    }
}
