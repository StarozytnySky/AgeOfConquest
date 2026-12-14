Shader "AgeOfConquest/FogOverlay"
{
    Properties
    {
        _FogMask ("Faction visibility", 2D) = "black" {}
        _FogBounds ("Fog world bounds", Vector) = (0,0,1,1)
        _EdgePreview ("Conservative edge preview", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _FogMask;
            float4 _FogBounds;
            float4 _FogMask_TexelSize;
            float _EdgePreview;
            struct Attributes { float4 vertex : POSITION; };
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings vert(Attributes input)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.uv = (mul(unity_ObjectToWorld, input.vertex).xz - _FogBounds.xy) * _FogBounds.zw;
                return output;
            }
            fixed4 frag(Varyings input) : SV_Target
            {
                fixed alpha = tex2D(_FogMask, input.uv).a;
                // Do not interpolate visibility itself: only darken the known side of an edge.
                if (_EdgePreview > 0.5 && alpha < 1)
                {
                    float2 texel = _FogMask_TexelSize.xy;
                    float2 grid = input.uv * _FogMask_TexelSize.zw - 0.5;
                    float2 weight = frac(grid);
                    float2 uv0 = (floor(grid) + 0.5) * texel;
                    fixed a = tex2D(_FogMask,uv0).a;
                    fixed b = tex2D(_FogMask,uv0 + float2(texel.x,0)).a;
                    fixed c = tex2D(_FogMask,uv0 + float2(0,texel.y)).a;
                    fixed d = tex2D(_FogMask,uv0 + texel).a;
                    alpha = max(alpha,lerp(lerp(a,b,weight.x),lerp(c,d,weight.x),weight.y));
                }
                return fixed4(0.025, 0.035, 0.04, alpha);
            }
            ENDCG
        }
    }
    Fallback Off
}
