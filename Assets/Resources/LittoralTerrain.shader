Shader "Littoral/Terrain"
{
    Properties
    {
        _GroundTex ("Hardpan / Gravel Albedo", 2D) = "white" {}
        _GroundNorm ("Hardpan / Gravel Normal", 2D) = "bump" {}
        _CliffTex ("Cliff Strata Albedo", 2D) = "white" {}
        _CliffNorm ("Cliff Strata Normal", 2D) = "bump" {}
        _SandColor ("Shore / Seabed Tint", Color) = (0.44, 0.41, 0.36, 1)
        _BasaltColor ("Coastal Basalt Tint", Color) = (0.21, 0.22, 0.24, 1)
        _PlateauColor ("Arid Ridge Tint", Color) = (0.52, 0.43, 0.34, 1)
        _FogColor ("Atmospheric Mist Color", Color) = (0.46, 0.54, 0.61, 1)
        _FogDensity ("Mist Density", Range(0, 0.01)) = 0.0014
        _ThermalMode ("Thermal Mode", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _SHADOWS_SOFT

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_GroundTex); SAMPLER(sampler_GroundTex);
            TEXTURE2D(_GroundNorm); SAMPLER(sampler_GroundNorm);
            TEXTURE2D(_CliffTex); SAMPLER(sampler_CliffTex);
            TEXTURE2D(_CliffNorm); SAMPLER(sampler_CliffNorm);

            CBUFFER_START(UnityPerMaterial)
                float4 _SandColor;
                float4 _BasaltColor;
                float4 _PlateauColor;
                float4 _FogColor;
                float _FogDensity;
                float _ThermalMode;
            CBUFFER_END

            float _OceanTime;
            float _UnderwaterBlend;
            float _SkyExposure;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float4 color      : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float4 color      : COLOR;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.color = v.color;
                return o;
            }

            // Triplanar texture sample eliminates all vertical cliff stretching
            float3 SampleTriplanar(TEXTURE2D_PARAM(tex, samp), float3 wp, float3 n, float scale)
            {
                float3 w = pow(abs(n), 4.0);
                w /= max(0.0001, w.x + w.y + w.z);
                float3 tx = SAMPLE_TEXTURE2D(tex, samp, wp.zy * scale).rgb;
                float3 ty = SAMPLE_TEXTURE2D(tex, samp, wp.xz * scale).rgb;
                float3 tz = SAMPLE_TEXTURE2D(tex, samp, wp.xy * scale).rgb;
                return tx * w.x + ty * w.y + tz * w.z;
            }

            float3 PerturbTriplanarNormal(TEXTURE2D_PARAM(ntex, samp), float3 wp, float3 n, float scale, float strength)
            {
                float3 w = pow(abs(n), 4.0);
                w /= max(0.0001, w.x + w.y + w.z);

                float3 nx = UnpackNormalScale(SAMPLE_TEXTURE2D(ntex, samp, wp.zy * scale), strength);
                float3 ny = UnpackNormalScale(SAMPLE_TEXTURE2D(ntex, samp, wp.xz * scale), strength);
                float3 nz = UnpackNormalScale(SAMPLE_TEXTURE2D(ntex, samp, wp.xy * scale), strength);

                float3 sx = float3(0, nx.y, nx.x);
                float3 sy = float3(ny.x, 0, ny.y);
                float3 sz = float3(nz.x, nz.y, 0);
                return normalize(n + sx * w.x + sy * w.y + sz * w.z);
            }

            float CausticPattern(float2 p, float t)
            {
                float2 q = p * 0.42;
                float c1 = sin(q.x * 2.7 + sin(q.y * 1.9 + t * 0.9) + t * 0.65)
                         + cos(q.y * 3.1 + sin(q.x * 2.1 - t * 0.8));
                float c2 = sin((q.x + q.y) * 2.3 - t * 0.75) + cos((q.x - q.y) * 2.6 + t * 0.55);
                float web = exp(-3.4 * abs(c1 * 0.5 + 0.28 * c2));
                return saturate(web);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 wp = i.positionWS;
                float3 geomN = normalize(i.normalWS);
                float3 viewVec = _WorldSpaceCameraPos - wp;
                float dist = length(viewVec);
                float3 V = viewVec / max(dist, 0.0001);

                // Macro variation breaks up any texture tiling across 1.6 km
                float macro1 = SAMPLE_TEXTURE2D(_GroundTex, sampler_GroundTex, wp.xz * 0.0065).g;
                float macro2 = SAMPLE_TEXTURE2D(_CliffTex, sampler_CliffTex, wp.xz * 0.014 + float2(0.31, 0.17)).r;
                float macro = lerp(0.76, 1.24, macro1 * 0.6 + macro2 * 0.4);

                // Multi-layer terrain blending (altitude, slope, road mask in vertex color.r, coastal basalt)
                float slope = 1.0 - saturate(geomN.y);
                float cliffMask = smoothstep(0.18, 0.46, slope);
                float highPlateau = smoothstep(8.0, 26.0, wp.y + (macro1 - 0.5) * 6.0);
                float subseaMask = 1.0 - smoothstep(-2.5, 0.6, wp.y);
                float roadMask = saturate(i.color.r);

                // Albedo sampling
                float3 groundNear = SAMPLE_TEXTURE2D(_GroundTex, sampler_GroundTex, wp.xz * 0.085).rgb;
                float3 groundFar  = SAMPLE_TEXTURE2D(_GroundTex, sampler_GroundTex, wp.xz * 0.024).rgb;
                float3 groundAlb  = lerp(groundNear, groundFar, 0.38);
                float3 cliffAlb   = SampleTriplanar(TEXTURE2D_ARGS(_CliffTex, sampler_CliffTex), wp, geomN, 0.068);

                // Stratify cliff rock with dark wet coastal basalt lower down and rusty sedimentary rock higher up
                float strata = 0.86 + 0.14 * sin(wp.y * 1.45 + macro2 * 4.5);
                float3 rockCol = lerp(cliffAlb * _BasaltColor.rgb * 2.1, cliffAlb * _PlateauColor.rgb * 1.65, highPlateau) * strata;

                // Blend seabed silt -> coastal gravel -> arid highland plateau
                float3 flatCol = lerp(groundAlb * _SandColor.rgb * 1.65, groundAlb * _PlateauColor.rgb * 1.55, highPlateau);
                flatCol = lerp(flatCol, groundAlb * float3(0.36, 0.39, 0.36) * 1.35, subseaMask);

                // Gravel access road from harbor quay up to hilltop FOB
                float3 roadCol = lerp(float3(0.28, 0.26, 0.24), groundAlb * 0.58, 0.55);
                flatCol = lerp(flatCol, roadCol, roadMask * (1.0 - cliffMask));

                float3 albedo = lerp(flatCol, rockCol, cliffMask) * macro;

                // Perturbed world normal (triplanar on cliffs, crisp micro-relief on flats)
                float3 nGround = PerturbTriplanarNormal(TEXTURE2D_ARGS(_GroundNorm, sampler_GroundNorm), wp, geomN, 0.09, 0.85);
                float3 nCliff  = PerturbTriplanarNormal(TEXTURE2D_ARGS(_CliffNorm, sampler_CliffNorm), wp, geomN, 0.075, 1.15);
                float3 N = normalize(lerp(nGround, nCliff, cliffMask));

                // Splash-zone wetness band: darkens rock/sand and increases gloss where waves surge!
                float waveSurge = 0.35 * sin(_OceanTime * 1.4 + wp.x * 0.09 + wp.z * 0.07);
                float wetness = 1.0 - smoothstep(-0.2, 1.85 + (macro2 - 0.5) * 0.9 + waveSurge, wp.y);
                albedo *= lerp(1.0, 0.44, wetness);
                float smoothness = lerp(0.14, 0.78, wetness * (1.0 - subseaMask * 0.65));

                // Thermal FLIR mode for terrain (sun-warmed dry rock vs cold wet shore & seabed)
                if (_ThermalMode > 0.5)
                {
                    float sunWarmth = saturate(dot(N, normalize(GetMainLight().direction))) * 0.16;
                    float heat = lerp(0.24, 0.10, wetness) + sunWarmth * (1.0 - subseaMask) - roadMask * 0.04;
                    float v = saturate(heat * lerp(0.85, 1.15, macro1));
                    if (_ThermalMode > 1.5) v = 1.0 - v;
                    return half4(v, v, v, 1.0);
                }

                // URP PBR Lighting with Main Light + Cascaded Shadows + Additional Harbor Lights
                float4 shadowCoord = TransformWorldToShadowCoord(wp);
                Light mainLight = GetMainLight(shadowCoord);
                float atten = mainLight.shadowAttenuation * mainLight.distanceAttenuation;
                float NdotL = saturate(dot(N, mainLight.direction));

                float3 H = normalize(mainLight.direction + V);
                float specPow = exp2(smoothness * 8.0 + 1.0);
                float spec = pow(saturate(dot(N, H)), specPow) * smoothness * 0.38 * atten;

                // Hemisphere ambient + subtle crevice AO from vertex color.g
                float ao = lerp(0.45, 1.0, i.color.g);
                float3 skyAmb = lerp(_FogColor.rgb * 0.32, _FogColor.rgb * 0.72, N.y * 0.5 + 0.5) * max(0.18, _SkyExposure);
                float3 col = albedo * (skyAmb * ao + mainLight.color * NdotL * atten) + mainLight.color * spec;

                // Additional local lights (harbor floodlights, FOB beacons)
                #ifdef _ADDITIONAL_LIGHTS
                uint lightCount = GetAdditionalLightsCount();
                for (uint li = 0u; li < lightCount; li++)
                {
                    Light addLight = GetAdditionalLight(li, wp);
                    float aNdotL = saturate(dot(N, addLight.direction));
                    col += albedo * addLight.color * (aNdotL * addLight.distanceAttenuation * addLight.shadowAttenuation);
                }
                #endif

                // Animated underwater caustics on submerged rocks & seafloor
                if (wp.y < 0.35)
                {
                    float depthBelow = max(0.0, -wp.y);
                    float causticFade = exp(-depthBelow * 0.085) * smoothstep(0.35, -0.35, wp.y);
                    float caustic = CausticPattern(wp.xz - wp.y * 0.25, _OceanTime);
                    col += mainLight.color * float3(0.45, 0.92, 0.96) * caustic * causticFade * saturate(N.y * 0.8 + 0.2) * atten * 0.55;
                }

                // Underwater volumetric turbidity fog vs Above-water coastal aerial perspective
                if (_UnderwaterBlend > 0.01)
                {
                    float3 deepFogCol = float3(0.008, 0.062, 0.088) * max(0.22, _SkyExposure);
                    float uFog = 1.0 - exp(-dist * 0.036 - dist * dist * 0.00055);
                    // Beer-Lambert red loss over distance underwater
                    float3 uwTint = exp(-dist * float3(0.055, 0.014, 0.009));
                    col = lerp(col, lerp(col * uwTint, deepFogCol, saturate(uFog)), _UnderwaterBlend);
                }
                else
                {
                    float fogDist = max(0.0, dist - 55.0);
                    float fog = 1.0 - exp(-fogDist * _FogDensity - fogDist * fogDist * (_FogDensity * _FogDensity * 0.35));
                    float sunHalo = pow(saturate(dot(-V, mainLight.direction)), 6.0);
                    float3 mistCol = lerp(_FogColor.rgb, _FogColor.rgb + mainLight.color * 0.28, sunHalo * 0.5);
                    col = lerp(col, mistCol, saturate(fog));
                }

                return half4(col, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings ShadowVert(Attributes v)
            {
                Varyings o;
                float3 wp = TransformObjectToWorld(v.positionOS.xyz);
                float3 wn = TransformObjectToWorldNormal(v.normalOS);
                o.positionCS = TransformWorldToHClip(ApplyShadowBias(wp, wn, _LightDirection));
                return o;
            }
            half4 ShadowFrag(Varyings i) : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; };
            Varyings DepthVert(Attributes v) { Varyings o; o.positionCS = TransformObjectToHClip(v.positionOS.xyz); return o; }
            half4 DepthFrag(Varyings i) : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
