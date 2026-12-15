Shader "DarkRealms/Cemetery Banner"
{
    Properties { _ClothColor ("Cloth Color", Color) = (.45, .29, .23, 1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _ClothColor;
            CBUFFER_END
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; half wave : TEXCOORD1; };
            Varyings Vert(float3 position : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings output;
                float3 anchor = TransformObjectToWorld(float3(0, 0, 0));
                float time = _Time.y;
                float phase = time * 2.7 + anchor.x * .21 + anchor.z * .16;
                float gust = .65 + .35 * sin(time * .82 + anchor.x * .17);
                float wave = sin(phase - uv.y * 6.1 + uv.x * 2.9);
                position.z += uv.y * gust * (.25 * wave + .09 * sin(phase * 1.68 + uv.x * 8));
                position.x += uv.y * uv.y * .13 * sin(phase * .73);
                output.position = TransformObjectToHClip(position);
                output.uv = uv;
                output.wave = wave;
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                float fade = .87 + .11 * sin(uv.y * 29 + uv.x * 13);
                float border = step(.045, uv.x) * step(uv.x, .085) + step(.915, uv.x) * step(uv.x, .955);
                float crest = step(abs(uv.x - .5) + 1.5 * abs(uv.y - .37), .21);
                half3 cloth = lerp(_ClothColor.rgb, half3(.61, .49, .29), (border + crest) * .52);
                return half4(cloth * fade * (.84 + .16 * input.wave), 1);
            }
            ENDHLSL
        }
    }
}
