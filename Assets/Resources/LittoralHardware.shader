Shader "Littoral/Hardware"
{
    Properties
    {
        _MainTex ("Photographic PBR Albedo", 2D) = "white" {}
        _BumpMap ("Derived Tangent Normal", 2D) = "bump" {}
        _RoughMap ("Smoothness(R) AO(G) Height(B)", 2D) = "gray" {}
        _Metallic ("Metallic", Range(0, 1)) = 0.35
        _Smoothness ("Base Smoothness", Range(0, 1)) = 0.48
        _BumpScale ("Normal Strength", Range(0, 2.5)) = 1.15
        _DetailScale ("Detail UV Tiling", Float) = 1.0
        _ThermalHeat ("Thermal Heat Signature", Range(0, 1)) = 0.32
        _RainWetness ("Storm Rain Wetness", Range(0, 1)) = 0.65
        _FogColor ("Mist Color", Color) = (0.14, 0.18, 0.23, 1)
        _FogDensity ("Mist Density", Range(0, 0.01)) = 0.0022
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
            #pragma multi_compile _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile _ _REFLECTION_PROBE_BOX_PROJECTION

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            TEXTURE2D(_RoughMap); SAMPLER(sampler_RoughMap);

            CBUFFER_START(UnityPerMaterial)
                float _Metallic;
                float _Smoothness;
                float _BumpScale;
                float _DetailScale;
                float _ThermalHeat;
                float _RainWetness;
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
                float4 tangentOS  : TANGENT;
                float2 uv         : TEXCOORD0;
                float4 color      : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float4 tangentWS  : TEXCOORD2;
                float2 uv         : TEXCOORD3;
                float4 color      : COLOR;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                float3 tWS = TransformObjectToWorldDir(v.tangentOS.xyz);
                o.tangentWS = float4(tWS, v.tangentOS.w);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            float CausticWeb(float2 p, float t)
            {
                float2 q = p * 0.45;
                float c = sin(q.x * 2.8 + sin(q.y * 2.0 + t * 0.9) + t * 0.6)
                        + cos(q.y * 3.1 + sin(q.x * 2.2 - t * 0.75));
                return saturate(exp(-3.6 * abs(c * 0.5)));
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 wp = i.positionWS;
                float3 geomN = normalize(i.normalWS);
                float3 T = normalize(i.tangentWS.xyz);
                float3 B = cross(geomN, T) * i.tangentWS.w;
                float3 viewVec = _WorldSpaceCameraPos - wp;
                float dist = length(viewVec);
                float3 V = viewVec / max(dist, 0.0001);

                bool isEmissive = i.color.a < 0.5;
                float2 uv = i.uv * _DetailScale;

                // Sample real photographic PBR Albedo + Tangent Normal + Smoothness/AO mask
                float3 photoAlb = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).rgb;
                float3 roughAo  = SAMPLE_TEXTURE2D(_RoughMap, sampler_RoughMap, uv).rgb;
                float3 nTS      = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv), _BumpScale);
                float3 N = normalize(T * nTS.x + B * nTS.y + geomN * nTS.z);

                // Blend photographic texture grain richly into vertex tint (preserves dark rivets, rust streaks, concrete grit)
                float lum = dot(photoAlb, float3(0.299, 0.587, 0.114));
                float3 normalizedPhoto = photoAlb / max(0.22, lerp(lum, 0.55, 0.5));
                float3 albedo = i.color.rgb * lerp(photoAlb * 1.65, normalizedPhoto, 0.45);
                float microAO = lerp(0.52, 1.0, roughAo.g);

                // Rain puddle & splash-zone wetness: upward-facing concrete/decks + waterline hulls get dark & mirror-slick!
                float waveSplash = 1.0 - smoothstep(-0.1, 1.65, wp.y);
                float rainSheet = _RainWetness * smoothstep(0.15, 0.78, geomN.y);
                float puddleNoise = SAMPLE_TEXTURE2D(_RoughMap, sampler_RoughMap, wp.xz * 0.085).b;
                float puddle = smoothstep(0.46, 0.68, puddleNoise) * rainSheet;
                float wetness = saturate(max(waveSplash, rainSheet * 0.58 + puddle * 0.45));

                // Subtle animated raindrop micro-ripples in puddles on horizontal decks/quays
                if (puddle > 0.15 && _ThermalMode < 0.5)
                {
                    float r1 = sin(wp.x * 16.0 + _OceanTime * 7.0) * cos(wp.z * 16.0 - _OceanTime * 5.8);
                    N = normalize(N + float3(r1, 0, -r1) * (0.045 * puddle));
                }

                albedo *= lerp(1.0, 0.46, wetness);
                float smooth = saturate(_Smoothness * lerp(0.55, 1.25, roughAo.r));
                smooth = lerp(smooth, 0.90, wetness);
                float rough = max(0.05, 1.0 - smooth);

                // Thermal FLIR mode
                if (_ThermalMode > 0.5)
                {
                    float facing = saturate(dot(N, V));
                    float rim = pow(1.0 - facing, 2.4) * 0.12;
                    float upShade = 0.72 + 0.28 * saturate(N.y * 0.5 + 0.5);
                    float baseHeat = _ThermalHeat * 0.60 * upShade * lerp(0.74, 1.16, roughAo.b) + rim;
                    float heat = isEmissive ? 0.98 : saturate(baseHeat);
                    if (wp.y < -0.5) heat *= 0.68;
                    float v = saturate(heat);
                    if (_ThermalMode > 1.5) v = 1.0 - v;
                    return half4(v, v, v, 1.0);
                }

                if (isEmissive)
                    return half4(i.color.rgb * 3.4, 1.0);

                // Full Cook-Torrance GGX PBR + Real URP Cubemap Reflection Probe (IBL)!
                float4 shadowCoord = TransformWorldToShadowCoord(wp);
                Light mainLight = GetMainLight(shadowCoord);
                float atten = mainLight.shadowAttenuation * mainLight.distanceAttenuation;
                float NdotL = saturate(dot(N, mainLight.direction));
                float NdotV = saturate(dot(N, V));
                float3 H = normalize(mainLight.direction + V);
                float NdotH = saturate(dot(N, H));

                float a2 = rough * rough * rough * rough;
                float denom = (NdotH * NdotH * (a2 - 1.0) + 1.0);
                float D = a2 / (3.14159265 * denom * denom + 0.0001);
                float3 F0 = lerp(float3(0.04, 0.04, 0.04), albedo, _Metallic);
                float3 F = F0 + (1.0 - F0) * pow(1.0 - saturate(dot(H, V)), 5.0);

                float3 kD = (1.0 - F) * (1.0 - _Metallic);
                float3 directDiff = kD * albedo / 3.14159265;
                float3 directSpec = (D * F) / (4.0 * NdotV * NdotL + 0.22);

                // Sample real URP Reflection Probe cubemap for true specular sky/harbor reflections!
                float3 R = reflect(-V, N);
                float3 iblSpec = GlossyEnvironmentReflection(R, wp, rough, microAO);
                float3 envFres = F0 + (max(float3(smooth, smooth, smooth), F0) - F0) * pow(1.0 - NdotV, 5.0);

                // Dark moody hemisphere ambient (crushed realistic shadows, not washed out)
                float3 ambLow = _FogColor.rgb * 0.16;
                float3 ambHigh = _FogColor.rgb * 0.56;
                float3 ambientDiff = kD * albedo * lerp(ambLow, ambHigh, N.y * 0.5 + 0.5) * microAO * max(0.18, _SkyExposure);
                float3 ambientSpec = iblSpec * envFres * lerp(0.45, 1.25, wetness);

                float3 col = ambientDiff + ambientSpec + (directDiff + directSpec) * mainLight.color * (NdotL * atten * 3.14159);

                // Additional local harbor floodlights, spotlights & submarine bow lights (with PBR specular glints!)
                #ifdef _ADDITIONAL_LIGHTS
                uint lightCount = GetAdditionalLightsCount();
                for (uint li = 0u; li < lightCount; li++)
                {
                    Light addLight = GetAdditionalLight(li, wp);
                    float aNdotL = saturate(dot(N, addLight.direction));
                    float3 aH = normalize(addLight.direction + V);
                    float aNdotH = saturate(dot(N, aH));
                    float aDenom = (aNdotH * aNdotH * (a2 - 1.0) + 1.0);
                    float aD = a2 / (3.14159265 * aDenom * aDenom + 0.0001);
                    float3 aSpec = (aD * F0) / (4.0 * NdotV * aNdotL + 0.25);
                    col += (directDiff + aSpec * 0.85) * addLight.color * (aNdotL * addLight.distanceAttenuation * addLight.shadowAttenuation * 3.14159);
                }
                #endif

                // Underwater caustics
                if (wp.y < 0.25)
                {
                    float dSub = max(0.0, -wp.y);
                    float cFade = exp(-dSub * 0.095) * smoothstep(0.25, -0.3, wp.y);
                    col += mainLight.color * float3(0.32, 0.78, 0.86) * CausticWeb(wp.xz, _OceanTime) * cFade * saturate(N.y * 0.8 + 0.2) * atten * 0.45;
                }

                // Deep dark oceanic underwater turbidity vs brooding storm mist
                if (_UnderwaterBlend > 0.01)
                {
                    float3 uwFog = float3(0.004, 0.036, 0.056) * max(0.18, _SkyExposure);
                    float uF = 1.0 - exp(-dist * 0.042 - dist * dist * 0.00065);
                    float3 uwTint = exp(-dist * float3(0.062, 0.018, 0.011));
                    col = lerp(col, lerp(col * uwTint, uwFog, saturate(uF)), _UnderwaterBlend);
                }
                else
                {
                    float fDist = max(0.0, dist - 42.0);
                    float fog = 1.0 - exp(-fDist * _FogDensity - fDist * fDist * (_FogDensity * _FogDensity * 0.4));
                    col = lerp(col, _FogColor.rgb, saturate(fog));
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
