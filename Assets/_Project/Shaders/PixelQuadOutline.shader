Shader "PixelSoul/URP/PixelQuadOutline"
{
    Properties
    {
        _BaseMap ("RenderTexture", 2D) = "white" {}
        _OutlineColor ("Outline Color (#0B1016)", Color) = (0.043137, 0.062745, 0.086275, 1)
        _HitFlashColor ("Hit Flash Color (#E3DDD1)", Color) = (0.890196, 0.866667, 0.819608, 1)
        _HitFlashAmount ("Hit Flash Amount", Range(0, 1)) = 0
        _Cutoff ("Alpha Cutoff", Range(0.01, 0.99)) = 0.5
        [Toggle] _OutlineEnabled ("Enable 1px Outline", Float) = 1
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            float4 _BaseMap_TexelSize;
            half4 _OutlineColor;
            half4 _HitFlashColor;
            half _HitFlashAmount;
            half _Cutoff;
            half _OutlineEnabled;
        CBUFFER_END

        struct Attributes
        {
            float4 positionOS : POSITION;
            float2 uv         : TEXCOORD0;
        };

        struct Varyings
        {
            float4 positionHCS : SV_POSITION;
            float2 uv          : TEXCOORD0;
        };

        Varyings PixelQuadVert(Attributes IN)
        {
            Varyings OUT;
            OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
            OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
            return OUT;
        }

        half4 PixelQuadFrag(Varyings IN) : SV_Target
        {
            half4 col = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv);

            if (col.a >= _Cutoff)
            {
                half3 rgb = lerp(col.rgb, _HitFlashColor.rgb, saturate(_HitFlashAmount));
                return half4(rgb, 1.0h);
            }

            if (_OutlineEnabled > 0.5h)
            {
                float2 texel = _BaseMap_TexelSize.xy;
                half aL = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv + float2(-texel.x, 0)).a;
                half aR = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv + float2( texel.x, 0)).a;
                half aD = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv + float2(0, -texel.y)).a;
                half aU = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv + float2(0,  texel.y)).a;

                half maxNeighbor = max(max(aL, aR), max(aD, aU));
                if (maxNeighbor >= _Cutoff)
                {
                    return half4(_OutlineColor.rgb, 1.0h);
                }
            }

            discard;
            return half4(0, 0, 0, 0);
        }
        ENDHLSL

        Pass
        {
            Name "Universal2D"
            Tags { "LightMode" = "Universal2D" }

            HLSLPROGRAM
            #pragma vertex PixelQuadVert
            #pragma fragment PixelQuadFrag
            ENDHLSL
        }

        Pass
        {
            Name "UniversalForward"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex PixelQuadVert
            #pragma fragment PixelQuadFrag
            ENDHLSL
        }
    }
}
