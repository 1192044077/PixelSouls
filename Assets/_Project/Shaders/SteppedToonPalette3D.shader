Shader "PixelSoul/URP/SteppedToonPalette3D"
{
    Properties
    {
        _BaseMap ("Palette Texture (Point)", 2D) = "white" {}
        _BaseColor ("Base Tint", Color) = (1, 1, 1, 1)
        _ShadowTint ("Shadow Band Tint", Color) = (0.48, 0.50, 0.56, 1)
        _MidTint ("Mid Band Tint", Color) = (0.78, 0.78, 0.80, 1)
        _ShadowThreshold ("Shadow Threshold", Range(-1, 1)) = 0.05
        _MidThreshold ("Mid Threshold", Range(-1, 1)) = 0.55
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Geometry"
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            Name "UniversalForward"
            Tags { "LightMode" = "UniversalForward" }

            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex ToonVert
            #pragma fragment ToonFrag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _ShadowTint;
                half4 _MidTint;
                half _ShadowThreshold;
                half _MidThreshold;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 normalWS    : TEXCOORD0;
                float2 uv          : TEXCOORD1;
            };

            Varyings ToonVert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                return OUT;
            }

            half4 ToonFrag(Varyings IN) : SV_Target
            {
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv).rgb * _BaseColor.rgb;

                Light mainLight = GetMainLight();
                half3 normalWS = normalize(IN.normalWS);
                half ndotl = dot(normalWS, normalize(mainLight.direction));

                half3 bandTint = ndotl >= _MidThreshold
                    ? half3(1.0h, 1.0h, 1.0h)
                    : (ndotl >= _ShadowThreshold ? _MidTint.rgb : _ShadowTint.rgb);

                half3 finalRgb = albedo * bandTint * mainLight.color;
                return half4(finalRgb, 1.0h);
            }
            ENDHLSL
        }
    }
}
