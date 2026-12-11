Shader "AgeOfConquest/ClassicFoliage"
{
    Properties
    {
        _MainTex ("Foliage atlas", 2D) = "white" {}
        _Kind ("Plant kind", Float) = 0
        _LocalFoliage ("Original native pixel atlas", Float) = 0
        _Color ("Season tint", Color) = (1,1,1,1)
        _EnvironmentLight ("Environment light", Float) = 1
        _EnvironmentPhase ("Simulation seconds", Float) = 0
        _EffectStrength ("Wind", Float) = 0
        _Shadow ("Shadow mode", Float) = 0
        _ZWrite ("Depth write", Float) = 1
        _SpriteDepthScale ("Tactical sprite depth band", Float) = 1
        _FogMask ("Exploration mask", 2D) = "black" {}
        _FogBounds ("Fog world bounds", Vector) = (0,0,1,1)
        _FogEnabled ("Anchor fog shading", Float) = 0
        _SrcBlend ("Source blend", Float) = 1
        _DstBlend ("Destination blend", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off
            ZWrite [_ZWrite]
            Blend [_SrcBlend] [_DstBlend]
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            sampler2D _MainTex, _FogMask;
            float _Kind, _LocalFoliage, _EnvironmentLight, _EnvironmentPhase, _EffectStrength, _Shadow, _SpriteDepthScale, _FogEnabled;
            float4 _FogBounds;
            float4 _Color;
            struct Attributes { float4 vertex : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float fog : TEXCOORD1; };
            Varyings vert(Attributes v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Varyings o;
                o.fog = 0;
                float3 origin = mul(unity_ObjectToWorld,float4(0,0,0,1)).xyz;
                float sx = length(mul((float3x3)unity_ObjectToWorld,float3(1,0,0)));
                float sy = length(mul((float3x3)unity_ObjectToWorld,float3(0,1,0)));
                if (_Shadow > .5)
                {
                    // Original tiles contain more transparent padding; keep the approximate ground shadow bounded.
                    float shrink = _LocalFoliage > .5 ? .45 : 1;
                    float3 world = origin+float3(v.vertex.x*sx*.78*shrink,.035,(v.uv.y-.5)*sy*.55*shrink);
                    o.pos = mul(UNITY_MATRIX_VP,float4(world,1));
                    o.uv = v.uv;
                }
                else
                {
                    float3 view = mul(UNITY_MATRIX_V,float4(origin,1)).xyz;
                    float bend = _LocalFoliage > .5 ? 0 : sin(_EnvironmentPhase*1.7+origin.x*.37+origin.z*.23)*.025*_EffectStrength;
                    float anchorY = v.vertex.y - (_LocalFoliage > .5 ? .125 : 0);
                    view.xy += float2((v.vertex.x+bend*saturate(v.vertex.y))*sx,anchorY*sy);
                    o.pos = mul(UNITY_MATRIX_P,float4(view,1));
                    // Same monotonic depth band as the unit and settlement body shader.
                    o.pos.z = lerp(UNITY_NEAR_CLIP_VALUE * o.pos.w, o.pos.z, _SpriteDepthScale);
                    if (_FogEnabled > .5)
                    {
                        float2 fogUv = (origin.xz - _FogBounds.xy) * _FogBounds.zw;
                        o.fog = tex2Dlod(_FogMask,float4(saturate(fogUv),0,0)).a;
                    }
                    float variant = floor(frac(sin(dot(origin.xz,float2(12.9898,78.233)))*43758.5453)*3);
                    o.uv = _LocalFoliage > .5
                        ? (float2(variant,3-_Kind)+(.5+v.uv*511)/512)/4
                        : (float2(variant,7-_Kind)+(.5+v.uv*255)/256)/float2(4,8);
                }
                return o;
            }
            float4 frag(Varyings i) : SV_Target
            {
                if (_Shadow > .5)
                    return float4(.025,.027,.014,(1-smoothstep(.15,1,length(i.uv*2-1)))*.29);
                float4 c = tex2D(_MainTex,i.uv);
                clip(c.a-.45);
                return float4(lerp(c.rgb*_Color.rgb*_EnvironmentLight,float3(.025,.035,.04),i.fog),1);
            }
            ENDCG
        }
    }
    Fallback Off
}
