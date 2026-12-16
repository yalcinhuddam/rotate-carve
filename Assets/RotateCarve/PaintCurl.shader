Shader "RotateCarve/PaintCurl"
{
    Properties { _MainTex ("Paint", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Geometry+10" "RenderType"="Opaque" }
        Cull Off
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            struct Varyings {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 tint : COLOR;
            };
            Varyings vert(appdata_full v)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.tint = v.color;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                if (i.tint.a < .99) return i.tint;
                half3 paint = tex2D(_MainTex, i.uv).rgb;
                half light = i.tint.r;
                half3 warm = lerp(half3(.97,.64,.34), half3(1.12,1.08,1.02), light);
                return half4(paint * warm * light, 1);
            }
            ENDCG
        }
    }
}
