Shader "Malandro/UIPoisonPortraitFilter"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _ArtTex ("Portrait Art", 2D) = "black" {}
        _ArtRectLocal ("Art Rect Local", Vector) = (-100000,-100000,100000,100000)
        _ArtUV ("Art UV", Vector) = (0,0,1,1)
        _ArtTint ("Art Tint", Color) = (1,1,1,1)
        _BlendMode ("Blend Mode", Float) = 0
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
                float3 artLocal : TEXCOORD2;
            };

            sampler2D _MainTex;
            sampler2D _ArtTex;
            fixed4 _Color;
            float4 _ClipRect;
            float4 _ArtRectLocal;
            float4 _ArtUV;
            float4 _ArtTint;
            float4x4 _VertexToArtLocal;
            float _BlendMode;
            float _ClipEnabled;

            fixed3 OverlayChannel(fixed3 baseCol, fixed3 tint)
            {
                fixed3 low = 2 * baseCol * tint;
                fixed3 high = 1 - 2 * (1 - baseCol) * (1 - tint);
                return lerp(low, high, step(0.5, baseCol));
            }

            v2f vert(appdata_t v)
            {
                v2f o;
                o.localPosition = v.vertex;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.texcoord = v.texcoord;
                o.color = v.color * _Color;
                // En Overlay, el vértice llega en espacio local del Canvas y unity_ObjectToWorld es identidad.
                o.artLocal = mul(_VertexToArtLocal, float4(v.vertex.xyz, 1)).xyz;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 col = tex2D(_MainTex, i.texcoord) * i.color;

                if (_ClipEnabled > 0.5)
                {
                    float2 size = _ArtRectLocal.zw - _ArtRectLocal.xy;
                    float2 uv = (i.artLocal.xy - _ArtRectLocal.xy) / max(size, float2(0.0001, 0.0001));
                    float inside =
                        step(0.0, uv.x) * step(uv.x, 1.0) *
                        step(0.0, uv.y) * step(uv.y, 1.0);
                    float2 artUv = _ArtUV.xy + uv * _ArtUV.zw;
                    fixed4 art = tex2D(_ArtTex, artUv) * _ArtTint;
                    float artA = inside * art.a;
                    if (_BlendMode < 0.5)
                    {
                        col.a *= artA;
                    }
                    else
                    {
                        fixed3 blended = _BlendMode < 1.5
                            ? art.rgb * col.rgb
                            : OverlayChannel(art.rgb, col.rgb);
                        col.rgb = lerp(art.rgb, blended, col.a);
                        col.a = artA;
                    }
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
