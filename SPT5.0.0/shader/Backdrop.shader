Shader "PinnedSecureContainer/Backdrop"
{
    Properties
    {
        [PerRendererData] _MainTex ("Feather", 2D) = "white" {}
        _Radius ("Blur radius", Float) = 8
        _TintOpacity ("Tint opacity", Float) = 0.6
        _StencilComp ("Stencil comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil operation", Float) = 0
        _StencilWriteMask ("Stencil write mask", Float) = 255
        _StencilReadMask ("Stencil read mask", Float) = 255
        _ColorMask ("Color mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Alpha clipping", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        ColorMask [_ColorMask]

        // Capture at this draw, after the inventory and before the actual pouch and button.
        GrabPass { "_PSCInventoryGrab" }
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            sampler2D _MainTex;
            sampler2D _PSCInventoryGrab;
            float4 _PSCInventoryGrab_TexelSize;
            float4 _ClipRect;
            float _Radius;
            half _TintOpacity;

            struct Varyings
            {
                float4 position : SV_POSITION;
                float4 grab : TEXCOORD0;
                float2 uv : TEXCOORD1;
                float2 localPos : TEXCOORD2;
                half4 color : COLOR;
            };

            Varyings vert(appdata_full v)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.grab = ComputeGrabScreenPos(o.position);
                o.uv = v.texcoord.xy;
                o.localPos = v.vertex.xy;
                o.color = v.color;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half alpha = tex2D(_MainTex, i.uv).a * i.color.a;
                #ifdef UNITY_UI_CLIP_RECT
                alpha *= UnityGet2DClipping(i.localPos, _ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(alpha - 0.001h);
                #endif

                float2 uv = i.grab.xy / i.grab.w;
                float2 radius = _Radius * abs(_PSCInventoryGrab_TexelSize.xy);
                // Symmetric pairs along a golden-angle spiral. Stable screen-space rotation
                // breaks up repeated copies of grid lines without temporal shimmer.
                float noise = frac(52.982 * frac(dot(i.position.xy, float2(0.06711056, 0.00583715))));
                float2 axis;
                sincos(noise * 3.141593, axis.x, axis.y);
                half3 sum = tex2D(_PSCInventoryGrab, uv).rgb;
                [unroll] for (int k = 0; k < 10; ++k)
                {
                    float2 offset = radius * axis * ((k + 0.5) * 0.1);
                    sum += tex2D(_PSCInventoryGrab, uv + offset).rgb;
                    sum += tex2D(_PSCInventoryGrab, uv - offset).rgb;
                    axis = float2(-0.737369 * axis.x - 0.675490 * axis.y,
                                   0.675490 * axis.x - 0.737369 * axis.y);
                }
                return half4(lerp(sum / 21.0h, i.color.rgb, _TintOpacity), alpha);
            }
            ENDCG
        }
    }
    Fallback Off
}
