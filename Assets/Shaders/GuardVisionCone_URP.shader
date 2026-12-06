Shader "WitchCourier/GuardVisionCone_URP"
{
    Properties
    {
        [HDR] _BaseColor("Cone Fill Color", Color) = (1.0, 0.72, 0.22, 1.0)
        [HDR] _BorderColor("Triangle Border Color", Color) = (1.0, 0.92, 0.58, 1.0)
        _FillOpacity("Floor Fill Opacity", Range(0.0, 1.0)) = 0.28
        _BorderOpacity("Border Line Opacity", Range(0.0, 1.0)) = 0.88
        _RimOpacity("Vertical Edge Curtain Opacity", Range(0.0, 1.0)) = 0.44
        _BorderWidth("Border Line Width", Range(0.005, 0.12)) = 0.032
        _PulseSpeed("Radar Pulse Speed", Range(0.0, 3.0)) = 0.55
        _PulseStrength("Radar Pulse Strength", Range(0.0, 1.0)) = 0.42
        _StripeDensity("Subtle Caution Stripe Density", Range(0.0, 40.0)) = 16.0
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent+15"
            "IgnoreProjector" = "True"
        }

        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        Offset -2, -2

        Pass
        {
            Name "StealthVisionConePass"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _BorderColor;
                half _FillOpacity;
                half _BorderOpacity;
                half _RimOpacity;
                half _BorderWidth;
                float _PulseSpeed;
                half _PulseStrength;
                float _StripeDensity;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                half4  color      : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                half4  color      : COLOR;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                OUT.color = IN.color;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                // u in [0..1] across triangle width (0=left leg, 1=right leg)
                // v in [0..1] forward distance from guard apex (0=guard, 1=far edge)
                float u = IN.uv.x;
                float v = IN.uv.y;

                // Vertex color: R=0 floor triangle, R=1 vertical translucent border curtain; G=height fade (1 at floor -> 0 at top)
                half isCurtain = IN.color.r;
                half heightFade = IN.color.g;

                // Radial attenuation: bright near lantern apex, gently softer toward far edge
                float distFade = lerp(1.0, 0.58, pow(saturate(v), 1.35));

                // Outward sweeping stealth radar wave (gives life with zero C# scripts!)
                float wavePhase = frac(v * 1.15 - _Time.y * _PulseSpeed);
                float radarWave = smoothstep(0.76, 0.96, wavePhase) * smoothstep(1.0, 0.96, wavePhase);

                if (isCurtain > 0.5h)
                {
                    // Vertical translucent light-curtain rim framing all 3 edges of the triangle!
                    float vGlow = pow(saturate(heightFade), 1.9);
                    float baseSeam = smoothstep(0.78, 1.0, heightFade);
                    half3 rimCol = lerp(_BaseColor.rgb, _BorderColor.rgb, baseSeam * 0.75h + radarWave * 0.25h);
                    half rimAlpha = saturate((vGlow * _RimOpacity + baseSeam * 0.28h) * distFade * (1.0h + radarWave * 0.35h));
                    return half4(rimCol * 1.25h, rimAlpha);
                }

                // Distance to left/right legs scales smoothly with v so line width looks physically uniform in world space!
                float sideDist = min(u, 1.0 - u) * lerp(0.18, 1.0, v);
                float farDist = (1.0 - v) * 0.95;
                float edgeDist = min(sideDist, farDist);

                // Crisp anti-aliased triangular outline + soft inner border bloom
                float borderLine = 1.0 - smoothstep(_BorderWidth * 0.45, _BorderWidth, edgeDist);
                float borderGlow = 1.0 - smoothstep(0.0, _BorderWidth * 3.4, edgeDist);

                // Subtle stealth caution scanlines inside the triangle
                float stripes = 0.5 + 0.5 * sin((u * 2.0 - 1.0) * _StripeDensity + v * _StripeDensity * 0.85 - _Time.y * 1.2);
                float stripeAccent = lerp(0.88, 1.08, stripes);

                // Subtle apex lantern focus glow right in front of the guard
                float apexFocus = smoothstep(0.32, 0.0, v) * 0.32;

                half3 col = lerp(_BaseColor.rgb * stripeAccent, _BorderColor.rgb * 1.35h, saturate(borderLine * 0.92 + radarWave * 0.55));
                half alpha = saturate(
                    (_FillOpacity * distFade * stripeAccent)
                    + (borderGlow * 0.22h)
                    + (borderLine * _BorderOpacity)
                    + (radarWave * _PulseStrength * distFade)
                    + apexFocus * _FillOpacity
                );

                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
