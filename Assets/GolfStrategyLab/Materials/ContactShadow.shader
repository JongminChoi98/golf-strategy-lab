Shader "GolfStrategyLab/Ball Contact Shadow" {
 SubShader { Tags {"Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent"}
  Pass { Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   struct V {float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half opacity:TEXCOORD1;};
   V Vert(float3 pos:POSITION,float2 uv:TEXCOORD0)
   {
    V o;
    o.pos=TransformObjectToHClip(pos);
    o.uv=uv;
    float width=length(TransformObjectToWorldDir(float3(1,0,0),false));
    o.opacity=lerp(.57h,.12h,smoothstep(.075,.23,width));
    return o;
   }
   half4 Frag(V i):SV_Target
   {
    float r=length((i.uv-.5)*2);
    return half4(.018,.035,.02,i.opacity*(1-smoothstep(.32,1,r)));
   }
   ENDHLSL
  }
 }
}
