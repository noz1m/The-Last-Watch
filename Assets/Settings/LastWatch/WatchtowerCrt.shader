Shader "The Last Watch/CCTV Glass"
{
    Properties { _BaseMap ("Live video", 2D) = "black" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(float4 position : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings output;
                output.position = TransformObjectToHClip(position.xyz);
                output.uv = uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 offset = (input.uv - 0.5) * 2.0;
                float2 curved = offset * (1.0 + 0.037 * dot(offset, offset));
                float2 uv = curved * 0.5 + 0.5;
                float border = 1.0 - smoothstep(0.94, 1.0, max(abs(curved.x), abs(curved.y)));
                half3 video = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, saturate(uv)).rgb;
                float scan = 1.0 - 0.055 * saturate(1.0 - fwidth(uv.y) * 180.0) *
                             (0.5 + 0.5 * cos(uv.y * 1130.97));
                half3 reflection = half3(0.026, 0.021, 0.014) * saturate(uv.y - uv.x * 0.45);
                half3 display = video * half3(0.78, 0.98, 0.95) * scan * (1.0 - 0.12 * dot(offset, offset));
                return half4(display * border + reflection, 1);
            }
            ENDHLSL
        }
    }
}
