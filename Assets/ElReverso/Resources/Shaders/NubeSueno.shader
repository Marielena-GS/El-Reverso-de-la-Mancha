// Ventanita de "sueño" del modo individual: muestra la imagen de la cámara del compañero recortada con
// forma de nube (máscara con bordes suaves), un poco más clara y con una ondulación muy leve, como un recuerdo.
Shader "ElReverso/NubeSueno"
{
    Properties
    {
        _MainTex ("Imagen", 2D) = "white" {}
        _Mascara ("Mascara de nube", 2D) = "white" {}
        _Alfa ("Alfa", Float) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        ZTest Always
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            sampler2D _Mascara;
            float _Alfa;

            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert (appdata_img v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 uv = i.uv;
                uv.x += sin(uv.y * 18.0 + _Time.y * 1.6) * 0.0025;      // ondulación de sueño
                fixed4 c = tex2D(_MainTex, uv);
                float gris = dot(c.rgb, float3(0.3, 0.59, 0.11));
                c.rgb = lerp(c.rgb, gris.xxx, 0.12);                    // un poco menos de color
                c.rgb = lerp(c.rgb, float3(1.0, 0.97, 0.92), 0.14);     // y más luz, como entre nubes
                c.a = tex2D(_Mascara, i.uv).a * _Alfa;
                return c;
            }
            ENDCG
        }
    }
}
