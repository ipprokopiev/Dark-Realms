Shader "DarkRealms/Enemy Focus"
{
    Properties
    {
        _Color ("Color", Color) = (1, .6, .2, 1)
        _Width ("Outline width", Float) = .026
        _Cull ("Cull", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent+5" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull [_Cull]
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Color;
            float _Width;
            CBUFFER_END
            float4 Vert(float3 position : POSITION, float3 normal : NORMAL) : SV_POSITION
            {
                float3 world = TransformObjectToWorld(position);
                if (_Width > 0)
                    world += TransformObjectToWorldNormal(normal) * _Width;
                return TransformWorldToHClip(world);
            }
            half4 Frag() : SV_Target { return _Color; }
            ENDHLSL
        }
    }
}
