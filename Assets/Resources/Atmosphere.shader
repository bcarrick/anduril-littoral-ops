Shader "Dustfall/Atmosphere" {
 Properties { _MainTex("Sky",2D)="white"{} }
 SubShader {
  Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Background" "RenderType"="Background"}
  Cull Off ZWrite Off
  Pass {
   Tags {"LightMode"="UniversalForward"}
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
   float _Dusk, _Maritime;
   struct interp {float4 pos:SV_POSITION; float3 ray:TEXCOORD0;};
   interp vert(float4 vertex:POSITION){
     interp o;
     float3 wp = TransformObjectToWorld(vertex.xyz);
     o.pos = TransformWorldToHClip(wp);
     o.ray = wp - _WorldSpaceCameraPos;
     return o;
   }
   half4 frag(interp i):SV_Target {
     float3 d = normalize(i.ray);
     float2 uv = float2(.5 + sin(atan2(d.x, d.z)) * .499, .115 + asin(d.y) * 1.65);
     float3 sky = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, saturate(uv)).rgb;
     if(_Maritime > .5){
        float3 upper = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, float2(uv.x, .37 + .61 * saturate(d.y * 1.9))).rgb;
        float warmth = pow(saturate(dot(d, normalize(float3(.61, .12, .78)))), 13);
        float3 horizon = lerp(float3(.78, .78, .76), float3(1, .797, .521), warmth);
        sky = lerp(horizon, lerp(upper, float3(.27, .49, .68), .28), smoothstep(-.022, .20, d.y));
        return half4(sky, 1);
     }
     return half4(lerp(float3(.904, .686, .459), sky, smoothstep(-.061, .014, d.y)) * lerp(1, float3(.16, .26, .51), _Dusk), 1);
   }
   ENDHLSL
  }
 }
}
