Shader "The Last Watch/Reserve Overcast"
{
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 direction : TEXCOORD0;
            };

            Varyings Vert(float4 position : POSITION)
            {
                Varyings output;
                output.position = TransformObjectToHClip(position.xyz);
                output.direction = position.xyz;
                return output;
            }

            float Hash(float2 cell)
            {
                return frac(sin(dot(cell, float2(127.1, 311.7))) * 43758.5453);
            }

            float CloudNoise(float2 p)
            {
                float2 cell = floor(p);
                float2 t = frac(p);
                t = t * t * (3.0 - 2.0 * t);
                return lerp(lerp(Hash(cell), Hash(cell + float2(1, 0)), t.x),
                            lerp(Hash(cell + float2(0, 1)), Hash(cell + 1.0), t.x), t.y);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 direction = normalize(input.direction);
                float elevation = saturate(direction.y);
                float2 projected = direction.xz / max(0.22, direction.y + 0.25);
                float cloud = CloudNoise(projected * 3.6) * 0.64 +
                              CloudNoise(projected * 8.9 + 19.0) * 0.24 +
                              CloudNoise(projected * 19.2 - 7.0) * 0.12;
                half3 horizon = half3(0.025, 0.044, 0.069);
                half3 zenith = half3(0.010, 0.017, 0.035);
                half3 sky = lerp(horizon, zenith, smoothstep(0.0, 0.85, elevation));
                float weight = smoothstep(0.015, 0.28, elevation);
                sky *= lerp(1.0, lerp(0.45, 1.12, cloud), weight);
                float moon = distance(direction, normalize(float3(0.21, 0.18, 1.0)));
                float disc = 1.0 - smoothstep(0.016, 0.0175, moon);
                float halo = exp(-moon * 22.0);
                float craters = CloudNoise(projected * 117.0);
                sky += half3(0.47, 0.61, 0.79) * (disc * (0.66 + craters * 0.30) + halo * 0.13)
                    * smoothstep(0.04, 0.61, cloud);
                return half4(sky, 1.0);
            }
            ENDHLSL
        }
    }
}
