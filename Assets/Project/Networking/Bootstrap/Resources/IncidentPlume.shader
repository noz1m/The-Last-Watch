Shader "The Last Watch/Incident Plume"
{
    Properties { _Mode ("Smoke 0, flame 1, ember 2", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Blend One OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _Mode;
            CBUFFER_END

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 tint : COLOR;
                half fog : TEXCOORD1;
            };
            Varyings Vert(float3 position : POSITION, float2 uv : TEXCOORD0, half4 color : COLOR)
            {
                Varyings o;
                o.position = TransformObjectToHClip(position);
                o.uv = uv;
                o.tint = color;
                o.fog = ComputeFogFactor(o.position.z);
                return o;
            }

            float hash21(float2 p)
            {
                float3 q = frac(p.xyx * float3(.1031,.1030,.0973));
                q += dot(q, q.yzx + 33.33);
                return frac((q.x + q.y) * q.z);
            }
            float noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f*f*(3-2*f);
                return lerp(lerp(hash21(i),hash21(i+float2(1,0)),f.x),
                            lerp(hash21(i+float2(0,1)),hash21(i+1),f.x), f.y);
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.uv * 2 - 1;
                float a = saturate(1-dot(p,p));
                half3 rgb = i.tint.rgb;
                if (_Mode > 1.5)
                {
                    rgb *= 6;
                    a *= a;
                }
                else
                {
                    float2 uv = i.uv * 4 + float2(i.tint.r * 7, -_Time.y * (_Mode > .5 ? 3.5 : .28));
                    float n = noise(uv)*.57 + noise(uv*2.12)*.29 + noise(uv*4.31)*.14;
                    if (_Mode > .5)
                    {
                        float h = i.uv.y;
                        float width = .62 - .57*h;
                        float d = abs(p.x + (n-.5)*(.55+h));
                        a *= 1-smoothstep(width*.32,width,d);
                        a *= smoothstep(.16,.62,n+.29-h*.30);
                        rgb = lerp(half3(1.6,.045,.002),half3(3.9,1.65,.19),saturate(a*1.32-h*.81));
                    }
                    else
                    {
                        a = smoothstep(.02,.88,a*(.55+n)) * (.42+.58*n);
                        rgb *= .65+.65*n;
                    }
                }
                a *= i.tint.a;
                return half4(MixFog(rgb,i.fog)*a,a);
            }
            ENDHLSL
        }
    }
}
