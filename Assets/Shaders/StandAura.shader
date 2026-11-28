// A see-through glowing look for Stands: faint in the middle, bright around the edges,
// with soft bands of energy moving up the body.
Shader "Jojolion/StandAura"
{
    Properties
    {
        _BaseColor ("Colour", Color) = (0.55, 0.3, 1, 1)
        _Alpha ("Visibility", Range(0, 1)) = 1
        _Flash ("Summon flash", Range(0, 1)) = 0
        [MainTexture] _BaseMap ("Skin texture", 2D) = "white" {}
        _Skin ("Show the skin", Range(0, 1)) = 0
        [Toggle] _ZWrite ("Write depth (on for skins)", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite [_ZWrite]
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float _Alpha;
                float _Flash;
                float4 _BaseMap_ST;
                float _Skin;
            CBUFFER_END

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD2;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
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

                // With a skin: mostly solid, showing the texture, with the aura glowing on the edges
                float3 texel = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb;
                float3 skinned = texel + _BaseColor.rgb * (rim * 0.9 + band * 0.08) + _Flash;
                float skinnedAlpha = saturate(0.8 + rim * 0.2 + _Flash * 0.4) * _Alpha;

                return half4(lerp(colour, skinned, _Skin), lerp(alpha, skinnedAlpha, _Skin));
            }
            ENDHLSL
        }
    }
}
