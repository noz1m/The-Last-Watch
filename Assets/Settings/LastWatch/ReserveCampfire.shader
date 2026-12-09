Shader "The Last Watch/Campfire"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Cull Off
        ZWrite Off
        Blend One OneMinusSrcAlpha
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
                float phase : TEXCOORD1;
            };

            Varyings Vert(float3 position : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings output;
                output.position = TransformObjectToHClip(position);
                output.uv = uv;
                output.phase = dot(TransformObjectToWorld(float3(0, 0, 0)).xz, float2(.67, .43));
                return output;
            }

            float Flame(float2 uv, float time, float offset, float size)
            {
                float h = uv.y / size;
                float width = .24 * saturate(1.06 - h) * smoothstep(0, .10, h);
                float drift = h * (.10 * sin(time - h * 5.2) + .08 * sin(time * 2.18 - h * 10.6));
                return 1.0 - smoothstep(width * .72, width + .008, abs(uv.x - .5 - offset - drift));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float time = _Time.y * 5.7 + input.phase;
                float2 uv = input.uv;
                float main = Flame(uv, time, .015, .76 + .16 * sin(time * 1.2));
                float left = Flame(uv, time + 2.12, -.17, .48 + .14 * sin(time * 1.59));
                float right = Flame(uv, time + 4.25, .17, .51 + .12 * cos(time * 1.84));
                float alpha = saturate(max(main, max(left, right)));
                alpha *= smoothstep(.01, .10, uv.y) * (1.0 - smoothstep(.66, .97, uv.y));
                half3 red = half3(2.1, .34, .024);
                half3 gold = half3(5.4, 2.30, .22);
                half3 core = half3(6.2, 4.0, 1.6);
                half3 color = lerp(red, gold, alpha * (1.0 - uv.y * .7));
                color = lerp(color, core, alpha * (1.0 - smoothstep(.07, .49, uv.y)) * .62);
                return half4(color * alpha * .86, alpha * .86);
            }
            ENDHLSL
        }
    }
}
