Shader "Dustfall/Surface" {
Properties { _Wind("Wave field",2D)="gray"{} _MainTex ("Stone",2D)="white"{} _Rock ("Sandstone",2D)="white"{} _Kind ("Model, terrain or cliff",Float)=0 }
SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
 Pass {
  Tags {"LightMode"="UniversalForward"}
  Cull Off
  HLSLPROGRAM
  #pragma vertex vert
  #pragma fragment frag
  #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
  TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
  TEXTURE2D(_Rock); SAMPLER(sampler_Rock);
  TEXTURE2D(_Wind); SAMPLER(sampler_Wind);
  float _Kind, _Submerged, _Dusk, _StoryTime, _Maritime;
  struct vtx { float4 vertex:POSITION; float3 normal:NORMAL; float4 color:COLOR; };
  struct interp { float4 pos:SV_POSITION; float3 p:TEXCOORD0; float3 n:TEXCOORD1; float4 col:COLOR; float3 local:TEXCOORD2; };
  interp vert(vtx v){
    interp o;
    o.p = TransformObjectToWorld(v.vertex.xyz);
    o.pos = TransformWorldToHClip(o.p);
    o.n = TransformObjectToWorldNormal(v.normal);
    o.col = v.color;
    o.local = v.vertex.xyz;
    return o;
  }
  half4 frag(interp i, FRONT_FACE_TYPE facing : FRONT_FACE_SEMANTIC):SV_Target{
    float3 n = normalize(i.n) * IS_FRONT_VFACE(facing, 1.0, -1.0);
    float3 d = _WorldSpaceCameraPos - i.p; float r = max(0.001, length(d)); d /= r;
    Light ml = GetMainLight(TransformWorldToShadowCoord(i.p));
    float3 l = normalize(ml.direction);
    float3 h = normalize(d + l);
    float sh = ml.shadowAttenuation;
    float3 alb = i.col.rgb;
    float3 sun = float3(1,.785,.552);
    float spec = 0;
    if(_Kind<.5){
        float2 uv=(i.local.xz+i.local.y*float2(.45,.9))*.37;
        float grain=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv).g-.51;
        float lines=sin(240*(i.local.x+i.local.z*.32))*sin(240*(i.local.z-i.local.x*.32));
        alb*=1+grain*.47+.035*lines*saturate((19-r)*.12);
        float gloss=pow(saturate(dot(n,h)+grain*.024),41);
        float rim=pow(1-saturate(dot(n,d)),3);
        float3 env=lerp(float3(.27,.14,.10),float3(.53,.62,.7),smoothstep(-.15,.34,reflect(-d,n).y));
        alb+=env*(.08+.48*rim);
        spec=gloss*.63*sh;
    } else {
        float2 uv=i.p.xz;
        float2 c=i.p.xz+i.p.y*float2(.32,1.69);
        float3 stone=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,c/13.7).rgb;
        float3 broad=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,mul(float2x2(.46,-.89,.89,.46),c/37.1)).rgb;
        float grain=stone.g+broad.g-1.17;
        if(_Kind<1.5){
            float cut=uv.x-sin(uv.y*.069)*1.7-sin(uv.y*.14)*.53;
            float distRoad=min(abs(cut),abs(abs(cut)-21));
            float road=1-smoothstep(3.4,5.3,distRoad+grain*3);
            float rut=1-smoothstep(.13,.36,abs(abs(distRoad-1.74)-.28));
            alb=lerp(lerp(stone,broad,.42)*float3(.96,.89,.85),float3(.79,.62,.453)+grain*.26,road*.77);
            alb*=1+grain*.22-rut*.154;
        }else{
            float layers=i.p.y+.13*sin(uv.y*1.1)+.31*sin(uv.x*.42)+grain*.32;
            float3 sideA=SAMPLE_TEXTURE2D(_Rock,sampler_Rock,float2(i.p.x,layers)/13.2).rgb;
            float3 sideB=SAMPLE_TEXTURE2D(_Rock,sampler_Rock,float2(i.p.z,layers)/13.2).rgb;
            float3 wall=lerp(sideA,sideB,smoothstep(.25,.82,abs(n.x)));
            alb=lerp(alb,wall,.85)*(.9+grain*.32);
            alb=lerp(alb,stone,smoothstep(.68,1,n.y)*.36);
        }
    }
    float3 ambient=lerp(float3(.185,.17,.185),float3(.62,.646,.72),n.y*.5+.5);
    float3 rgb=alb*(ambient+sun*(.09+.91*sh)*saturate(dot(n,l))*.92)+spec*sun;
    rgb=lerp(i.col.rgb,rgb,i.col.a);
    float mist=max(0,(unity_OrthoParams.w > 0.5 ? 47 : r)-24);
    float fog=1-exp(-mist*.0044-mist*mist*.000016);
    float3 haze=lerp(float3(.81,.626,.50),float3(1,.753,.487),pow(saturate(dot(-d,l)),6));
    if(_Maritime>.5){
       fog=1-exp(-mist*.0067-mist*mist*.000021);
       haze=lerp(float3(.56,.635,.697),float3(.94,.758,.61),pow(saturate(dot(-d,l)),6));
    }
    if(_Submerged>.5){
       haze=float3(.006,.177,.246)+saturate(-d.y)*float3(.11,.36,.39);
       fog=1-exp(-r*.028-.00115*r*r);
    }
    rgb=lerp(rgb,haze,fog);
    return half4(rgb*lerp(1,float3(.37,.48,.68),_Dusk*i.col.a),1);
  }
  ENDHLSL
 }
 Pass {
  Name "ShadowCaster"
  Tags {"LightMode"="ShadowCaster"}
  ZWrite On ZTest LEqual ColorMask 0 Cull Off
  HLSLPROGRAM
  #pragma vertex shadowVert
  #pragma fragment shadowFrag
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
  float3 _LightDirection;
  struct svtx { float4 vertex:POSITION; float3 normal:NORMAL; };
  float4 shadowVert(svtx v) : SV_POSITION {
    float3 wp = TransformObjectToWorld(v.vertex.xyz);
    float3 wn = TransformObjectToWorldNormal(v.normal);
    float4 clip = TransformWorldToHClip(ApplyShadowBias(wp, wn, _LightDirection));
    #if UNITY_REVERSED_Z
      clip.z = min(clip.z, UNITY_NEAR_CLIP_VALUE);
    #else
      clip.z = max(clip.z, UNITY_NEAR_CLIP_VALUE);
    #endif
    return clip;
  }
  half4 shadowFrag() : SV_Target { return 0; }
  ENDHLSL
 }
}
}
