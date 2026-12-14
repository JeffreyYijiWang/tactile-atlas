Shader "TouchLandscapes/SkinLandscape" {
Properties {
 _BaseMap("Capture",2D)="white"{}
 _LowColor("Low elevation",Color)=(.16,.065,.035,1)
 _MidColor("Middle elevation",Color)=(.48,.25,.13,1)
 _HighColor("High elevation",Color)=(.74,.49,.31,1)
 _SkinBlend("Elevation blend",Range(0,1))=.7
 _NoiseAmount("Brownian variation",Range(0,1))=.25
 _NoiseScale("Noise frequency",Float)=18
 _Seed("Seed",Float)=17
 _Scattering("Backlight approximation",Range(0,1))=.35
 _MinHeight("Minimum height",Float)=0
 _MaxHeight("Maximum height",Float)=10
}
SubShader {
 Tags {"RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry"}
 Cull Off
 HLSLINCLUDE
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 CBUFFER_START(UnityPerMaterial)
 float4 _BaseMap_ST,_LowColor,_MidColor,_HighColor;
 float _SkinBlend,_NoiseAmount,_NoiseScale,_Seed,_Scattering,_MinHeight,_MaxHeight;
 CBUFFER_END
 struct Attributes {float4 positionOS:POSITION;float3 normalOS:NORMAL;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct Varyings {float4 positionCS:SV_POSITION;float3 world:TEXCOORD0;float3 normal:TEXCOORD1;float2 uv:TEXCOORD2;float3 local:TEXCOORD3;UNITY_VERTEX_OUTPUT_STEREO};
 Varyings vert(Attributes v){Varyings o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);o.positionCS=TransformObjectToHClip(v.positionOS.xyz);o.world=TransformObjectToWorld(v.positionOS.xyz);o.normal=TransformObjectToWorldNormal(v.normalOS);o.uv=v.uv;o.local=v.positionOS.xyz;return o;}
 ENDHLSL
 Pass {
  Name "Skin" Tags {"LightMode"="UniversalForward"}
  HLSLPROGRAM
  #pragma vertex vert
  #pragma fragment frag
  #pragma multi_compile_instancing
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
  TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);
  float hash(float3 p){p=frac(p*.1031+_Seed*.017);p+=dot(p,p.yzx+33.33);return frac((p.x+p.y)*p.z);}
  float noise3(float3 p){float3 i=floor(p),f=frac(p);f=f*f*(3-2*f);
   return lerp(lerp(lerp(hash(i),hash(i+float3(1,0,0)),f.x),lerp(hash(i+float3(0,1,0)),hash(i+float3(1,1,0)),f.x),f.y),lerp(lerp(hash(i+float3(0,0,1)),hash(i+float3(1,0,1)),f.x),lerp(hash(i+float3(0,1,1)),hash(i+float3(1,1,1)),f.x),f.y),f.z);}
  float fbm(float3 p){float value=0,weight=.5;[unroll]for(int j=0;j<4;j++){value+=weight*noise3(p);p=p*2.03+17.1;weight*=.5;}return value/.9375;}
  half4 frag(Varyings i, FRONT_FACE_TYPE facing:FRONT_FACE_SEMANTIC):SV_Target {
   UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
   float h=saturate((i.world.y-_MinHeight)/max(.001,_MaxHeight-_MinHeight));
   float variation=fbm(i.local*_NoiseScale)-.5;
   h=saturate(h+variation*_NoiseAmount);
   half3 gradient=lerp(_LowColor.rgb,_MidColor.rgb,smoothstep(0,.5,h));
   gradient=lerp(gradient,_HighColor.rgb,smoothstep(.5,1,h));
   half3 capture=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb;
   half3 color=lerp(capture,gradient,_SkinBlend)*(1+variation*_NoiseAmount*.3);
   float3 n=normalize(i.normal)*IS_FRONT_VFACE(facing,1,-1);
   // Screen derivative bump from fine fBm. Fades below pixel resolution.
   float3 p=i.local*350;float footprint=max(length(ddx(p)),length(ddy(p)));
   float pore=noise3(p)*.0007*(1-smoothstep(.3,1.2,footprint));
   float3 dpdx=ddx(i.world),dpdy=ddy(i.world),r1=cross(dpdy,n),r2=cross(n,dpdx);
   float det=dot(dpdx,r1);float3 grad=sign(det)*(ddx(pore)*r1+ddy(pore)*r2);
   n=normalize(abs(det)*n-grad*max(1,length(dpdx)*500));
   Light light=GetMainLight();float diffuse=saturate(dot(n,light.direction));
   float3 view=GetWorldSpaceNormalizeViewDir(i.world);
   float spec=pow(saturate(dot(n,normalize(light.direction+view))),28)*.13;
   float back=pow(saturate(dot(view,-light.direction+n*.35)),3)*_Scattering;
   half3 result=color*(.19+light.color*(diffuse*.8))+spec*light.color+color*half3(1,.24,.12)*back;
   return half4(result,1);
  }
  ENDHLSL
 }
 Pass {
  Name "DepthOnly" Tags {"LightMode"="DepthOnly"} ZWrite On ColorMask R
  HLSLPROGRAM
  #pragma vertex vert
  #pragma fragment depth
  #pragma multi_compile_instancing
  half4 depth(Varyings i):SV_Target { UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);return i.positionCS.z; }
  ENDHLSL
 }
}
}
