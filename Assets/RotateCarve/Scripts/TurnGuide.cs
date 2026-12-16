using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;

namespace RotateCarve
{
    // A non-interactive trail starts at the grip and follows its actual turning circle.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class TurnGuide : MaskableGraphic
    {
        Board.Arm arm;
        float start;
        public void Bind(Board.Arm target)
        {
            arm = target;
            start = Time.unscaledTime;
            SetVerticesDirty();
        }
        void Update() => SetVerticesDirty();

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (arm == null) return;
            float t = Repeat((Time.unscaledTime - start) * .65f, 1);
            void Vertex(Vector2 p, Color32 tint) => vh.AddVert(new Vector3(p.x, -p.y, 0), tint, Vector2.zero);
            void Dot(Vector2 p, float r, Color32 tint)
            {
                int first = vh.currentVertCount;
                Vertex(p, tint);
                for (int j = 0; j <= 12; j++)
                {
                    Vertex(p + Board.Direction(j * Board.Tau / 12) * r, tint);
                    if (j > 0) vh.AddTriangle(first, first + j, first + j + 1);
                }
            }
            Color32 shadow = new(16, 55, 58, 205), light = new(255, 248, 209, 255);
            float reach = arm.Radius - WiperMesh.GripInset;
            Vector2 Point(float angle) => arm.Origin + Board.Direction(angle) * reach;
            var grip = Point(arm.Angle);
            void Ring(float radius, float width, Color32 tint)
            {
                for (int j = 0; j <= 48; j++)
                {
                    Vector2 dir = Board.Direction(j * Board.Tau / 48);
                    int k = vh.currentVertCount;
                    Vertex(grip + dir * (radius - width), tint);
                    Vertex(grip + dir * (radius + width), tint);
                    if (j == 0) continue;
                    vh.AddTriangle(k - 2, k - 1, k);
                    vh.AddTriangle(k, k - 1, k + 1);
                }
            }
            float radius = WiperMesh.GripRadius + 5 + 1.5f * Sin(t * Board.Tau);
            Ring(radius, 2.3f, shadow);
            Ring(radius, 1.25f, light);
            float a = arm.Angle + 24 / reach;
            for (int j = 0; j < 9; j++)
            {
                float r = 1.7f + 1.5f * Clamp01(1 - Abs(j - t * 11) * .6f);
                var p = Point(a + j * .118f);
                Dot(p, r + 1, shadow);
                Dot(p, r, light);
            }
            Vector2 axis = Board.Direction(a + 1.14f);
            Vector2 tip = Point(a + 1.14f);
            Vector2 tangent = Vector2.Perpendicular(axis);
            void Arrow(float size, Color32 tint)
            {
                int k = vh.currentVertCount;
                Vertex(tip + tangent * size, tint);
                Vertex(tip + (axis - tangent) * size * .8f, tint);
                Vertex(tip - (axis + tangent) * size * .8f, tint);
                vh.AddTriangle(k, k + 1, k + 2);
            }
            Arrow(8, shadow);
            Arrow(5, light);
        }
    }
}
