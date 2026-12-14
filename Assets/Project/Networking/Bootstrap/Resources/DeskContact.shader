Shader "The Last Watch/Desk Contact"
{
    SubShader
    {
        Tags { "Queue"="Transparent-50" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            ZWrite Off
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 tint : COLOR;
            };
            Varyings Vert(float3 position : POSITION, float2 uv : TEXCOORD0, half4 tint : COLOR)
            {
                Varyings output;
                output.position = TransformObjectToHClip(position);
                output.uv = uv;
                output.tint = tint;
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                half d = dot(input.uv, input.uv);
                half falloff = saturate(1 - d);
                return half4(input.tint.rgb, input.tint.a * falloff * falloff);
            }
            ENDHLSL
        }
    }
}
