Shader "DarkRealms/Veteran Surface"
{
    Properties
    {
        _BaseColor ("Base color", Color) = (.35,.32,.28,1)
        _SurfaceKind ("Surface kind", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half _SurfaceKind;
            CBUFFER_END
            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 local : TEXCOORD1;
                float3 normal : TEXCOORD2;
                float3 localNormal : TEXCOORD3;
            };
            Varyings Vert(float3 position : POSITION, float3 normal : NORMAL)
            {
                Varyings output;
                output.world = TransformObjectToWorld(position);
                output.position = TransformWorldToHClip(output.world);
                output.local = position;
                output.normal = TransformObjectToWorldNormal(normal);
                output.localNormal = normal;
                return output;
            }
            float Grain(float3 p)
            {
                return frac(sin(dot(p, float3(127.1, 311.7, 74.7))) * 43758.5453);
            }
            float Weave(float2 p)
            {
                float2 wave = sin(p * 580);
                return wave.x * wave.y;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                float3 p = input.local;
                float3 blend = abs(normalize(input.localNormal));
                blend /= max(.01, blend.x + blend.y + blend.z);
                float marks = Grain(floor(p * 352)) - .5;
                float wear = sin(p.x * 23 + sin(p.y * 41)) * cos(p.z * 39 - p.y * 12);
                half specular = .10;
                half power = 17;
                float textureValue;
                if (_SurfaceKind < .5)
                {
                    float weave = Weave(p.yz) * blend.x + Weave(p.xz) * blend.y + Weave(p.xy) * blend.z;
                    textureValue = 1 + .21 * weave + .11 * marks + .10 * wear;
                }
                else if (_SurfaceKind < 1.5)
                {
                    textureValue = 1 + .26 * marks + .13 * wear + .06 * sin(p.y * 310 + sin(p.x * 260));
                    specular = .23;
                }
                else if (_SurfaceKind < 2.5)
                {
                    textureValue = 1 + .19 * sin(p.y * 670 + 2.2 * sin(p.x * 52)) + .16 * wear + .12 * marks;
                    specular = .65;
                    power = 37;
                }
                else if (_SurfaceKind < 3.5)
                {
                    textureValue = 1 + .13 * marks + .08 * wear;
                }
                else
                {
                    textureValue = 1 + .25 * sin(p.x * 730 + p.z * 380 + sin(p.y * 24)) + .16 * marks;
                    specular = .21;
                }
                half3 normal = normalize(input.normal);
                half3 view = GetWorldSpaceNormalizeViewDir(input.world);
                Light sun = GetMainLight(TransformWorldToShadowCoord(input.world));
                half lit = saturate(dot(normal, sun.direction));
                half gloss = pow(saturate(dot(normal, normalize(view + sun.direction))), power) * specular;
                half3 diffuse = max(half3(.24,.25,.27), SampleSH(normal)) +
                    sun.color * (.55 * lit) * sun.shadowAttenuation;
                half3 color = _BaseColor.rgb * textureValue * diffuse + gloss * sun.color * sun.shadowAttenuation;
                #if defined(_ADDITIONAL_LIGHTS)
                    for (uint i = 0; i < GetAdditionalLightsCount(); i++)
                    {
                        Light lamp = GetAdditionalLight(i, input.world);
                        color += _BaseColor.rgb * textureValue * lamp.color * lamp.distanceAttenuation *
                            saturate(dot(normal, lamp.direction)) * .65;
                    }
                #endif
                return half4(color, 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    }
}
