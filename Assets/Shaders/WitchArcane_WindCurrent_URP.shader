Shader "WitchCourier/ArcaneWindCurrent_URP"
{
    Properties
    {
        [HDR] _MainColor("Wind Ribbon Color", Color) = (0.42, 0.92, 1.0, 1.0)
        [HDR] _SecondaryColor("Golden Spark Color", Color) = (1.0, 0.82, 0.42, 1.0)
        _ScrollSpeed("Upward Scroll Speed", Float) = 1.85
        _SwirlFreq("Swirl Ribbons", Float) = 6.0
        _Opacity("Overall Opacity", Range(0,1)) = 0.55
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Blend SrcAlpha One
        Cull Off
        ZWrite Off

        Pass
        {
            Name "ArcaneWindPass"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _MainColor;
                half4 _SecondaryColor;
                float _ScrollSpeed;
                float _SwirlFreq;
                half _Opacity;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalOS : TEXCOORD0;
                float2 uv : TEXCOORD1;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.normalOS = IN.normalOS;
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                // Hide flat cylinder top/bottom end-caps completely so only ethereal vertical wind ribbons show!
                float sideMask = 1.0 - smoothstep(0.15, 0.45, abs(IN.normalOS.y));
                if (sideMask < 0.01) discard;

                float t = _Time.y * _ScrollSpeed;
                float u = IN.uv.x;
                float v = IN.uv.y;

                // Animated swirling Genshin Anemo wind streaks!
                float swirl1 = sin((u * _SwirlFreq + v * 3.5 - t) * 6.2831853);
                float swirl2 = sin((u * (_SwirlFreq * 1.7) - v * 2.2 - t * 1.4) * 6.2831853);
                float streak = smoothstep(0.38, 0.94, swirl1 * 0.65 + swirl2 * 0.35);

                // Soft vertical fade at bottom and top of cylinder
                float vFade = smoothstep(0.0, 0.20, v) * smoothstep(1.0, 0.68, v);
                half3 col = lerp(_MainColor.rgb, _SecondaryColor.rgb, saturate(swirl2 * 0.5 + 0.5) * 0.45h);
                half alpha = saturate((0.06h + streak * 0.94h) * vFade * sideMask * _Opacity);
                return half4(col * 1.65h, alpha);
            }
            ENDHLSL
        }
    }
}
