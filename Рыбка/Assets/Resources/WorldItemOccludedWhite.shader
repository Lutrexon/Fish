Shader "Hidden/WorldItemOccludedWhite"
{
    Properties
    {
        _FadeNear ("Fade Out Near Distance", Float) = 3
        _FadeFar ("Full Highlight Distance", Float) = 8
    }
    SubShader
    {
        Tags { "Queue"="Transparent+50" "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "OccludedWhiteSilhouette"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Back
            ZTest Greater
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _FadeNear;
                float _FadeFar;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs positions = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionHCS = positions.positionCS;
                output.positionWS = positions.positionWS;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float distanceToCamera = distance(input.positionWS, _WorldSpaceCameraPos);
                float alpha = smoothstep(_FadeNear, _FadeFar, distanceToCamera);
                return half4(1, 1, 1, alpha);
            }
            ENDHLSL
        }
    }
}
