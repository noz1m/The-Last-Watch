Shader "TheLastWatch/ReserveChart"
{
    Properties
    {
        [PerRendererData] _MainTex ("Chart", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            sampler2D _MainTex;
            float4 _MainTex_TexelSize, _ClipRect;
            struct Vertex { float4 position : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; float2 local : TEXCOORD1; half4 color : COLOR; };
            Varyings vert(Vertex v)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(v.position);
                o.local = v.position.xy;
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                #ifdef UNITY_UI_CLIP_RECT
                    clip(UnityGet2DClipping(i.local, _ClipRect) - 0.5);
                #endif
                half3 base = tex2D(_MainTex, i.uv).rgb;
                // Retain the source mip chain at desk distance. On magnification recover
                // local contrast and add only high-frequency luminance, locked to map UV.
                float footprint = max(fwidth(i.uv.x)*_MainTex_TexelSize.z, fwidth(i.uv.y)*_MainTex_TexelSize.w);
                half amount = saturate(1.2 - footprint);
                half3 soft = tex2Dbias(_MainTex, float4(i.uv,0,1.0 + log2(max(1.0,rcp(max(.001,footprint)))))).rgb;
                float2 uv = frac(i.uv * 9.0) * .38 + float2(.1,.32);
                half3 fine = tex2Dlod(_MainTex, float4(uv,0,0)).rgb - tex2Dlod(_MainTex, float4(uv,0,2)).rgb;
                half detail = clamp(dot(fine, half3(.25,.65,.1)), -.05, .05);
                half3 color = base + amount * (.34 * (base-soft) + base * detail * 3);
                return half4(saturate(color),1) * i.color;
            }
            ENDCG
        }
    }
}
