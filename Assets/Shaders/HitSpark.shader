Shader "ActionDemo/HitSpark"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Input
            {
                float3 position : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };
            struct Output
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };
            Output Vertex(Input input)
            {
                Output output;
                output.position = TransformObjectToHClip(input.position);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }
            half4 Fragment(Output input) : SV_Target
            {
                float2 offset = input.uv * 2 - 1;
                half edge = saturate((1 - dot(offset, offset)) * 2);
                return half4(input.color.rgb, input.color.a * edge);
            }
            ENDHLSL
        }
    }
}
