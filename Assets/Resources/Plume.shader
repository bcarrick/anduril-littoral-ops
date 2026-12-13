Shader "Dustfall/Plume" {
 Properties { _MainTex("Falloff",2D)="white"{} _Dst("Blend",Float)=10 }
 SubShader {
  Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True"}
  Blend SrcAlpha [_Dst] ZWrite Off Cull Off
  Pass {
   Tags {"LightMode"="UniversalForward"}
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
   struct vtx { float4 vertex:POSITION; float4 color:COLOR; float2 texcoord:TEXCOORD0; };
   struct interp { float4 pos:SV_POSITION; float4 col:COLOR; float2 uv:TEXCOORD0; };
   interp vert(vtx v){
     interp o;
     o.pos = TransformObjectToHClip(v.vertex.xyz);
     o.col = v.color;
     o.uv = v.texcoord;
     return o;
   }
   half4 frag(interp i):SV_Target { return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv) * i.col; }
   ENDHLSL
  }
 }
}
