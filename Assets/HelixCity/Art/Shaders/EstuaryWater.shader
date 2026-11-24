Shader "Helix/Estuary Water"
{
    Properties { _BaseColor("Deep water",Color)=(.03,.13,.18,1) }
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
            struct Varyings { float4 position:SV_POSITION; float3 world:TEXCOORD0; float fog:TEXCOORD1; };
            float4 _BaseColor, _HelixSun;
            float _HelixNight;
            Varyings vert(float4 p:POSITION)
            {
                Varyings o; o.world=TransformObjectToWorld(p.xyz);
                o.position=TransformWorldToHClip(o.world); o.fog=ComputeFogFactor(o.position.z); return o;
            }
            half4 frag(Varyings i):SV_Target
            {
                float2 p=i.world.xz;
                float t=_Time.y;
                float a=cos(dot(p,float2(.18,.34))+t*1.4);
                float b=cos(dot(p,float2(-.66,.25))-t*.83+.9*sin(dot(p,float2(.036,.08))));
                float c=cos(dot(p,float2(.37,-.52))+t*1.15);
                float3 n=normalize(float3(.046*a-.033*b+.014*c,1,.057*a+.019*b-.024*c));
                float3 eye=normalize(_WorldSpaceCameraPos-i.world);
                float fresnel=pow(1-saturate(dot(n,eye)),3);
                float radius = length(p);
                float2 direction = p / max(radius, .01);
                float angle = atan2(direction.y, direction.x + .0001);
                float reach = lerp(13,48,direction.y*.5+.5)
                    + 10*sin(3*angle+.4) + 5*sin(7*angle-.7);
                float border = radius - 199.96 / max(max(abs(direction.x),abs(direction.y)), .001) - reach;
                float foam = (1-smoothstep(.2,2.9,abs(border-.5))) * saturate(.48+.34*a+.22*c);
                float shallows = 1-smoothstep(0,17,abs(border));
                float sparkle=pow(saturate(dot(reflect(-_HelixSun.xyz,n),eye)),72);
                float3 color=lerp(_BaseColor.rgb,float3(.25,.40,.47),fresnel)*(1-.68*_HelixNight);
                color += float3(.035,.082,.073)*shallows*(1-.64*_HelixNight);
                return half4(MixFog(color+foam*.22+sparkle*float3(.9,.63,.35),i.fog),1);
            }
            ENDHLSL
        }
    }
}
