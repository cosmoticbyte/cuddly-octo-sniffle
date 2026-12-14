Shader "SheruBhai/Saanjh Sky"
{
    Properties
    {
        _Zenith ("Zenith", Color) = (0.18,0.4,0.65,1)
        _Horizon ("Horizon", Color) = (0.7,0.75,0.7,1)
        _SunDirection ("Sun direction and strength", Vector) = (0,1,0,1)
        _Night ("Night, cloud, clock", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "RenderPipeline"="UniversalPipeline" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Zenith, _Horizon, _SunDirection, _Night;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 direction : TEXCOORD0; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.positionCS.z = UNITY_RAW_FAR_CLIP_VALUE * output.positionCS.w;
                output.direction = TransformObjectToWorldDir(input.positionOS.xyz);
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                float3 d = normalize(input.direction);
                float3 sky = lerp(_Horizon.rgb, _Zenith.rgb, sqrt(saturate(d.y)));
                float disc = pow(saturate(dot(d, normalize(_SunDirection.xyz))), 900.0);
                float stars = step(0.9985, frac(sin(dot(floor(d * 420.0), float3(13.1,71.7,29.3))) * 43758.5));
                sky += disc * _SunDirection.w * float3(1,0.85,0.61);
                sky += stars * _Night.x * (1 - _Night.y) * smoothstep(0,0.2,d.y) * 0.55;
                float cloud = saturate(sin(d.x * 12 + _Night.z) * sin(d.z * 9 - _Night.z) + 0.1) * _Night.y * 0.25;
                sky = lerp(sky, _Horizon.rgb, cloud);
                return half4(saturate(sky),1);
            }
            ENDHLSL
        }
    }
}
