Shader "Littoral/Ocean"
{
    Properties
    {
        _RippleTexA ("Wave Spectrum A", 2D) = "bump" {}
        _RippleTexB ("Wave Spectrum B", 2D) = "bump" {}
        _PlanarReflect ("Planar Reflection", 2D) = "black" {}
        _FoamTex ("Foam Noise", 2D) = "gray" {}
        _ShallowColor ("Shallow Color", Color) = (0.018, 0.088, 0.095, 1)
        _DeepColor ("Deep Color", Color) = (0.003, 0.012, 0.024, 1)
        _ScatterColor ("Subsurface Color", Color) = (0.025, 0.24, 0.21, 1)
        _HorizonFogColor ("Horizon Fog Color", Color) = (0.14, 0.18, 0.23, 1)
        _Absorption ("Beer-Lambert Absorption", Vector) = (0.38, 0.13, 0.075, 0.12)
        _SeaState ("Sea State Amplitude", Range(0.1, 2.5)) = 1.0
        _WindDir ("Wind Direction XZ", Vector) = (0.86, 0.51, 0, 0)
        _ReflectStrength ("Planar Reflect Blend", Range(0, 1)) = 0.85
        _ThermalMode ("Thermal Mode (0=EO, 1=WHOT, 2=BHOT)", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "LittoralOceanForward"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            TEXTURE2D(_RippleTexA); SAMPLER(sampler_RippleTexA);
            TEXTURE2D(_RippleTexB); SAMPLER(sampler_RippleTexB);
            TEXTURE2D(_PlanarReflect); SAMPLER(sampler_PlanarReflect);
            TEXTURE2D(_FoamTex); SAMPLER(sampler_FoamTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _ShallowColor;
                float4 _DeepColor;
                float4 _ScatterColor;
                float4 _HorizonFogColor;
                float4 _Absorption;
                float4 _WindDir;
                float _SeaState;
                float _ReflectStrength;
                float _ThermalMode;
            CBUFFER_END

            // Global synchronized wave parameters (shared with CPU buoyancy in LittoralWater.cs)
            float _OceanTime;
            float _SkyExposure;
            float4 _WakePositions[8]; // xyz = world pos, w = speed/intensity
            float4 _WakeDirections[8]; // xz = normalized forward dir, y = wake length, w = beam width
            int _WakeCount;

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float4 screenPos  : TEXCOORD2;
                float4 flatScreen : TEXCOORD3;
                float  crest      : TEXCOORD4;
                float  jacobian   : TEXCOORD5;
            };

            // 12-wave Gerstner cascade matching LittoralWater.cs CPU buoyancy exactly
            static const float4 kWaves[12] =
            {
                // dirX, dirZ, wavelength(m), steepness
                float4( 0.88,  0.47, 58.0, 0.24),
                float4( 0.62,  0.78, 37.0, 0.21),
                float4( 0.96, -0.28, 25.0, 0.19),
                float4(-0.35,  0.94, 18.5, 0.17),
                float4( 0.74, -0.67, 13.2, 0.16),
                float4( 0.21,  0.98,  9.4, 0.14),
                float4(-0.79,  0.61,  7.1, 0.12),
                float4( 0.91,  0.41,  5.3, 0.11),
                float4(-0.52, -0.85,  4.1, 0.09),
                float4( 0.43, -0.90,  3.2, 0.08),
                float4(-0.88, -0.47,  2.5, 0.06),
                float4( 0.12, -0.99,  1.9, 0.05)
            };

            void EvaluateGerstner(float2 xz, float t, float seaScale, out float3 disp, out float3 norm, out float crest, out float jac)
            {
                disp = float3(0, 0, 0);
                float3 tangent = float3(1, 0, 0);
                float3 binormal = float3(0, 0, 1);
                float jSum = 0.0;

                // Smoothly attenuate vertex displacement at extreme horizon to avoid swimming triangles
                float camDist = length(xz - _WorldSpaceCameraPos.xz);
                float distFade = 1.0 - smoothstep(260.0, 1450.0, camDist);

                [unroll]
                for (int i = 0; i < 12; i++)
                {
                    float2 dir = normalize(kWaves[i].xy);
                    float wl = kWaves[i].z;
                    float k = 6.2831853 / wl;
                    float c = sqrt(9.81 / k);
                    float amp = (kWaves[i].w / k) * 0.185 * seaScale * distFade;
                    float q = clamp(kWaves[i].w * 0.55 * seaScale, 0.0, 0.72);
                    float ph = k * (dot(dir, xz) - c * t);
                    float s, co;
                    sincos(ph, s, co);

                    disp.x += dir.x * (q * amp * co);
                    disp.y += amp * s;
                    disp.z += dir.y * (q * amp * co);

                    float wa = k * amp;
                    tangent += float3(-dir.x * dir.x * (q * wa * s), dir.x * (wa * co), -dir.x * dir.y * (q * wa * s));
                    binormal += float3(-dir.x * dir.y * (q * wa * s), dir.y * (wa * co), -dir.y * dir.y * (q * wa * s));
                    jSum += q * wa * s;
                }

                norm = normalize(cross(binormal, tangent));
                crest = saturate(disp.y * 0.75 + 0.25);
                jac = saturate(jSum * 1.45);
            }

            Varyings Vert(Attributes input)
            {
                Varyings o;
                float3 worldPos = TransformObjectToWorld(input.positionOS.xyz);
                float3 flatWS = worldPos;

                float3 disp, norm;
                float crest, jac;
                EvaluateGerstner(worldPos.xz, _OceanTime, _SeaState, disp, norm, crest, jac);
                worldPos += disp;

                o.positionWS = worldPos;
                o.normalWS = norm;
                o.positionCS = TransformWorldToHClip(worldPos);
                o.screenPos = ComputeScreenPos(o.positionCS);
                o.flatScreen = ComputeScreenPos(TransformWorldToHClip(flatWS));
                o.crest = crest;
                o.jacobian = jac;
                return o;
            }

            float EvaluateVesselWakes(float2 xz, float t, float foamNoise)
            {
                float wakeFoam = 0.0;
                for (int i = 0; i < _WakeCount && i < 8; i++)
                {
                    float speed = _WakePositions[i].w;
                    if (speed < 0.05) continue;
                    float2 origin = _WakePositions[i].xz;
                    float2 fwd = _WakeDirections[i].xz;
                    float2 right = float2(-fwd.y, fwd.x);
                    float len = max(8.0, _WakeDirections[i].y);
                    float beam = max(1.2, _WakeDirections[i].w);

                    float2 rel = xz - origin;
                    float behind = -dot(rel, fwd); // positive behind vessel
                    float across = abs(dot(rel, right));

                    // Bow wave + hull collar
                    float bow = exp(-dot(rel - fwd * (beam * 1.15), rel - fwd * (beam * 1.15)) / (beam * beam * 2.2));
                    wakeFoam += bow * speed * (0.45 + 0.55 * foamNoise);

                    if (behind > -beam && behind < len)
                    {
                        float along = saturate((behind + beam) / len);
                        // Kelvin V-wake arms (half-angle ~19.47 deg => tan ~ 0.353)
                        float armDist = beam * 0.48 + behind * 0.34;
                        float armWidth = lerp(beam * 0.45, beam * 1.85, along);
                        float kelvin = exp(-pow((across - armDist) / max(0.35, armWidth), 2.0));
                        // Turbulent center prop wash
                        float propWash = exp(-pow(across / (beam * lerp(0.55, 1.45, along)), 2.0));
                        float ripples = 0.65 + 0.35 * sin(behind * 2.4 - t * 6.5 + across * 1.6);
                        float fade = pow(1.0 - along, 1.35);
                        wakeFoam += (kelvin * 0.72 + propWash * 0.88) * fade * speed * ripples * (0.4 + 0.75 * foamNoise);
                    }
                }
                return saturate(wakeFoam);
            }

            half4 Frag(Varyings i, bool isFrontFace : SV_IsFrontFace) : SV_Target
            {
                float t = _OceanTime;
                float2 q = i.positionWS.xz;
                float3 viewVec = _WorldSpaceCameraPos - i.positionWS;
                float dist = length(viewVec);
                float3 V = viewVec / max(dist, 0.0001);

                Light mainLight = GetMainLight();
                float3 L = normalize(mainLight.direction);
                float3 sunColor = mainLight.color;

                // Multi-cascade JONSWAP wind spectrum detail normals
                float2 wDir = normalize(_WindDir.xy + float2(0.0001, 0));
                float2 rotQ = float2(q.x * 0.81 - q.y * 0.586, q.x * 0.586 + q.y * 0.81);
                float3 s0 = SAMPLE_TEXTURE2D(_RippleTexA, sampler_RippleTexA, q * 0.042 - wDir * (t * 0.038)).rgb * 2.0 - 1.0;
                float3 s1 = SAMPLE_TEXTURE2D(_RippleTexB, sampler_RippleTexB, rotQ * 0.145 + float2(wDir.y, -wDir.x) * (t * 0.054) + s0.xy * 0.05).rgb * 2.0 - 1.0;
                float3 s2 = SAMPLE_TEXTURE2D(_RippleTexA, sampler_RippleTexA, q * 0.46 - wDir * (t * 0.082) + s1.xy * 0.06).rgb * 2.0 - 1.0;

                // Distance normal damping prevents harsh distant shimmer while preserving crisp horizon glints
                float microFade = 1.0 - smoothstep(35.0, 260.0, dist);
                float midFade   = 1.0 - smoothstep(140.0, 950.0, dist);
                float2 detailSlope = s0.xy * (0.28 * midFade) + s1.xy * (0.20 * midFade) + s2.xy * (0.14 * microFade);
                detailSlope *= lerp(0.65, 1.35, saturate(_SeaState * 0.7));

                float3 N = normalize(i.normalWS + float3(-detailSlope.x, 0.0, -detailSlope.y));

                // Screen UVs and optical depth from URP _CameraDepthTexture
                float2 screenUV = i.screenPos.xy / max(i.screenPos.w, 0.0001);
                float rawSceneDepth = SampleSceneDepth(screenUV);
                float sceneEyeDepth = LinearEyeDepth(rawSceneDepth, _ZBufferParams);
                float surfaceEyeDepth = i.screenPos.w;
                float waterThickness = max(0.0, sceneEyeDepth - surfaceEyeDepth);

                // Thermal FLIR mode override: cold dark sea with slightly warmer wakes & sky reflection
                if (_ThermalMode > 0.5)
                {
                    float foamN = SAMPLE_TEXTURE2D(_FoamTex, sampler_FoamTex, q * 0.18 + s0.xy * 0.15).r;
                    float wake = EvaluateVesselWakes(q, t, foamN);
                    float fresT = pow(1.0 - saturate(abs(dot(V, N))), 4.0);
                    // Water is thermally cold (~0.10-0.16), disturbed wakes mix cooler/warmer thermal signature
                    float heat = 0.09 + 0.06 * saturate(N.x * 0.5 + 0.5) + 0.07 * fresT + wake * 0.22;
                    float edge = exp(-waterThickness * 1.4) * 0.06;
                    float v = saturate(heat + edge);
                    if (_ThermalMode > 1.5) v = 1.0 - v; // BHOT
                    return half4(v, v, v, 1.0);
                }

                // UNDERWATER VIEW (looking up from beneath the ocean surface: Snell's Window!)
                if (!isFrontFace)
                {
                    float3 uN = -N;
                    float cosTheta = saturate(dot(V, uN));
                    // Critical angle for air-water interface is ~48.6 deg -> cos(48.6) = 0.661
                    float snellWindow = smoothstep(0.56, 0.74, cosTheta);
                    float2 refractUV = clamp(screenUV + uN.xz * 0.065, 0.002, 0.998);
                    float3 skyThrough = lerp(float3(0.14, 0.42, 0.48), float3(0.72, 0.88, 0.94), snellWindow) * max(0.2, _SkyExposure);
                    // Sun disk refracted through Snell's window
                    float sunBurst = pow(saturate(dot(-V, L + uN * 0.35)), 24.0) * snellWindow;
                    skyThrough += sunColor * sunBurst * 1.8;
                    float3 totalInternal = lerp(float3(0.006, 0.042, 0.068), float3(0.015, 0.095, 0.12), saturate(s1.z * 0.5 + 0.5));
                    float3 underCol = lerp(totalInternal, skyThrough, snellWindow);
                    float underFog = 1.0 - exp(-dist * 0.042);
                    underCol = lerp(underCol, float3(0.008, 0.058, 0.082) * max(0.25, _SkyExposure), underFog);
                    return half4(underCol, 1.0);
                }

                // ABOVE-WATER VIEW
                // 1. Refracted underwater scene with above-water bleed guard
                float refractScale = saturate(waterThickness * 0.28) * lerp(0.042, 0.008, saturate(dist / 90.0));
                float2 refractUV = clamp(screenUV + N.xz * refractScale, 0.002, 0.998);
                float refractedEyeDepth = LinearEyeDepth(SampleSceneDepth(refractUV), _ZBufferParams);
                float refractedThickness = refractedEyeDepth - surfaceEyeDepth;
                if (refractedThickness < 0.0)
                {
                    // Refracted pixel lies in front of water surface (e.g., boat hull or boulder); clamp cleanly
                    refractUV = screenUV;
                    refractedThickness = waterThickness;
                }

                float3 underwaterOpaque = SampleSceneColor(refractUV);

                // 2. Beer-Lambert optical absorption & volumetric water scatter
                float3 transmittance = exp(-refractedThickness * _Absorption.rgb);
                float depthFactor = 1.0 - exp(-refractedThickness * _Absorption.w);
                float3 waterBody = lerp(_ShallowColor.rgb, _DeepColor.rgb, depthFactor);
                waterBody *= max(0.18, dot(float3(0, 1, 0), L) * 0.65 + 0.45) * max(0.22, _SkyExposure);

                // Subsurface scattering through thin sunlit wave crests
                float3 sssDir = normalize(L + N * 0.45);
                float sssBack = pow(saturate(dot(V, -sssDir)), 4.0);
                float sssSide = pow(saturate(dot(V, -L)), 2.5) * 0.35;
                float sssMask = saturate(i.crest * 0.85 + i.jacobian * 0.45) * (1.0 - smoothstep(140.0, 500.0, dist));
                waterBody += _ScatterColor.rgb * sunColor * (sssBack + sssSide) * sssMask * 0.85;

                float3 refractedCol = lerp(waterBody, underwaterOpaque * transmittance + waterBody * (1.0 - transmittance), saturate(exp(-refractedThickness * 0.14)));

                // 3. Planar reflection + procedural sky/cloud reflection fallback + Schlick Fresnel
                float NdotV = saturate(dot(N, V));
                float fresnel = 0.02 + 0.98 * pow(1.0 - NdotV, 5.0);

                float2 flatUV = i.flatScreen.xy / max(i.flatScreen.w, 0.0001);
                float2 reflDistort = float2(N.x * 0.14, N.z * 0.24) * lerp(1.0, 0.22, saturate(dist / 160.0));
                float2 reflUV = clamp(flatUV + reflDistort, 0.002, 0.998);
                float3 planarCol = SAMPLE_TEXTURE2D(_PlanarReflect, sampler_PlanarReflect, reflUV).rgb;

                // Procedural physical sky reflection fallback (for grazing/off-screen rays)
                float3 R = reflect(-V, N);
                float rUp = saturate(R.y);
                float3 skyFallback = lerp(_HorizonFogColor.rgb, _HorizonFogColor.rgb * float3(0.42, 0.56, 0.78), pow(rUp, 0.55));
                float3 reflectCol = lerp(skyFallback, planarCol, _ReflectStrength * (1.0 - smoothstep(260.0, 720.0, dist)));

                float3 col = lerp(refractedCol, reflectCol, saturate(fresnel * 1.08));

                // 4. Dual-lobe GGX sun glitter across swells + capillary ripples
                float3 H = normalize(L + V);
                float NdotH = saturate(dot(N, H));
                float tightGlint = pow(NdotH, 920.0) * 4.2;
                float broadGlint = pow(NdotH, 72.0) * 0.32;
                col += sunColor * (tightGlint + broadGlint) * saturate(0.25 + fresnel * 0.85);

                // 5. Four-layer realistic foam: shoreline swash + whitecaps + wind streaks + dynamic vessel wakes
                float foamN1 = SAMPLE_TEXTURE2D(_FoamTex, sampler_FoamTex, q * 0.19 + s0.xy * 0.12 - wDir * (t * 0.025)).r;
                float foamN2 = SAMPLE_TEXTURE2D(_FoamTex, sampler_FoamTex, rotQ * 0.52 + s1.xy * 0.08 + wDir * (t * 0.018)).r;
                float cellular = saturate(foamN1 * 0.65 + foamN2 * 0.55);

                // (a) Real depth-buffer shoreline & object contact foam + animated swash bands
                float shoreMask = 1.0 - smoothstep(0.02, 1.85, waterThickness);
                float swashWave = sin(waterThickness * 5.8 - t * 2.6 + foamN1 * 4.2) * 0.5 + 0.5;
                float shoreFoam = shoreMask * smoothstep(0.24, 0.68, cellular + shoreMask * 0.55 + swashWave * 0.25);
                float tightContact = (1.0 - smoothstep(0.0, 0.28, waterThickness)) * smoothstep(0.18, 0.55, foamN2 + 0.25);

                // (b) Jacobian crest whitecaps
                float whitecapMask = smoothstep(0.32, 0.78, i.jacobian + (i.crest - 0.55) * 0.65 + s0.z * 0.22);
                float whitecaps = whitecapMask * smoothstep(0.34, 0.74, cellular) * saturate(_SeaState * 0.85);

                // (c) Wind-blown Langmuir streaks
                float2 streakUV = float2(dot(q, wDir) * 0.015, dot(q, float2(-wDir.y, wDir.x)) * 0.12);
                float streak = SAMPLE_TEXTURE2D(_FoamTex, sampler_FoamTex, streakUV - float2(t * 0.01, 0)).r;
                float windStreaks = smoothstep(0.68, 0.90, streak * (0.65 + 0.35 * foamN2)) * 0.24 * saturate(_SeaState - 0.35);

                // (d) Dynamic vessel Kelvin wakes & prop wash
                float vesselWake = EvaluateVesselWakes(q, t, cellular);

                float totalFoam = saturate(max(max(shoreFoam, tightContact), max(whitecaps, vesselWake)) + windStreaks);
                float3 foamLit = lerp(float3(0.55, 0.62, 0.67), float3(0.92, 0.94, 0.95), saturate(dot(N, L) * 0.55 + 0.45)) * max(0.22, _SkyExposure);
                col = lerp(col, foamLit, totalFoam * 0.92);

                // 6. Atmospheric sea-haze horizon blend
                float horizonFog = 1.0 - exp(-max(0.0, dist - 85.0) * 0.00145 - max(0.0, dist - 85.0) * max(0.0, dist - 85.0) * 0.0000018);
                float sunHalo = pow(saturate(dot(-V, L)), 8.0);
                float3 fogCol = lerp(_HorizonFogColor.rgb, _HorizonFogColor.rgb + sunColor * 0.32, sunHalo * 0.65);
                col = lerp(col, fogCol, saturate(horizonFog));

                // Soft shoreline feathering so the water edge meets wet rock seamlessly without hard polygons
                float edgeAlpha = smoothstep(0.0, 0.08, waterThickness);
                return half4(col, saturate(max(edgeAlpha, totalFoam)));
            }
            ENDHLSL
        }
    }
}
