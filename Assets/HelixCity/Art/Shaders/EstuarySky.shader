Shader "Helix/Estuary Sky"
{
    Properties
    {
        _Tint ("Horizon", Color) = (.45,.56,.65,1)
        [NoScaleOffset] _DaySky ("Photographed daylight", 2D) = "black" {}
    }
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
            TEXTURE2D(_DaySky); SAMPLER(sampler_DaySky);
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
            float CloudHash(float2 cell)
            {
                float3 q=frac(cell.xyx*float3(.1031,.11369,.13787));
                q+=dot(q,q.yzx+19.19);
                return frac((q.x+q.y)*q.z);
            }

            float CloudNoise(float2 p)
            {
                float2 id=floor(p), f=frac(p);
                f=f*f*(3-2*f);
                // Hash the integer lattice coordinate directly so adjacent cells share their corners.
                float4 v=float4(CloudHash(id),CloudHash(id+float2(1,0)),
                    CloudHash(id+float2(0,1)),CloudHash(id+float2(1,1)));
                return lerp(lerp(v.x,v.y,f.x),lerp(v.z,v.w,f.x),f.y);
            }

            half4 frag(Vertex i) : SV_Target
            {
                float3 ray = normalize(i.direction);
                float elevation = saturate(ray.y);
                float3 horizon = lerp(_Tint.rgb, float3(.41,.44,.46), _HelixCloud);
                float3 highSky = lerp(float3(.12,.26,.39), float3(.31,.34,.36), _HelixCloud);
                float3 daylight = lerp(horizon, highSky, pow(elevation, .45));
                float twilight = 1 - smoothstep(.08,.7,abs(_HelixSun.y));
                float sunlight = saturate(dot(ray, _HelixSun.xyz));
                daylight += float3(.64,.22,.045) * twilight * pow(sunlight,8);
                float2 plane = ray.xz / max(.14,ray.y+.16)*1.7+float2(_Time.y*.0016, 2.19);
                float cloudDensity=.56*CloudNoise(plane)+.28*CloudNoise(plane*2.15+4.38)
                    +.16*CloudNoise(plane*4.62+11.7);
                float coverage=smoothstep(lerp(.54,.34,_HelixCloud),lerp(.75,.63,_HelixCloud),cloudDensity);
                coverage*=smoothstep(-.018,.22,ray.y);
                float3 clouds=lerp(float3(.48,.50,.51),float3(.68,.69,.68),coverage);
                clouds+=twilight*sunlight*float3(.20,.076,.02);
                daylight=lerp(daylight,clouds,lerp(coverage*.89, .50 + .45*coverage, _HelixCloud));
                float2 panoramaUV = float2(frac(.73 - atan2(ray.z, ray.x) / TWO_PI),
                    .5 + asin(clamp(ray.y, -1, 1)) / PI);
                float3 photographed = min(SAMPLE_TEXTURE2D(_DaySky, sampler_DaySky, panoramaUV).rgb, 3.5);
                photographed = photographed * .78 / (1 + photographed * .30);
                float photoWeight = smoothstep(.015, .18, ray.y) * (1 - _HelixCloud * .88)
                    * (1 - twilight * .65);
                daylight = lerp(daylight, photographed, photoWeight);
                float3 sky = lerp(daylight,float3(.027,.05,.102) + .045*(1-elevation),_HelixNight);
                sky = lerp(sky, dot(sky, float3(.2126,.7152,.0722)) * float3(.9,1,1.07), _HelixCloud*.8);
                sky += smoothstep(.9993,.99985,sunlight)*float3(1.8,1.28,.65)*(1-_HelixCloud*.90)*(1-_HelixNight);
                return half4(sky,1);
            }
            ENDHLSL
        }
    }
}
