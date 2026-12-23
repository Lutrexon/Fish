Shader "IslandNature/VertexColorWind"
{
    Properties
    {
        _ColorTint ("Color Tint", Color) = (1,1,1,1)
        _WindAmplitude ("Wind Amplitude", Range(0,0.5)) = 0.18
        _WindSpeed ("Wind Speed", Range(0,3)) = 0.45
        _WrapLighting ("Wrap Lighting", Range(0,1)) = 0.42
        _AmbientBoost ("Ambient / Grass Bounce", Range(0,2)) = 1.18
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
        }
        LOD 200
        Cull Back

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ColorTint;
                half _WindAmplitude;
                half _WindSpeed;
                half _WrapLighting;
                half _AmbientBoost;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half4 color : COLOR;
                float4 shadowCoord : TEXCOORD2;
                half fogFactor : TEXCOORD3;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                half windMask = input.color.a;
                // Та же временная частота, что и у SNB_Grass: _Time.y * (2 * _WindTrunkSpeed).
                float phase = _Time.y * (2.0 * _WindSpeed);
                positionWS.x += sin(phase) * _WindAmplitude * windMask;
                positionWS.z += windMask * ((_WindAmplitude * 0.5) * cos(phase));

                output.positionWS = positionWS;
                output.positionCS = TransformWorldToHClip(positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.color = input.color;
                output.shadowCoord = TransformWorldToShadowCoord(positionWS);
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half3 normalWS = NormalizeNormalPerPixel(input.normalWS);
                Light mainLight = GetMainLight(input.shadowCoord);
                half ndotl = dot(normalWS, mainLight.direction);
                half wrapped = saturate((ndotl + _WrapLighting) / (1.0h + _WrapLighting));
                half3 ambient = SampleSH(normalWS) * _AmbientBoost;
                half3 direct = mainLight.color * wrapped * mainLight.shadowAttenuation;
                half3 albedo = input.color.rgb * _ColorTint.rgb;
                half3 color = albedo * (ambient + direct);
                color = MixFog(color, input.fogFactor);
                return half4(color, 1);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    }
    FallBack "Universal Render Pipeline/Lit"
}
