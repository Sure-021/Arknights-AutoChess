Shader "Custom/ArenaLedRibbonURP"
{
    Properties
    {
        _PrimaryColor   ("Primary Color", Color) = (0.20, 0.92, 1.38, 1)
        _SecondaryColor ("Secondary Color", Color) = (0.85, 0.94, 1.12, 1)
        _AccentColor    ("Accent Color", Color) = (1.35, 0.85, 0.25, 1)
        _BgColor        ("Background Color", Color) = (0.03, 0.045, 0.07, 1)
        _ScrollOffset   ("Scroll Offset", Float) = 0
        _AspectScale    ("Horizontal Aspect Scale", Float) = 6
        _BossAlert      ("Boss Alert", Range(0, 1)) = 0
        _GoldWaveAmount ("Gold Wave Amount", Range(0, 1)) = 0
        _GoldWaveCenter ("Gold Wave Center", Float) = -0.5
        _Intensity      ("Intensity", Float) = 1.25
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
            "RenderType" = "Opaque"
        }

        Cull Off
        ZWrite On

        Pass
        {
            Name "ArenaLedRibbon"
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
                float4 _PrimaryColor;
                float4 _SecondaryColor;
                float4 _AccentColor;
                float4 _BgColor;
                float  _ScrollOffset;
                float  _AspectScale;
                float  _BossAlert;
                float  _GoldWaveAmount;
                float  _GoldWaveCenter;
                float  _Intensity;
            CBUFFER_END

            float hash11(float p)
            {
                p = frac(p * 0.1031);
                p *= p + 33.33;
                p *= p + p;
                return frac(p);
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
                float uNorm = IN.uv.x;
                float v = IN.uv.y;
                float u = uNorm * _AspectScale;
                float scroll = _ScrollOffset;

                // Smooth palette transition into Boss crimson alert mode
                float bossPulse = 0.55 + 0.45 * sin(_Time.y * 6.0 + u * 0.65);
                float3 priCol = lerp(_PrimaryColor.rgb, float3(1.58, 0.18, 0.24) * (0.78 + 0.45 * bossPulse), _BossAlert);
                float3 secCol = lerp(_SecondaryColor.rgb, float3(1.48, 0.58, 0.20), _BossAlert);
                float3 accCol = lerp(_AccentColor.rgb, float3(1.75, 0.28, 0.18), _BossAlert);
                float3 bgCol  = lerp(_BgColor.rgb, float3(0.08, 0.02, 0.03), _BossAlert);

                float3 col = bgCol;

                // Top & bottom thin technical bezel rail glow lines
                float railLine = step(v, 0.09) + step(0.91, v);
                col += priCol * saturate(railLine) * 0.55;

                // Inner horizontal telemetry track
                float inTrack = smoothstep(0.11, 0.16, v) * smoothstep(0.89, 0.84, v);

                // Layer 1: scrolling forward-leaning tactical chevrons (>>>)
                float chevCoord = frac(u * 0.82 - scroll - abs(v - 0.5) * 0.68);
                float chevMain = smoothstep(0.0, 0.04, chevCoord) * smoothstep(0.24, 0.18, chevCoord);
                float chevThin = smoothstep(0.32, 0.35, chevCoord) * smoothstep(0.42, 0.39, chevCoord);
                float chevGroup = floor((u * 0.82 - scroll) * 0.5);
                float chevSeed = hash11(chevGroup);

                float midBand = smoothstep(0.20, 0.32, v) * smoothstep(0.80, 0.68, v);
                float3 chevCol = (chevSeed > 0.72) ? secCol : ((chevSeed > 0.45) ? priCol : accCol * 0.55);
                col += chevCol * chevMain * midBand * 0.68;
                col += secCol * chevThin * midBand * 0.28;

                // Layer 2: segmented data-stream bars on lower lane
                float lowBand = smoothstep(0.15, 0.20, v) * smoothstep(0.36, 0.30, v);
                float barCell = frac(u * 1.45 - scroll * 1.35);
                float barId = floor(u * 1.45 - scroll * 1.35);
                float barOn = step(0.26, hash11(barId + 17.3));
                float barMask = smoothstep(0.05, 0.10, barCell) * smoothstep(0.86, 0.78, barCell);
                col += priCol * lowBand * barMask * barOn * 0.58;

                // Layer 3: counter-scrolling fine silver ticks on upper lane
                float highBand = smoothstep(0.66, 0.72, v) * smoothstep(0.86, 0.80, v);
                float tickCell = frac(u * 2.8 + scroll * 0.6);
                float tickMask = step(0.62, tickCell);
                col += secCol * highBand * tickMask * 0.34;

                // Boss warning diagonal hazard stripes subtly overlaid on top/bottom bands
                if (_BossAlert > 0.01)
                {
                    float stripe = smoothstep(0.45, 0.55, frac(u * 1.2 - _Time.y * 1.4 + v * 1.6));
                    col += float3(1.45, 0.16, 0.18) * stripe * _BossAlert * inTrack * 0.35 * bossPulse;
                }

                // Golden celebration ripple sweeping along normalized perimeter UV
                if (_GoldWaveAmount > 0.001)
                {
                    float dist = abs(uNorm - _GoldWaveCenter);
                    float waveBand = exp(-dist * dist * 46.0);
                    float waveCore = exp(-dist * dist * 240.0);
                    float3 goldCol = float3(1.85, 1.38, 0.34);
                    float3 coreCol = float3(2.20, 1.92, 1.15);
                    col = lerp(col, col + goldCol * 1.25 + coreCol * waveCore * 0.95, saturate(waveBand * _GoldWaveAmount));
                }

                // Subtle physical LED dot-matrix pixel pitch mask
                float pxX = 0.84 + 0.16 * sin(u * 90.0 * 6.28318);
                float pxY = 0.82 + 0.18 * sin(v * 14.0 * 6.28318);
                col *= (pxX * pxY) * _Intensity;

                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
}
