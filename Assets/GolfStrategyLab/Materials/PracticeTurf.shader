Shader "GolfStrategyLab/Practice Turf"
{
 Properties { _Grain("Mown grass and soil grain",2D)="gray"{} }
 SubShader {
  Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
  Pass {
   Tags {"LightMode"="UniversalForward"}
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
   #pragma multi_compile_fragment _ _SHADOWS_SOFT
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
   TEXTURE2D(_Grain); SAMPLER(sampler_Grain);
   float4 _GreenEllipse, _FairwayRect, _BareRect;
   struct Varyings {float4 positionCS:SV_POSITION; float3 world:TEXCOORD0;};
   Varyings Vert(float3 p:POSITION){Varyings o;o.world=TransformObjectToWorld(p);o.positionCS=TransformWorldToHClip(o.world);return o;}
   float RectDistance(float2 p,float4 bounds){float2 d=max(bounds.xy-p,p-bounds.zw);return max(d.x,d.y);}
   float Coverage(float d){float w=max(fwidth(d),.0002); return 1-smoothstep(-w*.5,w*.5,d);}
   half4 Frag(Varyings i):SV_Target{
    float2 p=i.world.xz;
    float ellipse=length((p-_GreenEllipse.xy)/_GreenEllipse.zw)-1;
    half green=Coverage(ellipse);
    half fair=Coverage(RectDistance(p,_FairwayRect));
    half bare=Coverage(RectDistance(p,_BareRect));
    half3 broad=SAMPLE_TEXTURE2D(_Grain,sampler_Grain,p*.061).rgb;
    half3 blade=SAMPLE_TEXTURE2D(_Grain,sampler_Grain,p*.90).rgb-.5;
    half lanes=sin(dot(p,float2(.66,.75))*2.25);
    half check=sin(dot(p,float2(-.75,.66))*2.25);
    half3 rough=half3(.34,.444,.236)+(.088*(broad.r-.5)+.105*blade.g+.052*blade.b);
    half3 fairway=half3(.444,.571,.303)+(.039*lanes+.048*(broad.r-.5)+.080*blade.g+.025*blade.b);
    half3 greenGrass=half3(.522,.635,.371)+(.011*(lanes+check)+.022*(broad.r-.5)+.034*blade.g);
    half3 soil=half3(.58,.475,.347)+.095*(broad.r-.5)+.10*blade.b;
    half3 col=lerp(rough,fairway,fair);
    col=lerp(col,soil,bare);
    // A mown collar lies inside the analytic ellipse; its outer edge is the exact surface change.
    half collar=green*smoothstep(-.075,-.044,ellipse);
    col=lerp(col,greenGrass,green)-collar*half3(.068,.064,.047);
    #ifndef UNITY_COLORSPACE_GAMMA
     col=SRGBToLinear(col);
    #endif
    Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
    col*=lerp(half3(.68,.78,.85),half3(1.06,1.025,.94),sun.shadowAttenuation);
    return half4(col,1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }
}
