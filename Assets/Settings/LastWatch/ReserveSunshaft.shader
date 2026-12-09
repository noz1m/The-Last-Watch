Shader "The Last Watch/Forest Sunshaft"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-15" "RenderType"="Transparent" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha One
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                half fade : TEXCOORD1;
                float3 world : TEXCOORD2;
            };
            Varyings Vert(float3 position : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings output;
                float3 world = TransformObjectToWorld(position);
                output.position = TransformWorldToHClip(world);
                output.uv = uv;
                float range = distance(world, GetCameraPositionWS());
                output.fade = smoothstep(2, 9, range) * (1.0 - smoothstep(38.0, 78.0, range));
                output.world = world;
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                half edge = smoothstep(0, .76, 1.0 - abs(input.uv.x * 2.0 - 1.0));
                half lengthFade = smoothstep(0, .21, input.uv.y) * (1 - smoothstep(.5, 1, input.uv.y));
                half streak = .68 + .23 * sin(input.uv.x * 38.0 + input.world.x * .12)
                    + .09 * sin(input.uv.x * 74.0 - _Time.y * .25);
                float depth = LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(input.position)), _ZBufferParams);
                half intersection = saturate((depth + TransformWorldToView(input.world).z) * .65);
                return half4(1.0, .81, .54, edge * edge * lengthFade * streak * intersection * input.fade * .11);
            }
            ENDHLSL
        }
    }
}
