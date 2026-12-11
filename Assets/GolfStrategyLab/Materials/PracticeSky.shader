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
    half3 sky=lerp(half3(.85,.873,.80),half3(.40,.665,.82),saturate(pow(h,.58)*1.32));
    float2 p=d.xz/max(.10,h+.12)*1.7;
    float cloud=Noise(p)*.52+Noise(p*2.04)*.27+Noise(p*4.1)*.14+Noise(p*8.3)*.07;
    sky=lerp(sky,half3(.98,.964,.89),smoothstep(.47,.72,cloud)*.56*smoothstep(.008,.12,h));
    #ifndef UNITY_COLORSPACE_GAMMA
     sky=SRGBToLinear(sky);
    #endif
    return half4(sky,1);
   }
   ENDHLSL
  }
 }
}
