Shader "GolfStrategyLab/Practice Sky"
{
 SubShader{
  Tags {"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox"}
  Cull Off ZWrite Off
  Pass{
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
   struct V{float4 pos:SV_POSITION;float3 dir:TEXCOORD0;};
   V Vert(float3 v:POSITION){V o;o.pos=TransformObjectToHClip(v);o.dir=v;return o;}
   float Hash(float2 p){float3 q=frac(p.xyx*.1031);q+=dot(q,q.yzx+33.33);return frac((q.x+q.y)*q.z);}
   float Noise(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(Hash(i),Hash(i+float2(1,0)),f.x),lerp(Hash(i+float2(0,1)),Hash(i+1),f.x),f.y);}
   half4 Frag(V i):SV_Target{
    float3 d=normalize(i.dir);float h=max(0,d.y);
    half3 sky=lerp(half3(.87,.914,.881),half3(.31,.616,.825),saturate(pow(h,.55)*1.48));
    float2 p=d.xz/max(.10,h+.12)*float2(1.55,2.10);
    float cloud=Noise(p)*.52+Noise(p*2.04)*.27+Noise(p*4.1)*.14+Noise(p*8.3)*.07;
    half3 vapour=lerp(half3(.78,.84,.87),half3(1,.982,.93),smoothstep(.49,.69,cloud));
    sky=lerp(sky,vapour,smoothstep(.48,.68,cloud)*.75*smoothstep(.03,.17,h));
    #ifndef UNITY_COLORSPACE_GAMMA
     sky=SRGBToLinear(sky);
    #endif
    return half4(sky,1);
   }
   ENDHLSL
  }
 }
}
