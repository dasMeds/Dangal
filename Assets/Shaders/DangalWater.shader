Shader "Dangal/OrthoWater"
{
    Properties
    {
        _ShallowColor ("Shallow Color", Color) = (0.18, 0.64, 0.78, 1)
        _DeepColor ("Deep Color", Color) = (0.06, 0.30, 0.50, 1)
        _FoamColor ("Foam Color", Color) = (0.94, 0.99, 1.0, 1)
        _WaveSpeed ("Wave Speed", Float) = 1.0
        _WaveAmp ("Wave Amplitude", Float) = 0.015
        _RippleScale ("Ripple Scale", Float) = 1.6
        _FoamAmount ("Foam Amount", Float) = 0.14
        _FlowDir ("Flow Direction", Vector) = (1.0, 0.5, 0, 0)
        _ShoreHalfExtents ("Shore Half Extents (X, Z, Enabled)", Vector) = (0, 0, 0, 0)
        _IsRiver ("Is River", Float) = 0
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
                float4 _ShoreHalfExtents;
                float _IsRiver;
            CBUFFER_END

            float2 hash22(float2 p)
            {
                p = float2(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3)));
                return frac(sin(p) * 43758.5453);
            }

            float voronoiCaustics(float2 x, float time)
            {
                float2 n = floor(x);
                float2 f = frac(x);
                float md = 8.0;
                for (int j = -1; j <= 1; j++)
                {
                    for (int i = -1; i <= 1; i++)
                    {
                        float2 g = float2((float)i, (float)j);
                        float2 o = hash22(n + g);
                        o = 0.5 + 0.45 * sin(time + 6.2831 * o);
                        float2 r = g + o - f;
                        float d = dot(r, r);
                        md = min(md, d);
                    }
                }
                return sqrt(md);
            }

            float noise2D(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = hash22(i).x;
                float b = hash22(i + float2(1.0, 0.0)).x;
                float c = hash22(i + float2(0.0, 1.0)).x;
                float d = hash22(i + float2(1.0, 1.0)).x;
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 wp = TransformObjectToWorld(IN.positionOS.xyz);
                float t = _Time.y * _WaveSpeed;
                float w1 = sin(wp.x * 1.4 + wp.z * 1.1 + t * 1.8);
                float w2 = cos(wp.x * 0.9 - wp.z * 1.6 + t * 1.4);
                wp.y += (w1 + w2) * 0.5 * _WaveAmp;

                OUT.worldPos = wp;
                OUT.positionHCS = TransformWorldToHClip(wp);
                OUT.worldNormal = TransformObjectToWorldNormal(IN.normalOS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float t = _Time.y * _WaveSpeed;
                float2 flow = _FlowDir.xy * t * 0.18;

                if (_IsRiver > 0.5)
                {
                    // Directional flowing river current streaks (looks like a real flowing stream, no round cloud blobs)
                    float2 riverUv = float2(
                        dot(IN.worldPos.xz, normalize(_FlowDir.xy)) * (_RippleScale * 0.45) - t * 0.55,
                        dot(IN.worldPos.xz, float2(-normalize(_FlowDir.xy).y, normalize(_FlowDir.xy).x)) * (_RippleScale * 1.8));
                    float stream1 = noise2D(riverUv);
                    float stream2 = noise2D(riverUv * float2(1.4, 2.2) + float2(-t * 0.35, 1.7));
                    float streak = smoothstep(0.55, 0.88, (stream1 + stream2) * 0.55);

                    Light mainLightR = GetMainLight();
                    float3 normR = normalize(IN.worldNormal + float3((stream1 - 0.5) * 0.14, 0.0, (stream2 - 0.5) * 0.14));
                    half ndotlR = saturate(dot(normR, mainLightR.direction)) * 0.30 + 0.70;

                    half3 rCol = lerp(_DeepColor.rgb, _ShallowColor.rgb, saturate(stream1 * 0.65 + 0.25)) * ndotlR * mainLightR.color;
                    rCol = lerp(rCol, _FoamColor.rgb, streak * saturate(_FoamAmount * 1.4) * 0.55);
                    return half4(rCol, 1.0);
                }

                // Ocean: Stylized Voronoi caustics + gentle ripple FBM + shoreline lacy foam
                float v1 = voronoiCaustics(IN.worldPos.xz * _RippleScale + flow, t * 1.1);
                float v2 = voronoiCaustics(IN.worldPos.xz * (_RippleScale * 1.35) - flow * 0.6, t * 0.9);
                float caustic = smoothstep(0.45, 0.92, (v1 + v2) * 0.5);
                float n = noise2D(IN.worldPos.xz * (_RippleScale * 0.8) + flow * 0.5);

                Light mainLight = GetMainLight();
                float3 normal = normalize(IN.worldNormal + float3((v1 - 0.5) * 0.16, 0.0, (v2 - 0.5) * 0.16));
                half ndotl = saturate(dot(normal, mainLight.direction)) * 0.35 + 0.65;

                // Depth gradient from sandy shoreline (when _ShoreHalfExtents.z > 0.5)
                float shallowFactor = saturate(n * 0.55 + caustic * 0.45);
                float shoreFoam = 0.0;
                if (_ShoreHalfExtents.z > 0.5)
                {
                    float2 dBox = abs(IN.worldPos.xz) - _ShoreHalfExtents.xy;
                    float distToShore = length(max(dBox, 0.0));
                    float shallowBand = 1.0 - smoothstep(0.0, 4.2, distToShore);
                    shallowFactor = saturate(shallowFactor * 0.45 + shallowBand * 0.78);

                    // Animated lacy shoreline foam waves lapping against the beach
                    float lap = sin(distToShore * 4.5 - t * 2.2 + n * 3.0) * 0.5 + 0.5;
                    float edgeFoam = (1.0 - smoothstep(0.0, 0.65, distToShore)) * (0.65 + 0.35 * n);
                    float surfWaves = (1.0 - smoothstep(0.2, 2.4, distToShore)) * smoothstep(0.62, 0.92, lap + n * 0.25);
                    shoreFoam = saturate(edgeFoam + surfWaves * 0.75);
                }

                half3 waterCol = lerp(_DeepColor.rgb, _ShallowColor.rgb, shallowFactor) * ndotl * mainLight.color;
                // Subtle caustic shimmer
                waterCol += _ShallowColor.rgb * (caustic * 0.16);

                // Combine shoreline lacy foam + subtle open-water crest foam
                float openFoam = smoothstep(1.0 - saturate(_FoamAmount * 0.55), 1.0, caustic * 0.75 + n * 0.35);
                float totalFoam = saturate(max(shoreFoam, openFoam * 0.45));
                waterCol = lerp(waterCol, _FoamColor.rgb, totalFoam * 0.82);

                return half4(waterCol, 1.0);
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
