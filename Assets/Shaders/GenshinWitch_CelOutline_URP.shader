Shader "WitchCourier/GenshinCelOutline_URP"
{
    Properties
    {
        [MainTexture] _BaseMap("Base Texture", 2D) = "white" {}
        [MainColor] _BaseColor("Base Color", Color) = (1,1,1,1)
        _ShadeColor("Cel Shadow Tint", Color) = (0.58,0.52,0.68,1)
        _ShadowThreshold("Cel Shadow Step", Range(-0.5,0.6)) = 0.08
        _ShadowSoftness("Cel Ramp Softness", Range(0.01,0.45)) = 0.09
        _AmbientFill("Anime Ambient Fill", Range(0.1,1.2)) = 0.52
        _SpecColor("Stylized Specular Color", Color) = (1,0.95,0.85,1)
        _SpecStrength("Specular Strength", Range(0,2)) = 0.35
        _SpecPower("Specular Tightness", Range(8,128)) = 38
        _RimColor("Anime Rim Light Color", Color) = (1.0,0.84,0.58,1)
        _RimStrength("Rim Strength", Range(0,2.5)) = 0.72
        _RimPower("Rim Tightness", Range(1,8)) = 3.2
        [HDR] _EmissionColor("HDR Emission Color", Color) = (0,0,0,1)
        _EmissionStrength("Emission Strength", Range(0,8)) = 0
        _OutlineColor("Ink Outline Color", Color) = (0.12,0.08,0.11,1)
        _OutlineWidth("Outline Thickness", Range(0,0.01)) = 0.0022
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }

        Pass
        {
            Name "GenshinCelForward"
            Tags { "LightMode"="UniversalForward" }
            Cull Back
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

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv);
                half3 albedo = tex.rgb * _BaseColor.rgb;
                half3 N = normalize(IN.normalWS);
                half3 V = GetWorldSpaceNormalizeViewDir(IN.positionWS);

                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    shadowCoord = ComputeScreenPos(IN.positionCS);
                #endif
                Light mainLight = GetMainLight(shadowCoord);

                // Crisp 2-step Genshin/WuWa anime cel-shading ramp
                half ndl = dot(N, mainLight.direction);
                half cel = smoothstep(_ShadowThreshold - _ShadowSoftness, _ShadowThreshold + _ShadowSoftness, ndl);
                cel *= lerp(0.35h, 1.0h, mainLight.shadowAttenuation);

                half3 lightColor = lerp(_ShadeColor.rgb * _AmbientFill, mainLight.color * 1.15h + _AmbientFill * 0.32h, cel);
                half3 col = albedo * lightColor;

                // Stylized stepped specular highlight (crisp anime hair/brass gleam)
                half3 H = normalize(V + mainLight.direction);
                half specRaw = pow(saturate(dot(N, H)), _SpecPower) * cel;
                half specStep = smoothstep(0.18h, 0.35h, specRaw);
                col += _SpecColor.rgb * specStep * _SpecStrength;

                // Point/Spot streetlamp warm glow on the Witch as she runs through town!
                #if defined(_ADDITIONAL_LIGHTS)
                    uint lightCount = GetAdditionalLightsCount();
                    for (uint i = 0u; i < lightCount; ++i)
                    {
                        Light extra = GetAdditionalLight(i, IN.positionWS);
                        half atten = extra.distanceAttenuation * extra.shadowAttenuation;
                        half eCel = smoothstep(0.05h, 0.45h, saturate(dot(N, extra.direction)));
                        col += albedo * extra.color * (0.25h + 0.75h * eCel) * atten * 0.55h;
                    }
                #endif

                // Crisp Genshin-style grazing Fresnel Rim Light (accentuated on lit side + subtle sky rim)
                half fresnel = pow(1.0h - saturate(dot(N, V)), _RimPower);
                half rimStep = smoothstep(0.28h, 0.62h, fresnel);
                col += _RimColor.rgb * rimStep * _RimStrength * (0.45h + 0.55h * cel);

                // HDR Emissive glow (goggles, broom lantern, arcane gems)
                col += _EmissionColor.rgb * _EmissionStrength;

                col = MixFog(col, IN.fogFactor);
                return half4(col, 1.0h);
            }
            ENDHLSL
        }

        // Inverted-Hull Anime Ink Outline Pass (Genshin / WuWa character pop!)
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
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half fogFactor : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vertOutline(Attributes IN)
            {
                Varyings OUT = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 norWS = normalize(TransformObjectToWorldNormal(IN.normalOS));
                float camDist = length(_WorldSpaceCameraPos - posWS);
                float scaledWidth = _OutlineWidth * clamp(camDist * 0.25, 0.65, 2.2);
                posWS += norWS * scaledWidth;
                OUT.positionCS = TransformWorldToHClip(posWS);
                OUT.fogFactor = ComputeFogFactor(OUT.positionCS.z);
                return OUT;
            }

            half4 fragOutline(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                half3 col = MixFog(_OutlineColor.rgb, IN.fogFactor);
                return half4(col, 1.0h);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/SHADOWCASTER"
        UsePass "Universal Render Pipeline/Lit/DEPTHONLY"
    }
    Fallback "Hidden/Universal Render Pipeline/FallbackError"
}
