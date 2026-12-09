Shader "The Last Watch/Daylight Freshwater"
{
    Properties
    {
        _BaseColor ("Deep water scattering", Color) = (.12,.29,.24,1)
        _FoamColor ("Aerated water", Color) = (.74,.81,.78,1)
        _GlintStrength ("Specular highlight", Range(0,1)) = 1
        _ReflectionStrength ("Reflection strength", Range(0,1)) = 1
        _ReflectionRoughness ("Extra roughness", Range(0,1)) = 0
        _RippleIrregularity ("Irregular ripple movement", Range(0,1)) = 0
        _RippleContrast ("Ripple contrast", Range(0,.4)) = 0
        _Flow ("Current strength", Range(0,1)) = 0
        _Absorption ("Absorption per metre", Range(.1,4)) = 1.6
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-40" "RenderType"="Transparent" }
        Cull Off
        ZWrite On

        Pass
        {
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            #include "ReserveFogLighting.hlsl"

            float4 _ReserveFogWaterOptics;
            half4 _ReserveFogWaterTint;

            CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor, _FoamColor;
            half _Flow, _Absorption, _GlintStrength, _RippleContrast;
            half _ReflectionRoughness, _ReflectionStrength, _RippleIrregularity;
            CBUFFER_END

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 world : TEXCOORD0;
                float2 channel : TEXCOORD1;
                half fog : TEXCOORD2;
            };

            Varyings Vert(float3 position : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings output;
                output.world = TransformObjectToWorld(position);
                output.position = TransformWorldToHClip(output.world);
                output.channel = uv;
                output.fog = ComputeFogFactor(output.position.z);
                return output;
            }

            float Hash(float2 p)
            {
                p = frac(p * float2(.1031, .11369));
                p += dot(p, p.yx + 19.19);
                return frac(p.x * p.y);
            }

            float Noise(float2 p)
            {
                float2 cell = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(cell), Hash(cell + float2(1, 0)), f.x),
                    lerp(Hash(cell + float2(0, 1)), Hash(cell + 1), f.x), f.y);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 p = input.world.xz;
                float time = _Time.y;
                float2 position = GetNormalizedScreenSpaceUV(input.position);
                float3 eye = GetWorldSpaceNormalizeViewDir(input.world);
                float surfaceEye = -TransformWorldToView(input.world).z;
                float groundEye = LinearEyeDepth(SampleSceneDepth(position), _ZBufferParams);
                float pathLength = max(0, groundEye - surfaceEye);
                float depth = pathLength * max(.06, abs(eye.y));
                // The longitudinal UV follows the authored channel, so turbulence travels around bends.
                float current = input.channel.y * 10;
                float run = sin(current * 1.41 - time * 3.0 + sin(input.channel.x * 15));
                float2 wavePosition = p;
                if (_RippleIrregularity > 0)
                {
                    // Bend each wave field at a different scale so the lake has no parallel bands.
                    float waveX = sin(dot(p, float2(.43, -.36)) + time * .31);
                    float waveY = sin(dot(p, float2(.25, .52)) - time * .28 + waveX);
                    wavePosition += float2(waveX, waveY) * (1.7 * _RippleIrregularity);
                }
                float swell = sin(dot(wavePosition, float2(.91, 1.27)) - time * 1.12);
                float cross = sin(dot(wavePosition, float2(-1.71, .82)) + time * 1.53);
                float detail = 1 - smoothstep(.14, .65, max(length(ddx(p)), length(ddy(p))));
                float ripples = sin(dot(wavePosition, float2(4.21, 2.38)) - time * 3.25 + swell + _Flow * run);
                float fine = sin(dot(wavePosition, float2(-6.17, 4.57)) + time * 4.5 + cross);
                float2 slope = float2(.025,.039) * swell + float2(-.039,.02) * cross;
                slope += detail * (float2(.041,.029) * ripples + float2(-.029,.033) * fine + _Flow * run * float2(.036,-.021));
                float3 normal = normalize(float3(slope.x, 1, slope.y));

                float2 bend = mul((float3x3)UNITY_MATRIX_V, normal - float3(0, 1, 0)).xy;
                float2 distorted = clamp(position + bend * min(depth, 1.1) * .063, .001, .999);
                float distortedDepth = LinearEyeDepth(SampleSceneDepth(distorted), _ZBufferParams);
                half3 bottom = SampleSceneColor(distortedDepth > surfaceEye + .05 ? distorted : position);
                half3 transmit = exp(-min(pathLength, 18) * _Absorption * float3(.81,.37,.26));
                Light sun = GetMainLight(TransformWorldToShadowCoord(input.world));
                half lit = saturate(dot(normal, sun.direction)) * sun.shadowAttenuation;
                half3 scatter = MixFog(_BaseColor.rgb * (.56 + .36 * lit), input.fog);
                half3 throughWater = bottom * transmit + scatter * (1 - transmit);

                float3 reflected = reflect(-eye, normal);
                reflected.y = max(.015, reflected.y);
                half3 reflection = GlossyEnvironmentReflection(reflected, saturate(lerp(.19,.29,_Flow) + _ReflectionRoughness), 1);
                half fresnel = .028 + .72 * pow(1 - saturate(dot(eye, normal)), 5);
                half sunGlint = .16 * _GlintStrength * lit * pow(saturate(dot(normal, normalize(sun.direction + eye))), 90);
                half3 reflectionColor = MixFog(reflection + sun.color * sunGlint, input.fog);

                float foam = 0;
                if (_Flow > 0 && detail > .01 && surfaceEye < 110)
                {
                    float2 streakUV = float2(input.channel.x * 16, current * .86 - time * 1.65);
                    float turbulence = Noise(streakUV) * .75 + Noise(streakUV * 2.65) * .25;
                    float rapids = smoothstep(.57,.78,Noise(float2(current * .117, input.channel.x * 2.3)));
                    float bank = smoothstep(.018,.14,depth) * (1 - smoothstep(.15,.48,depth));
                    float crest = smoothstep(.62,.84,turbulence + bank * .27);
                    foam = crest * (bank * .68 + rapids * .59) * detail * _Flow;
                }

                half3 surface = lerp(throughWater, reflectionColor, fresnel * _ReflectionStrength);
                float broadWeight = 1 - _RippleIrregularity * .64;
                surface *= 1 + _RippleContrast * ((swell * .42 + cross * .25) * broadWeight + ripples * detail * .33);
                half3 foamColor = MixFog(_FoamColor.rgb * (.54 + .43 * lit), input.fog);
                surface = lerp(surface, foamColor, saturate(foam));
                // Refraction draws after the opaque fog pass and samples an unfogged opaque
                // texture. Apply the same scattering up to the water surface here.
                if (_ReserveFogWaterOptics.x > .000001)
                {
                    half4 fog = IntegrateReserveFog(GetCameraPositionWS(), input.world,
                        _ReserveFogWaterOptics, _ReserveFogWaterTint.rgb);
                    surface = surface * (1.0h - fog.a) + fog.rgb;
                }
                return half4(surface, 1);
            }
            ENDHLSL
        }
    }
}
