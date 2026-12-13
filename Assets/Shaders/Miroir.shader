// Miroir : affiche la texture de reflet (caméra de MiroirReflet) en coordonnées d'écran, avec un voile de saleté.
// Fonctionne en URP (passe « SRPDefaultUnlit ») comme en rendu Built-in.
Shader "Maison/Miroir"
{
    Properties
    {
        _MiroirTex ("Reflet (rempli par le script)", 2D) = "black" {}
        _SaleTex ("Saleté (blanc = sale)", 2D) = "black" {}
        _Teinte ("Teinte du verre", Color) = (0.74, 0.80, 0.76, 1)
        _Fond ("Verre éteint", Color) = (0.025, 0.03, 0.03, 1)
        _Voile ("Voile de saleté", Range(0, 1)) = 0.75
        _Actif ("Actif (0 ou 1)", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Cull Back
        ZWrite On

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MiroirTex;
            sampler2D _SaleTex;
            float4 _SaleTex_ST;
            fixed4 _Teinte;
            fixed4 _Fond;
            float _Voile;
            float _Actif;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 scr : TEXCOORD1;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _SaleTex);
                o.scr = ComputeScreenPos(o.pos);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 s = i.scr.xy / i.scr.w;
                s.x = 1.0 - s.x;                                   // la caméra de reflet voit l'image à l'envers (gauche/droite)
                fixed3 reflet = tex2D(_MiroirTex, s).rgb * _Teinte.rgb;
                fixed sale = tex2D(_SaleTex, i.uv).r * _Voile;
                fixed3 fond = _Fond.rgb;
                fixed3 rgb = lerp(fond, reflet, _Actif);
                rgb = lerp(rgb, fixed3(0.16, 0.17, 0.16) + rgb * 0.5, sale);   // buée, taches et bords ternis
                return fixed4(rgb, 1);
            }
            ENDCG
        }
    }
    FallBack "Unlit/Color"
}
