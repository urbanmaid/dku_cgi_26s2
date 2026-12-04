Shader "WitchCourier/AcropolisRiverWater_URP"
{
    Properties
    {
        _NormalMap("Tiled Water Normal Map", 2D) = "bump" {}
        _FoamMap("Seamless Organic Foam Map", 2D) = "black" {}
        _DeepColor("Deep Twilight River Color", Color) = (0.055, 0.138, 0.225, 0.96)
        _ShallowColor("Shallow Embankment Water", Color) = (0.115, 0.275, 0.345, 0.88)
        _SkyHorizonColor("Twilight Horizon Reflection", Color) = (0.76, 0.44, 0.32, 1.0)
        _SkyMidColor("Twilight Mid-Sky Reflection", Color) = (0.30, 0.24, 0.44, 1.0)
        _SkyZenithColor("Twilight Night Zenith Reflection", Color) = (0.11, 0.16, 0.30, 1.0)
        _SunSpecColor("Sunset / Moon Glint Color", Color) = (1.0, 0.85, 0.62, 1.0)
        _LampReflColor("Gas Lamp Water Shimmer Color", Color) = (1.0, 0.72, 0.34, 1.0)
        _FoamColor("Bank Shoreline Foam Color", Color) = (0.76, 0.83, 0.90, 1.0)
        _NormalScale1("Primary Swell Tiling", Float) = 0.044
        _NormalScale2("Secondary Ripple Tiling", Float) = 0.115
        _NormalStrength("Wave Normal Strength", Range(0.02, 0.6)) = 0.26
        _FlowSpeed("River Current Speed", Vector) = (0.032, 0.006, -0.016, 0.022)
        _Smoothness("Water Glossiness", Range(0.5, 0.99)) = 0.95
        _FresnelPower("Fresnel Falloff", Range(1.2, 6.0)) = 2.6
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-50" }

        Pass
        {
            Name "AcropolisRiverWaterForward"
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            ZWrite On
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_NormalMap);
            SAMPLER(sampler_NormalMap);
            TEXTURE2D(_FoamMap);
            SAMPLER(sampler_FoamMap);

            CBUFFER_START(UnityPerMaterial)
                half4 _DeepColor;
                half4 _ShallowColor;
                half4 _SkyHorizonColor;
                half4 _SkyMidColor;
                half4 _SkyZenithColor;
                half4 _SunSpecColor;
                half4 _LampReflColor;
                half4 _FoamColor;
                float4 _FlowSpeed;
                float _NormalScale1;
                float _NormalScale2;
                half _NormalStrength;
                half _Smoothness;
                half _FresnelPower;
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

            Varyings vert(Attributes IN)
            {
                Varyings OUT = (Varyings)0;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float t = _Time.y;
                posWS.y += sin(posWS.x * 0.18 - t * 1.15 + posWS.z * 0.11) * 0.028
                         + cos(posWS.x * 0.31 + t * 0.85 - posWS.z * 0.24) * 0.012;
                OUT.positionWS = posWS;
                OUT.positionCS = TransformWorldToHClip(posWS);
                OUT.uv = IN.uv;
                OUT.fogFactor = ComputeFogFactor(OUT.positionCS.z);
                return OUT;
            }

            // Smooth distance to the actual stone quay walls (zero fake seam where East Canal meets Grand River!)
            float ComputeRealQuayBankDist(float wx, float wz)
            {
                float dNorth = max(0.0, 82.0 - wz);
                float dCanalW = max(0.0, wx - 42.0);
                float dCanalE = max(0.0, 58.0 - wx);
                float dCanal = min(dCanalW, dCanalE);
                if (wz >= 54.0)
                {
                    // Inside Grand River: south bank only exists outside the East Canal opening (x < 42 or x > 58)
                    float inOpening = smoothstep(41.0, 43.0, wx) * smoothstep(59.0, 57.0, wx);
                    float dSouthSolid = max(0.0, wz - 54.0);
                    float dCornerW = length(float2(wx - 42.0, wz - 54.0));
                    float dCornerE = length(float2(wx - 58.0, wz - 54.0));
                    float dSouth = lerp(dSouthSolid, min(dCornerW, dCornerE), inOpening);
                    return min(dNorth, dSouth);
                }
                return dCanal;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float t = _Time.y;
                float2 uv1 = IN.positionWS.xz * _NormalScale1 + _FlowSpeed.xy * t;
                float2 uv2 = IN.positionWS.xz * _NormalScale2 + _FlowSpeed.zw * t;
                float2 uv3 = IN.positionWS.xz * (_NormalScale2 * 2.2) + float2(0.014, -0.020) * t;

                // Silky 3-octave normal-mapped water waves: clearly readable liquid ripples with ZERO harsh clipping!
                half3 n1 = UnpackNormalScale(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, uv1), _NormalStrength);
                half3 n2 = UnpackNormalScale(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, uv2), _NormalStrength * 0.65h);
                half3 n3 = UnpackNormalScale(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, uv3), _NormalStrength * 0.35h);

                half2 slopeXZ = n1.xy + n2.xy + n3.xy;
                half3 N = normalize(half3(slopeXZ.x, 1.0h, slopeXZ.y));
                half3 Nsoft = normalize(half3(slopeXZ.x * 0.52h, 1.0h, slopeXZ.y * 0.52h));

                half3 V = GetWorldSpaceNormalizeViewDir(IN.positionWS);
                Light mainLight = GetMainLight();

                float bankDist = ComputeRealQuayBankDist(IN.positionWS.x, IN.positionWS.z);

                // Luminous emerald-sapphire river depth + subtle underwater caustic wave modulation + quay wall AO
                half shallowFactor = smoothstep(4.5h, 0.3h, (half)bankDist);
                half wallAO = lerp(0.68h, 1.0h, smoothstep(0.0h, 2.2h, (half)bankDist));
                half3 baseWater = lerp(_DeepColor.rgb, _ShallowColor.rgb, shallowFactor * 0.62h) * wallAO;

                // Subtle liquid subsurface current glow so ripples read richly even in shadow!
                half causticTex = SAMPLE_TEXTURE2D(_FoamMap, sampler_FoamMap, uv1 * 0.85 + slopeXZ * 0.15).r;
                half waveCrest = saturate(dot(N, normalize(half3(-0.35h, 0.90h, 0.25h))) * 0.5h + 0.5h);
                baseWater += half3(0.025h, 0.068h, 0.095h) * (causticTex * 0.65h + waveCrest * 0.45h);

                // Smooth 3-stop twilight sky mirror reflection (refined dusk-rose -> mauve -> midnight sapphire; never washes out at low grazing angle!)
                half ndv = saturate(dot(Nsoft, V));
                half fresnel = 0.14h + 0.50h * pow(1.0h - ndv, _FresnelPower);
                half3 R = reflect(-V, Nsoft);
                half ry = saturate(abs(R.y));
                half3 skyLow = lerp(_SkyHorizonColor.rgb, _SkyMidColor.rgb, smoothstep(0.0h, 0.22h, ry));
                half3 skyRefl = lerp(skyLow, _SkyZenithColor.rgb, smoothstep(0.16h, 0.65h, ry));

                // Soft warm twilight sunset shimmer across the rippled sky reflection
                half sunsetGlow = pow(saturate(dot(normalize(half3(R.x, 0.06h, R.z)), normalize(half3(mainLight.direction.x, 0.06h, mainLight.direction.z)))), 4.0h);
                skyRefl += _SunSpecColor.rgb * sunsetGlow * 0.32h;

                half3 col = lerp(baseWater, skyRefl, fresnel);

                // Crisp twilight sun/moon diamond sparkles dancing across wave crests
                half3 H = normalize(V + mainLight.direction);
                half specBroad = pow(saturate(dot(Nsoft, H)), 48.0h) * 0.42h;
                half specGlint = pow(saturate(dot(N, H)), 260.0h) * 1.65h;
                col += _SunSpecColor.rgb * mainLight.color * (specBroad + specGlint);

                // Shimmering warm golden water reflections from the Bridge Gas Lamps & Waterfront Streetlamps!
                // Broken organically by the live ripple normals (slopeXZ) like real Venice / Fontaine twilight water!
                float rx = IN.positionWS.x + slopeXZ.x * 3.8;
                float rz = IN.positionWS.z + slopeXZ.y * 3.8;
                // Bridge lamps at X = 0, -28, +28 along Z = 68 + Waterfront quay lamps every 16m along Z = 54 & 82
                float bridgeGlow0 = exp(-((rx * rx) * 0.025 + (rz - 68.0) * (rz - 68.0) * 0.008));
                float bridgeGlowW = exp(-(((rx + 28.0) * (rx + 28.0)) * 0.035 + (rz - 68.0) * (rz - 68.0) * 0.010));
                float bridgeGlowE = exp(-(((rx - 28.0) * (rx - 28.0)) * 0.035 + (rz - 68.0) * (rz - 68.0) * 0.010));
                float lampPeriodic = pow(saturate(cos(rx * 0.3927) * 0.5 + 0.5), 4.0);
                float quayLamps = lampPeriodic * (exp(-(rz - 55.0) * (rz - 55.0) * 0.045) + exp(-(rz - 81.0) * (rz - 81.0) * 0.045))
                                * smoothstep(95.0, 65.0, abs(IN.positionWS.x));
                half rippleBreak = smoothstep(0.18h, 0.85h, saturate(0.45h + slopeXZ.y * 2.4h + slopeXZ.x * 1.6h));
                half lampShimmer = (half)(bridgeGlow0 * 0.85 + bridgeGlowW * 0.65 + bridgeGlowE * 0.65 + quayLamps * 0.55) * (0.28h + 0.95h * rippleBreak);
                col += _LampReflColor.rgb * lampShimmer * 0.68h;

                // REAL URP Additional Point Lights (illuminates moving riverboat lantern halos in real time!)
                #if defined(_ADDITIONAL_LIGHTS)
                    uint lightCount = GetAdditionalLightsCount();
                    for (uint i = 0u; i < lightCount; ++i)
                    {
                        Light extra = GetAdditionalLight(i, IN.positionWS);
                        half atten = extra.distanceAttenuation * extra.shadowAttenuation;
                        half3 eH = normalize(V + extra.direction);
                        half eBroad = pow(saturate(dot(Nsoft, eH)), 18.0h) * 0.65h;
                        half eSparkle = pow(saturate(dot(N, eH)), 110.0h) * 1.90h;
                        col += extra.color * (eBroad + eSparkle) * atten;
                    }
                #endif

                // Delicate lacy organic foam strictly along real stone quay walls!
                half foamTex = SAMPLE_TEXTURE2D(_FoamMap, sampler_FoamMap, uv2 * 1.45 + slopeXZ * 0.25).r;
                half bankFoam = smoothstep(1.25h, 0.06h, (half)bankDist) * smoothstep(0.35h, 0.82h, foamTex);
                col = lerp(col, _FoamColor.rgb, saturate(bankFoam * 0.38h));

                col = MixFog(col, IN.fogFactor);
                half alpha = lerp(0.96h, 0.86h, shallowFactor);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
