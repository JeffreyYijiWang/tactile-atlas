Shader "TouchLandscapes/Pointer" {
 SubShader {
  Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Overlay"}
  Pass {
   ZTest Always ZWrite Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   struct Input {float4 vertex:POSITION;UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct Output {float4 vertex:SV_POSITION;UNITY_VERTEX_OUTPUT_STEREO};
   Output vert(Input i){Output o;UNITY_SETUP_INSTANCE_ID(i);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);o.vertex=TransformObjectToHClip(i.vertex.xyz);return o;}
   half4 frag(Output i):SV_Target {UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);return half4(1,.8,.5,1);}
   ENDHLSL
  }
 }
}
