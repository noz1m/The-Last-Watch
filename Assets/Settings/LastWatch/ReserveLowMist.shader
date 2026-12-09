Shader "The Last Watch/Reserve Low Mist"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-20" "RenderType"="Transparent" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; float distanceToEye : TEXCOORD1; };
            Varyings Vert(float3 position : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings output;
                float3 world = TransformObjectToWorld(position);
                output.position = TransformWorldToHClip(world);
                output.uv = uv;
                output.distanceToEye = distance(GetCameraPositionWS(), world);
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                half width = smoothstep(0.0, 0.22, input.uv.x) * (1.0 - smoothstep(.78, 1.0, input.uv.x));
                half crown = .76 + .16 * sin(input.uv.x * 9.8 + _Time.y * .09);
                half height = smoothstep(0, .15, input.uv.y) * (1.0 - smoothstep(.22, crown, input.uv.y));
                half range = smoothstep(7, 30, input.distanceToEye) * (1.0 - smoothstep(110, 180, input.distanceToEye));
                half drift = .70 + .16 * sin(input.uv.x * 19 + _Time.y * .14) + .09 * sin(input.uv.x * 36);
                return half4(lerp(half3(.55,.63,.60), unity_FogColor.rgb, .78), width * height * range * drift * .20);
            }
            ENDHLSL
        }
    }
}
