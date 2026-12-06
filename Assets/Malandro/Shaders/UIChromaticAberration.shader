Shader "Malandro/UIChromaticAberration"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Intensity ("Aberration", Range(0,1)) = 0
        _SplitAmount ("RGB Split", Range(0,0.05)) = 0.012
        _WobbleAmp ("Wobble Amp", Range(0,0.02)) = 0.004
        _WobbleSpeed ("Wobble Speed", Range(0,40)) = 12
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
        // Sin flash blanco: fringe aditivo suave, nunca cubre opaco.
        Blend SrcAlpha One
        ColorMask [_ColorMask]

        GrabPass { "_MalandroCAGrab" }

        Pass
        {
            Name "Default"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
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
                float4 grabPos : TEXCOORD2;
            };

            sampler2D _MainTex;
            sampler2D _MalandroCAGrab;
            float4 _MalandroCAGrab_TexelSize;
            fixed4 _Color;
            float _Intensity;
            float _SplitAmount;
            float _WobbleAmp;
            float _WobbleSpeed;
            float4 _ClipRect;

            v2f vert(appdata_t v)
            {
                v2f o;
                o.worldPosition = v.vertex;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.texcoord = v.texcoord;
                o.color = v.color * _Color;
                o.grabPos = ComputeGrabScreenPos(o.vertex);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float intensity = saturate(_Intensity);
                if (intensity <= 0.001)
                    return fixed4(0, 0, 0, 0);

                float2 uv = i.grabPos.xy / max(i.grabPos.w, 0.0001);
                float wobble = sin(_Time.y * _WobbleSpeed) * _WobbleAmp * intensity;
                float wobbleY = cos(_Time.y * _WobbleSpeed * 0.73) * _WobbleAmp * 0.65 * intensity;
                float2 off = float2(_SplitAmount * intensity + wobble, wobbleY);

                fixed4 cR = tex2D(_MalandroCAGrab, uv + off);
                fixed4 cG = tex2D(_MalandroCAGrab, uv);
                fixed4 cB = tex2D(_MalandroCAGrab, uv - off);

                // Franja CRT: canales separados; alpha bajo — sin destello blanco.
                fixed4 col;
                col.r = cR.r;
                col.g = cG.g;
                col.b = cB.b;
                float fringe = saturate(abs(cR.r - cB.b) * 2.5 + abs(cR.r - cG.g));
                col.a = saturate(intensity * (0.22 + fringe * 0.55)) * i.color.a;

                #ifdef UNITY_UI_CLIP_RECT
                col.a *= UnityGet2DClipping(i.worldPosition.xy, _ClipRect);
                #endif

                // Nunca forzar blanco opaco aunque Grab falle (negro).
                col.rgb *= col.a;
                return col;
            }
            ENDCG
        }
    }
}
