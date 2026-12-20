Shader "AgeOfConquest/LocalClassicTerrain"
{
    Properties
    {
        _Layer0 ("CK layer 0", 2D) = "white" {}
        _Layer1 ("CK layer 1", 2D) = "white" {}
        _Layer2 ("CK layer 2", 2D) = "white" {}
        _Layer3 ("CK layer 3", 2D) = "white" {}
        _Layer4 ("CK layer 4", 2D) = "white" {}
        _Layer5 ("CK layer 5", 2D) = "white" {}
        _Layer6 ("CK layer 6", 2D) = "white" {}
        _Layer7 ("CK layer 7", 2D) = "white" {}
        _Layer8 ("CK layer 8", 2D) = "white" {}
        _Layer9 ("CK layer 9", 2D) = "white" {}
        _Layer10 ("CK waves", 2D) = "white" {}
        _Layer11 ("CK shore rocks", 2D) = "white" {}
        _Layer12 ("CK layer 12", 2D) = "white" {}
        _Layer13 ("CK layer 13", 2D) = "white" {}
        _Layer14 ("CK layer 14", 2D) = "white" {}
        _Layer15 ("CK layer 15", 2D) = "white" {}
        _TownRoads ("Scenario roads", 2D) = "black" {}
        _TownRoadUV ("Scenario road scale", Vector) = (0,0,0,0)
        _Corners ("Corner IDs", 2D) = "black" {}
        _Transitions ("Original transition masks", 2D) = "black" {}
        _TexelDensity ("Source texels per world unit", Vector) = (32,23,0,0)
        _Grid ("Grid origin and inverse step", Vector) = (0,0,1,0)
        _GridSize ("Grid size and inverse", Vector) = (1,1,1,1)
        _OverviewLand ("Generated overview land", Float) = 0
        _EnvironmentLight ("Environment light", Float) = 1
        _NativeLightPreview ("Experimental authored light", Float) = 0
        _NativeShorePreview ("Experimental authored shallow waves", Float) = 0
        _NativeLightMap ("Raw authored light diagnostic", Float) = 0
        _NativeSeamPreview ("Experimental continuous terrain edges", Float) = 0
        _WaterMode ("Water mode", Float) = 0
        _WaterTransitionsEnabled ("Water transition lattice", Float) = 0
        _WavePhase ("Shore animation phase", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Layer0);
            TEXTURE2D(_Layer3);
            TEXTURE2D(_Layer4);
            TEXTURE2D(_Layer5);
            TEXTURE2D(_Layer6);
            TEXTURE2D(_Layer7);
            TEXTURE2D(_Layer8);
            TEXTURE2D(_Layer9);
            TEXTURE2D(_Layer10);
            TEXTURE2D(_Layer11);
            TEXTURE2D(_Layer12);
            TEXTURE2D(_Layer13);
            TEXTURE2D(_Layer14);
            TEXTURE2D(_Layer1);
            TEXTURE2D(_Layer2);
            TEXTURE2D(_Layer15);
            SAMPLER(sampler_Layer0);
            TEXTURE2D(_TownRoads); SAMPLER(sampler_TownRoads);
            TEXTURE2D(_Corners); SAMPLER(sampler_Corners);
            TEXTURE2D(_Transitions); SAMPLER(sampler_Transitions);
            CBUFFER_START(UnityPerMaterial)
                float _OverviewLand;
                float4 _Grid, _GridSize, _TexelDensity, _TownRoadUV;
                float _EnvironmentLight, _WaterMode, _WaterTransitionsEnabled, _WavePhase;
                float _NativeLightPreview, _NativeShorePreview, _NativeLightMap, _NativeSeamPreview;
                float4 _Layer1_TexelSize; float4 _Layer2_TexelSize; float4 _Layer15_TexelSize; float4 _Layer0_TexelSize; float4 _Layer3_TexelSize; float4 _Layer4_TexelSize; float4 _Layer5_TexelSize; float4 _Layer6_TexelSize; float4 _Layer7_TexelSize; float4 _Layer8_TexelSize; float4 _Layer9_TexelSize; float4 _Layer10_TexelSize; float4 _Layer11_TexelSize; float4 _Layer12_TexelSize; float4 _Layer13_TexelSize; float4 _Layer14_TexelSize;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 world : TEXCOORD0; float light : TEXCOORD1; };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                float3 world = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(world);
                o.world = world.xz;
                o.light = v.color.r * 255.0;
                return o;
            }

            // Provisional texel density: 64x46 source texels per 2m comparison cell.
            // Retain original texture dimensions, global phase and repeating UVs.
            half3 ReadLayer(int layer, float2 p, float2 dx, float2 dy)
            {
                p *= _TexelDensity.xy; dx *= _TexelDensity.xy; dy *= _TexelDensity.xy;
                if (layer == 3) return SAMPLE_TEXTURE2D_GRAD(_Layer3, sampler_Layer0, p * _Layer3_TexelSize.xy, dx * _Layer3_TexelSize.xy, dy * _Layer3_TexelSize.xy).rgb;
                if (layer == 4) return SAMPLE_TEXTURE2D_GRAD(_Layer4, sampler_Layer0, p * _Layer4_TexelSize.xy, dx * _Layer4_TexelSize.xy, dy * _Layer4_TexelSize.xy).rgb;
                if (layer == 5) return SAMPLE_TEXTURE2D_GRAD(_Layer5, sampler_Layer0, p * _Layer5_TexelSize.xy, dx * _Layer5_TexelSize.xy, dy * _Layer5_TexelSize.xy).rgb;
                if (layer == 6) return SAMPLE_TEXTURE2D_GRAD(_Layer6, sampler_Layer0, p * _Layer6_TexelSize.xy, dx * _Layer6_TexelSize.xy, dy * _Layer6_TexelSize.xy).rgb;
                if (layer == 7) return SAMPLE_TEXTURE2D_GRAD(_Layer7, sampler_Layer0, p * _Layer7_TexelSize.xy, dx * _Layer7_TexelSize.xy, dy * _Layer7_TexelSize.xy).rgb;
                if (layer == 8) return SAMPLE_TEXTURE2D_GRAD(_Layer8, sampler_Layer0, p * _Layer8_TexelSize.xy, dx * _Layer8_TexelSize.xy, dy * _Layer8_TexelSize.xy).rgb;
                if (layer == 9) return SAMPLE_TEXTURE2D_GRAD(_Layer9, sampler_Layer0, p * _Layer9_TexelSize.xy, dx * _Layer9_TexelSize.xy, dy * _Layer9_TexelSize.xy).rgb;
                if (layer == 10) return SAMPLE_TEXTURE2D_GRAD(_Layer10, sampler_Layer0, p * _Layer10_TexelSize.xy + float2(_WavePhase,0), dx * _Layer10_TexelSize.xy, dy * _Layer10_TexelSize.xy).rgb;
                if (layer == 11) return SAMPLE_TEXTURE2D_GRAD(_Layer11, sampler_Layer0, p * _Layer11_TexelSize.xy, dx * _Layer11_TexelSize.xy, dy * _Layer11_TexelSize.xy).rgb;
                if (layer == 12) return SAMPLE_TEXTURE2D_GRAD(_Layer12, sampler_Layer0, p * _Layer12_TexelSize.xy, dx * _Layer12_TexelSize.xy, dy * _Layer12_TexelSize.xy).rgb;
                if (layer == 13) return SAMPLE_TEXTURE2D_GRAD(_Layer13, sampler_Layer0, p * _Layer13_TexelSize.xy, dx * _Layer13_TexelSize.xy, dy * _Layer13_TexelSize.xy).rgb;
                if (layer == 14) return SAMPLE_TEXTURE2D_GRAD(_Layer14, sampler_Layer0, p * _Layer14_TexelSize.xy, dx * _Layer14_TexelSize.xy, dy * _Layer14_TexelSize.xy).rgb;
                if (layer == 1) return SAMPLE_TEXTURE2D_GRAD(_Layer1, sampler_Layer0, p * _Layer1_TexelSize.xy, dx * _Layer1_TexelSize.xy, dy * _Layer1_TexelSize.xy).rgb;
                if (layer == 2) return SAMPLE_TEXTURE2D_GRAD(_Layer2, sampler_Layer0, p * _Layer2_TexelSize.xy, dx * _Layer2_TexelSize.xy, dy * _Layer2_TexelSize.xy).rgb;
                if (layer == 15) return SAMPLE_TEXTURE2D_GRAD(_Layer15, sampler_Layer0, p * _Layer15_TexelSize.xy, dx * _Layer15_TexelSize.xy, dy * _Layer15_TexelSize.xy).rgb;
                return SAMPLE_TEXTURE2D_GRAD(_Layer0, sampler_Layer0, p * _Layer0_TexelSize.xy, dx * _Layer0_TexelSize.xy, dy * _Layer0_TexelSize.xy).rgb;
            }

            // Sort only four corner IDs, then composite each distinct present layer
            // in the original z order. No per-fragment loop over all 16 layers.
            void SortPair(inout int a, inout int b)
            {
                int low = min(a,b); b = max(a,b); a = low;
            }

            half Coverage(int4 corners, int layer, int family, float2 local)
            {
                int bits = (corners.x == layer ? 8 : 0) + (corners.y == layer ? 4 : 0) +
                           (corners.z == layer ? 2 : 0) + (corners.w == layer ? 1 : 0);
                if (bits == 0) return 0;
                if (bits == 15) return 1;
                // Atlas rows A-D are top-down in the PNG. Unity texture Y is bottom-up.
                float2 pixel = float2(bits*64, (3-family)*46) + .5 + saturate(local)*float2(63,45);
                half source = SAMPLE_TEXTURE2D_LOD(_Transitions, sampler_Transitions, pixel/float2(1024,184), 0).r;
                if (_NativeSeamPreview < .5) return source;
                // At a shared edge only the two shared corner IDs contribute. Fade into
                // original masks over the outer eighth of a patch; not a native equation.
                float2 p = saturate(local);
                float bottom = lerp(corners.w == layer ? 1.0 : 0.0, corners.z == layer ? 1.0 : 0.0, p.x);
                float top = lerp(corners.x == layer ? 1.0 : 0.0, corners.y == layer ? 1.0 : 0.0, p.x);
                float edge = min(min(p.x,1-p.x),min(p.y,1-p.y));
                return lerp(lerp(bottom,top,p.y), source, smoothstep(0,.125,edge));
            }

            // Weight only distinct present layers; normalized coverage avoids bleeding
            // from an unrelated lower-priority corner at a shared edge.
            void AddWeighted(int4 c, int layer, int family, float2 local, float2 world,
                             float2 dx, float2 dy, inout float3 sum, inout float weight)
            {
                float coverage = Coverage(c,layer,family,local);
                if (coverage > 0)
                {
                    sum += ReadLayer(layer,world,dx,dy) * coverage;
                    weight += coverage;
                }
            }

            // Convert an absolute corner mask into the fraction of its parent coverage.
            // Prevent the parent lerp from attenuating the same coverage a second time.
            half ConditionalCoverage(half part, half parent)
            {
                return parent > .0001 ? saturate(part / parent) : 0;
            }

            // A presentation-only approximation: use the original masks, sand, waves and water layers.
            // Water geometry stays on existing wet cells; no transparency or simulation changes.
            half3 ReadWater(int4 c, int family, float2 local, float2 world, float2 dx, float2 dy)
            {
                if (all(c == 12)) return ReadLayer(12,world,dx,dy);
                if (all(c == 13)) return ReadLayer(13,world,dx,dy);
                if (all(c == 9)) return ReadLayer(9,world,dx,dy);
                if (all(c == 11)) return ReadLayer(11,world,dx,dy);
                int4 wet = int4(c.x >= 12 ? 12 : 9, c.y >= 12 ? 12 : 9,
                                c.z >= 12 ? 12 : 9, c.w >= 12 ? 12 : 9);
                half waterCoverage = Coverage(wet,12,family,local);
                half deepCoverage = ConditionalCoverage(Coverage(c,13,family,local),waterCoverage);
                half3 water = lerp(ReadLayer(12,world,dx,dy),ReadLayer(13,world,dx,dy),deepCoverage);
                half3 shore = ReadLayer(9,world,dx,dy);
                if (any(c == 11))
                    shore = lerp(shore,ReadLayer(11,world,dx,dy),ConditionalCoverage(Coverage(c,11,family,local),1-waterCoverage));
                half3 color = lerp(shore,water,waterCoverage);
                // Layer 10 is the native shallow-water transition texture. Native blend/phase is unknown.
                half waveBand = 4 * waterCoverage * (1-waterCoverage) * (1-deepCoverage);
                if (any(c == 12) && waveBand > .001)
                    color = lerp(color,ReadLayer(10,world,dx,dy),waveBand * .35);
                return color;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 dx = ddx(i.world), dy = ddy(i.world);
                // Raw grid visualization, not an engine lighting equation. 21 is the observed maximum.
                if (_NativeLightMap > .5)
                {
                    half rawLight = saturate(i.light / 21.0);
                    return half4(rawLight,rawLight,rawLight,1);
                }
                if (_WaterMode > .5 && _WaterTransitionsEnabled < .5)
                    return half4(ReadLayer(_WaterMode > 1.5 ? 13 : 12, i.world, dx, dy) * _EnvironmentLight, 1);
                // Clamp the index explicitly instead of subtracting an epsilon that can round
                // back to the full extent on a large lattice. Retain the last patch's outer edge.
                float2 grid = clamp((i.world-_Grid.xy)*_Grid.z, 0, _GridSize.xy);
                float2 cell = min(floor(grid), _GridSize.xy-1);
                float2 local = saturate(grid-cell);
                float2 uv = (cell+.5)*_GridSize.zw;
                int4 c = (int4)round(SAMPLE_TEXTURE2D_LOD(_Corners,sampler_Corners,uv,0)*255);
                int family = c.x / 16; c.x = c.x - family * 16;
                if (_WaterMode > .5)
                    return half4(ReadWater(c,family,local,i.world,dx,dy) * _EnvironmentLight,1);
                int a = c.x, b = c.y, d = c.z, e = c.w;
                SortPair(a,b); SortPair(d,e); SortPair(a,d); SortPair(b,e); SortPair(b,d);
                half3 color = ReadLayer(a, i.world, dx, dy);
                if (_NativeSeamPreview > .5 && a != e)
                {
                    float3 weighted = 0; float weight = 0;
                    AddWeighted(c,a,family,local,i.world,dx,dy,weighted,weight);
                    if (b != a) AddWeighted(c,b,family,local,i.world,dx,dy,weighted,weight);
                    if (d != b) AddWeighted(c,d,family,local,i.world,dx,dy,weighted,weight);
                    if (e != d) AddWeighted(c,e,family,local,i.world,dx,dy,weighted,weight);
                    if (weight > .0001) color = weighted / weight;
                }
                else
                {
                    if (b != a) color = lerp(color, ReadLayer(b,i.world,dx,dy), Coverage(c,b,family,local));
                    if (d != b) color = lerp(color, ReadLayer(d,i.world,dx,dy), Coverage(c,d,family,local));
                    if (e != d) color = lerp(color, ReadLayer(e,i.world,dx,dy), Coverage(c,e,family,local));
                }
                // Native TERRAIN XML links shallow water (12) to animated transition (10).
                // This band is a candidate compositing equation, not the original engine's blend.
                if (_NativeShorePreview > .5 && any(c == 12) && (any(c < 12) || any(c == 14)) && !any(c == 15))
                {
                    int4 wet = int4(c.x >= 12 && c.x <= 13 ? 12 : 9,
                                    c.y >= 12 && c.y <= 13 ? 12 : 9,
                                    c.z >= 12 && c.z <= 13 ? 12 : 9,
                                    c.w >= 12 && c.w <= 13 ? 12 : 9);
                    half shoreCoverage = Coverage(wet,12,family,local);
                    half deepCoverage = Coverage(c,13,family,local);
                    half band = 4 * shoreCoverage * (1-shoreCoverage) * (1-deepCoverage);
                    if (band > .001)
                        color = lerp(color, ReadLayer(10,i.world,dx,dy), band * .35);
                }
                // Reuse the local grass texture at a lower frequency to retain visible
                // variation at overview scale. Leave snow, beaches and water unchanged.
                if (_OverviewLand > .5 && e < 9 && color.g > color.b * 1.15)
                {
                    half3 detail = ReadLayer(a, i.world * .32, dx * .32, dy * .32);
                    half patchWeight = smoothstep(.015, .12, detail.r - detail.g + .05);
                    color = lerp(color, detail, .38);
                    color *= lerp(half3(.94,1.05,.95),half3(1.16,1.02,.92),patchWeight);
                }
                if (_TownRoadUV.x > 0)
                {
                    half2 paving = SAMPLE_TEXTURE2D_LOD(_TownRoads,sampler_TownRoads,i.world * _TownRoadUV.xy + .5,0).rg;
                    if (paving.r > 0) color = lerp(color, ReadLayer(7,i.world,dx,dy), paving.r);
                    if (paving.g > 0) color = lerp(color, ReadLayer(14,i.world,dx,dy), paving.g);
                }
                // Diagnostic normalization only; the native lighting equation is not yet established.
                half light = lerp(1.0, min(i.light,21.0) / 16.0, _NativeLightPreview);
                return half4(color * _EnvironmentLight * light,1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "LocalClassicDepth"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex VertDepth
            #pragma fragment FragDepth
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _OverviewLand;
                float4 _Grid, _GridSize, _TexelDensity, _TownRoadUV;
                float _EnvironmentLight, _WaterMode, _WaterTransitionsEnabled, _WavePhase;
                float _NativeLightPreview, _NativeShorePreview, _NativeLightMap, _NativeSeamPreview;
                float4 _Layer1_TexelSize; float4 _Layer2_TexelSize; float4 _Layer15_TexelSize; float4 _Layer0_TexelSize; float4 _Layer3_TexelSize; float4 _Layer4_TexelSize; float4 _Layer5_TexelSize; float4 _Layer6_TexelSize; float4 _Layer7_TexelSize; float4 _Layer8_TexelSize; float4 _Layer9_TexelSize; float4 _Layer10_TexelSize; float4 _Layer11_TexelSize; float4 _Layer12_TexelSize; float4 _Layer13_TexelSize; float4 _Layer14_TexelSize;
            CBUFFER_END
            float4 VertDepth(float4 positionOS : POSITION) : SV_POSITION { return TransformObjectToHClip(positionOS.xyz); }
            half4 FragDepth() : SV_Target { return 0; }
            ENDHLSL
        }
    }
    Fallback Off
}
