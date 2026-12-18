using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace RotateCarve
{
    // Shared vertex layout for the wipers and chain. Height above the grass is -Z.
    internal abstract class HardwareMesh
    {
        readonly List<Vector3> vertices = new();
        readonly List<Vector3> normals = new();
        readonly List<Color32> colors = new();
        readonly List<Vector2> surfaces = new();
        readonly List<int> indices = new();
        protected int Count => vertices.Count;

        protected void Vertex(Vector3 point, Vector3 normal, Color32 color, Vector2 surface)
        {
            vertices.Add(point);
            normals.Add(normal);
            colors.Add(color);
            surfaces.Add(surface);
        }

        protected void Triangle(int a, int b, int c)
        {
            indices.Add(a);
            indices.Add(b);
            indices.Add(c);
        }

        protected Mesh Finish(string name, bool dynamicMesh = false)
        {
            var mesh = new Mesh { name = name };
            if (dynamicMesh) mesh.MarkDynamic();
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetUVs(0, surfaces);
            mesh.SetTriangles(indices, 0);
            if (!dynamicMesh) mesh.UploadMeshData(true);
            return mesh;
        }

        protected static readonly Color32 Rubber = new(25, 35, 43, 255);
        protected static readonly Color32 Graphite = new(56, 78, 91, 255);
        protected static readonly Color32 Steel = new(196, 209, 217, 255);
        protected static readonly Color32 Enamel = new(255, 255, 255, 255);

        protected void Disc(float radius, float bottom, float top, float bevel, Color32 color, float x = 0, float y = 0)
            => Part(-radius, radius, radius, radius, bottom, top, bevel, color, 0, x, y);

        // Rounded rectangle spanning [left,right], with a rolled edge on its top face.
        protected void Part(float left, float right, float half, float corner, float bottom,
                  float top, float bevel, Color32 color, float rotation = 0, float x = 0, float y = 0)
        {
            Vector2 surface = new(color.Equals(Enamel) ? 1 : 0,
                                  color.Equals(Steel) ? 1 : color.Equals(Graphite) ? .6f : color.a == 254 ? .52f : 0);
            var turn = Quaternion.AngleAxis(rotation * Rad2Deg, Vector3.forward);
            int start = Count;
            bool circle = right - left == 2 * corner && half == corner;
            int count = circle ? (half < 2 ? 16 : 40) : 24;
            for (int i = 0; i < count; i++)
            {
                int side = i / 6;
                float a = circle ? i * Board.Tau / count : (side + i % 6 / 5f) * PI * .5f;
                Vector3 dir = turn * new Vector3(Cos(a), Sin(a), 0);
                Vector3 center = turn * new Vector3(side == 0 || side == 3 ? right - corner : left + corner,
                    side < 2 ? half - corner : corner - half, 0);
                var edge = center + dir * corner + new Vector3(x, y, 0);
                Vertex(edge + Vector3.back * bottom, dir, color, surface);
                for (int j = 0; j <= 3; j++)
                {
                    float angle = j * PI / 6;
                    Vector3 normal = dir * Cos(angle) + Vector3.back * Sin(angle);
                    Vertex(edge - dir * bevel + Vector3.back * (top - bevel) + normal * bevel, normal, color, surface);
                }
            }
            const int steps = 5;
            int cap = Count;
            Vector3 middle = turn * new Vector3((left + right) / 2, 0, 0) + new Vector3(x, y, 0);
            Vertex(middle + Vector3.back * top, Vector3.back, color, surface);
            Vertex(middle + Vector3.back * bottom, Vector3.forward, color, surface);
            for (int i = 0; i < count; i++)
            {
                int a = start + i * steps, b = start + (i + 1) % count * steps;
                Triangle(cap, b + steps - 1, a + steps - 1);
                Triangle(cap + 1, a, b);
                for (int j = 0; j < steps - 1; j++)
                {
                    Triangle(a + j, a + j + 1, b + j);
                    Triangle(b + j, a + j + 1, b + j + 1);
                }
            }
        }
    }

    // Local +X runs from the pivot to the tip.
    internal sealed class WiperMesh : HardwareMesh
    {
        // Keep the outer point of the curved knives at the end of the cutting radius.
        public const float GripRadius = 19f, KnifePlane = 4.65f;
        public const int RotorTeeth = 5;
        // Mean height of the standing tips, measured from the XY board.
        public const float GrassHeightScale = 1.02f, CanopyHeight = 57f * GrassHeightScale;
        // The enamel sits above the long grass, the lower casing inside it.
        public const float KnifeHeight = CanopyHeight * .705f;
        public const float BodyHalfWidth = Board.Rail * 1.25f, PivotRadius = Board.Hub * 1.25f;
        // Lift the drive housing separately from the cutting lips and knife plane.
        const float BodyBase = 2.6f, BodyTop = 12f;
        // Pick halfway from the cutting edge to the top of the rotor cap.
        public const float RotorTop = 15.48f, TouchPlane = (KnifePlane + RotorTop) * .5f;
        public const float GripInset = GripRadius - Board.Rail;
        public const int HeadCount = 12;
        // The finishing bar has its own head size and spacing.
        public const float MowerRadius = 16f, HeadSpacing = MowerRadius * 1.5f;
        public const float MowerWidth = (HeadCount - 1) * HeadSpacing + 2 * MowerRadius;

        // Lift the knife plane along the camera rays. The cutting edge keeps
        // its projected position and dimensions relative to the ground mask.
        public static void PlaceOnGrass(Transform model, Vector3 eye, Vector3 origin, float height, float scale, float depthScale)
        {
            float fraction = height / -eye.z;
            float width = scale * (1 - fraction);
            model.localPosition = Vector3.Lerp(origin, eye, fraction) + Vector3.forward * (KnifePlane * depthScale);
            model.localScale = new Vector3(width, width, depthScale);
        }

        // Axles run down the centre of the bar. The knives turn below its
        // underside (the highest point on a blade is 4.65 + .75).
        public Mesh BuildMower()
        {
            const float width = MowerWidth;
            Shadow(width, -HeadSpacing * .5f);
            Part(-3, width + 3, 7.5f, 3, 5.7f, 6.7f, .65f, Rubber);
            Part(-3, width + 3, 7, 3, 6.7f, 7.9f, .8f, Steel);
            Part(-3, width + 3, 5.9f, 3, 7.9f, 10, 1.4f, Enamel);
            for (int i = 0; i < HeadCount; i++)
            {
                float x = MowerRadius + i * HeadSpacing;
                // Adjacent paths overlap. Stagger their cutting planes so the
                // knives can pass each other without touching.
                Rotor(x, i * .73f, covered: true, drop: (i & 1) * 1.4f);
                Disc(4.25f, 10, 10.8f, .5f, Graphite, x);
                Disc(3.45f, 10.8f, 12, .85f, Steel, x);
                Part(-2.1f, 2.1f, .45f, .4f, 12, 12.15f, .1f, Rubber, .64f, x);
                if (i == HeadCount - 1) continue;
                float gap = x + HeadSpacing * .5f;
                for (int j = -1; j <= 1; j++)
                    Part(-2.9f, 2.9f, .88f, .8f, 10, 10.4f, .25f, Graphite,
                        1.04f, gap + j * 4);
            }
            return Finish("Finishing mower");
        }

        public Mesh Build(float length, bool includeHub = true)
        {
            float gripX = length - GripInset;
            // Project the shadow just below the knives, where compressed grass
            // can receive it. A patch below the housing would be buried in grass.
            Shadow(gripX, BodyHalfWidth, KnifePlane - 1.2f);
            Lip(gripX, 1);
            Lip(gripX, -1);
            Part(0, gripX, 5.85f, 2, BodyBase, 6.25f, .72f, Graphite);
            Part(0, gripX, 5.54f, 1.9f, 6.18f, 7.22f, .44f, Steel);
            Part(0, gripX, 5.08f, 1.8f, 7.18f, BodyTop, 1.35f, Enamel);
            // Cluster the vents between the two bearings, even on short arms.
            int vents = Clamp(FloorToInt((gripX - 21) / 6), 1, 5);
            for (int i = 0; i < vents; i++)
            {
                float x = (gripX + 2) * .5f + (i - (vents - 1) * .5f) * 5.3f;
                Part(-2.7f, 2.7f, .75f, .7f, BodyTop - .08f, BodyTop + .2f, .16f, Graphite, .85f, x);
            }
            Rotor(gripX);
            if (includeHub)
            {
                // A flared foot, machined collar and recessed seat under the enamel.
                Disc(PivotRadius + .8f, .1f, 3.7f, .72f, Rubber);
                Disc(PivotRadius, 3.65f, 5.1f, .55f, Steel);
                Disc(PivotRadius - .75f, 5f, 7.4f, .48f, Graphite);
                Disc(PivotRadius - .5f, 7.3f, 12.3f, 1.28f, Enamel);
                Disc(8.05f, 12.2f, 12.85f, .36f, Graphite);
                Disc(7.15f, 12.8f, 15.1f, 1.55f, Steel);
                Part(-5.08f, 5.08f, .91f, .85f, 15.06f, 15.26f, .15f, Rubber, .64f);
            }
            return Finish("Rotary mower " + length);
        }

        void Rotor(float x, float phase = 0, bool covered = false, float drop = 0)
        {
            // Each swept blade has a cambered back, a polished bevel and a dark underside.
            // The shader turns just these vertices around x without a draw call per knife.
            const int steps = 12, sides = 5;
            int teeth = covered ? 3 : RotorTeeth;
            for (int blade = 0; blade < teeth; blade++)
            {
                int first = Count;
                for (int i = 0; i <= steps; i++)
                {
                    float t = (float)i / steps;
                    float a = phase + blade * Board.Tau / teeth + (covered ? .88f : .70f) * t * t;
                    float radius = Lerp(4.2f, covered ? MowerRadius : GripRadius, t);
                    float width = .05f + (1 - t * t) * (3.1f + 1.3f * Sin(t * PI));
                    // Broader shoulders, with the tip raked down into the canopy.
                    if (!covered) width = .12f + (1 - t * t * t) * (3.14f + 1.95f * Sin(t * PI));
                    float rake = covered ? 0 : 1.65f * t * t;
                    Vector3 radial = new(Cos(a), Sin(a), 0);
                    Vector3 tangent = new(-radial.y, radial.x, 0);
                    Vector3 center = new Vector3(x, 0, -KnifePlane + drop + rake) + radial * radius;
                    void Edge(float offset, float height, float slope, byte shade)
                    {
                        var normal = (Vector3.back + tangent * slope).normalized;
                        Vertex(center + tangent * (offset * width) + Vector3.back * height,
                            normal, new Color32(shade, shade, 255, 255), new Vector2(x, -2));
                    }
                    Edge(-1, -.38f, -4, 75);
                    Edge(-1, .22f, -.75f, 175);
                    Edge(-.48f, .75f, -.16f, covered ? (byte)215 : (byte)195);
                    Edge(.57f, .61f, .15f, 240);
                    Edge(1, -.20f, .88f, 255);
                    if (i == 0) continue;
                    for (int j = 0; j < sides; j++)
                    {
                        int prev = first + (i - 1) * sides;
                        int b = prev + j, c = prev + (j + 1) % sides;
                        Triangle(b, c, b + sides);
                        Triangle(c, c + sides, b + sides);
                    }
                }
            }
            Disc(6.65f, .12f, 4.55f, .7f, Graphite, x);
            Disc(7.2f, 4.55f, 6.25f, .64f, Steel, x);
            if (covered) return;
            Disc(8.35f, 6.24f, 9.85f, .72f, Graphite, x);
            Disc(8.15f, 9.8f, 10.65f, .36f, Steel, x);
            Disc(7.9f, 10.58f, 12.85f, 1.15f, Enamel, x);
            Disc(5.15f, 12.8f, 13.28f, .32f, Rubber, x);
            Disc(4.5f, 13.25f, 14.78f, .92f, Enamel, x);
            Disc(2.05f, 14.72f, RotorTop, .55f, Steel, x);
        }

        void Lip(float length, int side)
        {
            // Cross section measured from the central rail. Negative Z is up.
            const float r = BodyHalfWidth;
            Vector2[] profile = { new(1.6f, 4.2f), new(4.75f, 3.55f), new(r - .78f, 2.1f),
                new(r, .36f), new(r, 0), new(r - .82f, .23f), new(1.6f, 1.15f) };
            for (int i = 0; i < profile.Length; i++)
            {
                var a = profile[i];
                var b = profile[(i + 1) % profile.Length];
                var normal = new Vector3(0, side * (a.y - b.y), a.x - b.x).normalized;
                int k = Count;
                void Point(float x, Vector2 p)
                {
                    Vertex(new Vector3(x, side * p.x, -p.y), normal, Steel, new Vector2(x / length, -1));
                }
                Point(3, a); Point(3, b); Point(length - 2, b); Point(length - 2, a);
                Triangle(k, k + 2 - side, k + 2);
                Triangle(k, k + 2, k + 2 + side);
            }
        }

        // A ground plane patch for the soft contact shadow. The shader receives the capsule sizes.
        void Shadow(float length, float radius, float height = -.1f)
        {
            var dims = new Vector2(length, radius);
            var tint = new Color32(0, 0, 0, 0);
            float margin = GripRadius + 13;
            Vertex(new Vector3(-margin, -margin, -height), Vector3.back, tint, dims);
            Vertex(new Vector3(-margin, margin, -height), Vector3.back, tint, dims);
            Vertex(new Vector3(length + margin, margin, -height), Vector3.back, tint, dims);
            Vertex(new Vector3(length + margin, -margin, -height), Vector3.back, tint, dims);
            Triangle(0, 1, 2);
            Triangle(0, 2, 3);
        }

    }
}
