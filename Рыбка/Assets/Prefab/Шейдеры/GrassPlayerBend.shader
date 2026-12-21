Shader "Fish/Grass Player Bend"
{
    Properties
    {
        [MainTexture] _MainTex("Grass Texture", 2D) = "white" {}
        [MainColor] _NearColor("Near Color", Color) = (0.23, 0.57, 0.29, 1)
        _FarColor("Far Color", Color) = (0.27, 0.53, 0.20, 1)
        _BaseColor("Base Tint", Color) = (0.43, 0.78, 0.49, 1)
        _BottonColor("Root Tint", Color) = (0.75, 0.74, 0.33, 0)
        _NearForRange("Distance Color Range", Vector) = (3.1, 27.03, 0, 0)
        _Cutoff("Alpha Cutoff", Range(0, 1)) = 0.5
        _WindIntensity("Wind Intensity", Range(0, 1)) = 0.15
        _WindSpead("Wind Speed", Float) = 0.1
        _WindNoiseSpead("Wind Noise Speed", Float) = 0
        _WindNoiseScale("Wind Noise Scale", Vector) = (20.77, 60.4, 0, 0)
        _WindHeight("Wind Height", Float) = 0.5
        _WindNoiseContrast("Wind Noise Contrast", Vector) = (0.45, 1, 0, 0)
        _WindTexture("Wind Noise", 2D) = "gray" {}
        _TerrainColor("Terrain Color", 2D) = "white" {}
        _TerrainSize("Terrain Size", Float) = 50
        _TerrainOffSet("Terrain Offset", Float) = 1
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        Cull Off
        ZWrite On

        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_WindTexture); SAMPLER(sampler_WindTexture);
            TEXTURE2D(_TerrainColor); SAMPLER(sampler_TerrainColor);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _NearColor;
                float4 _FarColor;
                float4 _BaseColor;
                float4 _BottonColor;
                float4 _NearForRange;
                float4 _WindNoiseScale;
                float4 _WindNoiseContrast;
                float _Cutoff;
                float _WindIntensity;
                float _WindSpead;
                float _WindNoiseSpead;
                float _WindHeight;
                float _TerrainSize;
                float _TerrainOffSet;
            CBUFFER_END

            float4 _GrassPlayerPositions[2];
            int _GrassPlayerCount;
            float _GrassBendRadius;
            float _GrassBendStrength;
            float4 _GrassBladeBounds;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                float heightMask : TEXCOORD3;
                float4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings output = (Varyings)0;
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3 positionOS = input.positionOS.xyz;
                float bladeHeight = max(_GrassBladeBounds.y, 0.01);
                float heightMask = saturate((positionOS.y - _GrassBladeBounds.x) / bladeHeight);
                float3 positionWS = TransformObjectToWorld(positionOS);

                float2 bendDirection = 0;
                float bestInfluence = 0;
                for (int playerIndex = 0; playerIndex < 2; playerIndex++)
                {
                    if (playerIndex >= _GrassPlayerCount) break;
                    if (_GrassPlayerPositions[playerIndex].w < 0.5) continue;
                    float2 away = positionWS.xz - _GrassPlayerPositions[playerIndex].xz;
                    float distanceToPlayer = length(away);
                    float influence = 1.0 - smoothstep(_GrassBendRadius * 0.15, _GrassBendRadius, distanceToPlayer);
                    if (influence > bestInfluence)
                    {
                        bestInfluence = influence;
                        bendDirection = distanceToPlayer > 0.001 ? away / distanceToPlayer : float2(1, 0);
                    }
                }

                float2 noiseUv = positionWS.xz * 0.035 + _Time.y * _WindNoiseSpead;
                float noise = SAMPLE_TEXTURE2D_LOD(_WindTexture, sampler_WindTexture, noiseUv, 0).r;
                float wind = sin(_Time.y * _WindSpead + positionWS.x * 0.7 + positionWS.z * 0.43 + noise * 6.28318);
                float windAmount = wind * _WindIntensity * (0.5 + noise * _WindNoiseContrast.x) * heightMask;
                float bendAmount = bestInfluence * _GrassBendStrength * heightMask * bladeHeight * 1.1;
                float3 worldOffset = float3(bendDirection.x * bendAmount + windAmount, -bendAmount * 0.42, bendDirection.y * bendAmount + windAmount * 0.45);
                positionWS += worldOffset;

                output.positionWS = positionWS;
                output.positionCS = TransformWorldToHClip(positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);
                output.heightMask = heightMask;
                output.color = input.color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                clip(tex.a - _Cutoff);

                float cameraDistance = distance(_WorldSpaceCameraPos, input.positionWS);
                float farBlend = saturate((cameraDistance - _NearForRange.x) / max(_NearForRange.y - _NearForRange.x, 0.01));
                float3 palette = lerp(_NearColor.rgb, _FarColor.rgb, farBlend);
                float3 tint = lerp(palette, _BaseColor.rgb, 0.32);
                float3 color = tex.rgb * tint * 1.02;
                float foliageBlend = smoothstep(0.05, 0.62, input.heightMask);
                color = lerp(_BottonColor.rgb * 0.76, color, foliageBlend);

                Light mainLight = GetMainLight();
                float3 normalWS = normalize(input.normalWS);
                float lightAmount = 0.72 + 0.28 * saturate(dot(normalWS, mainLight.direction));
                color *= lightAmount;
                return half4(color, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct ShadowAttributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct ShadowVaryings { float4 positionCS : SV_POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            ShadowVaryings ShadowVert(ShadowAttributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                ShadowVaryings output = (ShadowVaryings)0;
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }
            half4 ShadowFrag(ShadowVaryings input) : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
