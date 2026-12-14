Shader "TouchLandscapes/CorridorSkin" {
 Properties {_Width("Flake width",Float)=4 _Density("Density",Float)=1 _Lift("Edge lift",Float)=.8 _Geometry("Geometry mode",Float)=0 _Roughness("Roughness",Float)=.55 _Hero("Raised flake XZ",Vector)=(0,0,0,0)}
 SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"} Cull Off
 HLSLINCLUDE
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 #include "Flakes.hlsl"
 CBUFFER_START(UnityPerMaterial)
 float _Width,_Density,_Lift,_Geometry,_Roughness;float4 _Hero;
 CBUFFER_END
 struct A {float4 p:POSITION;float3 n:NORMAL;};
 struct V {float4 p:SV_POSITION;float3 world:TEXCOORD0;float3 n:TEXCOORD1;};
 V vert(A i){V o;o.p=TransformObjectToHClip(i.p.xyz);o.world=TransformObjectToWorld(i.p.xyz);o.n=TransformObjectToWorldNormal(i.n);return o;}
 float h(float2 p){float f=flakeHeight(p,_Width,_Density,_Lift);float2 q=(p-_Hero.xy)/(_Width*float2(.7,.55));if(dot(q,q)<1)f=max(f,_Lift*(.3+3*pow((q.x*.875+1)*.5,4)));return f;}
 ENDHLSL
 Pass {
 Tags {"LightMode"="UniversalForward"}
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
 #pragma multi_compile_fragment _ _SHADOWS_SOFT
 half4 frag(V i,FRONT_FACE_TYPE face:FRONT_FACE_SEMANTIC):SV_Target {
  float3 n=normalize(i.n)*IS_FRONT_VFACE(face,1,-1);
  float e=.012*_Width;
  if(_Geometry<.5){float dx=(h(i.world.xz+float2(e,0))-h(i.world.xz-float2(e,0)))/(2*e);float dz=(h(i.world.xz+float2(0,e))-h(i.world.xz-float2(0,e)))/(2*e);n=normalize(n+float3(-dx,0,-dz)*abs(n.y));}
  float fine=flakeNoise(i.world.xz*20,80)+.5*flakeNoise(i.world.xz*40,160)+.25*flakeNoise(i.world.xz*80,320);
  float attenuation=1-smoothstep(.2,1,max(length(ddx(i.world.xz*30)),length(ddy(i.world.xz*30))));
  float3 dpdx=ddx(i.world),dpdy=ddy(i.world),r1=cross(dpdy,n),r2=cross(n,dpdx);float det=dot(dpdx,r1);
  n=normalize(abs(det)*n-sign(det)*(ddx(fine)*r1+ddy(fine)*r2)*.006*attenuation);
  Light light=GetMainLight(TransformWorldToShadowCoord(i.world));float3 v=GetWorldSpaceNormalizeViewDir(i.world);
  float grain=flakeNoise(i.world.xz/max(.25,_Width),64);
  float3 color=lerp(float3(.29,.105,.055),float3(.75,.43,.26),grain*.5+.35);
  float diffuse=saturate(dot(n,light.direction));float shine=pow(saturate(dot(n,normalize(v+light.direction))),lerp(80,6,_Roughness))*.15;
  return half4(color*(.2+light.color*diffuse*light.shadowAttenuation)+shine*light.shadowAttenuation+color*float3(.2,.025,.01)*pow(saturate(dot(v,-light.direction)),4),1);
 }
 ENDHLSL
 }
 Pass {
 Name "ShadowCaster" Tags {"LightMode"="ShadowCaster"} ZWrite On ColorMask 0
 HLSLPROGRAM
 #pragma vertex shadowVert
 #pragma fragment shadowFrag
 float3 _LightDirection;
 float4 shadowVert(A i):SV_POSITION {float3 p=ApplyShadowBias(TransformObjectToWorld(i.p.xyz),TransformObjectToWorldNormal(i.n),_LightDirection);float4 c=TransformWorldToHClip(p);
 #if UNITY_REVERSED_Z
 c.z=min(c.z,UNITY_NEAR_CLIP_VALUE*c.w);
 #else
 c.z=max(c.z,UNITY_NEAR_CLIP_VALUE*c.w);
 #endif
 return c;}
 half4 shadowFrag():SV_Target{return 0;}
 ENDHLSL
 }
 Pass {Name "DepthOnly" Tags {"LightMode"="DepthOnly"} ZWrite On ColorMask 0
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment depth
 half4 depth(V i):SV_Target{return 0;}
 ENDHLSL
 }
 }
}
