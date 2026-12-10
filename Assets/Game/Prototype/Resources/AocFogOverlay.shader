Shader "AgeOfConquest/FogOverlay"
{
    Properties
    {
        _FogMask ("Faction visibility", 2D) = "black" {}
        _FogBounds ("Fog world bounds", Vector) = (0,0,1,1)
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
                return fixed4(0.025, 0.035, 0.04, alpha);
            }
            ENDCG
        }
    }
    Fallback Off
}
