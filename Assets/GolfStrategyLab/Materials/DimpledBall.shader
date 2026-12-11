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
    float2 cell=i.uv*float2(32,18);cell.x+=.5*fmod(floor(cell.y),2);
    float2 local=frac(cell)-.5;float radius=length(local);
    half detail=saturate(1-max(fwidth(cell.x),fwidth(cell.y))*1.1)*saturate(1-radius*2.4);
    float3 n=normalize(i.n);Light sun=GetMainLight();float3 eye=normalize(_WorldSpaceCameraPos-i.w);
    half diffuse=saturate(dot(n,sun.direction));
    half spec=pow(saturate(dot(n,normalize(eye+sun.direction))),32);
    return half4(_BaseColor.rgb*(half3(.42,.49,.51)+diffuse*half3(.65,.63,.55))+.32*spec-detail*(.09+local.y*.45),1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }
}
