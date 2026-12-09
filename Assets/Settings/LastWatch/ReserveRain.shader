Shader "The Last Watch/Reserve Rain"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float3 position : POSITION;
                float2 corner : TEXCOORD0;
                float2 random : TEXCOORD1;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                half opacity : TEXCOORD1;
            };

            float4x4 _NorthCabinWorldToLocal;
            float4x4 _SouthCabinWorldToLocal;

            float OutsideCabin(float3 world, float4x4 worldToCabin)
            {
                float3 cabin = mul(worldToCabin, float4(world, 1)).xyz;
                bool sheltered = max(abs(cabin.x), abs(cabin.z)) < 5.3 &&
                    cabin.y > -0.2 && cabin.y < 4.35;
                return sheltered ? 0 : 1;
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 camera = GetCameraPositionWS();
                float speed = lerp(8, 15, input.random.x);
                float falling = input.position.y * 2 - _Time.y * speed;
                // Wrap a continuous world-space tile around each camera. The distance fade
                // hides the horizontal seam and the top and bottom of the falling cycle.
                float2 offset = input.position.xz + float2(26, 19) - camera.xz;
                float2 horizontal = camera.xz + (frac(offset / 108 + 0.5) - 0.5) * 108;
                float phase = frac((falling - camera.y) / 27 + 0.5);
                float3 world = float3(horizontal.x, camera.y + (phase - 0.5) * 27, horizontal.y);
                world.xz += (phase - 0.5) * float2(2.2, -1.1);
                float3 toCamera = camera - world;
                float distanceToCamera = length(toCamera);
                float3 right = normalize(cross(float3(0, 1, 0), toCamera) + float3(0.001, 0, 0));
                float streakLength = lerp(0.36, 0.82, input.random.x);
                float shelteredFade = OutsideCabin(world, _NorthCabinWorldToLocal) *
                    OutsideCabin(world, _SouthCabinWorldToLocal);
                world += right * ((input.corner.x - 0.5) * lerp(0.016, 0.043, input.random.y)) +
                         float3(0.082, 1, -0.041) * (input.corner.y * streakLength);
                output.position = TransformWorldToHClip(world);
                output.uv = input.corner;
                output.opacity = shelteredFade * smoothstep(0.55, 1.65, distanceToCamera) *
                    (1 - smoothstep(17, 49, distanceToCamera)) * smoothstep(0.0, 0.09, phase) *
                    (1 - smoothstep(0.91, 1.0, phase)) * lerp(0.29, 0.64, input.random.y);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half profile = 1 - abs(input.uv.x * 2 - 1);
                half shape = profile * smoothstep(0, 0.17, input.uv.y) * (1 - smoothstep(0.3, 1, input.uv.y));
                return half4(0.49, 0.60, 0.70, shape * input.opacity);
            }
            ENDHLSL
        }
    }
}
