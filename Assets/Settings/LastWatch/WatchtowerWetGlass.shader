Shader "The Last Watch/Wet Window Glass"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+15" "RenderType"="Transparent" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 worldPosition : TEXCOORD1;
                float3 normal : TEXCOORD2;
            };

            Varyings Vert(float4 position : POSITION, float2 uv : TEXCOORD0, float3 normal : NORMAL)
            {
                Varyings output;
                VertexPositionInputs space = GetVertexPositionInputs(position.xyz);
                output.position = space.positionCS;
                output.worldPosition = space.positionWS;
                output.normal = TransformObjectToWorldNormal(normal);
                output.uv = uv;
                return output;
            }

            float Random(float2 cell)
            {
                return frac(sin(dot(cell, float2(91.7, 29.3))) * 43758.55);
            }

            float Runoff(float2 uv, float columns, float timeOffset)
            {
                float column = floor((uv.x + timeOffset) * columns);
                float speed = lerp(0.15, 0.42, Random(float2(column, timeOffset)));
                float2 p = float2((uv.x + timeOffset) * columns, uv.y * 3.7 + _Time.y * speed);
                float2 cell = floor(p);
                float seed = Random(cell + timeOffset);
                float2 xy = frac(p);
                float head = 0.17 + seed * 0.43;
                float x = abs(xy.x - (0.22 + seed * 0.56 + 0.025 * sin(xy.y * 14.0 + seed * 31.0)));
                float tailDistance = xy.y - head;
                float droplet = 1.0 - smoothstep(0.62, 1.0, length(float2(x / 0.031, tailDistance / 0.041)));
                float trail = (1 - smoothstep(0.009, 0.026, x)) *
                              smoothstep(-0.005, 0.036, tailDistance) * (1 - smoothstep(0.045, 0.32, tailDistance));
                return (droplet * 0.52 + trail * 0.23) * step(0.36, seed);
            }

            float2 Beads(float2 uv)
            {
                float2 grid = uv * float2(65, 27);
                float2 cell = floor(grid);
                float seed = Random(cell);
                float2 center = lerp(0.2, 0.8, float2(seed, Random(cell + 17.0)));
                float2 delta = (frac(grid) - center) / lerp(0.06, 0.20, seed);
                float radius = length(delta * float2(1.0, 0.87));
                float body = 1 - smoothstep(0.65, 1.0, radius);
                float glint = (1 - smoothstep(0.15, 0.55, length(delta - float2(-0.24, 0.36)))) * body;
                return float2(body, glint) * step(0.37, seed);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 view = GetWorldSpaceNormalizeViewDir(input.worldPosition);
                float angle = pow(1 - abs(dot(normalize(input.normal), view)), 2.1);
                float water = Runoff(input.uv, 46.0, 0.0) + 0.65 * Runoff(input.uv, 67.0, 0.018);
                float2 beads = Beads(input.uv) + 0.4 * Beads(input.uv * 1.37 + 0.13);
                float3 waterTint = lerp(float3(0.08, 0.13, 0.17), float3(0.68, 0.80, 0.90),
                    saturate(beads.y * 1.4 + water * 0.85 + angle * 0.24));
                return half4(waterTint, saturate(beads.x * 0.28 + beads.y * 0.39 + water * 0.72 + 0.025 * angle));
            }
            ENDHLSL
        }
    }
}
