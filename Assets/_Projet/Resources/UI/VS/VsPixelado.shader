// Chef de la pelea: lo junta en cuadros grandes y lo pinta de blanco. Lo maneja Junta3Chef.
Shader "VillaDelChef/VsPixelado"
{
    Properties
    {
        [PerRendererData] _MainTex ("Dibujo", 2D) = "white" {}
        _Zona ("Zona del dibujo en la textura", Vector) = (0,0,1,1)
        _Cuadros ("Cuadros a lo ancho y a lo alto", Vector) = (64,64,0,0)
        _Blanco ("Blanco", Range(0,1)) = 0
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull Off Lighting Off ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #include "UnityCG.cginc"
            struct appdata { float4 vertex : POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            sampler2D _MainTex;
            float4 _Zona;
            float4 _Cuadros;
            half _Blanco;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // Cada cuadro lleva el color promedio de lo que tapa.
                float2 medida = _Zona.zw - _Zona.xy;
                float2 cuadro = floor((i.uv - _Zona.xy) / medida * _Cuadros.xy);
                half3 suma = 0;
                half peso = 0;
                for (int y = 0; y < 4; y++)
                    for (int x = 0; x < 4; x++)
                    {
                        float2 uv = _Zona.xy + clamp((cuadro + (float2(x, y) + 0.5) * 0.25) / _Cuadros.xy, 0.001, 0.999) * medida;
                        half4 c = tex2Dlod(_MainTex, float4(uv, 0, 0));
                        suma += c.rgb * c.a;
                        peso += c.a;
                    }
                clip(peso - 6.0); // borde duro, como pixel art
                half3 color = suma / peso * i.color.rgb;
                // Separa apenas los cuadros vecinos para que se noten cuando son grandes.
                float2 dentro = frac((i.uv - _Zona.xy) / medida * _Cuadros.xy);
                half canto = (dentro.x < 0.10 || dentro.y < 0.10) ? 0.10 * saturate((48.0 - _Cuadros.x) / 30.0) : 0;
                color = lerp(color * (1 - canto), half3(1, 1, 1), _Blanco);
                return fixed4(color, i.color.a);
            }
            ENDCG
        }
    }
}
