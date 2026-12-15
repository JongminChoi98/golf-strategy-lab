Shader "GolfStrategyLab/Range Backdrop"
{
 Properties { _MainTex("Canopy atlas or white",2D)="white"{} _Cutoff("Alpha cutoff",Range(0,1))=0.24 }
 SubShader {
  Tags {"RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" "RenderType"="TransparentCutout"}
  Cull Off
  Pass {
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
   #pragma multi_compile_fragment _ _SHADOWS_SOFT
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
   TEXTURE2D(_MainTex);SAMPLER(sampler_MainTex);
   CBUFFER_START(UnityPerMaterial)
    float _Cutoff;
   CBUFFER_END
   struct A{float3 pos:POSITION;half4 col:COLOR;float2 uv:TEXCOORD0;};
   struct V{float4 pos:SV_POSITION;half4 col:COLOR;float2 uv:TEXCOORD0;float dist:TEXCOORD1;float3 world:TEXCOORD2;};
   V Vert(A v)
   {
    V o;
    float3 w=TransformObjectToWorld(v.pos);
    float3 view=TransformWorldToView(w);
    // In a shallow orthographic view the outer apron crosses the lens.
    // Continue only that untextured ground behind the 0.35 m screen-space canvas.
    // Changing view depth in orthographic projection preserves the projected XY.
    if (unity_OrthoParams.w > .5 && v.uv.x < 0 && view.z > -1)
    {
     w.y=v.uv.y;
     view=TransformWorldToView(w);
     view.z=min(view.z,-1.0);
    }
    o.pos=TransformWViewToHClip(view);
    o.world=w;
    o.uv=v.uv;
    o.col=v.col;
    o.dist=distance(w,_WorldSpaceCameraPos);
    return o;
   }
   half4 Frag(V i):SV_Target{
    // A cut-off stake or foliage card must never paint over the HUD either.
    if (unity_OrthoParams.w > .5 && i.uv.x >= 0)
        clip(-TransformWorldToView(i.world).z - .5);
    half4 tex=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);clip(tex.a-_Cutoff);
    // Only the foliage submesh has atlas UVs. Keep the stakes, grass and flag on their
    // authored colours while lighting the tips of each tree above its shaded lower boughs.
    half crown=smoothstep(.24h,.84h,i.uv.y);
    half3 tint=i.col.rgb;
    half3 haze=half3(.69,.79,.83);
    #ifndef UNITY_COLORSPACE_GAMMA
     tint=SRGBToLinear(tint);haze=SRGBToLinear(haze);
    #endif
    half shadow=GetMainLight(TransformWorldToShadowCoord(i.world)).shadowAttenuation;
    half3 shade=lerp(half3(.59,.71,.79),half3(1,1,1),shadow);
    half3 pigment=tex.rgb*tint*shade*(1.h+crown*half3(.28,.19,.04));
    // Separate near woodland from the distant ridge without flattening the foreground.
    half air=saturate((i.dist-30.)/175.);
    return half4(lerp(pigment,haze,air*(.39h+.17h*air)),1);
   }
   ENDHLSL
  }
  Pass {
   Name "ShadowCaster"
   Tags { "LightMode"="ShadowCaster" }
   ZWrite On ColorMask 0 Cull Off
   HLSLPROGRAM
   #pragma vertex ShadowVert
   #pragma fragment ShadowFrag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   TEXTURE2D(_MainTex);SAMPLER(sampler_MainTex);
   CBUFFER_START(UnityPerMaterial)
   float _Cutoff;
   CBUFFER_END
   struct ShadowV {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
   ShadowV ShadowVert(float3 p:POSITION,float2 uv:TEXCOORD0){
    ShadowV o;o.pos=TransformObjectToHClip(p);o.uv=uv;return o;
   }
   half4 ShadowFrag(ShadowV v):SV_Target{clip(SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,v.uv).a-_Cutoff);return 0;}
   ENDHLSL
  }
 }
}
