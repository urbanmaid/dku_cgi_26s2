Shader "WitchCourier/AcropolisRiverWater_URP"
{
    Properties
    {
        _DeepColor("Deep Twilight Water", Color) = (0.06, 0.17, 0.30, 0.94)
        _ShallowColor("Luminous Turquoise Water", Color) = (0.14, 0.40, 0.54, 0.90)
        _FoamColor("Delicate Current Foam", Color) = (0.86, 0.93, 1.0, 1.0)
        _ReflectionColor("Twilight Sunset & Moon Reflection", Color) = (1.0, 0.72, 0.46, 1.0)
        _FlowDir("Flow Direction (XY)", Vector) = (1.0, 0.0, 0.0, 0.0)
        _FlowSpeed("Flow Speed", Range(0.05, 3.0)) = 0.65
        _WaveScale("Wave Scale", Range(0.05, 2.0)) = 0.38
        _SparkleStrength("Moonlight Sparkle", Range(0.0, 3.0)) = 1.15
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-50" }

        Pass
        {
            Name "AcropolisRiverWater"
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            ZWrite On
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _DeepColor;
                half4 _ShallowColor;
                half4 _FoamColor;
                half4 _ReflectionColor;
                float4 _FlowDir;
                half _FlowSpeed;
                half _WaveScale;
                half _SparkleStrength;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
                half fogFactor : TEXCOORD2;
            };

            // Silky elongated Ghibli / Genshin Fontaine river current ripples (non-grid rotated octaves!)
            float riverRipple(float2 p, float t)
            {
                // Elongate along flow (X) so ripples form sleek longitudinal water streaks instead of spots
                float2 s1 = float2(p.x * 0.42 - t * 1.4, p.y * 1.65);
                float2 s2 = float2(p.x * 0.75 + p.y * 0.55 - t * 1.9, p.y * 1.9 - p.x * 0.35);
                float2 s3 = float2(p.x * 1.25 - p.y * 0.72 - t * 2.5, p.y * 2.4 + p.x * 0.45);
                float w = sin(s1.x + sin(s1.y) * 1.2) * 0.45
                        + sin(s2.x + cos(s2.y) * 0.9) * 0.35
                        + sin(s3.x + sin(s3.y) * 0.7) * 0.20;
                return w;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT = (Varyings)0;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float t = _Time.y * _FlowSpeed;
                posWS.y += riverRipple(posWS.xz * 0.22, t) * 0.045;
                OUT.positionWS = posWS;
                OUT.positionCS = TransformWorldToHClip(posWS);
                OUT.uv = IN.uv;
                OUT.fogFactor = ComputeFogFactor(OUT.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float t = _Time.y * _FlowSpeed;
                float2 p = IN.positionWS.xz * _WaveScale;

                float h0 = riverRipple(p, t);
                float hx = riverRipple(p + float2(0.18, 0.0), t);
                float hz = riverRipple(p + float2(0.0, 0.18), t);

                half3 N = normalize(half3((h0 - hx) * 0.85, 1.0, (h0 - hz) * 0.85));
                half3 V = GetWorldSpaceNormalizeViewDir(IN.positionWS);
                Light mainLight = GetMainLight();

                // Rich twilight teal-indigo water base with gentle flowing wave bands
                half band = smoothstep(-0.45h, 0.70h, (half)h0);
                half3 waterCol = lerp(_DeepColor.rgb, _ShallowColor.rgb, band * 0.55h);

                // Subtle bank-edge shore foam + ultra-delicate elongated current ribbons
                half edgeDist = min(min(IN.uv.x, 1.0 - IN.uv.x), min(IN.uv.y, 1.0 - IN.uv.y));
                half shoreFoam = smoothstep(0.045h, 0.008h, edgeDist + (half)h0 * 0.012h);
                half ribbon = smoothstep(0.76h, 0.94h, (half)(riverRipple(p * 1.45, t * 1.25) * 0.5 + 0.5)) * 0.18h;

                // Grazing Fresnel twilight sunset sky reflection
                half fresnel = pow(1.0h - saturate(dot(N, V)), 3.4h);
                waterCol = lerp(waterCol, _ReflectionColor.rgb * 0.68h + half3(0.14h, 0.12h, 0.24h), fresnel * 0.68h);

                // Crisp anime shimmering sunlight / moonlight specular glints
                half3 H = normalize(V + normalize(mainLight.direction + half3(0.0, 0.42, 0.0)));
                half spec = pow(saturate(dot(N, H)), 96.0h);
                half glint = smoothstep(0.28h, 0.62h, spec) * _SparkleStrength;
                waterCol += _ReflectionColor.rgb * glint;

                waterCol = lerp(waterCol, _FoamColor.rgb, saturate(shoreFoam * 0.62h + ribbon));
                waterCol = MixFog(waterCol, IN.fogFactor);
                return half4(waterCol, 0.93h);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
