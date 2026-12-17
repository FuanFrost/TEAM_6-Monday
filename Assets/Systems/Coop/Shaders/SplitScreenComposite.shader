// Draws the Player 2 render texture only on Player 2's side of an angled divider and
// paints the divider line. Used by a full-screen RawImage on an overlay canvas.
Shader "CookingGame/UI/SplitScreenComposite"
{
    Properties
    {
        [PerRendererData] _MainTex ("Player 2 view", 2D) = "black" {}
        _SplitDir ("Divider normal (Player 1 to Player 2, screen space)", Vector) = (1, 0, 0, 0)
        _ScreenSizePx ("Screen size in pixels", Vector) = (1920, 1080, 0, 0)
        _DividerWidth ("Divider width in pixels", Float) = 6
        _DividerColor ("Divider color", Color) = (1, 1, 1, 1)
        _DividerAlpha ("Divider alpha", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" "PreviewType" = "Plane" "CanUseSpriteAtlas" = "True" }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _SplitDir;
            float4 _ScreenSizePx;
            float _DividerWidth;
            fixed4 _DividerColor;
            float _DividerAlpha;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                // Pixel offset from the screen centre; s > 0 is Player 2's side.
                float2 p = (i.uv - 0.5) * _ScreenSizePx.xy;
                float s = dot(p, normalize(_SplitDir.xy));
                float halfWidth = _DividerWidth * 0.5;

                if (s < -halfWidth)
                    return fixed4(0, 0, 0, 0);

                fixed4 view = tex2D(_MainTex, i.uv);
                float dividerMask = (1.0 - smoothstep(halfWidth - 1.0, halfWidth + 1.0, abs(s))) * _DividerAlpha;
                fixed3 rgb = lerp(view.rgb, _DividerColor.rgb, dividerMask * _DividerColor.a);
                return fixed4(rgb, 1);
            }
            ENDCG
        }
    }
}
