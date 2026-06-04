Shader "Retro/PS1_Vertex_Affine_Lit_Final"
{
    Properties
    {
        _MainTex ("Base Texture (Atlas)", 2D) = "white" {}
        _JitterIntensity ("Vertex Jitter (Grid Scale)", Range(10, 400)) = 120.0
        _ColorTint ("Color Tint", Color) = (1,1,1,1)
        _AmbientLight ("Ambient Multiplier", Range(0.0, 1.0)) = 0.2
    }

    SubShader
    {
        Tags
        {
            "RenderType"="Opaque"
            "RenderPipeline"="UniversalPipeline"
        }

        LOD 100

        Pass
        {
            Name "ForwardLit"
            Tags
            {
                "LightMode"="UniversalForward"
            }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            // Main directional light shadows
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            // Additional point/spot lights
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _ADDITIONAL_LIGHT_SHADOWS

            // Unity 6 URP Forward+
            #pragma multi_compile _ _FORWARD_PLUS

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/CommonMaterial.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 uvAffine : TEXCOORD0;
                float3 worldNormal : TEXCOORD1;
                float3 worldPos : TEXCOORD2;
                float4 shadowCoord : TEXCOORD3;
                float fogFactor : TEXCOORD4;
            };

            Texture2D _MainTex;
            SamplerState sampler_MainTex;

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float _JitterIntensity;
                float4 _ColorTint;
                float _AmbientLight;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;

                VertexPositionInputs vertexInput = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normalInput = GetVertexNormalInputs(input.normalOS);

                float4 clipPos = vertexInput.positionCS;

                // PS1-style vertex snapping
                if (clipPos.w > 0.0)
                {
                    float2 snapGrid = clipPos.xy / clipPos.w;
                    snapGrid = floor(snapGrid * _JitterIntensity) / _JitterIntensity;
                    clipPos.xy = snapGrid * clipPos.w;
                }

                output.positionCS = clipPos;
                output.fogFactor = ComputeFogFactor(clipPos.z);
                output.worldPos = vertexInput.positionWS;
                output.worldNormal = normalInput.normalWS;

                #if defined(_MAIN_LIGHT_SHADOWS) || defined(_MAIN_LIGHT_SHADOWS_CASCADE) || defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                output.shadowCoord = GetShadowCoord(vertexInput);
                #else
                output.shadowCoord = float4(0, 0, 0, 0);
                #endif

                // Affine UV calculation
                float wValue = clipPos.w;
                output.uvAffine.xy = TRANSFORM_TEX(input.uv, _MainTex) * wValue;
                output.uvAffine.z = wValue;

                return output;
            }

            float3 CalculateDiffuseLight(float3 normalWS, Light light)
            {
                float3 lightDir = normalize(light.direction);
                float ndotl = saturate(dot(normalWS, lightDir));

                float attenuation = light.distanceAttenuation * light.shadowAttenuation;

                return light.color * ndotl * attenuation;
            }

            float4 GetMainShadowCoordFragment(Varyings input)
            {
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                return ComputeScreenPos(input.positionCS);
                #elif defined(_MAIN_LIGHT_SHADOWS) || defined(_MAIN_LIGHT_SHADOWS_CASCADE)
                return TransformWorldToShadowCoord(input.worldPos);
                #else
                return float4(0, 0, 0, 0);
                #endif
            }

            float4 frag(Varyings input) : SV_Target
            {
                float2 affineUV = input.uvAffine.xy / input.uvAffine.z;
                float4 texColor = _MainTex.Sample(sampler_MainTex, affineUV);

                float3 normalWS = normalize(input.worldNormal);

                InputData inputData = (InputData)0;
                inputData.positionWS = input.worldPos;
                inputData.normalWS = normalWS;
                inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.worldPos);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                float4 mainShadowCoord = GetMainShadowCoordFragment(input);
                inputData.shadowCoord = mainShadowCoord;

                float3 totalLighting = 0;

                // Main directional light
                Light mainLight = GetMainLight(mainShadowCoord);
                totalLighting += CalculateDiffuseLight(normalWS, mainLight);

                // Additional lights: point, spot, and extra directional lights
                #if defined(_ADDITIONAL_LIGHTS)

                // Forward+ additional directional lights
                #if USE_FORWARD_PLUS
                UNITY_LOOP for (uint lightIndex = 0; lightIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT,
                                               MAX_VISIBLE_LIGHTS); lightIndex++)
                {
                    Light light = GetAdditionalLight(lightIndex, inputData.positionWS, half4(1, 1, 1, 1));
                    totalLighting += CalculateDiffuseLight(normalWS, light);
                }
                #endif

                // Forward additional lights, and Forward+ local clustered lights
                uint pixelLightCount = GetAdditionalLightsCount();

                LIGHT_LOOP_BEGIN(pixelLightCount)
                Light light = GetAdditionalLight(lightIndex, inputData.positionWS, half4(1, 1, 1, 1));
                totalLighting += CalculateDiffuseLight(normalWS, light);
                LIGHT_LOOP_END

                #endif

                totalLighting += _AmbientLight;
                float3 finalColor = texColor.rgb * totalLighting * _ColorTint.rgb;

                finalColor = MixFog(finalColor, input.fogFactor);
                return float4(finalColor, texColor.a);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags
            {
                "LightMode"="ShadowCaster"
            }

            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_shadowcaster

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/CommonMaterial.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float _JitterIntensity;
                float4 _ColorTint;
                float _AmbientLight;
            CBUFFER_END

            float3 _LightDirection;

            Varyings vert(Attributes input)
            {
                Varyings output;

                VertexPositionInputs vertexInput = GetVertexPositionInputs(input.positionOS.xyz);

                float3 worldPos = vertexInput.positionWS;
                float3 worldNormal = TransformObjectToWorldNormal(input.normalOS);

                // Use URP's proper shadow bias instead of manual worldPos -= normal * 0.01
                worldPos = ApplyShadowBias(worldPos, worldNormal, _LightDirection);

                output.positionCS = TransformWorldToHClip(worldPos);

                #if UNITY_REVERSED_Z
                output.positionCS.z = min(output.positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                output.positionCS.z = max(output.positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif

                return output;
            }

            float4 frag(Varyings input) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }
}