Shader "RotateCarve/Restoration"
{
    Properties {
        [PerRendererData] _MainTex("Paint",2D)="white"{}
        _ArtTex("Painting",2D)="white"{}
        _UsePainting("Show painting",Float)=1
        _BackgroundColor("Scraped background",Color)=(.063,.141,.286,1)
        _CutTex("Mask",2D)="black"{}
        _Crop("UV scale and offset",Vector)=(1,1,0,0)
        _Window("Board UV",Vector)=(1,1,0,0)
        _Reveal("Reveal",Float)=0
    }
    SubShader {
        Tags {"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True"}
        Cull Off ZWrite Off ZTest Always
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex, _ArtTex, _CutTex;
            float4 _Crop, _Window, _CutTex_TexelSize;
            half _Reveal, _UsePainting;
            half4 _BackgroundColor;
            struct Out { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            Out vert(appdata_base v) {
                Out o; o.pos=UnityObjectToClipPos(v.vertex); o.uv=v.texcoord.xy; return o;
            }
            half cut(float2 uv,float2 d) {
                // Long blades can reach the last texel. Don't stretch its cut into the margins.
                float2 sampleUV=uv+d*_CutTex_TexelSize.xy;
                half value=tex2D(_CutTex,sampleUV).r;
                return all(sampleUV==saturate(sampleUV)) ? value : 0;
            }
            fixed4 frag(Out i):SV_Target {
                float2 screen=float2(i.uv.x,1-i.uv.y);
                float2 p=screen*_Window.xy+_Window.zw;
                // Mirror the paper beyond the board on wide displays.
                float2 paperUV=1-abs(frac(p*.5)*2-1);
                half3 paper=tex2D(_MainTex,float2(paperUV.x,1-paperUV.y)).rgb;
                float2 border=min(screen,1-screen);
                paper*=1-.25*pow(saturate(1-min(border.x,border.y)*27),3);
                half m=cut(p,0);
                half a=cut(p,float2(-2,-3)), b=cut(p,float2(2,3));
                half edge=max(max(a,b),max(cut(p,float2(-3,1)),cut(p,float2(3,-1))));
                paper=lerp(paper,half3(1,.967,.86),edge*.9);
                paper=lerp(paper,half3(.68,.51,.34),b*.85);
                if (_UsePainting < .5)
                    return fixed4(lerp(paper,_BackgroundColor.rgb,lerp(m,1,_Reveal)),1);
                float2 uv=screen*_Crop.xy+_Crop.zw;
                half3 art=tex2D(_ArtTex,float2(uv.x,1-uv.y)).rgb;
                if(any(uv<0)||any(uv>1))art=half3(.063,.153,.169);
                half lit=(a+b+cut(p,float2(-6,-5))+cut(p,float2(4,-7))+
                    cut(p,float2(-3,-10))+cut(p,float2(-9,-3)))*.166667;
                half3 cleaned=art*(.39+.61*lit);
                return fixed4(lerp(lerp(paper,cleaned,m),art,_Reveal),1);
            }
            ENDCG
        }
    }
}
