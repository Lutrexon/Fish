Shader "Custom/GPUGrassDMI"
{
    Properties
    {
        _Color("Color", Color) = (1,1,1,1)
    }

        SubShader
    {
        Tags {"RenderType" = "Opaque"}
        Pass
        {
            Cull Off

            HLSLINCLUDE
            #include "UnityCG.cginc"

            StructuredBuffer<float4> _Positions;

            float _InstanceCount;

            float4 _Color;

            UNITY_INSTANCING_BUFFER_START(Props)
            UNITY_INSTANCING_BUFFER_END(Props)

            struct appdata
            {
                float3 vertex : POSITION;
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 normal : NORMAL;
            };

            v2f vert(appdata v, uint id : SV_InstanceID)
            {
                v2f o;

                float3 pos = _Positions[id].xyz;
                float scale = _Positions[id].w;

                float3 world = pos + v.vertex * scale;

                o.pos = UnityObjectToClipPos(float4(world, 1));
                o.normal = v.normal;

                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                return _Color;
            }
            ENDHLSL
        }
    }
}