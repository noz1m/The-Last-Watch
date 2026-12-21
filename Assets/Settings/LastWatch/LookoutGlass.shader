Shader "The Last Watch/Lookout Glass"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+12" "RenderType"="Transparent" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Shade
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/EntityLighting.hlsl"
            struct Output { float4 clip : SV_POSITION; float3 world : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; };
            Output Vertex(float3 p:POSITION,float3 n:NORMAL,float2 uv:TEXCOORD0)
            {
                Output o;
                o.clip=TransformObjectToHClip(p);
                o.world=TransformObjectToWorld(p);
                o.n=TransformObjectToWorldNormal(n);
                o.uv=uv;
                return o;
            }
            half4 Shade(Output i):SV_Target
            {
                float3 v=GetWorldSpaceNormalizeViewDir(i.world);
                float3 n=normalize(i.n);
                float f=1-saturate(abs(dot(v,n)));
                float2 edge=min(i.uv,1-i.uv)*float2(6,2.42);
                float dust=1-smoothstep(0,.105,min(edge.x,edge.y));
                float streak=.55+.22*sin(i.uv.x*321)+.18*sin(i.uv.x*833+i.uv.y*2);
                half4 raw=SAMPLE_TEXTURECUBE_LOD(unity_SpecCube0,samplerunity_SpecCube0,reflect(-v,n),1.8+dust);
                half3 reflected=DecodeHDREnvironment(raw,unity_SpecCube0_HDR);
                return half4(min(reflected,1.15)+half3(.125,.104,.078)*dust*streak,
                    .021+.19*f*f*f+.105*dust*streak);
            }
            ENDHLSL
        }
    }
}
