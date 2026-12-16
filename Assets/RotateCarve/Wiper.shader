Shader "RotateCarve/Wiper"
{
    Properties {
        _Enamel ("Enamel", Color) = (0.04, 0.8, 0.78, 1)
        _Hub ("Pivot radius", Float) = 8.5
        _GripRadius ("Grip radius", Float) = 9.5
        _Opacity ("Opacity", Range(0,1)) = 1
    }
    SubShader {
        Tags { "RenderType"="Opaque" "DisableBatching"="True" }
        CGINCLUDE
            #include "UnityCG.cginc"

            half3 _Enamel;
            half _Opacity;
            float _Hub, _GripRadius;
            struct Input {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                half4 color : COLOR;
                float2 surface : TEXCOORD0;
            };
        ENDCG
        Pass {
            // Overlapping links must blend their shadows without occluding one another.
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct Varyings {
                float4 position : SV_POSITION;
                float2 local : TEXCOORD1;
                float2 surface : TEXCOORD2;
                float2 lightOffset : TEXCOORD3;
            };
            Varyings vert(Input v)
            {
                Varyings o;
                o.position = v.color.a < .5 ? UnityObjectToClipPos(v.vertex) : float4(0,0,0,1);
                o.local = v.vertex.xy;
                o.surface = v.surface;
                o.lightOffset = UnityWorldToObjectDir(float3(0.6, -0.8, 0)).xy;
                return o;
            }
            float distanceToArm(float2 p, float2 dims)
            {
                float2 nearest = float2(clamp(p.x, 0, dims.x), 0);
                float2 grip = float2(dims.x + dims.y - _GripRadius, 0);
                float ends = min(length(p) - _Hub, length(p - grip) - _GripRadius);
                return min(ends, length(p - nearest) - dims.y);
            }
            half4 frag(Varyings i) : SV_Target
            {
                if (i.surface.x == 0) return half4(.095, .054, .029, i.surface.y);
                float contact = distanceToArm(i.local, i.surface);
                float cast = distanceToArm(i.local - 2.6 * i.lightOffset, i.surface);
                half shadow = .36 * (1 - smoothstep(-.6, 1.9, contact))
                            + .32 * (1 - smoothstep(-1.5, 4.2, cast));
                return half4(.095, .054, .029, shadow * _Opacity);
            }
            ENDCG
        }
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct Varyings {
                float4 position : SV_POSITION;
                half3 normal : TEXCOORD0;
                float2 surface : TEXCOORD1;
                float2 local : TEXCOORD2;
                half3 color : COLOR;
            };
            Varyings vert(Input v)
            {
                Varyings o;
                o.position = v.color.a > .5 ? UnityObjectToClipPos(v.vertex) : float4(0,0,0,1);
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.local = v.vertex.xy;
                o.surface = v.surface;
                o.color = v.color.rgb;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                half3 n = normalize(i.normal);
                half3 light = normalize(half3(-.48, .68, -.65));
                half3 view = UNITY_MATRIX_V[2].xyz;
                half3 h = normalize(light + view);
                half3 reflection = reflect(-view, n);
                // Longitudinal brushing and broad light bands on the two steel faces.
                if (i.surface.y < 0) {
                    float across = abs(i.local.y);
                    half grain = .024 * sin(across * 7.5 + sin(i.local.x * .16));
                    half glint = sin(14 * i.surface.x + 3.5 * reflection.x + 2 * reflection.y);
                    half value = .70 + .14 * dot(n, light) + .11 * glint + grain;
                    value -= .25 * (1 - smoothstep(1.7, 2.45, across));
                    value += .21 * smoothstep(4.75, 5.05, across);
                    return half4(value * half3(.98, 1, 1.025), _Opacity);
                }
                half paint = i.surface.x, metal = i.surface.y;
                half3 albedo = lerp(i.color.rgb, _Enamel, paint);
                half diffuse = .55 + .6 * saturate(dot(n, light));
                half3 base = albedo * diffuse;

                // Broad sky reflection and a narrow studio strip on the polished steel.
                half band = reflection.y - .28 * reflection.x;
                half sky = smoothstep(-.25, .32, band);
                half strip = 1 - smoothstep(.06, .25, abs(band - .58));
                half3 chrome = lerp(half3(.29,.35,.4), half3(.92,1,1.06), sky);
                chrome += .55 * strip + .32 * (1 - smoothstep(.02,.17,abs(band + .64)));
                base = lerp(base, albedo * chrome, metal);
                half spec = pow(saturate(dot(n,h)), 36);
                half rim = pow(1 - saturate(dot(n,view)), 3);
                half gloss = .09 + .5 * paint * (1 - metal) + .42 * metal;
                base += gloss * (spec + .28 * rim + .18 * strip);
                return half4(base, _Opacity);
            }
            ENDCG
        }
    }
}
