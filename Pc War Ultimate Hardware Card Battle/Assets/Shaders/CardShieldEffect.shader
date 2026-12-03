Shader "UI/Card Shield Effect"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Image Tint", Color) = (1,1,1,1)
        _ShieldColor ("Shield Color", Color) = (0.18,0.82,1,1)
        _CornerRadius ("Rounded Corner Radius", Range(0.01,0.2)) = 0.075
        _RimThickness ("Rim Thickness", Range(0.01,0.1)) = 0.035
        _RimOpacity ("Rim Glow", Range(0,1)) = 0.82
        _SurfaceOpacity ("Energy Surface", Range(0,0.5)) = 0.08
        _FlowSpeed ("Flow Speed", Range(0,4)) = 0.9

        // Standard uGUI stencil and clipping properties.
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
            Name "CardShield"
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
            fixed4 _ShieldColor;
            float4 _ClipRect;
            float _CornerRadius;
            float _RimThickness;
            float _RimOpacity;
            float _SurfaceOpacity;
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

                // Rounded-rectangle signed distance keeps the shield's
                // silhouette and rim curved around all four card corners.
                float radius = min(_CornerRadius, 0.49);
                float2 roundedBox = abs(uv - 0.5) - (0.5 - radius);
                float signedDistance =
                    length(max(roundedBox, 0.0)) +
                    min(max(roundedBox.x, roundedBox.y), 0.0) -
                    radius;
                float insideDistance = max(0.0, -signedDistance);
                float shapeMask = 1.0 - smoothstep(-0.004, 0.004, signedDistance);
                float rim = 1.0 - smoothstep(
                    _RimThickness,
                    _RimThickness + 0.035,
                    insideDistance);

                float flowWave = 0.5 + 0.5 * sin(
                    (uv.x * 8.0 + uv.y * 5.0 - _Time.y * _FlowSpeed) * 6.28318);
                float energyBand = pow(saturate(flowWave), 8.0);
                float pulse = 0.88 + 0.12 * sin(_Time.y * 2.2);

                float surface = _SurfaceOpacity * (0.55 + 0.45 * flowWave);
                float glow = _RimOpacity * rim * (0.82 + 0.18 * energyBand);
                float alpha = (surface + glow) * pulse * shapeMask;
                alpha *= sprite.a * input.color.a * _ShieldColor.a;

                #ifdef UNITY_UI_CLIP_RECT
                alpha *= UnityGet2DClipping(input.worldPosition.xy, _ClipRect);
                #endif

                fixed4 outputColor = fixed4(_ShieldColor.rgb, saturate(alpha));

                #ifdef UNITY_UI_ALPHACLIP
                clip(outputColor.a - 0.001);
                #endif

                return outputColor;
            }
            ENDCG
        }
    }
}
