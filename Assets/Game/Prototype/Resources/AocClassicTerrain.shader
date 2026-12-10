Shader "AgeOfConquest/ClassicTerrain"
{
    Properties
    {
        _Grass ("Grass", 2D) = "white" {}
        _Meadow ("Meadow", 2D) = "white" {}
        _DryGrass ("Dry grass", 2D) = "white" {}
        _Earth ("Earth", 2D) = "white" {}
        _Rock ("Rock", 2D) = "white" {}
        _Sand ("Sand", 2D) = "white" {}
        _Road ("Road", 2D) = "white" {}
        _Snow ("Snow", 2D) = "white" {}
        _BlendMask ("World mask", 2D) = "black" {}
        _WorldBounds ("World bounds", Vector) = (0,0,1,1)
        _Season ("Season", Float) = 1
        _EnvironmentLight ("Environment light", Float) = 1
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
            TEXTURE2D(_Grass); SAMPLER(sampler_Grass);
            TEXTURE2D(_Meadow); TEXTURE2D(_DryGrass); TEXTURE2D(_Earth);
            TEXTURE2D(_Rock); TEXTURE2D(_Sand); TEXTURE2D(_Road); TEXTURE2D(_Snow);
            TEXTURE2D(_BlendMask); SAMPLER(sampler_BlendMask);
            CBUFFER_START(UnityPerMaterial)
                float4 _WorldBounds;
                float _Season, _EnvironmentLight;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.world = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.world.xz;
                float2 uv = p * .25;
                half4 m = SAMPLE_TEXTURE2D(_BlendMask,sampler_BlendMask,(p-_WorldBounds.xy)*_WorldBounds.zw);
                float variation = sin(p.x*.17+sin(p.y*.09))*sin(p.y*.13-p.x*.06);
                float edge = sin(p.x*2.7+sin(p.y*1.9))*.045;
                half3 grass = lerp(SAMPLE_TEXTURE2D(_Grass,sampler_Grass,uv).rgb,
                    SAMPLE_TEXTURE2D(_Meadow,sampler_Grass,uv*.87).rgb,smoothstep(-.4,.65,variation));
                grass = lerp(grass,SAMPLE_TEXTURE2D(_DryGrass,sampler_Grass,uv*1.18).rgb,
                    smoothstep(.18,.85,-variation)*.72);
                half3 color = lerp(grass,SAMPLE_TEXTURE2D(_Earth,sampler_Grass,uv*1.1).rgb,
                    smoothstep(.45,.88,variation)*.38);
                color = lerp(color,SAMPLE_TEXTURE2D(_Rock,sampler_Grass,uv*.8).rgb,saturate(m.r));
                color = lerp(color,SAMPLE_TEXTURE2D(_Sand,sampler_Grass,uv*1.2).rgb,saturate((1-m.a)*1.6));
                half road = smoothstep(.20,.82,m.g+edge);
                color = lerp(color,SAMPLE_TEXTURE2D(_Road,sampler_Grass,uv*1.2).rgb*lerp(.86,1.04,m.b),road);
                if (_Season < .5) color *= half3(.94,1.05,.94);
                else if (_Season > 1.5 && _Season < 2.5) color *= half3(1.13,.91,.74);
                else if (_Season > 2.5)
                    color = lerp(color,SAMPLE_TEXTURE2D(_Snow,sampler_Grass,uv*.8).rgb,saturate(.91-road*.66-m.r*.28));
                // Baked-style diffuse contrast rather than specular PBR lighting.
                half shade = .76+.24*saturate(dot(normalize(i.normal),normalize(half3(.45,.85,.25))));
                return half4(color*shade*_EnvironmentLight,1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ClassicDepth"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex VertDepth
            #pragma fragment FragDepth
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _WorldBounds;
                float _Season, _EnvironmentLight;
            CBUFFER_END
            float4 VertDepth(float4 positionOS : POSITION) : SV_POSITION { return TransformObjectToHClip(positionOS.xyz); }
            half4 FragDepth() : SV_Target { return 0; }
            ENDHLSL
        }
    }
    Fallback Off
}
