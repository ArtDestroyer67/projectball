Shader "UI/ScrollingBackgroundFull"
{
    Properties
    {
        [PerRendererData] _MainTex ("Layer 1 Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        [Header(Layer 1)]
        _Tiling ("Tiling (X,Y)", Vector) = (1,1,0,0)
        _Speed ("Scroll Speed (X,Y)", Vector) = (0.1,0.1,0,0)

        [Header(Layer 2 Parallax)]
        [Toggle] _UseLayer2 ("Enable Layer 2", Float) = 0
        _Layer2Tex ("Layer 2 Texture", 2D) = "white" {}
        _Layer2Color ("Layer 2 Tint", Color) = (1,1,1,1)
        _Layer2Tiling ("Layer 2 Tiling (X,Y)", Vector) = (1,1,0,0)
        _Layer2Speed ("Layer 2 Speed (X,Y)", Vector) = (0.2,0.2,0,0)

        [Header(Rotation)]
        _Rotation ("Rotation (degrees)", Range(0, 360)) = 0

        [Header(Wobble)]
        _WobbleAmount ("Wobble Amount", Range(0, 0.2)) = 0
        _WobbleFrequency ("Wobble Frequency", Float) = 10
        _WobbleSpeed ("Wobble Speed", Float) = 1

        [Header(Time)]
        [Toggle] _UseUnscaledTime ("Use Unscaled Time", Float) = 0

        // UI required
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="False"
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
            #pragma target 3.0

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex   : SV_POSITION;
                fixed4 color    : COLOR;
                float2 uv       : TEXCOORD0;
                float4 worldPos : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            sampler2D _Layer2Tex;
            fixed4 _Color;
            fixed4 _Layer2Color;
            float4 _Tiling;
            float4 _Speed;
            float4 _Layer2Tiling;
            float4 _Layer2Speed;
            float  _UseLayer2;
            float  _Rotation;
            float  _WobbleAmount;
            float  _WobbleFrequency;
            float  _WobbleSpeed;
            float  _UseUnscaledTime;
            float4 _ClipRect;

            // Set globally by UIScrollTime.cs
            float  _UIUnscaledTime;

            v2f vert(appdata_t v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.worldPos = v.vertex;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord;
                o.color = v.color * _Color;
                return o;
            }

            float2 Rotate(float2 uv, float degrees)
            {
                float rad = radians(degrees);
                float s = sin(rad);
                float c = cos(rad);
                uv -= 0.5;
                uv = float2(uv.x * c - uv.y * s, uv.x * s + uv.y * c);
                return uv + 0.5;
            }

            // Forces tiling in the shader, so it repeats even if the texture's Wrap Mode is Clamp.
            // Gradients come from the unwrapped UV to avoid seam lines from mip selection.
            fixed4 SampleRepeat(sampler2D tex, float2 uv)
            {
                return tex2Dgrad(tex, frac(uv), ddx(uv), ddy(uv));
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float t = lerp(_Time.y, _UIUnscaledTime, _UseUnscaledTime);

                // Rotate base UVs around the center
                float2 baseUV = Rotate(i.uv, _Rotation);

                // Wobble distortion
                float2 wobble = float2(
                    sin(baseUV.y * _WobbleFrequency + t * _WobbleSpeed),
                    cos(baseUV.x * _WobbleFrequency + t * _WobbleSpeed)
                ) * _WobbleAmount;
                baseUV += wobble;

                // Layer 1
                float2 uv1 = baseUV * _Tiling.xy + frac(_Speed.xy * t);
                fixed4 col = SampleRepeat(_MainTex, uv1) * i.color;

                // Layer 2 (parallax), composited over layer 1
                if (_UseLayer2 > 0.5)
                {
                    float2 uv2 = baseUV * _Layer2Tiling.xy + frac(_Layer2Speed.xy * t);
                    fixed4 l2 = SampleRepeat(_Layer2Tex, uv2) * _Layer2Color * i.color.a;
                    col.rgb = lerp(col.rgb, l2.rgb, l2.a);
                    col.a = saturate(col.a + l2.a * (1 - col.a));
                }

                #ifdef UNITY_UI_CLIP_RECT
                col.a *= UnityGet2DClipping(i.worldPos.xy, _ClipRect);
                #endif

                #ifdef UNITY_UI_ALPHACLIP
                clip(col.a - 0.001);
                #endif

                return col;
            }
            ENDCG
        }
    }
}