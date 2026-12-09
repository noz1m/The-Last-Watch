Shader "The Last Watch/Moss Stone"
{
    Properties
    {
        _BaseColor ("Stone", Color) = (.38,.36,.30,1)
        _MossColor ("Moss", Color) = (.36,.47,.16,1)
        _SurfaceMap ("Rock grain", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Name "Forward"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_SurfaceMap);
            SAMPLER(sampler_SurfaceMap);
            CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half4 _MossColor;
            CBUFFER_END
            struct Attributes { float3 position : POSITION; half3 normal : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 position : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; half fog : TEXCOORD2; };
            Varyings Vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings output;
                output.world = TransformObjectToWorld(input.position);
                output.position = TransformWorldToHClip(output.world);
                output.normal = TransformObjectToWorldNormal(input.normal);
                output.fog = ComputeFogFactor(output.position.z);
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                half3 normal = normalize(input.normal);
                float3 position = input.world * .78;
                half3 blend = abs(normal);
                blend *= blend;
                blend /= dot(blend, 1.0h);
                half3 grain =
                    SAMPLE_TEXTURE2D(_SurfaceMap, sampler_SurfaceMap, position.yz).rgb * blend.x +
                    SAMPLE_TEXTURE2D(_SurfaceMap, sampler_SurfaceMap, position.xz).rgb * blend.y +
                    SAMPLE_TEXTURE2D(_SurfaceMap, sampler_SurfaceMap, position.xy).rgb * blend.z;
                half mineral = dot(grain, half3(.26,.55,.19));
                float seam = sin(position.x * 3.9 + position.z * 5.6 + sin(position.y * 4.3)) *
                    sin(position.z * 6.7 + position.y * 2.5);
                half moss = smoothstep(.36, .78, normal.y + .31 * seam + (mineral - .32) * .92);
                Light sun = GetMainLight();
                half direct = saturate(dot(sun.direction, normal));
                half3 stone = _BaseColor.rgb * (.46 + .98 * sqrt(saturate(mineral)));
                half3 vegetation = _MossColor.rgb * (.46 + 1.15 * mineral);
                half3 color = lerp(stone, vegetation, moss) * (SampleSH(normal) * .73 + sun.color * direct);
                return half4(MixFog(color, input.fog), 1);
            }
            ENDHLSL
        }
    }
}
