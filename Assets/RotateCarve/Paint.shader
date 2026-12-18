Shader "RotateCarve/Restoration"
{
    Properties {
        [HideInInspector] _BoardSize("Board size",Vector)=(320,720,0,0)
        _MainTex("Grass variation",2D)="white"{}
        _ShortGrassTex("Freshly cut grass",2D)="white"{}
        _CutTex("Mask",2D)="black"{}
        [HideInInspector] _MotifMipBias("Motif mip bias", Float)=0
        [HideInInspector] _MotifTex("Lawn motif", 2D)="black"{}
        [HideInInspector] _CanopyHeight("Standing grass height", Float)=0
        [HideInInspector] _KnifeHeight("Blade height", Float)=0
        [HideInInspector] _RotorRadius("Rotor radius", Float)=0
        [HideInInspector] _CutProjection("Grass to mask", Vector)=(0,0,1,0)
        [HideInInspector] _LushGrass("Lush grass", Float)=0
        _CutLine("Finishing mower edge",Float)=-10000
    }
    SubShader {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" "DisableBatching"="True" }
        Cull Off ZWrite On
        Pass {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ GRASS_STEMS GRASS_CLIPPINGS
            #include "UnityCG.cginc"
            #include "GrassPalette.cginc"
            sampler2D _MainTex, _ShortGrassTex;
            float4 _CutTex_TexelSize;
            #if defined(GRASS_CLIPPINGS)
            struct Output { float4 pos:SV_POSITION; half4 tint:COLOR; };
            Output vert(appdata_full v) {
                Output o;
                o.pos=UnityObjectToClipPos(v.vertex);
                half3 blade=MeadowColor(v.texcoord.xy);
                half3 tint=blade*(v.color.g*1.25)+.16*v.color.r;
                // Light catches the torn ends as the leaf rolls over.
                tint+=_LushGrass*v.color.r*v.color.r*half3(.23,.21,.065);
                o.tint=half4(tint,1);
                return o;
            }
            half4 frag(Output i):SV_Target { return i.tint; }
            #elif defined(GRASS_STEMS)
            struct Input { float4 vertex:POSITION; float4 stem:TEXCOORD0; float2 shading:TEXCOORD1; };
            struct Output { float4 pos:SV_POSITION; half3 tint:COLOR; half cutEnd:TEXCOORD0; };
            Output vert(Input v) {
                Output o;
                o.cutEnd=0;
                float3 pos=mul(unity_ObjectToWorld,v.vertex).xyz;
                float2 root=(unity_ObjectToWorld._m03_m13+v.stem.xy)*float2(1,-1);
                half h=v.stem.z, seed=v.stem.w;
                float2 atKnife=CutPoint(root);
                float contact=ArmContact(atKnife);
                bool finished=root.y<=_CutLine;
                if (finished && _LushGrass<.5) {
                    half3 field=MownField(root);
                    float top=saturate(v.shading.y);
                    float spread=.29;
                    float2 stump=root*float2(1,-1)+(v.vertex.xy-v.stem.xy)*(spread*step(v.shading.y,1));
                    o.pos=UnityWorldToClipPos(float3(stump,-FinalHeight()*top-.03));
                    o.tint=field*(.50+.15*seed+.53*top+v.shading.x)*(1-.36*contact);
                    return o;
                }

                // A shared lay of the grass and a moving gust, continuous across tiles.
                half3 meadow=tex2Dlod(_MainTex,float4(root*float2(1,-1)/238,0,5)).rgb;
                half patch=meadow.g-.54;
                float lay=sin(root.y*.051+sin(root.x*.046)+patch*4)+sin(dot(root,float2(.031,-.038)));
                float sway=sin(root.x*.042+root.y*.027+_Time.y*1.55+lay*.48);
                float ripple=sin(root.y*.098-root.x*.067+_Time.y*2.3+seed*.9);
                float2 wind=float2(2+lay*3.65,0)+WindScale*float2(sway*3+ripple,1.6*sway+ripple);
                if (_LushGrass>.5) wind+=MeadowGust(root,_Time.y)*float2(1,-1);
                half cut=finished ? 1 : CutMask(atKnife);
                float2 surface=cut ? atKnife : CanopyPoint(root,_WorldSpaceCameraPos);
                float3 response=CutterBend(surface);
                float2 bend=wind*(1-.76*contact)+response.xy*float2(16,-16);
                bend*=min(1,24*rsqrt(max(1,dot(bend,bend))));
                if (cut) {
                    // Keep the original base and twist. The last two rows share a cut plane.
                    float row=min(1,v.shading.y*lerp(.5,1,_LushGrass));
                    float stemLength=-v.vertex.z/max(.001,h*(1.1-.1*h));
                    float fraction=FirstCutFraction();
                    if (finished) fraction=min(fraction,FinalHeight()/max(.001,stemLength));
                    float trimmed=row*fraction;
                    bend*=finished ? 0 : lerp(1,1.65,_LushGrass);
                    pos.z=-stemLength*trimmed;
                    pos.xy=root*float2(1,-1)+(v.vertex.xy-v.stem.xy)*lerp(.54,.29,row)+bend*trimmed*trimmed;
                    o.pos=UnityWorldToClipPos(pos);
                    o.cutEnd=row;
                    float extraLight=finished ? RootLight(FinalHeight())*(1-row) : 0;
                    o.tint=MownField(root)*CutShade(root)*(.37+.15*seed+.61*row+v.shading.x+extraLight)
                          *(1-.36*contact)*(1+.19*response.z);
                    return o;
                }
                float pressure=1-smoothstep(0,42,abs(surface.y-_CutLine));
                // The finishing bar presses the whole leaf. Puzzle cutters
                // only need clearance where the blade actually leans in.
                pos.z=lerp(pos.z,max(pos.z,-(_CanopyHeight-6)*h),pressure);
                bend.y-=9*pressure;
                pos.xy=lerp(pos.xy,root*float2(1,-1),.67*contact*h)+bend*h*h;
                pos.z+=min(6,dot(bend,bend)*.014)*h*h-.03;
                pos=PressTip(pos,_WorldSpaceCameraPos);
                o.pos=UnityWorldToClipPos(pos);

                half3 tip=MeadowColor(root)*(1+.26*patch);
                half3 color=lerp(half3(.01,.035,.006)+tip*.115,tip*1.14+.062,h*(1.29-.29*h));
                if (_LushGrass>.5) color=TallGradient(tip,h)*CanopyLight(root,patch);
                half diffuse=.93+v.shading.x+.15*(seed-.5);
                o.tint=color*(diffuse+WindScale*(.047*sway+.042*ripple))*(1-.30*contact);
                return o;
            }
            half4 frag(Output i):SV_Target {
                half bevel=smoothstep(.88,1,i.cutEnd);
                return half4(i.tint*(1+half3(.24,.17,.10)*bevel),1);
            }
            #else
            struct Output { float4 pos:SV_POSITION; float2 board:TEXCOORD0; };
            Output vert(appdata_base v) {
                Output o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.board=mul(unity_ObjectToWorld,v.vertex).xy*float2(1,-1);
                return o;
            }
            half4 frag(Output i):SV_Target {
                float2 texel=_CutTex_TexelSize.xy;
                half3 turf=tex2D(_ShortGrassTex,i.board*float2(1,-1)/320).rgb;
                float2 shadow=texel*_BoardSize.xy*(.55+turf.g);
                half light=.32*Cleared(i.board-float2(3,5)*shadow)+.28*Cleared(i.board-float2(7,12)*shadow)
                          +.23*Cleared(i.board-float2(11,20)*shadow)+.17*Cleared(i.board-float2(16,29)*shadow);
                // Layer fine fibres over the same green relief as the blades.
                half3 grain=tex2D(_ShortGrassTex,(i.board.yx+float2(37,11))/139).rgb;
                half3 field=MownField(i.board);
                half variation=.49*(turf.g-.49)+.34*(grain.g-.49);
                half3 ground=field*(lerp(.88,1,_LushGrass)+variation);
                half3 bed=lerp(field*.28,ground,Cleared(i.board));
                return half4(bed*(.59+.41*light),1);
            }
            #endif
            ENDCG
        }
    }
}
