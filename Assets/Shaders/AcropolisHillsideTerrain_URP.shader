Shader "WitchCourier/AcropolisHillsideTerrain_URP"
{
    Properties
    {
        _CobbleMap("City Cobblestone 2K Albedo", 2D) = "gray" {}
        _CobbleBump("City Cobblestone 2K Normal", 2D) = "bump" {}
        _StoneMap("Cliff & Embankment Stone 2K Albedo", 2D) = "gray" {}
        _StoneBump("Cliff Stone 2K Normal", 2D) = "bump" {}
        _CobbleTint("Cobble Tint", Color) = (0.72, 0.70, 0.72, 1)
        _CliffTint("Cliff Rock Tint", Color) = (0.52, 0.48, 0.46, 1)
        _GrassDark("Twilight Hillside Moss Dark", Color) = (0.14, 0.21, 0.16, 1)
        _GrassLight("Twilight Hillside Heather Light", Color) = (0.26, 0.34, 0.22, 1)
        _TileScale("World Texture Tiling", Float) = 0.18
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }

        Pass
        {
            Name "HillsideTerrainForward"
            Tags { "LightMode"="UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_CobbleMap); SAMPLER(sampler_CobbleMap);
            TEXTURE2D(_CobbleBump); SAMPLER(sampler_CobbleBump);
            TEXTURE2D(_StoneMap); SAMPLER(sampler_StoneMap);
            TEXTURE2D(_StoneBump); SAMPLER(sampler_StoneBump);

            CBUFFER_START(UnityPerMaterial)
                half4 _CobbleTint;
                half4 _CliffTint;
                half4 _GrassDark;
                half4 _GrassLight;
                float _TileScale;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR; // R = City Cobblestone Mask (1=city, 0=natural hillside grass), G = Cliff/Riverbed override
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half4 color : TEXCOORD2;
                half fogFactor : TEXCOORD3;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT = (Varyings)0;
                VertexPositionInputs pos = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionCS = pos.positionCS;
                OUT.positionWS = pos.positionWS;
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.color = IN.color;
                OUT.fogFactor = ComputeFogFactor(pos.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 uv = IN.positionWS.xz * _TileScale;
                half3 N = normalize(IN.normalWS);

                // Sample real 2K PBR Cobblestone & Cliff Stone textures cleanly!
                half3 cobbleAlb = SAMPLE_TEXTURE2D(_CobbleMap, sampler_CobbleMap, uv).rgb * _CobbleTint.rgb;
                half3 stoneAlb = SAMPLE_TEXTURE2D(_StoneMap, sampler_StoneMap, uv * 0.65).rgb * _CliffTint.rgb;

                // Multi-scale organic hillside moss/heather/granite variation (breaks up flat green hills into rich twilight foliage!)
                half mossVar1 = saturate(sin(IN.positionWS.x * 0.085 + 0.5) * cos(IN.positionWS.z * 0.075 - 0.3) * 0.5h + 0.5h);
                half mossVar2 = saturate(sin((IN.positionWS.x - IN.positionWS.z) * 0.19) * 0.5h + 0.5h);
                half3 grassBase = lerp(_GrassDark.rgb, _GrassLight.rgb, mossVar1 * 0.7h + mossVar2 * 0.3h);
                half3 grassAlb = grassBase * (0.68h + 0.58h * stoneAlb.r);
                // Blend subtle warm granite outcroppings onto outer sloped hillsides
                half outerRock = smoothstep(0.92h, 0.74h, N.y) * (1.0h - saturate(IN.color.r));
                grassAlb = lerp(grassAlb, stoneAlb * 0.85h, outerRock * 0.55h);

                // Slope-driven cliff rock blending + vertex-color city cobble vs natural hill grass!
                half slopeRock = smoothstep(0.84h, 0.52h, N.y);
                half cityMask = saturate(IN.color.r);
                half riverRock = saturate(IN.color.g);

                half3 flatAlb = lerp(grassAlb, cobbleAlb, cityMask);
                half3 albedo = lerp(flatAlb, stoneAlb, saturate(slopeRock + riverRock));

                // Subtle normal perturbation from 2K cobble/stone bump
                half3 bC = UnpackNormalScale(SAMPLE_TEXTURE2D(_CobbleBump, sampler_CobbleBump, uv), 0.75h);
                half3 bS = UnpackNormalScale(SAMPLE_TEXTURE2D(_StoneBump, sampler_StoneBump, uv * 0.65), 0.85h);
                half3 bMix = lerp(bC, bS, saturate(slopeRock + riverRock + (1.0h - cityMask) * 0.5h));
                half3 Nlit = normalize(N + half3(bMix.x, 0.0h, bMix.y) * 0.35h);

                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    shadowCoord = ComputeScreenPos(IN.positionCS);
                #endif
                Light mainLight = GetMainLight(shadowCoord);
                half ndl = saturate(dot(Nlit, mainLight.direction));
                half3 ambient = SampleSH(Nlit) * 0.85h;
                half3 col = albedo * (ambient + mainLight.color * ndl * mainLight.shadowAttenuation);

                // Streetlamp pools illuminate cobblestone terraces & hillside stairs warmly!
                #if defined(_ADDITIONAL_LIGHTS)
                    uint lightCount = GetAdditionalLightsCount();
                    for (uint i = 0u; i < lightCount; ++i)
                    {
                        Light extra = GetAdditionalLight(i, IN.positionWS);
                        half atten = extra.distanceAttenuation * extra.shadowAttenuation;
                        half eNdl = saturate(dot(Nlit, extra.direction));
                        col += albedo * extra.color * (0.25h + 0.75h * eNdl) * atten * 0.75h;
                    }
                #endif

                col = MixFog(col, IN.fogFactor);
                return half4(col, 1.0h);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/SHADOWCASTER"
        UsePass "Universal Render Pipeline/Lit/DEPTHONLY"
    }
    Fallback "Universal Render Pipeline/Lit"
}
