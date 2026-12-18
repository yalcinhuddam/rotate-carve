Shader "RotateCarve/Wiper"
{
    Properties {
        _Enamel ("Enamel", Color) = (0.04, 0.8, 0.78, 1)
        _Hub ("Pivot radius", Float) = 8.5
        _GripRadius ("Grip radius", Float) = 16
        _Contour ("Cutter outline", Float) = 0
        _Spin ("Rotor angle", Float) = 0
        _Opacity ("Opacity", Range(0,1)) = 1
    }
    SubShader {
        Tags { "RenderType"="Opaque" "DisableBatching"="True" }
        CGINCLUDE
            #include "UnityCG.cginc"

            half3 _Enamel;
            half _Opacity;
            float _Hub, _GripRadius, _Spin, _Contour;
            struct Input {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                half4 color : COLOR;
                float2 surface : TEXCOORD0;
            };
            void RotateTeeth(inout Input v)
            {
                if (v.surface.y >= -1.5) return;
                float s, c;
                sincos(_Spin, s, c);
                float2x2 spin = float2x2(c, -s, s, c);
                float2 axle = float2(v.surface.x, 0);
                v.vertex.xy = axle + mul(spin, v.vertex.xy - axle);
                v.normal.xy = mul(spin, v.normal.xy);
            }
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
                // The finishing bar encodes half the axle spacing as a negative width.
                if (dims.y < 0) {
                    float spacing = -2*dims.y;
                    float axle = floor((p.x-_GripRadius) / spacing + .5);
                    float x = p.x - clamp(_GripRadius + axle*spacing, _GripRadius, dims.x-_GripRadius);
                    return min(abs(p.y)-7.5, length(float2(x,p.y))-.8*_GripRadius);
                }
                float2 grip = float2(dims.x, 0);
                float2 nearest = float2(clamp(p.x, 0, grip.x), 0);
                float ends = min(length(p) - _Hub, length(p - grip) - _GripRadius * .77);
                return min(ends, length(p - nearest) - dims.y);
            }
            half4 frag(Varyings i) : SV_Target
            {
                if (i.surface.x == 0) return half4(.095, .054, .029, i.surface.y);
                float contact = distanceToArm(i.local, i.surface);
                // Tight ambient occlusion at the foot and softer shade from the raised casing.
                float cast = distanceToArm(i.local - (2.6 + 5.6*_Contour) * i.lightOffset, i.surface);
                half shadow = (.36 + .16*_Contour) * (1 - smoothstep(-.6, 1.9 + 3.2*_Contour, contact))
                            + .32 * (1 - smoothstep(-1.5, 4.2 + 3.5*_Contour, cast));
                return half4(.095, .054, .029, shadow * _Opacity);
            }
            ENDCG
        }
        // Expand back faces in view space so the outline follows the moving
        // teeth without changing their depth or covering the top faces.
        Pass {
            Cull Front
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct Outline { float4 position : SV_POSITION; };
            Outline vert(Input v)
            {
                Outline o;
                RotateTeeth(v);
                float3 eye = UnityObjectToViewPos(v.vertex);
                float2 outward = mul((float3x3)UNITY_MATRIX_V, UnityObjectToWorldNormal(v.normal)).xy;
                eye.xy += outward * _Contour;
                o.position = _Contour > 0 && v.color.a > .5 ? mul(UNITY_MATRIX_P, float4(eye, 1)) : float4(0,0,0,1);
                return o;
            }
            half4 frag(Outline i) : SV_Target { return half4(.042,.082,.115, .94*_Opacity); }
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
                float3 local : TEXCOORD2;
                float3 toEye : TEXCOORD3;
                half3 color : COLOR;
            };
            Varyings vert(Input v)
            {
                Varyings o;
                RotateTeeth(v);
                o.position = v.color.a > .5 ? UnityObjectToClipPos(v.vertex) : float4(0,0,0,1);
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.toEye = UnityWorldSpaceViewDir(mul(unity_ObjectToWorld, v.vertex).xyz);
                o.local = v.vertex.xyz;
                o.surface = v.surface;
                o.color = v.color.rgb;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                // Keep depth testing against individual stems during the exit fade.
                if (_Opacity < 1)
                    clip(_Opacity - frac(52.982 * frac(dot(floor(i.position.xy), float2(.06711,.00584)))));
                half3 n = normalize(i.normal);
                half3 light = normalize(half3(-.48, .68, -.65));
                half3 view = normalize(i.toEye);
                half3 h = normalize(light + view);
                half3 reflection = reflect(-view, n);
                if (i.surface.y < -1.5) {
                    half bevel = saturate(i.color.r);
                    bevel = lerp(bevel, smoothstep(.61, .98, bevel), saturate(_Contour));
                    half reflectionBand = pow(saturate(dot(n,h)),14);
                    half glint = 1 - smoothstep(.03, .24, abs(reflection.x + .32*reflection.y - .12));
                    half3 silver = lerp(half3(.27,.39,.54),half3(.96,.985,1),bevel);
                    silver *= .72 + .38*saturate(dot(n,light));
                    // Let the polished cutting edge catch light as each tooth turns.
                    half edgeLight = smoothstep(.91, 1, i.color.r) * saturate(.5 + .7 * reflection.x);
                    silver += _Contour * (.22 * edgeLight + .17 * glint);
                    return half4(silver + (.37-.15*_Contour)*reflectionBand, _Opacity);
                }
                // Longitudinal brushing and broad light bands on the two steel faces.
                if (i.surface.y < 0) {
                    float across = abs(i.local.y);
                    half grain = .024 * sin(across * 7.5 + sin(i.local.x * .16));
                    half glint = sin(14 * i.surface.x + 3.5 * reflection.x + 2 * reflection.y);
                    half value = .70 + .14 * dot(n, light) + .11 * glint + grain;
                    value -= .25 * (1 - smoothstep(1.7, 2.45, across));
                    value += .21 * smoothstep(5.75, 6.5, across);
                    // The lower lip reflects the lawn, with a narrow polished bevel.
                    half bevel = smoothstep(5.8, 6.6, across);
                    half3 reflected = lerp(half3(.68, .82, .78), half3(.94, 1, 1.02), bevel);
                    return half4(value * reflected, _Opacity);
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
                // Roll the brightest steel highlights off before they clip to white.
                half3 hot = max(0, base - .74);
                base -= _Contour * metal * (hot - hot / (1 + 4 * hot));
                // A long soft highlight on the enamel and a crisp catchlight
                // along the rolled bevel, driven by the actual view direction.
                half edge = 1 - abs(n.z);
                half sheen = 1 - smoothstep(.04, .38, abs(reflection.x + .52*reflection.y - .24));
                base += _Contour * (.13 * sheen * paint + .26 * edge * strip * (paint + metal));
                // A soft bounce on the rounded shoulders gives way to occlusion
                // under the casing. Use model height so the gradient turns with the arm.
                half height = smoothstep(2, 12, -i.local.z);
                half side = _Contour * edge;
                half bounce = saturate(.5 - .5*n.x);
                base += side * (.055 + .22*paint) * bounce * albedo;
                base *= 1 - side * (.40 - .34*height);
                return half4(base, _Opacity);
            }
            ENDCG
        }
    }
}
