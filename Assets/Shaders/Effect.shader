// Unlit, vertex coloured transparency for HDRP: particles, skid marks, coronas and dashboard glyphs.
// _Nits is a physical luminance, so effects sit correctly in the auto-exposed scene. _Exposed = 1 skips exposure for textures that already hold display colours.
Shader "GeceHatti/Effect"
{
    Properties
    {
        _MainTex("Texture", 2D) = "white" {}
        _Color("Tint", Color) = (1,1,1,1)
        _Nits("Luminance (nits)", Float) = 1
        _Soft("Soft distance (m)", Float) = 0
        _Exposed("Already exposed", Float) = 0
        [HideInInspector] _DstBlend("Destination blend", Float) = 10
    }
    HLSLINCLUDE
    #pragma target 4.5
    #pragma only_renderers d3d11 playstation xboxone xboxseries vulkan metal switch
    ENDHLSL
    SubShader
    {
        Tags { "RenderPipeline" = "HDRenderPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
        Pass
        {
            Name "ForwardOnly"
            Tags { "LightMode" = "ForwardOnly" }
            Blend SrcAlpha [_DstBlend], Zero OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipeline/ShaderPass/ShaderPass.cs.hlsl"
            #define SHADERPASS SHADERPASS_FORWARD_UNLIT
            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST;
            float4 _Color;
            float _Nits;
            float _Soft;
            float _Exposed;
            float _DstBlend;
            CBUFFER_END

            struct Attributes
            {
                float3 position : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                float3 world = TransformObjectToWorld(input.position); // camera relative
                output.position = TransformWorldToHClip(world);
                output.color = input.color * _Color;
                output.uv = input.uv * _MainTex_ST.xy + _MainTex_ST.zw;
                return output;
            }

            float4 Frag(Varyings input) : SV_Target0
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv) * input.color;
                if (_Soft > 0.0)
                {
                    float scene = LinearEyeDepth(LoadCameraDepth(input.position.xy), _ZBufferParams);
                    c.a *= saturate((scene - input.position.w) / _Soft);
                }
                c.rgb *= _Nits * lerp(GetCurrentExposureMultiplier(), 1.0, _Exposed);
                return c;
            }
            ENDHLSL
        }
    }
    Fallback Off
}
