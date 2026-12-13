Shader "Littoral/UnderwaterShaft"
{
    Properties
    {
        _Color ("Shaft Color", Color) = (0.14, 0.46, 0.52, 0.16)
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent+20"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "GodRay"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            ZWrite Off
            Blend SrcAlpha One

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 _Color;
            float _OceanTime;
            float _UnderwaterBlend;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.worldPos = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.worldPos);
                o.uv = v.uv;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                if (_UnderwaterBlend < 0.01) discard;
                float edgeX = sin(i.uv.x * 3.14159265);
                float vertFade = pow(i.uv.y, 1.55) * smoothstep(1.0, 0.86, i.uv.y);
                float shimmer = 0.62 + 0.38 * sin(i.uv.x * 9.0 + _OceanTime * 0.95 + i.worldPos.x * 0.25);
                float distFade = 1.0 - smoothstep(18.0, 65.0, length(_WorldSpaceCameraPos - i.worldPos));
                float a = edgeX * edgeX * vertFade * shimmer * distFade * _Color.a * _UnderwaterBlend;
                return half4(_Color.rgb, a);
            }
            ENDHLSL
        }
    }
}
