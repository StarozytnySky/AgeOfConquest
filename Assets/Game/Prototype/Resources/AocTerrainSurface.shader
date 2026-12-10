Shader "AgeOfConquest/TerrainSurface"
{
    Properties
    {
        _GrassAlbedo ("Grass albedo", 2D) = "white" {}
        _EarthAlbedo ("Earth albedo", 2D) = "white" {}
        _RockAlbedo ("Rock albedo", 2D) = "white" {}
        _SnowAlbedo ("Snow albedo", 2D) = "white" {}
        _GrassSurface ("Grass normal XY / smoothness / AO", 2D) = "gray" {}
        _EarthSurface ("Earth normal XY / smoothness / AO", 2D) = "gray" {}
        _RockSurface ("Rock normal XY / smoothness / AO", 2D) = "gray" {}
        _SnowSurface ("Snow normal XY / smoothness / AO", 2D) = "gray" {}
        _BlendMask ("World blend mask", 2D) = "black" {}
        _WorldBounds ("World minimum and inverse size", Vector) = (0,0,1,1)
        _Season ("Season index", Float) = 1
        _Color ("Base tint", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "TerrainForward"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_GrassAlbedo); SAMPLER(sampler_GrassAlbedo);
            TEXTURE2D(_EarthAlbedo); TEXTURE2D(_RockAlbedo); TEXTURE2D(_SnowAlbedo);
            TEXTURE2D(_GrassSurface); TEXTURE2D(_EarthSurface); TEXTURE2D(_RockSurface); TEXTURE2D(_SnowSurface);
            TEXTURE2D(_BlendMask); SAMPLER(sampler_BlendMask);
            CBUFFER_START(UnityPerMaterial)
                float4 _WorldBounds;
                float4 _Color;
                float _Season;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half4 tangentWS : TEXCOORD2;
                float2 uv : TEXCOORD3;
                half fog : TEXCOORD4;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                VertexPositionInputs pos = GetVertexPositionInputs(v.positionOS.xyz);
                VertexNormalInputs n = GetVertexNormalInputs(v.normalOS, v.tangentOS);
                o.positionCS = pos.positionCS;
                o.positionWS = pos.positionWS;
                o.normalWS = n.normalWS;
                o.tangentWS = half4(n.tangentWS, v.tangentOS.w * GetOddNegativeScale());
                o.uv = v.uv;
                o.fog = ComputeFogFactor(pos.positionCS.z);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 world = i.positionWS.xz;
                half4 mask = SAMPLE_TEXTURE2D(_BlendMask, sampler_BlendMask, (world - _WorldBounds.xy) * _WorldBounds.zw);
                // Low-frequency, non-aligned modulation breaks the four-metre repeat without moving logical borders.
                float macro = sin(world.x * .21 + world.y * .16) * sin(world.y * .31 - world.x * .07);
                float edge = sin(world.x * 2.37 + sin(world.y * 1.71)) * .065;
                half rock = saturate(mask.r + edge * mask.r * (1 - mask.r) * 4);
                half road = smoothstep(.16, .86, mask.g + edge);
                half shore = (1 - mask.a) * .65;
                half earth = max(road, shore);
                // The weights sum to one; road coverage takes precedence over underlying hill/grass.
                half grassWeight = (1 - rock) * (1 - earth);
                half rockWeight = rock * (1 - earth);
                float2 uv = i.uv;
                float2 rockUv = float2(uv.x * .8 - uv.y * .6, uv.x * .6 + uv.y * .8) * .75;
                half3 grass = SAMPLE_TEXTURE2D(_GrassAlbedo, sampler_GrassAlbedo, uv).rgb;
                half3 soil = SAMPLE_TEXTURE2D(_EarthAlbedo, sampler_GrassAlbedo, uv * 1.35).rgb;
                half3 stone = SAMPLE_TEXTURE2D(_RockAlbedo, sampler_GrassAlbedo, rockUv).rgb;
                if (_Season < .5) grass *= half3(.94, 1.12, .91);
                else if (_Season > 1.5 && _Season < 2.5) grass *= half3(1.40, .90, .60);
                soil *= lerp(.90, 1.12, mask.b);
                half3 color = grass * grassWeight + stone * rockWeight + soil * earth;
                half4 rockPacked = SAMPLE_TEXTURE2D(_RockSurface, sampler_GrassAlbedo, rockUv);
                // Undo the rock UV rotation for tangent-space normal components.
                half2 rockXY = rockPacked.rg - .5;
                rockPacked.rg = half2(.8 * rockXY.x + .6 * rockXY.y, -.6 * rockXY.x + .8 * rockXY.y) + .5;
                half4 packed = SAMPLE_TEXTURE2D(_GrassSurface, sampler_GrassAlbedo, uv) * grassWeight
                    + rockPacked * rockWeight
                    + SAMPLE_TEXTURE2D(_EarthSurface, sampler_GrassAlbedo, uv * 1.35) * earth;
                if (_Season > 2.5)
                {
                    half snow = saturate(.94 - earth * .72 - rock * .36 + macro * .08);
                    color = lerp(color, SAMPLE_TEXTURE2D(_SnowAlbedo, sampler_GrassAlbedo, uv * .8).rgb, snow);
                    packed = lerp(packed, SAMPLE_TEXTURE2D(_SnowSurface, sampler_GrassAlbedo, uv * .8), snow);
                }
                color *= (1 + macro * .13) * _Color.rgb;
                // Packed XY are linear data, not a Unity normal-map import.
                half2 xy = (packed.rg * 2 - 1) * .8;
                half3 normalTS = half3(xy, sqrt(saturate(1 - dot(xy, xy))));
                half3 n = normalize(i.normalWS);
                half3 t = normalize(i.tangentWS.xyz);
                half3 b = normalize(cross(n, t)) * i.tangentWS.w;
                InputData input = (InputData)0;
                input.positionWS = i.positionWS;
                input.normalWS = normalize(t * normalTS.x + b * normalTS.y + n * normalTS.z);
                input.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    input.shadowCoord = ComputeScreenPos(TransformWorldToHClip(i.positionWS));
                #else
                    input.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                #endif
                input.bakedGI = SampleSH(input.normalWS);
                input.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                input.shadowMask = half4(1,1,1,1);
                input.fogCoord = i.fog;
                SurfaceData surface = (SurfaceData)0;
                surface.albedo = color;
                surface.metallic = 0;
                surface.smoothness = packed.b;
                surface.occlusion = packed.a;
                surface.normalTS = normalTS;
                surface.alpha = 1;
                half4 result = UniversalFragmentPBR(input, surface);
                result.rgb = MixFog(result.rgb, i.fog);
                return result;
            }
            ENDHLSL
        }
        Pass
        {
            Name "TerrainDepth"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex VertDepth
            #pragma fragment FragDepth
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _WorldBounds;
                float4 _Color;
                float _Season;
            CBUFFER_END
            float4 VertDepth(float4 positionOS : POSITION) : SV_POSITION
            {
                return TransformObjectToHClip(positionOS.xyz);
            }
            half4 FragDepth() : SV_Target { return 0; }
            ENDHLSL
        }
    }
    Fallback Off
}
