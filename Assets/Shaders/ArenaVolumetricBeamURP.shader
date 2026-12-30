Shader "Custom/ArenaVolumetricBeamURP"
{
    Properties
    {
        _BeamColor  ("Beam Color", Color) = (0.62, 0.86, 1.0, 1.0)
        _Opacity    ("Opacity", Range(0, 0.5)) = 0.11
        _NoiseSpeed ("Noise Speed", Float) = 0.35
        _FadeStart  ("Fade Start", Range(0, 0.4)) = 0.08
        _FadeEnd    ("Fade End", Range(0.4, 1.0)) = 0.96
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent+30"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
        }

        Cull Off
        ZWrite Off
        Blend SrcAlpha One

        Pass
        {
            Name "ArenaVolumetricBeam"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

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
                float3 viewDirWS   : TEXCOORD1;
                float2 uv          : TEXCOORD2;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _BeamColor;
                float  _Opacity;
                float  _NoiseSpeed;
                float  _FadeStart;
                float  _FadeEnd;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionHCS = TransformWorldToHClip(posWS);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.viewDirWS = GetWorldSpaceViewDir(posWS);
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 N = normalize(IN.normalWS);
                float3 V = normalize(IN.viewDirWS);

                // Soft Fresnel edge fade so cone silhouette completely dissolves without polygon edges
                float ndotv = saturate(abs(dot(N, V)));
                float edgeFade = pow(ndotv, 1.65);

                // Smooth axial fade from lamp emitter (uv.y = 0) down toward floor (uv.y = 1)
                float t = IN.uv.y;
                float topFade = smoothstep(0.0, max(0.02, _FadeStart), t);
                float bottomFade = pow(saturate((_FadeEnd - t) / max(0.05, _FadeEnd)), 1.85);

                // Subtle drifting atmospheric haze bands inside the beam
                float hazeA = 0.78 + 0.22 * sin(IN.uv.x * 18.849 + _Time.y * _NoiseSpeed * 1.1 + t * 5.0);
                float hazeB = 0.84 + 0.16 * sin(IN.uv.x * 31.415 - _Time.y * _NoiseSpeed * 0.7 - t * 8.0);
                float haze = hazeA * hazeB;

                float alpha = saturate(_Opacity * edgeFade * topFade * bottomFade * haze);
                return half4(_BeamColor.rgb * alpha * 1.65, alpha);
            }
            ENDHLSL
        }
    }
}
