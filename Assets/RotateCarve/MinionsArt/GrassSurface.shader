// Minions Art GrassSurface, BIRP. Use vertex tinting in the unlit puzzle scene.
// Read the package triangle buffer on Metal as well as Direct3D.
Shader "RotateCarve/MinionsArt/GrassSurface"
{
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct DrawVertex
            {
                float3 positionWS; // The position in world space
                float2 uv;
            };

            // A triangle on the generated mesh
            struct DrawTriangle
            {
                float3 normalOS;
                float3 diffuseColor;
                DrawVertex vertices[3]; // The three points on the triangle
            };

            StructuredBuffer<DrawTriangle> _DrawTriangles;
            float4 _GS_BottomTint;
            struct Output
            {
                float4 position : SV_POSITION;
                half3 color : COLOR;
                half cutEnd : TEXCOORD0;
            };

            Output vert(uint vertexID : SV_VertexID)
            {
                DrawTriangle tri = _DrawTriangles[vertexID / 3];
                DrawVertex input = tri.vertices[vertexID % 3];
                Output o;
                o.position = UnityWorldToClipPos(input.positionWS);
                bool cut = input.uv.y >= 2;
                // Stem UVs are 0..1 for tall, 2..3 for final stubble, 4..5 for the first cut.
                bool firstCut = input.uv.y >= 4;
                float t = input.uv.y - (firstCut ? 4 : cut ? 2 : 0);
                o.cutEnd = firstCut ? t : 0;
                float3 tip = tri.diffuseColor;
                float3 root = cut ? tip * (firstCut ? .51 : .69) : _GS_BottomTint.rgb * .10 + tip * .115;
                float diffuse = abs(dot(tri.normalOS, float3(-.54, .56, -.63)));
                float light = cut ? .96 + .14 * diffuse : .72 + .36 * diffuse;
                float edge = 1 + (cut ? .055 : .14) * (1 - 2 * input.uv.x);
                float3 sun = cut ? tip * 1.09 : tip * 1.14 + .062;
                o.color = lerp(root, sun, cut ? t : t * (1.29 - .29 * t)) * light * edge;
                return o;
            }

            half4 frag(Output i) : SV_Target
            {
                half bevel = smoothstep(.88, 1, i.cutEnd);
                return half4(i.color * (1 + half3(.24, .17, .10) * bevel), 1);
            }
            ENDCG
        }
    }
}
