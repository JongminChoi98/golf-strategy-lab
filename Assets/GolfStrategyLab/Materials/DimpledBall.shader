Shader "GolfStrategyLab/Dimpled Ball"
{
 Properties{_BaseColor("Cover",Color)=(.97,.98,.94,1)}
 SubShader{
  Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
  Pass{
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   CBUFFER_START(UnityPerMaterial)
    half4 _BaseColor;
   CBUFFER_END
   struct A{float3 pos:POSITION;float3 normal:NORMAL;float2 uv:TEXCOORD0;};
   struct V{float4 pos:SV_POSITION;float3 n:TEXCOORD0;float3 w:TEXCOORD1;float2 uv:TEXCOORD2;};
   V Vert(A i){V o;o.w=TransformObjectToWorld(i.pos);o.pos=TransformWorldToHClip(o.w);o.n=TransformObjectToWorldNormal(i.normal);o.uv=i.uv;return o;}
   half4 Frag(V i):SV_Target{
    float2 cell=i.uv*float2(28,15);
    float footprint=max(fwidth(cell.x),fwidth(cell.y));
    cell.x+=.5*fmod(floor(cell.y),2);
    float2 local=frac(cell)-.5;float radius=length(local);
    half detail=(1-smoothstep(.29,.88,footprint))*(1-smoothstep(.25,.47,radius));
    float3 n=normalize(i.n);Light sun=GetMainLight();float3 eye=normalize(_WorldSpaceCameraPos-i.w);
    half diffuse=saturate(dot(n,sun.direction));
    half spec=pow(saturate(dot(n,normalize(eye+sun.direction))),32);
    half3 skyFill=lerp(half3(.19,.24,.20),half3(.54,.61,.69),saturate(.5+.52*n.y));
    half rim=pow(1-saturate(dot(eye,n)),3);
    half3 cover=_BaseColor.rgb*(skyFill+diffuse*half3(.60,.56,.49))+.20*spec+.08*rim;
    return half4(cover-detail*(.054+.20*local.y-.11*local.x),1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }
}
