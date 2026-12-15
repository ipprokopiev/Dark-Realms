Shader "DarkRealms/Cemetery Shroud"
{
    Properties { _Hero ("Hero", Vector) = (0,0,0,0) _Slope ("View slope", Vector) = (0,0,0,0) }
    SubShader
    {
        Tags { "Queue"="Transparent+70" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            ZWrite Off
            ZTest Always
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Hero;
            float4 _Slope;
            CBUFFER_END
            struct Varyings { float4 position : SV_POSITION; float3 world : TEXCOORD0; };
            Varyings Vert(float3 position : POSITION)
            {
                Varyings output;
                output.world = TransformObjectToWorld(position);
                output.position = TransformWorldToHClip(output.world);
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                float2 ground = input.world.xz + _Slope.xz * (input.world.y - _Hero.y);
                float distanceToHero = length(ground - _Hero.xz);
                half alpha = smoothstep(_Hero.w - 2, _Hero.w, distanceToHero);
                clip(alpha - .001);
                float2 swirls = ground * .31 + float2(_Time.y * .08, -_Time.y * .07);
                half band = .5 + .5 * sin(swirls.x + 1.4 * sin(swirls.y)) * cos(swirls.y * .77);
                return half4(lerp(half3(.021, .034, .043), half3(.062, .09, .106), band), alpha);
            }
            ENDHLSL
        }
    }
}
