Shader "Custom/ArknightsSpineURP"
{
    Properties
    {
        _MainTex ("Main Texture", 2D) = "white" {}
        _Color ("Tint Color", Color) = (1, 1, 1, 1)
        _FlashColor ("Hit Flash Color", Color) = (1, 1, 1, 1)
        _FlashAmount ("Hit Flash Amount", Range(0, 1)) = 0
        _FreezeAmount ("Freeze Tint Amount", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
        }

        Cull Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            Name "ArknightsSpineUnlit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                half4  color      : COLOR;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv          : TEXCOORD0;
                half4  color       : COLOR;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _Color;
                half4 _FlashColor;
                half _FlashAmount;
                half _FreezeAmount;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = TRANSFORM_TEX(IN.uv, _MainTex);
                OUT.color = IN.color * _Color;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv);
                // Spine PNGs from PRTS use Premultiplied Alpha (PMA)
                half4 col = tex * IN.color;
                // Apply ice tint while preserving PMA alpha
                half3 iceRgb = half3(0.55, 0.88, 1.0) * col.a;
                col.rgb = lerp(col.rgb, iceRgb, _FreezeAmount * 0.65);
                // Apply white hit flash while preserving PMA alpha
                half3 flashRgb = _FlashColor.rgb * col.a;
                col.rgb = lerp(col.rgb, flashRgb, _FlashAmount);
                return col;
            }
            ENDHLSL
        }
    }
    Fallback Off
}
