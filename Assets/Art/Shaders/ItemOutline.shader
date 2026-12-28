Shader "QuickDemo/Item Outline"
{
    Properties
    {
        _OutlineColor ("Outline Color", Color) = (0.25, 1, 0.65, 1)
        _OutlineWidth ("Outline Width (Pixels)", Range(0, 12)) = 3
        [HideInInspector] _StencilComp ("Stencil Comparison", Float) = 6
        [HideInInspector] _StencilPass ("Stencil Pass", Float) = 0
        [HideInInspector] _ColorMask ("Color Mask", Float) = 15
        [HideInInspector] _ZWrite ("Depth Write", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+2" }
        Pass
        {
            Name "ItemOutline"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off
            // Fill writes depth so the later skybox pass cannot overwrite silhouette pixels.
            ZWrite [_ZWrite]
            ZTest LEqual
            ColorMask [_ColorMask]
            Stencil
            {
                Ref 1
                ReadMask 1
                WriteMask 1
                Comp [_StencilComp]
                Pass [_StencilPass]
            }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _OutlineColor;
                float _OutlineWidth;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                float3 normalVS = TransformWorldToViewDir(normalWS, true);
                // Project the normal too: URP can flip projection Y when rendering to a texture.
                float2 direction = mul((float2x2)UNITY_MATRIX_P, normalVS.xy);
                direction /= max(length(direction), 0.0001);
                output.positionCS.xy += direction * (_OutlineWidth * 2.0 / _ScaledScreenParams.xy)
                    * output.positionCS.w;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target { return _OutlineColor; }
            ENDHLSL
        }
    }
}
