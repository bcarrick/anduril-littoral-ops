Shader "Dustfall/Water" {
Properties { _Sub("Undersea",Float)=0 _Wind("Wind spectrum",2D)="gray"{} _Mirror("Reflection",2D)="gray"{} _Sea("Surface",Float)=0 _Swell("Swell",Float)=1 }
SubShader{
 Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Geometry+10" "RenderType"="Opaque"}
 Cull Off ZWrite On
 Pass {
  Tags {"LightMode"="UniversalForward"}
  HLSLPROGRAM
  #pragma vertex vert
  #pragma fragment frag
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
  float _Sub,_Sea,_StoryTime,_Coast,_Swell;
  float4 _Deck;
  TEXTURE2D(_Wind); SAMPLER(sampler_Wind);
  TEXTURE2D(_Mirror); SAMPLER(sampler_Mirror);
  struct io {float4 pos:SV_POSITION;float3 p:TEXCOORD0;float4 screen:TEXCOORD1;float3 tangent:TEXCOORD2;};
  void wave(inout float3 pos,inout float3 slope,float2 q,float2 dir,float k,float amp,float t){
     float ph=k*dot(q,dir)-sqrt(9.81*k)*t;
     float s,c;sincos(ph,s,c);
     pos.y+=amp*s; pos.xz+=dir*(.39*amp*c);
     slope.xy+=k*amp*c*dir; slope.z+=s*amp;
  }
  io vert(float4 vertex:POSITION){
    io o;
    float3 p=TransformObjectToWorld(vertex.xyz);
    float2 q=p.xz; float3 slope=0; float t=_StoryTime;
    if(_Sea>.5||_Sub>.5){
      float amp=(_Sub>.5?.52:_Swell)*(1-.91*smoothstep(27,58,length(q)));
      wave(p,slope,q,float2(.94,.342),.585,.091*amp,t);
      wave(p,slope,q,float2(-.43,.903),1.16,.043*amp,t);
      wave(p,slope,q,float2(.754,-.657),1.87,.024*amp,t);
    }
    o.pos=TransformWorldToHClip(p); o.p=p;
    o.screen=ComputeScreenPos(TransformWorldToHClip(float3(p.x,0,p.z)));
    o.tangent=slope; return o;
  }
  half4 frag(io i):SV_Target{
    float t=_StoryTime; float2 q=i.p.xz;
    float3 d=_WorldSpaceCameraPos-i.p; float dist=max(0.001,length(d)); d/=dist;
    float3 n0=SAMPLE_TEXTURE2D(_Wind,sampler_Wind,q*.086+float2(-.046,.009)*t).rgb-.5;
    float2 steep=i.tangent.xy+n0.xy*.24;
    float3 n=normalize(float3(-steep.x,1,-steep.y));
    float fresnel=.053+.94*pow(1-saturate(abs(dot(d,n))),4.65);
    if(_Sub>.5) return half4(lerp(float3(.016,.16,.23),float3(.33,.72,.77),smoothstep(.59,.71,abs(dot(d,n)))),1);
    float2 uv=clamp(i.screen.xy/max(0.001,i.screen.w)+steep*.15,.002,.998);
    float3 refl=SAMPLE_TEXTURE2D(_Mirror,sampler_Mirror,uv).rgb;
    float3 col=lerp(float3(.02,.15,.19),refl,saturate(.12+fresnel*.88));
    return half4(lerp(col,float3(.64,.71,.76),.7*smoothstep(45,230,dist)),1);
  }
  ENDHLSL
 }
}
}
