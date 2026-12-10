Shader "AgeOfConquest/TerritoryOverlay"
{
    Properties
    {
        _RegionMask ("Region indices and edges", 2D) = "black" {}
        _RegionPalette ("Region control colors", 2D) = "black" {}
        _RegionGrid ("Grid dimensions and inverse palette width", Vector) = (48,32,1,0)
        _FogEnabled ("Fog enabled", Float) = 0
        _FogMask ("Fog mask", 2D) = "black" {}
        _FogBounds ("Fog world bounds", Vector) = (0,0,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent-10" "RenderType"="Transparent" }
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
            sampler2D _RegionMask, _RegionPalette, _FogMask;
            float _FogEnabled;
            float4 _FogBounds, _RegionGrid;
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
                if (_FogEnabled > 0.5) clip(0.01 - tex2D(_FogMask, input.uv).a);
                float2 uv = clamp(input.uv, 0.0, 0.999999);
                float2 encoded = tex2D(_RegionMask, uv).rg;
                float region = floor(encoded.r * 255.0 + 0.5);
                clip(region - 0.5);
                float flags = floor(encoded.g * 255.0 + 0.5);
                float2 cell = frac(uv * _RegionGrid.xy);
                const float band = 0.175; // 350mm of each two-meter cell.
                bool edge = (fmod(flags, 2.0) >= 1.0 && cell.y < band)
                    || (fmod(floor(flags / 2.0), 2.0) >= 1.0 && cell.y > 1.0 - band)
                    || (fmod(floor(flags / 4.0), 2.0) >= 1.0 && cell.x < band)
                    || (fmod(floor(flags / 8.0), 2.0) >= 1.0 && cell.x > 1.0 - band);
                float x = (region + 0.5) * _RegionGrid.z;
                fixed4 color = tex2D(_RegionPalette, float2(x, edge ? 0.75 : 0.25));
                clip(color.a - 0.001);
                return color;
            }
            ENDCG
        }
    }
    Fallback Off
}
