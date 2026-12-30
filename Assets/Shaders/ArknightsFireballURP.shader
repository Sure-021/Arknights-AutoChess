Shader "Custom/ArknightsFireballURP"
{
    Properties
    {
        _Phase ("Phase", Float) = 0
        _Intensity ("Intensity", Range(0, 2.5)) = 1
        _Alpha ("Alpha", Range(0, 1)) = 1
        _TailDir ("Tail Direction XY", Vector) = (-1, 0, 0, 0)
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent+50"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
        }

        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Name "ArknightsFireball"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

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

            CBUFFER_START(UnityPerMaterial)
                float  _Phase;
                half   _Intensity;
                half   _Alpha;
                float4 _TailDir;
            CBUFFER_END

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float vnoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = hash21(i);
                float b = hash21(i + float2(1.0, 0.0));
                float c = hash21(i + float2(0.0, 1.0));
                float d = hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float fbm3(float2 p)
            {
                float s = 0.0;
                float amp = 0.5;
                for (int k = 0; k < 3; k++)
                {
                    s += amp * vnoise(p);
                    p = p * 2.07 + float2(13.1, 7.7);
                    amp *= 0.5;
                }
                return s;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 p = (IN.uv - 0.5) * 2.0;

                float2 tail = _TailDir.xy;
                float tailLen = length(tail);
                float2 tDir = tailLen > 0.001 ? tail / tailLen : float2(-1.0, 0.0);

                // Subtle directional elongation opposite travel direction
                float along = dot(p, tDir);
                float2 perp = p - tDir * along;
                float stretch = along > 0.0 ? along * 0.72 : along * 1.08;
                float2 q = perp + tDir * stretch;

                float r = length(q);
                float t = _Time.y * 2.6 + _Phase;
                float angle = atan2(q.y, q.x);

                // Swirling outward turbulence + jagged flame tongues
                float2 flowUv = q * 3.4 - tDir * (t * 0.9) + float2(cos(angle), sin(angle)) * (-t * 0.35);
                float n1 = fbm3(flowUv);
                float n2 = fbm3(q * 6.5 + float2(-t * 1.25, t * 0.75));
                float turb = (n1 * 0.65 + n2 * 0.35) - 0.48;

                float distortedR = r + turb * (0.24 + 0.20 * saturate(r));
                float heat = saturate(1.0 - distortedR * 1.28);

                // Soft outer warm bloom outside flame silhouette
                float outerGlow = exp(-r * r * 3.2) * 0.45 * saturate(1.05 - r);

                // 4-stop Arknights Evoker flame ramp: crimson rim -> orange body -> gold -> white-hot core
                half3 cCrimson = half3(0.82, 0.12, 0.02);
                half3 cOrange  = half3(1.00, 0.42, 0.05);
                half3 cGold    = half3(1.00, 0.84, 0.18);
                half3 cCore    = half3(1.00, 0.99, 0.90);

                half3 flameCol = lerp(cCrimson, cOrange, smoothstep(0.06, 0.34, heat));
                flameCol = lerp(flameCol, cGold, smoothstep(0.34, 0.64, heat));
                flameCol = lerp(flameCol, cCore, smoothstep(0.64, 0.88, heat));

                float bodyAlpha = smoothstep(0.03, 0.22, heat);
                half alpha = saturate(max(bodyAlpha, outerGlow)) * _Alpha;

                half3 glowCol = half3(1.00, 0.38, 0.06);
                half3 finalRgb = lerp(glowCol, flameCol, smoothstep(0.04, 0.30, heat)) * _Intensity;
                finalRgb += cCore * (smoothstep(0.75, 0.98, heat) * 0.35 * _Intensity);

                return half4(finalRgb, alpha);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
