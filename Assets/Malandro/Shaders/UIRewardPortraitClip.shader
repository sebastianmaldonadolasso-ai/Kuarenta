Shader "Malandro/UIRewardPortraitClip"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _MaskTex ("Mask Texture", 2D) = "white" {}
        _ClipRectLocal ("Clip Rect Local", Vector) = (-100000,-100000,100000,100000)
        _ClipRect ("Clip Rect", Vector) = (-32767,-32767,32767,32767)
        _ClipEnabled ("Clip Enabled", Float) = 1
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
                float4 localPosition : TEXCOORD1;
                float3 maskLocal : TEXCOORD2;
            };

            sampler2D _MainTex;
            sampler2D _MaskTex;
            fixed4 _Color;
            float4 _ClipRect;
            float4 _ClipRectLocal;
            float4x4 _ClipWorldToLocal;
            float _ClipEnabled;

            v2f vert(appdata_t v)
            {
                v2f o;
                o.localPosition = v.vertex;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.texcoord = v.texcoord;
                o.color = v.color * _Color;
                float3 world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.maskLocal = mul(_ClipWorldToLocal, float4(world, 1)).xyz;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 col = tex2D(_MainTex, i.texcoord) * i.color;

                if (_ClipEnabled > 0.5)
                {
                    float2 size = _ClipRectLocal.zw - _ClipRectLocal.xy;
                    float2 uv = (i.maskLocal.xy - _ClipRectLocal.xy) / max(size, float2(0.0001, 0.0001));
                    float inside =
                        step(0.0, uv.x) * step(uv.x, 1.0) *
                        step(0.0, uv.y) * step(uv.y, 1.0);
                    col.a *= inside * tex2D(_MaskTex, uv).a;
                }
                clip(col.a - 0.001);

                #ifdef UNITY_UI_CLIP_RECT
                col.a *= UnityGet2DClipping(i.localPosition.xy, _ClipRect);
                #endif

                return col;
            }
            ENDCG
        }
    }
}
