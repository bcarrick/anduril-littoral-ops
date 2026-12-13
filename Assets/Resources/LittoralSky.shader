Shader "Littoral/Sky"
{
    Properties
    {
        _ZenithColor ("Zenith Color", Color) = (0.14, 0.24, 0.36, 1)
        _HorizonColor ("Horizon Color", Color) = (0.58, 0.64, 0.68, 1)
        _GroundColor ("Ground Haze Color", Color) = (0.12, 0.16, 0.20, 1)
        _SunColor ("Sun Color", Color) = (1.0, 0.86, 0.68, 1)
        _CloudColor ("Cloud Lit Color", Color) = (0.86, 0.88, 0.90, 1)
        _CloudShadow ("Cloud Shadow Color", Color) = (0.28, 0.33, 0.39, 1)
        _CloudCoverage ("Cloud Coverage", Range(0, 1)) = 0.56
        _CloudDensity ("Cloud Density", Range(0.2, 2.0)) = 1.0
        _NightAmount ("Night Amount", Range(0, 1)) = 0.0
        _ThermalMode ("Thermal Mode", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Background"
            "RenderType" = "Background"
            "PreviewType" = "Skybox"
        }
        Cull Off
        ZWrite Off

        Pass
        {
            Name "LittoralSkyPass"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _ZenithColor;
                float4 _HorizonColor;
                float4 _GroundColor;
                float4 _SunColor;
                float4 _CloudColor;
                float4 _CloudShadow;
                float _CloudCoverage;
                float _CloudDensity;
                float _NightAmount;
                float _ThermalMode;
            CBUFFER_END

            float _OceanTime;
            float _UnderwaterBlend;
            float _SkyExposure;

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 dirWS      : TEXCOORD0;
            };

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float Noise2D(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = Hash21(i);
                float b = Hash21(i + float2(1, 0));
                float c = Hash21(i + float2(0, 1));
                float d = Hash21(i + float2(1, 1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float FbmClouds(float2 p)
            {
                float v = 0.0;
                float a = 0.52;
                float2x2 rot = float2x2(0.80, 0.60, -0.60, 0.80);
                [unroll]
                for (int i = 0; i < 5; i++)
                {
                    v += a * Noise2D(p);
                    p = mul(rot, p) * 2.07 + float2(17.1, 31.7);
                    a *= 0.49;
                }
                return v;
            }

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.dirWS = v.positionOS.xyz;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.dirWS);
                Light mainLight = GetMainLight();
                float3 sunDir = normalize(mainLight.direction);

                if (_ThermalMode > 0.5)
                {
                    // Open sky is radiatively ice-cold in LWIR thermal; slight horizon atmospheric warmth
                    float v = lerp(0.11, 0.02, pow(saturate(d.y), 0.55));
                    if (_ThermalMode > 1.5) v = 1.0 - v;
                    return half4(v, v, v, 1.0);
                }

                float up = saturate(d.y);
                // Rayleigh atmospheric gradient
                float3 sky = lerp(_HorizonColor.rgb, _ZenithColor.rgb, pow(up, 0.52));

                // Mie forward scattering haze band near sun & horizon
                float sunDot = saturate(dot(d, sunDir));
                float horizonBand = exp(-abs(d.y) * 7.5);
                float mieGlow = pow(sunDot, 7.0) * 0.42 + pow(sunDot, 42.0) * 0.65;
                sky += _SunColor.rgb * mieGlow * (0.45 + 0.55 * horizonBand) * (1.0 - _NightAmount * 0.85);

                // Crisp physical solar/lunar disk
                float sunDisk = smoothstep(0.99935, 0.99982, sunDot);
                sky += _SunColor.rgb * sunDisk * lerp(14.0, 2.2, _NightAmount);

                // Subtle starfield at night
                if (_NightAmount > 0.25 && d.y > 0.02)
                {
                    float2 starGrid = floor(d.xz / (d.y + 0.35) * 260.0);
                    float star = step(0.9965, Hash21(starGrid)) * smoothstep(0.05, 0.45, d.y);
                    sky += float3(0.75, 0.82, 0.96) * star * _NightAmount * 0.85;
                }

                // Projected multi-layer marine cloud deck
                if (d.y > 0.008)
                {
                    float2 cloudUV = d.xz / (d.y + 0.14);
                    float2 wind = float2(0.011, 0.006) * _OceanTime;
                    float nBase = FbmClouds(cloudUV * 0.62 - wind);
                    float nDetail = FbmClouds(cloudUV * 1.48 - wind * 1.65 + float2(nBase * 0.45, -nBase * 0.3));
                    float cloudShape = nBase * 0.68 + nDetail * 0.32;

                    float cov = smoothstep(1.0 - _CloudCoverage, 1.08 - _CloudCoverage * 0.42, cloudShape);
                    // Sample directional optical depth toward sun for realistic self-shadowed cloud bellies & bright silver linings
                    float2 towardSun = sunDir.xz / max(0.25, sunDir.y + 0.35);
                    float shadowSample = FbmClouds((cloudUV + towardSun * 0.18) * 0.62 - wind);
                    float lit = saturate(1.15 - (shadowSample - nBase) * 2.6);
                    float silverLining = pow(sunDot, 12.0) * (1.0 - cov * 0.55) * 0.95;

                    float3 cloudCol = lerp(_CloudShadow.rgb, _CloudColor.rgb, lit);
                    cloudCol += _SunColor.rgb * silverLining * (1.0 - _NightAmount * 0.8);

                    // Fade clouds smoothly into marine horizon haze
                    float horizonFade = smoothstep(0.012, 0.22, d.y);
                    sky = lerp(sky, cloudCol, saturate(cov * _CloudDensity * horizonFade));
                }

                // Below horizon ground/sea mist fallback
                sky = lerp(_GroundColor.rgb, sky, smoothstep(-0.08, 0.015, d.y));
                // Eliminate bright horizon sky leak when camera is submerged underwater!
                if (_UnderwaterBlend > 0.01)
                {
                    float3 uwAbyss = float3(0.008, 0.062, 0.088) * max(0.22, _SkyExposure);
                    sky = lerp(sky, uwAbyss, _UnderwaterBlend);
                }
                return half4(sky, 1.0);
            }
            ENDHLSL
        }
    }
}
