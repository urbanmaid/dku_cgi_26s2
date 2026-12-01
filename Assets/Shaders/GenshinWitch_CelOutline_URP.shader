Shader "WitchCourier/GenshinCelOutline_URP"
{
    Properties
    {
        [MainTexture] _BaseMap("Base Texture", 2D) = "white" {}
        [MainColor] _BaseColor("Base Color", Color) = (1,1,1,1)
        _ShadeColor("Cel Shadow Tint", Color) = (0.78,0.68,0.78,1)
        _ShadowThreshold("Cel Shadow Step", Range(-0.5,0.6)) = 0.04
        _ShadowSoftness("Cel Ramp Softness", Range(0.01,0.55)) = 0.14
        _AmbientFill("Anime Ambient Fill", Range(0.1,1.4)) = 0.72
        _FaceMode("Soft Anime Face Mode (0-1)", Range(0,1)) = 0.0
        _AlphaClip("Enable Alpha Cutout (0-1)", Range(0,1)) = 0.0
        _Cutoff("Alpha Cutoff", Range(0,1)) = 0.45
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull Mode", Float) = 2
        _SpecColor("Stylized Specular Color", Color) = (1,0.96,0.90,1)
        _SpecStrength("Specular Strength", Range(0,2)) = 0.28
        _SpecPower("Specular Tightness", Range(8,128)) = 42
        _RimColor("Anime Rim Light Color", Color) = (1.0,0.88,0.72,1)
        _RimStrength("Rim Strength", Range(0,2.5)) = 0.55
        _RimPower("Rim Tightness", Range(1,8)) = 3.6
        [HDR] _EmissionColor("HDR Emission Color", Color) = (0,0,0,1)
        _EmissionStrength("Emission Strength", Range(0,8)) = 0
        _OutlineColor("Ink Outline Color", Color) = (0.28,0.16,0.20,1)
        _OutlineWidth("Outline Thickness", Range(0,0.01)) = 0.0014
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }

        Pass
        {
            Name "GenshinCelForward"
            Tags { "LightMode"="UniversalForward" }
            Cull [_Cull]
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _ShadeColor;
                half4 _SpecColor;
                half4 _RimColor;
                half4 _EmissionColor;
                half4 _OutlineColor;
                half _ShadowThreshold;
                half _ShadowSoftness;
                half _AmbientFill;
                half _FaceMode;
                half _AlphaClip;
                half _Cutoff;
                half _SpecStrength;
                half _SpecPower;
                half _RimStrength;
                half _RimPower;
                half _EmissionStrength;
                float _OutlineWidth;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half fogFactor : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                VertexPositionInputs pos = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionCS = pos.positionCS;
                OUT.positionWS = pos.positionWS;
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.fogFactor = ComputeFogFactor(pos.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN, bool isFrontFace : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv);
                half alpha = tex.a * _BaseColor.a;
                if (_AlphaClip > 0.5h)
                    clip(alpha - _Cutoff);

                half3 albedo = tex.rgb * _BaseColor.rgb;
                half3 N = normalize(IN.normalWS) * (isFrontFace ? 1.0h : -1.0h);
                half3 V = GetWorldSpaceNormalizeViewDir(IN.positionWS);

                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    shadowCoord = ComputeScreenPos(IN.positionCS);
                #endif
                Light mainLight = GetMainLight(shadowCoord);

                // MToon / Genshin luminous anime shading:
                // Body/hair/cloth uses clean 2-step cel ramp; Anime Face Mode prevents harsh shadow blobs across cheeks/nose!
                half ndl = dot(N, mainLight.direction);
                half celBody = smoothstep(_ShadowThreshold - _ShadowSoftness, _ShadowThreshold + _ShadowSoftness, ndl);
                celBody *= lerp(0.55h, 1.0h, mainLight.shadowAttenuation);
                half celFace = lerp(0.76h, 1.0h, smoothstep(-0.45h, 0.35h, ndl));
                half cel = lerp(celBody, celFace, _FaceMode);

                // Preserve bright pastel anime colors even under evening dusk light (pure Genshin/MToon tone curve!)
                half3 litTerm = lerp(half3(1.0h, 0.96h, 0.93h), mainLight.color * 0.92h + half3(0.28h, 0.26h, 0.30h), 0.55h);
                half3 shadeTerm = _ShadeColor.rgb * lerp(_AmbientFill, 0.92h, _FaceMode);
                half3 col = albedo * lerp(shadeTerm, litTerm, cel);

                // Stylized stepped specular gleam (reduced automatically on anime skin/face)
                half3 H = normalize(V + mainLight.direction);
                half specRaw = pow(saturate(dot(N, H)), _SpecPower) * cel;
                half specStep = smoothstep(0.20h, 0.42h, specRaw);
                col += _SpecColor.rgb * specStep * _SpecStrength * (1.0h - _FaceMode * 0.85h);

                // Warm town streetlamps subtly bathe the character in evening golden light!
                #if defined(_ADDITIONAL_LIGHTS)
                    uint lightCount = GetAdditionalLightsCount();
                    for (uint i = 0u; i < lightCount; ++i)
                    {
                        Light extra = GetAdditionalLight(i, IN.positionWS);
                        half atten = extra.distanceAttenuation * extra.shadowAttenuation;
                        half eCel = smoothstep(-0.10h, 0.55h, saturate(dot(N, extra.direction)));
                        col += albedo * extra.color * (0.30h + 0.70h * eCel) * atten * 0.32h;
                    }
                #endif

                // Soft Genshin Fresnel Rim Light (makes anime silhouette pop cleanly against twilight buildings!)
                half fresnel = pow(1.0h - saturate(dot(N, V)), _RimPower);
                half rimStep = smoothstep(0.32h, 0.68h, fresnel);
                col += _RimColor.rgb * rimStep * _RimStrength * (0.50h + 0.50h * cel);

                // HDR Emissive glow (lantern crystal, arcane accents)
                col += _EmissionColor.rgb * _EmissionStrength;

                col = MixFog(col, IN.fogFactor);
                return half4(col, 1.0h);
            }
            ENDHLSL
        }

        // Inverted-Hull Delicate Anime Ink Outline Pass (skipped cleanly when _OutlineWidth <= 0)
        Pass
        {
            Name "AnimeInkOutline"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vertOutline
            #pragma fragment fragOutline
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _ShadeColor;
                half4 _SpecColor;
                half4 _RimColor;
                half4 _EmissionColor;
                half4 _OutlineColor;
                half _ShadowThreshold;
                half _ShadowSoftness;
                half _AmbientFill;
                half _FaceMode;
                half _AlphaClip;
                half _Cutoff;
                half _SpecStrength;
                half _SpecPower;
                half _RimStrength;
                half _RimPower;
                half _EmissionStrength;
                float _OutlineWidth;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half fogFactor : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vertOutline(Attributes IN)
            {
                Varyings OUT = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                if (_OutlineWidth <= 0.00001)
                {
                    OUT.positionCS = float4(0, 0, -2, 1);
                    return OUT;
                }
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 norWS = normalize(TransformObjectToWorldNormal(IN.normalOS));
                float camDist = length(_WorldSpaceCameraPos - posWS);
                float scaledWidth = _OutlineWidth * clamp(camDist * 0.24, 0.55, 1.9);
                posWS += norWS * scaledWidth;
                OUT.positionCS = TransformWorldToHClip(posWS);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.fogFactor = ComputeFogFactor(OUT.positionCS.z);
                return OUT;
            }

            half4 fragOutline(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                if (_OutlineWidth <= 0.00001) discard;
                if (_AlphaClip > 0.5h)
                {
                    half a = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv).a * _BaseColor.a;
                    clip(a - _Cutoff);
                }
                half3 col = MixFog(_OutlineColor.rgb, IN.fogFactor);
                return half4(col, 1.0h);
            }
            ENDHLSL
        }

        // Alpha-Clip Aware Shadow Caster Pass
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vertShadow
            #pragma fragment fragShadow
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _ShadeColor;
                half4 _SpecColor;
                half4 _RimColor;
                half4 _EmissionColor;
                half4 _OutlineColor;
                half _ShadowThreshold;
                half _ShadowSoftness;
                half _AmbientFill;
                half _FaceMode;
                half _AlphaClip;
                half _Cutoff;
                half _SpecStrength;
                half _SpecPower;
                half _RimStrength;
                half _RimPower;
                half _EmissionStrength;
                float _OutlineWidth;
            CBUFFER_END

            float3 _LightDirection;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vertShadow(Attributes IN)
            {
                Varyings OUT = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 norWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.positionCS = TransformWorldToHClip(ApplyShadowBias(posWS, norWS, _LightDirection));
                #if UNITY_REVERSED_Z
                    OUT.positionCS.z = min(OUT.positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    OUT.positionCS.z = max(OUT.positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                return OUT;
            }

            half4 fragShadow(Varyings IN) : SV_Target
            {
                if (_AlphaClip > 0.5h)
                {
                    half a = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv).a * _BaseColor.a;
                    clip(a - _Cutoff);
                }
                return 0;
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/DEPTHONLY"
    }
    Fallback "Hidden/Universal Render Pipeline/FallbackError"
}
