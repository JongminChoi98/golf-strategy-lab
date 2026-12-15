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
    // The linear grain atlas packs patch density, grass fibres and granular soil in RGB.
    // Use filtered samples at different angles to avoid repeating a single clump up the fairway.
    half patchTone=SAMPLE_TEXTURE2D(_Grain,sampler_Grain,p*.057).r-.5h;
    half3 blade=SAMPLE_TEXTURE2D(_Grain,sampler_Grain,p*float2(.97,.81)).rgb-.5h;
    float2 grainUV=float2(.68*p.x+.73*p.y,.68*p.y-.73*p.x);
    half3 tufts=SAMPLE_TEXTURE2D(_Grain,sampler_Grain,grainUV*.29).rgb-.5h;
    half fibres=blade.g*.86h+tufts.g*.40h+blade.r*.15h;
    half sunTips=max(0.h,fibres-.12h);
    half3 leafLight=fibres*half3(.13,.14,.09)+sunTips*half3(.11,.09,.035);

    // Soft, alternating passes of the mower. Filter fine patterning into a uniform tone at distance.
    float2 stripeUV=float2(.88*p.x+.475*p.y,.88*p.y-.475*p.x)*1.62;
    half2 bands=clamp(sin(stripeUV)*1.65,-1.,1.)*saturate(1.-fwidth(stripeUV)*.33);
    half3 rough=half3(.285,.419,.226)+leafLight*1.22h+
                patchTone*half3(.112,.10,.042)+tufts.r*half3(.055,.061,.025);
    half3 fairway=half3(.414,.566,.282)+leafLight*.85h+
                  bands.x*half3(.040,.034,.024)+patchTone*half3(.066,.057,.029);
    half3 greenGrass=half3(.525,.667,.355)+leafLight*.30h+
                     (bands.x+bands.y)*.012h+patchTone*.028h;
    half3 soil=half3(.614,.482,.333)+.09h*patchTone+.055h*tufts.r+.13h*blade.b;
    half3 col=lerp(rough,fairway,fair);
    col=lerp(col,soil,bare);
    // A mown collar lies inside the analytic ellipse; its outer edge is the exact surface change.
    half collar=green*smoothstep(-.075,-.044,ellipse);
    col=lerp(col,greenGrass,green)-collar*half3(.068,.064,.047);
    #ifndef UNITY_COLORSPACE_GAMMA
     col=SRGBToLinear(col);
    #endif
    Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
    col*=lerp(half3(.54,.68,.79),half3(1.07,1.035,.95),sun.shadowAttenuation);
    return half4(col,1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }
}
