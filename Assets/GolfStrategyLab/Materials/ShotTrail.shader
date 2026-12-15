Shader "GolfStrategyLab/Shot Trail"
{
    Properties
    {
        _Tint ("Tint", Color) = (1,1,1,1)
        _Repeats ("Pattern repeats per metre", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="AlphaTest" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                float _Repeats;
            CBUFFER_END
            struct Input { float4 position : POSITION; float2 uv : TEXCOORD0; };
            struct Output { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
            Output Vert(Input v)
            {
                Output o;
                o.position = TransformObjectToHClip(v.position.xyz);
                o.uv = v.uv;
                return o;
            }
            half4 Frag(Output i) : SV_Target
            {
                // A contrasting edge keeps the flight visible against both sky and turf.
                float width = min(0.5, 2.2 * min(_ScreenParams.x, _ScreenParams.y) / 720.0 * fwidth(i.uv.y));
                float edge = abs(i.uv.y - .5);
                clip(width - edge);
                if (_Repeats > 0)
                    clip((_Repeats == 2 ? 0.40 : 0.68) - frac(i.uv.x * _Repeats));
                return half4(lerp(_Tint.rgb, half3(.035,.11,.09), smoothstep(width*.60, width, edge)*.78), 1);
            }
            ENDHLSL
        }
    }
}
