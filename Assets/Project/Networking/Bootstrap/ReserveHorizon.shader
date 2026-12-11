Shader "The Last Watch/Reserve Horizon"
{
    Properties { _BaseColor ("Canopy tint", Color) = (.16,.24,.17,1) }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half fog : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            float Hash(float2 cell)
            {
                float3 value = frac(float3(cell.xyx) * .1031);
                value += dot(value, value.yzx + 33.33);
                return frac((value.x + value.y) * value.z);
            }

            float Noise(float2 coordinate)
            {
                float2 cell = floor(coordinate);
                float2 weight = frac(coordinate);
                weight *= weight * (3.0 - 2.0 * weight);
                return lerp(lerp(Hash(cell), Hash(cell + float2(1, 0)), weight.x),
                            lerp(Hash(cell + float2(0, 1)), Hash(cell + 1), weight.x), weight.y);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half3 normal = normalize(input.normalWS);
                float2 position = input.positionWS.xz;
                half stands = Noise(position * .022);
                float2 crown = position * .19;
                half crownWeight = 1 - smoothstep(.18, .65, max(fwidth(crown.x), fwidth(crown.y)));
                half canopyGrain = lerp(.5, Noise(crown), crownWeight);
                half3 canopy = _BaseColor.rgb * lerp(half3(.56,.64,.62), half3(1.31,1.27,1.03), stands);
                canopy *= lerp(.76, 1.21, canopyGrain);
                half cliff = 1 - smoothstep(.61, .82, normal.y);
                half3 albedo = lerp(canopy, half3(.17,.16,.14) * lerp(.8, 1.1, stands), cliff);
                Light sun = GetMainLight();
                half3 light = max(SampleSH(normal), half3(.11,.13,.16));
                light += sun.color * (.37 * saturate(dot(normal, sun.direction)));
                return half4(MixFog(albedo * light, input.fog), 1);
            }
            ENDHLSL
        }
    }
}
