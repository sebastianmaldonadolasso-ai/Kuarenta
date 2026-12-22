Shader "Malandro/UIButtonSilhouetteOutline"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _OutlineColor ("Outline Color", Color) = (1,1,1,1)
        _Thickness ("Thickness", Float) = 8
        _ButtonSize ("Button Size", Vector) = (880,200,0,0)
        _SpriteUV ("Sprite UV", Vector) = (0,0,1,1)
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            Name "Default"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct appdata_t
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
            };

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            fixed4 _Color;
            fixed4 _OutlineColor;
            float _Thickness;
            float4 _ButtonSize;
            float4 _SpriteUV;
            float4 _ClipRect;

            v2f vert(appdata_t v)
            {
                v2f o;
                o.worldPosition = v.vertex;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.texcoord = v.texcoord;
                o.color = v.color * _Color;
                return o;
            }

            float SampleSpriteAlpha(float2 buttonUV)
            {
                if (buttonUV.x < 0 || buttonUV.x > 1 || buttonUV.y < 0 || buttonUV.y > 1)
                    return 0;
                float2 texUV = _SpriteUV.xy + buttonUV * _SpriteUV.zw;
                return tex2D(_MainTex, texUV).a;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float thickness = max(_Thickness, 0);
                float2 buttonSize = max(_ButtonSize.xy, float2(1, 1));
                float2 outlineSize = buttonSize + thickness * 2;
                float2 buttonLocal = i.texcoord * outlineSize - thickness;
                float2 buttonUV = buttonLocal / buttonSize;

                float source = SampleSpriteAlpha(buttonUV);
                float dilated = source;
                int radius = (int)ceil(thickness);
                radius = clamp(radius, 0, 32);
                for (int y = -32; y <= 32; y++)
                {
                    if (y < -radius || y > radius) continue;
                    for (int x = -32; x <= 32; x++)
                    {
                        if (x < -radius || x > radius) continue;
                        if (x * x + y * y > radius * radius) continue;
                        float2 offset = float2(x, y) / buttonSize;
                        dilated = max(dilated, SampleSpriteAlpha(buttonUV + offset));
                    }
                }

                // Solo el anillo: el interior del sprite queda para el botón negro.
                float ring = saturate(dilated - source);
                fixed4 col = _OutlineColor * i.color;
                col.a *= ring;

                #ifdef UNITY_UI_CLIP_RECT
                col.a *= UnityGet2DClipping(i.worldPosition.xy, _ClipRect);
                #endif

                return col;
            }
            ENDCG
        }
    }
}
