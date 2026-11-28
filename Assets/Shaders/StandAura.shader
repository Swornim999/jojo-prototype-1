// A see-through glowing look for Stands: faint in the middle, bright around the edges,
// with soft bands of energy moving up the body.
Shader "Jojolion/StandAura"
{
    Properties
    {
        _BaseColor ("Colour", Color) = (0.55, 0.3, 1, 1)
        _Alpha ("Visibility", Range(0, 1)) = 1
        _Flash ("Summon flash", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float _Alpha;
                float _Flash;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionHCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 view = normalize(GetWorldSpaceViewDir(input.positionWS));
                float rim = pow(1.0 - saturate(dot(normalize(input.normalWS), view)), 1.6);
                float band = 0.5 + 0.5 * sin(input.positionWS.y * 16.0 - _Time.y * 7.0);

                float3 colour = _BaseColor.rgb * (0.8 + rim * 0.9) + rim * 0.3 + _Flash;
                float alpha = saturate(0.3 + rim * 0.65 + band * 0.1 + _Flash * 0.4) * _Alpha;
                return half4(colour, alpha);
            }
            ENDHLSL
        }
    }
}
