Shader "UI/Card Immunity Effect"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Image Tint", Color) = (1,1,1,1)
        _ImmuneColor ("Immunity Color", Color) = (0.55,0.9,1,0.72)
        _CornerRadius ("Rounded Corner Radius", Range(0.01,0.2)) = 0.075
        _SurfaceOpacity ("Glass Opacity", Range(0,0.4)) = 0.13
        _EdgeOpacity ("Edge Glow", Range(0,1)) = 0.34
        _FlowSpeed ("Flow Speed", Range(0,4)) = 0.55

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
            Name "CardImmunity"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct appdata_t
            {
                float4 vertex : POSITION;
                fixed4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            fixed4 _Color;
            fixed4 _ImmuneColor;
            float4 _ClipRect;
            float _CornerRadius;
            float _SurfaceOpacity;
            float _EdgeOpacity;
            float _FlowSpeed;

            v2f vert(appdata_t input)
            {
                v2f output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.worldPosition = input.vertex;
                output.vertex = UnityObjectToClipPos(input.vertex);
                output.texcoord = input.texcoord;
                output.color = input.color * _Color;
                return output;
            }

            fixed4 frag(v2f input) : SV_Target
            {
                fixed4 sprite = tex2D(_MainTex, input.texcoord);
                float2 uv = input.texcoord;

                float radius = min(_CornerRadius, 0.49);
                float2 roundedBox = abs(uv - 0.5) - (0.5 - radius);
                float signedDistance =
                    length(max(roundedBox, 0.0)) +
                    min(max(roundedBox.x, roundedBox.y), 0.0) -
                    radius;
                float insideDistance = max(0.0, -signedDistance);
                float shapeMask = 1.0 - smoothstep(-0.004, 0.004, signedDistance);

                float2 radialUV = (uv - 0.5) * float2(1.0, 1.28);
                float radialDistance = length(radialUV);
                float ringWave = 0.5 + 0.5 * sin(
                    (radialDistance * 24.0 - _Time.y * _FlowSpeed) * 6.28318);
                float rings = pow(saturate(ringWave), 10.0);
                float scanWave = 0.5 + 0.5 * sin(
                    (uv.y * 16.0 + uv.x * 3.0 + _Time.y * _FlowSpeed) * 6.28318);
                float edge = 1.0 - smoothstep(0.006, 0.035, insideDistance);
                float pulse = 0.94 + 0.06 * sin(_Time.y * 1.7);

                float glass = _SurfaceOpacity * (0.72 + 0.28 * scanWave);
                float edgeGlow = _EdgeOpacity * edge;
                float rippleGlow = 0.07 * rings;
                float alpha = (glass + edgeGlow + rippleGlow) * pulse * shapeMask;
                alpha *= sprite.a * input.color.a * _ImmuneColor.a;

                #ifdef UNITY_UI_CLIP_RECT
                alpha *= UnityGet2DClipping(input.worldPosition.xy, _ClipRect);
                #endif

                fixed4 outputColor = fixed4(
                    _ImmuneColor.rgb * input.color.rgb,
                    saturate(alpha));

                #ifdef UNITY_UI_ALPHACLIP
                clip(outputColor.a - 0.001);
                #endif

                return outputColor;
            }
            ENDCG
        }
    }
}
