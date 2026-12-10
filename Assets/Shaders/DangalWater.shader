Shader "Dangal/OrthoWater"
{
    Properties
    {
        _ShallowColor ("Shallow Color", Color) = (0.16, 0.56, 0.74, 1)
        _DeepColor ("Deep Color", Color) = (0.07, 0.34, 0.54, 1)
        _FoamColor ("Foam Color", Color) = (0.92, 0.98, 1.0, 1)
        _WaveSpeed ("Wave Speed", Float) = 1.0
        _WaveAmp ("Wave Amplitude", Float) = 0.015
        _RippleScale ("Ripple Scale", Float) = 2.2
        _FoamAmount ("Foam Amount", Float) = 0.14
        _FlowDir ("Flow Direction", Vector) = (1.0, 0.5, 0, 0)
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        LOD 100

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 worldPos : TEXCOORD0;
                float3 worldNormal : TEXCOORD1;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _DeepColor;
                half4 _FoamColor;
                float _WaveSpeed;
                float _WaveAmp;
                float _RippleScale;
                float _FoamAmount;
                float4 _FlowDir;
            CBUFFER_END

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float noise2D(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = hash21(i);
                float b = hash21(i + float2(1.0, 0.0));
                float c = hash21(i + float2(0.0, 1.0));
                float d = hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 wp = TransformObjectToWorld(IN.positionOS.xyz);
                float t = _Time.y * _WaveSpeed;
                float w1 = sin(wp.x * 1.8 + wp.z * 1.2 + t * 2.1);
                float w2 = cos(wp.x * 1.1 - wp.z * 2.0 + t * 1.7);
                wp.y += (w1 + w2) * 0.5 * _WaveAmp;

                OUT.worldPos = wp;
                OUT.positionHCS = TransformWorldToHClip(wp);
                OUT.worldNormal = TransformObjectToWorldNormal(IN.normalOS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float t = _Time.y * _WaveSpeed;
                float2 flow = _FlowDir.xy * t * 0.28;
                float2 uv1 = IN.worldPos.xz * _RippleScale + flow;
                float2 uv2 = IN.worldPos.xz * (_RippleScale * 1.65) - flow * 0.7;

                float n1 = noise2D(uv1);
                float n2 = noise2D(uv2);
                float ripple = (n1 + n2) * 0.5;

                // Crisp directional lighting + subtle specular shimmer
                Light mainLight = GetMainLight();
                float3 normal = normalize(IN.worldNormal + float3((n1 - 0.5) * 0.22, 0.0, (n2 - 0.5) * 0.22));
                half ndotl = saturate(dot(normal, mainLight.direction)) * 0.45 + 0.55;

                half3 waterCol = lerp(_DeepColor.rgb, _ShallowColor.rgb, saturate(ripple * 1.15)) * ndotl * mainLight.color;

                // Soft animated foam crests
                float foamMask = smoothstep(1.0 - saturate(_FoamAmount), 1.0, ripple + (n1 * n2) * 0.25);
                waterCol = lerp(waterCol, _FoamColor.rgb, foamMask * 0.65);

                return half4(waterCol, 1.0);
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
