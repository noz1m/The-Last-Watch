Shader "The Last Watch/Recorder Screen"
{
    Properties { [PerRendererData] _MainTex ("Video", 2D) = "black" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            Varyings Vert(float4 position : POSITION, float2 uv : TEXCOORD0, half4 color : COLOR)
            {
                Varyings output;
                output.position = TransformObjectToHClip(position.xyz);
                output.uv = uv;
                output.color = color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half3 source = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv).rgb;
                half gray = dot(source, half3(0.2126, 0.7152, 0.0722));
                half3 video = lerp(source, gray.xxx, 0.46) * half3(0.92, 1.0, 1.02);
                // Lift low-exposure detail on the recorder while retaining black and flame highlights.
                video *= 1.0h + 1.35h * (1.0h - smoothstep(.015h,.26h,gray));
                float2 centered = 2.0 * input.uv - 1.0;
                float vignette = 1.0 - 0.18 * dot(centered, centered);
                float scanline = cos(input.uv.y * 1256.637) * saturate(1.0 - fwidth(input.uv.y) * 230.0);
                float2 pixel = floor(input.uv * float2(640.0, 360.0));
                float grain = frac(sin(dot(pixel, float2(12.9898, 78.233)) + floor(_Time.y * 12.0)) * 43758.5453);
                video = (half3)max(float3(0.0, 0.0, 0.0), video * vignette * (1.0 + 0.033 * scanline) + (grain - 0.35) * 0.007);
                return half4(video, 1.0) * input.color;
            }
            ENDHLSL
        }
    }
}
