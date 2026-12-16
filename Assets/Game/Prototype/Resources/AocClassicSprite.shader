Shader "AgeOfConquest/ClassicSprite"
{
    Properties
    {
        _MainTex ("Directional atlas", 2D) = "white" {}
        _Frame ("Atlas rectangle", Vector) = (0,0,1,1)
        _Tint ("Faction and selection", Color) = (1,1,1,1)
        _TeamRemap ("Prototype palette remap", Float) = 1
        _Shadow ("Ground shadow", Float) = 0
        _AtlasShadow ("Original shadow atlas", Float) = 0
        _AtlasShadowR8 ("Shadow alpha in red channel", Float) = 0
        _IndexedTeam ("Reserved palette index mask", Float) = 0
        _RememberedShade ("Settlement memory shading", Float) = 0
        _SrcBlend ("Source blend", Float) = 1
        _DstBlend ("Destination blend", Float) = 0
        _ZWrite ("Depth write", Float) = 1
        _Opacity ("Body layer opacity", Float) = 1
        _SourceAlpha ("Preserve source alpha", Float) = 0
        _SpriteDepthScale ("Tactical sprite depth band", Float) = 1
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
            sampler2D _MainTex;
            float _Shadow, _TeamRemap, _AtlasShadow, _AtlasShadowR8, _IndexedTeam, _SpriteDepthScale, _RememberedShade, _Opacity, _SourceAlpha;
            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Frame)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Tint)
            UNITY_INSTANCING_BUFFER_END(Props)
            struct Attributes { float4 vertex : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 tint : TEXCOORD1; };
            Varyings vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings output;
                output.pos = UnityObjectToClipPos(input.vertex);
                // Move only opaque body depth into the common tactical band. XY, UV,
                // world anchor and ground-shadow depth remain unchanged. The near clip
                // constant handles reversed-Z and non-reversed graphics APIs.
                if (_Shadow < .5 && _AtlasShadow < .5)
                    output.pos.z = lerp(UNITY_NEAR_CLIP_VALUE * output.pos.w, output.pos.z, _SpriteDepthScale);
                float4 frame = UNITY_ACCESS_INSTANCED_PROP(Props, _Frame);
                output.uv = _Shadow > .5 ? input.uv : frame.xy + input.uv * frame.zw;
                output.tint = UNITY_ACCESS_INSTANCED_PROP(Props, _Tint);
                return output;
            }
            float4 frag(Varyings input) : SV_Target
            {
                if (_Shadow > .5)
                {
                    float r = length(input.uv * 2 - 1);
                    float alpha = (1-smoothstep(.35,1,r))*.33 * input.tint.x;
                    // Thin yellow selection outline, independent of player-color remapping.
                    float ring = input.tint.a * smoothstep(.82,.85,r) * (1-smoothstep(.88,.91,r));
                    return float4(lerp(float3(.04,.04,.025),float3(.94,.89,.28),ring),max(alpha,ring*.9));
                }
                float4 c = tex2D(_MainTex, input.uv);
                if (_AtlasShadow > .5) return float4(0,0,0,lerp(c.a,c.r,_AtlasShadowR8));
                // Keep the existing opaque cutout for body atlases. Explicit alpha layers
                // preserve faint pixels instead of dropping everything below 45 percent.
                clip(c.a - lerp(.45,.5/255.0,saturate(_SourceAlpha)));
                float mask = _TeamRemap * smoothstep(.08,.35,min(c.r,c.b)-c.g);
                // Alpha 254 marks an explicitly exported reserved palette index, not translucency.
                float indexed = _IndexedTeam * step(253.5/255.0,c.a) * step(c.a,254.5/255.0);
                mask = max(mask,indexed);
                c.rgb = lerp(c.rgb,input.tint.rgb * (.35 + .65*max(c.r,c.b)),mask);
                // Only economic architecture encodes the extra ownership flag. Preserve the existing
                // reserved palette where available, and accent unmarked building pixels otherwise.
                float ownership = step(1.5,abs(input.tint.a));
                float stateTint = sign(input.tint.a)*max(0,abs(input.tint.a)-2*ownership);
                float luminance = dot(c.rgb,float3(.299,.587,.114));
                float3 accent = input.tint.rgb*(.25+.75*luminance);
                c.rgb = lerp(c.rgb,accent,ownership*(1-mask)*.32);
                // Remembered settlements remain dim even when ground fog can no longer cut their cards.
                c.rgb = lerp(c.rgb,float3(.025,.035,.04),_RememberedShade * saturate(stateTint) * (145.0/255.0));
                // Architecture uses a negative tint alpha for a selected body, never its ground shadow.
                c.rgb = lerp(c.rgb,float3(1,1,1),saturate(-stateTint)*.22);
                return float4(c.rgb,_Opacity * lerp(1,c.a,_SourceAlpha));
            }
            ENDCG
        }
    }
    Fallback Off
}
