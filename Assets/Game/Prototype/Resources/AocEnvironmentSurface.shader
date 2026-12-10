Shader "AgeOfConquest/EnvironmentSurface"
{
    Properties
    {
        _PlantArt ("Built-in foliage detail", Float) = 0
        _PlantTexture ("Foliage detail", 2D) = "white" {}
        _Color ("Season color", Color) = (1,1,1,1)
        _Mode ("0 foliage, 1 water, 2 static", Float) = 0
        _EnvironmentPhase ("Simulation seconds", Float) = 0
        _EffectStrength ("Animation strength", Float) = 0
        _EnvironmentLight ("Environment light", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            float4 _Color;
            sampler2D _PlantTexture;
            float _PlantArt;
            float _Mode, _EnvironmentPhase, _EffectStrength, _EnvironmentLight;
            struct Attributes { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; float4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 position : SV_POSITION; float3 world : TEXCOORD0; float shade : TEXCOORD1; float2 uv : TEXCOORD2; float tint : TEXCOORD3; };
            Varyings vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings output;
                float3 world = mul(unity_ObjectToWorld, input.vertex).xyz;
                if (_EffectStrength > 0 && _Mode < .5)
                {
                    // Anchor the normalized plant base; small bounded world-space bend keeps chunk bounds valid.
                    float weight = saturate(input.vertex.y);
                    world.x += sin(_EnvironmentPhase * 2.1 + world.z * .43) * weight * .18 * _EffectStrength;
                    world.z += cos(_EnvironmentPhase * 1.7 + world.x * .31) * weight * .10 * _EffectStrength;
                }
                output.position = mul(UNITY_MATRIX_VP, float4(world,1));
                output.world = world;
                float3 normal = UnityObjectToWorldNormal(input.normal);
                output.shade = .68 + .32 * saturate(dot(normal, normalize(float3(.45,.8,.25))));
                output.uv = input.uv;
                output.tint = input.color.r;
                return output;
            }
            fixed4 frag(Varyings input) : SV_Target
            {
                float ripple = 0;
                if (_EffectStrength > 0 && _Mode > .5 && _Mode < 1.5)
                    ripple = sin(input.world.x * 2.1 + input.world.z * 1.3 + _EnvironmentPhase * 2.4) *
                        cos(input.world.z * 1.9 - _EnvironmentPhase * 1.6) * .075 * _EffectStrength;
                float detail = 1;
                if (_PlantArt > .5)
                    detail = lerp(.68, 1.24, tex2D(_PlantTexture, input.uv).r) * lerp(.85, 1.1, input.tint);
                return fixed4(saturate(_Color.rgb * (input.shade + ripple) * _EnvironmentLight * detail), 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
