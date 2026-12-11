// The Last Watch / Reserve Foliage
// URP Lit + vertex-based wind animation for understory plants and shrubs.
// Wind bends from the base upward; set _WindRootY to the world-space Y of the mesh pivot.
// Drive _WindStrength and _WindTime globally from ReserveWindDriver.cs.
Shader "The Last Watch/Reserve Foliage"
{
    Properties
    {
        _BaseMap        ("Albedo", 2D)         = "white" {}
        _BaseColor      ("Tint",  Color)       = (1,1,1,1)
        _Cutoff         ("Alpha cutoff",   Range(0,1)) = 0.5
        _Smoothness     ("Smoothness",     Range(0,1)) = 0.2
        _Metallic       ("Metallic",       Range(0,1)) = 0
        _NormalMap      ("Normal map",     2D)         = "bump" {}
        _NormalStrength ("Normal strength",Range(0,2)) = 1

        [Header(Wind)]
        _WindStrength   ("Wind strength",  Range(0,1)) = 0.35
        _WindFrequency  ("Wind frequency", Range(0.1,4)) = 1.4
        _WindGust       ("Gust turbulence",Range(0,1)) = 0.4
        _WindRootY      ("Pivot world Y",  Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
        Cull Off

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma shader_feature_local _NORMALMAP
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_NormalMap); SAMPLER(sampler_NormalMap);

            CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4  _BaseColor;
            half   _Cutoff, _Smoothness, _Metallic, _NormalStrength;
            half   _WindStrength, _WindFrequency, _WindGust, _WindRootY;
            CBUFFER_END

            // Foveated quality globals — written every frame by ReserveFoveatedRenderer.
            // Declared outside the per-material CBUFFER so they can be set via
            // Shader.SetGlobalVector / Shader.SetGlobalFloat from any script.
            float3 _FocusWorldPoint;
            float  _FocusRadius;    // world-space radius around the focus point
            float  _GazeLodBias;    // 1 = neutral, >1 = high quality gaze

            struct Attributes
            {
                float4 position : POSITION;
                float3 normal   : NORMAL;
                float4 tangent  : TANGENT;
                float2 uv       : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 posCS   : SV_POSITION;
                float2 uv      : TEXCOORD0;
                float3 posWS   : TEXCOORD1;
                float3 normalWS: TEXCOORD2;
                float3 tangentWS : TEXCOORD3;
                float3 bitangentWS : TEXCOORD4;
                half   fog     : TEXCOORD5;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // Simple oscillator with two frequencies for turbulent gusting.
            // Near the gaze focus point a third high-frequency octave is blended in,
            // adding micro-trembling detail exactly where the player is looking.
            float2 WindOffset(float3 worldPos, float heightRatio)
            {
                float t   = _Time.y * _WindFrequency;
                float px  = worldPos.x * 0.37 + worldPos.z * 0.19;
                float base = sin(t + px) + _WindGust * sin(t * 2.3 + px * 1.7 + 1.1);
                float gust = sin(t * 0.41 + px * 0.6) * _WindGust;
                float2 dir = float2(0.71, 0.0); // dominant wind direction (east)

                // Foveated detail boost: high-frequency micro-flutter near gaze point.
                float focusDist  = length(worldPos - _FocusWorldPoint);
                float focusWeight = 1.0 - saturate(focusDist / max(_FocusRadius, 0.1));
                focusWeight      = focusWeight * focusWeight; // quadratic falloff
                float microFlutter = sin(t * 5.1 + px * 2.9) * 0.18 * focusWeight * _WindStrength;

                return dir * (base + gust + microFlutter) * heightRatio * heightRatio * _WindStrength * 0.4;
            }

            Varyings Vert(Attributes IN)
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                Varyings OUT;
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                float3 worldPos = TransformObjectToWorld(IN.position.xyz);

                // Height above pivot — clamps to [0,1]. Roots stay fixed; tips bend most.
                float heightRatio = saturate((worldPos.y - _WindRootY) * 0.5);
                float2 windXZ = WindOffset(worldPos, heightRatio);
                worldPos.xz += windXZ;

                OUT.posCS = TransformWorldToHClip(worldPos);
                OUT.posWS = worldPos;
                OUT.normalWS = TransformObjectToWorldNormal(IN.normal);
                float3 tanWS = TransformObjectToWorldDir(IN.tangent.xyz);
                OUT.tangentWS   = tanWS;
                OUT.bitangentWS = cross(OUT.normalWS, tanWS) * IN.tangent.w;
                OUT.uv  = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.fog = ComputeFogFactor(OUT.posCS.z);
                return OUT;
            }

            half4 Frag(Varyings IN) : SV_Target
            {
                half4 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv) * _BaseColor;
                clip(albedo.a - _Cutoff);

                float3 normal = normalize(IN.normalWS);
                #if defined(_NORMALMAP)
                half3 tn = UnpackNormalScale(
                    SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, IN.uv), _NormalStrength);
                float3x3 tbn = float3x3(normalize(IN.tangentWS),
                                        normalize(IN.bitangentWS),
                                        normal);
                normal = normalize(mul(tn, tbn));
                #endif

                InputData lighting = (InputData)0;
                lighting.positionWS = IN.posWS;
                lighting.normalWS   = normal;
                lighting.viewDirectionWS = GetWorldSpaceNormalizeViewDir(IN.posWS);
                lighting.shadowCoord = TransformWorldToShadowCoord(IN.posWS);
                lighting.fogCoord    = IN.fog;
                lighting.bakedGI     = SampleSH(normal);

                SurfaceData surface = (SurfaceData)0;
                surface.albedo      = albedo.rgb;
                surface.alpha       = albedo.a;
                surface.smoothness  = _Smoothness;
                surface.metallic    = _Metallic;
                surface.normalTS    = half3(0, 0, 1);

                half4 color = UniversalFragmentPBR(lighting, surface);
                color.rgb = MixFog(color.rgb, IN.fog);
                return color;
            }
            ENDHLSL
        }

        // Shadow caster pass — required for vegetation to cast shadows.
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4  _BaseColor;
            half   _Cutoff, _Smoothness, _Metallic, _NormalStrength;
            half   _WindStrength, _WindFrequency, _WindGust, _WindRootY;
            CBUFFER_END

            float3 _LightDirection;

            struct ShadowAttribs { float4 pos : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct ShadowVary    { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            float2 WindOffsetS(float3 wp, float hr)
            {
                float t = _Time.y * _WindFrequency;
                float px = wp.x * 0.37 + wp.z * 0.19;
                return float2(0.71,0) * (sin(t+px) + _WindGust*sin(t*2.3+px*1.7+1.1)) * hr * hr * _WindStrength * 0.4;
            }

            ShadowVary ShadowVert(ShadowAttribs IN)
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                ShadowVary OUT;
                float3 wp = TransformObjectToWorld(IN.pos.xyz);
                float hr  = saturate((wp.y - _WindRootY) * 0.5);
                wp.xz += WindOffsetS(wp, hr);
                float3 normalWS = TransformObjectToWorldNormal(float3(0,1,0));
                OUT.pos = TransformWorldToHClip(ApplyShadowBias(wp, normalWS, _LightDirection));
                OUT.uv  = TRANSFORM_TEX(IN.uv, _BaseMap);
                return OUT;
            }

            half4 ShadowFrag(ShadowVary IN) : SV_Target
            {
                half a = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv).a * _BaseColor.a;
                clip(a - _Cutoff);
                return 0;
            }
            ENDHLSL
        }
    }
}
