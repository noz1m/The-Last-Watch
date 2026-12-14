Shader "The Last Watch/Wildlife Coat"
{
    Properties
    {
        _Color ("Tint", Color) = (1,1,1,1)
        [PerRendererData] _AnimalPose ("Gait, effort, flap, glance", Vector) = (0,0,0,0)
        [PerRendererData] _AnimalMotion ("Forage, pulse, bank, species", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        CBUFFER_START(UnityPerMaterial)
        half4 _Color;
        CBUFFER_END
        UNITY_INSTANCING_BUFFER_START(Wildlife)
            UNITY_DEFINE_INSTANCED_PROP(float4, _AnimalPose)
            UNITY_DEFINE_INSTANCED_PROP(float4, _AnimalMotion)
        UNITY_INSTANCING_BUFFER_END(Wildlife)

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            half4 color : COLOR;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        float2 RotatePair(float2 v, float angle)
        {
            float s, c;
            sincos(angle, s, c);
            return float2(c * v.x - s * v.y, s * v.x + c * v.y);
        }

        float2 StepOffset(float phase, float length, float height)
        {
            float step = frac(phase);
            if (step < .45)
            {
                float swing = step / .45;
                return float2(lerp(-length, length, smoothstep(0,1,swing)), sin(swing * PI) * height);
            }
            return float2(lerp(length, -length, (step - .45) / .55), 0);
        }

        float3 Animate(float3 p, inout float3 normal)
        {
            float4 pose = UNITY_ACCESS_INSTANCED_PROP(Wildlife, _AnimalPose);
            float4 motion = UNITY_ACCESS_INSTANCED_PROP(Wildlife, _AnimalMotion);
            float kind = motion.w;
            float effort = saturate(pose.y);

            if (kind > 10.5)
            {
                float phase = pose.x + (p.x > 0 ? .5 : 0) + (p.z > 0 ? .32 : 0);
                p.zy += StepOffset(phase,.28,.14) * effort * (1 - smoothstep(.08,.80,p.y));
                float neck = smoothstep(1.1,1.44,p.y) * smoothstep(.06,.32,p.z);
                float dip = neck * (motion.x * 1.98 + .035 * motion.y);
                float turn = neck * pose.w * .47;
                p.xz = float2(0,.35) + RotatePair(p.xz - float2(0,.35),turn);
                normal.xz = RotatePair(normal.xz,turn);
                float2 shoulder = float2(.98,.32);
                p.yz = shoulder + RotatePair(p.yz - shoulder,dip);
                normal.yz = RotatePair(normal.yz,dip);
                return p;
            }

            if (kind > 9.5)
            {
                float leg = (1 - smoothstep(.55, 1.30, p.y)) * (1 - smoothstep(.29, .45, abs(p.x)));
                float arm = smoothstep(.29, .47, abs(p.x)) * (1 - smoothstep(1.55, 2.03, p.y));
                float2 stride = StepOffset(pose.x + (p.x > 0 ? .5 : 0), .28, .16);
                p.zy += stride * leg * effort;
                p.z -= stride.x * arm * effort * .78;
                float turn = pose.w * smoothstep(2.16, 2.37, p.y) * .43;
                p.xz = float2(0,.1) + RotatePair(p.xz - float2(0,.1), turn);
                normal.xz = RotatePair(normal.xz, turn);
                p.y += motion.y * .009 * smoothstep(1.1, 2.1, p.y);
                return p;
            }

            if (kind < .5 || (kind > 1.5 && kind < 3.5))
            {
                float scale = kind < .5 ? .68 : kind < 2.5 ? .94 : 1.6;
                float3 q = p / scale;
                float front = step(0, q.z);
                float gait = pose.x + (q.x > 0 ? .5 : 0) + (front > .5 ? .25 : 0);
                // Anchor the thighs at the body and blend into the articulated stride at the paws.
                float leg = 1 - smoothstep(.08, kind < .5 ? .42 : .49, q.y);
                q.zy += StepOffset(gait, .19, .085) * leg * effort;
                float neck = smoothstep(.37, .68, q.z) * smoothstep(.27, .49, q.y);
                float2 pivot = float2(.53, kind < .5 ? .31 : .37);
                float tilt = (.33 * motion.x + .025 * motion.y) * neck;
                q.yz = pivot + RotatePair(q.yz - pivot, tilt);
                normal.yz = RotatePair(normal.yz, tilt);
                float turn = pose.w * neck * .45;
                q.xz = float2(0,.43) + RotatePair(q.xz - float2(0,.43), turn);
                normal.xz = RotatePair(normal.xz, turn);
                float tail = 1 - smoothstep(-1.12, -.50, q.z);
                q.x += tail * (.07 * motion.y + .07 * sin(pose.x * TWO_PI) * effort);
                q.y += .012 * motion.y * smoothstep(.26, .60, q.y);
                return q * scale;
            }

            if (kind < 1.5)
            {
                float plume = smoothstep(.07, .24, -p.z);
                float puff = plume * (.18 * motion.y + .16 * effort);
                p.xy = float2(0,.11) + RotatePair(p.xy - float2(0,.11), puff);
                normal.xy = RotatePair(normal.xy, puff);
                float head = smoothstep(.07, .13, p.z) * smoothstep(.16, .27, p.y);
                float tilt = head * (motion.x * .30 + effort * .13);
                p.yz = float2(.22,.044) + RotatePair(p.yz - float2(.22,.044), tilt);
                normal.yz = RotatePair(normal.yz, tilt);
                p.z += (.032 * sin(TWO_PI * pose.x)) * effort * (1 - smoothstep(.02,.11,p.y));
                return p;
            }

            bool flying = kind > 6.5;
            float bird = flying ? kind - 3 : kind;
            float scale = bird < 4.5 ? .49 : bird < 5.5 ? .46 : .20;
            float3 q = p / scale;
            if (flying)
            {
                float signX = q.x < 0 ? -1 : 1;
                float wing = smoothstep(.11, .37, abs(q.x)) * smoothstep(.29, .54, q.y);
                float flap = signX * wing * (pose.z + smoothstep(.51, 1.1, abs(q.x)) * .22 * pose.z);
                float2 joint = float2(.125 * signX, bird > 4.5 && bird < 5.5 ? .45 : .53);
                q.xy = joint + RotatePair(q.xy - joint, flap);
                normal.xy = RotatePair(normal.xy, flap);
                q.x += smoothstep(.26, .65, -q.z) * motion.z * .09;
            }
            else
            {
                float leg = 1 - smoothstep(.045,.29,q.y);
                q.zy += StepOffset(pose.x + (q.x > 0 ? .5 : 0), .18, .09) * leg * effort;
                float weight = smoothstep(.37,.64,q.y) * smoothstep(.01,.24,q.z);
                float tilt = weight * (motion.x * (.73 + .21 * motion.y) + effort * .24 * sin(pose.x * TWO_PI));
                q.yz = float2(.45,.095) + RotatePair(q.yz - float2(.45,.095), tilt);
                normal.yz = RotatePair(normal.yz, tilt);
                float turn = weight * pose.w * (bird > 4.5 && bird < 5.5 ? 1.18 : .63);
                q.xz = RotatePair(q.xz, turn);
                normal.xz = RotatePair(normal.xz, turn);
            }

            return q * scale;
        }
        ENDHLSL

        Pass
        {
            Name "Wildlife forward"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half fog : TEXCOORD2;
                float3 coatPosition : TEXCOORD3;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Varyings o;
                float3 normal = v.normalOS;
                VertexPositionInputs p = GetVertexPositionInputs(Animate(v.positionOS.xyz, normal));
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(normal);
                o.fog = ComputeFogFactor(o.positionCS.z);
                o.coatPosition = v.positionOS.xyz;
                o.color = v.color;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half3 n = normalize(i.normalWS);
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half direct = saturate(dot(n, sun.direction));
                half3 ambient = max(half3(.04,.04,.04), SampleSH(n));
                half grazing = saturate(dot(n, -sun.direction) * .5 + .5) * .085;
                half3 illumination = ambient + sun.color * (direct + grazing) * sun.shadowAttenuation;
                float2 strands = float2(i.coatPosition.x * 128 + i.coatPosition.z * 17,
                    i.coatPosition.y * 121 + i.coatPosition.z * 24);
                float strandSize = max(fwidth(strands.x), fwidth(strands.y));
                float2 cell = floor(strands);
                float pigment = frac(dot(frac(cell * float2(.1239, .1282)), float2(37.53, 46.49)));
                half coat = 1 + (pigment - .5) * .24 * (1 - smoothstep(.35, 1.3, strandSize));
                return half4(MixFog(i.color.rgb * _Color.rgb * illumination * coat, i.fog), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Wildlife shadow"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex ShadowVertex
            #pragma fragment ShadowFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            float3 _LightDirection;
            float3 _LightPosition;

            float4 ShadowVertex(Attributes v) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(v);
                float3 normal = v.normalOS;
                float3 positionWS = TransformObjectToWorld(Animate(v.positionOS.xyz, normal));
                float3 normalWS = TransformObjectToWorldNormal(normal);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 direction = normalize(_LightPosition - positionWS);
                #else
                float3 direction = _LightDirection;
                #endif
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, direction)));
            }

            half4 ShadowFragment() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
