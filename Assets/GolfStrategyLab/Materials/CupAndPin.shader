Shader "GolfStrategyLab/Cup and Pin"
{
 Properties { _Shaft ("Striped flagstick", Float)=0 }
 SubShader {
  Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
  Pass {
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   CBUFFER_START(UnityPerMaterial)
    float _Shaft;
   CBUFFER_END
   struct V {float4 clip:SV_POSITION;float3 local:TEXCOORD0;half3 normal:TEXCOORD1;};
   V Vert(float3 p:POSITION,float3 n:NORMAL){V o;o.clip=TransformObjectToHClip(p);o.local=p;o.normal=TransformObjectToWorldNormal(n);return o;}
   half4 Frag(V i):SV_Target{
    if(_Shaft>.5){
     float h=i.local.y*.5+.5;
     half dark=step(.15,h)*(1-step(.28,h))+step(.56,h)*(1-step(.68,h));
     half3 paint=lerp(half3(.91,.87,.72),half3(.105,.15,.135),dark);
     return half4(paint*(.48+.58*saturate(dot(normalize(i.normal),GetMainLight().direction))),1);
    }
    float r=length(i.local.xz)*2;
    float edge=smoothstep(.89,.97,r);
    half3 interior=lerp(half3(.007,.012,.010),half3(.048,.054,.039),saturate(r*r*.7-i.local.z*.8));
    return half4(lerp(interior,half3(.40,.41,.32),edge),1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }
}
