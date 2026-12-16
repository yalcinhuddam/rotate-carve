using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace RotateCarve
{
    // Shared vertex layout for the wipers and chain. Height above the paint is -Z.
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
        // Visual only. Inset the pad so its far edge stays at the old cap's reach.
        public const float GripRadius = 9.5f;
        public const float GripInset = GripRadius - Board.Rail;

        public Mesh Build(float length, bool includeHub = true)
        {
            float r = Board.Rail, hub = Board.Hub;
            float gripX = length - GripInset;
            Shadow(length, r);
            // The two outer lips meet the paint at the limits of the collision capsule.
            Part(0, length, 1.95f, 1, .25f, 1.65f, .3f, Graphite);
            Lip(length, 1);
            Lip(length, -1);
            Part(0, length, 1.85f, 1, 1.55f, 3.35f, .52f, Enamel);
            for (int i = 1; i <= 3; i++)
            {
                float x = Lerp(hub, gripX - GripRadius, i * .25f);
                Disc(1.7f, 3.05f, 3.5f, .22f, Graphite, x);
                Disc(1.48f, 3.46f, 4, .48f, Steel, x);
                Part(-.88f, .88f, .22f, .18f, 3.99f, 4.06f, .05f, Rubber, .4f, x);
                Part(-.88f, .88f, .22f, .18f, 3.99f, 4.08f, .05f, Rubber, .4f + PI * .5f, x);
            }

            Grip(gripX);

            // Only the first blade owns the shared screw.
            if (!includeHub) return Finish("Scraper extension " + length);

            // Stepped pivot, enamel bezel and slotted fastener.
            Disc(hub, 0, 3.1f, .85f, Rubber);
            Disc(hub - .45f, 3, 5.3f, .88f, Enamel);
            Disc(6.05f, 5.25f, 5.58f, .26f, Graphite);
            Disc(5.5f, 5.5f, 7.1f, 1.25f, Steel);
            Part(-4.3f, 4.3f, .66f, .58f, 7.08f, 7.2f, .1f, Rubber, .64f);

            return Finish("Double-sided scraper " + length);
        }

        void Grip(float x)
        {
            const int sides = 40;
            var center = new Vector3(x, 0, 0);
            var ivory = new Color32(255, 251, 232, 255);
            int previous = -1;
            // Revolve the profile from the outer skirt down into the finger cup.
            // The enamel weight lets the recess stay darker in every selection state.
            void Ring(float radius, float height, float tilt, float enamel, bool stripe = false)
            {
                int first = Count;
                float radial = Sin(tilt * Deg2Rad), up = Cos(tilt * Deg2Rad);
                for (int i = 0; i < sides; i++)
                {
                    float angle = i * Board.Tau / sides;
                    var dir = new Vector3(Cos(angle), Sin(angle), 0);
                    Vertex(center + dir * radius + Vector3.back * height,
                        dir * radial + Vector3.back * up, stripe ? ivory : Rubber, new Vector2(enamel, 0));
                    if (previous < 0) continue;
                    int next = (i + 1) % sides;
                    Triangle(previous + i, first + i, previous + next);
                    Triangle(previous + next, first + i, first + next);
                }
                previous = first;
            }

            Ring(GripRadius, .15f, 90, .15f);
            Ring(GripRadius, 4.65f, 90, .85f);
            Ring(9.15f, 5.65f, 48, 1);
            Ring(8.35f, 6.1f, 12, 1);
            Ring(7.7f, 6.15f, 0, 1);
            Ring(7.5f, 6.15f, 0, 0, true);
            Ring(6.25f, 6.15f, 0, 0, true);
            Ring(6.05f, 6.1f, -22, .9f);
            Ring(5.55f, 5.65f, -55, .58f);
            Ring(4.6f, 4.65f, -34, .78f);
            Ring(2.8f, 4.05f, -12, .94f);
            int middle = Count;
            Vertex(center + Vector3.back * 3.8f, Vector3.back, Rubber, Vector2.right);
            for (int i = 0; i < sides; i++)
                Triangle(middle, previous + (i + 1) % sides, previous + i);
        }

        void Lip(float length, int side)
        {
            // Cross section measured from the central rail. Negative Z is up.
            float r = Board.Rail;
            Vector2[] profile = { new(1.3f, 1.84f), new(3.8f, 1.32f), new(r - .58f, .88f),
                new(r, .22f), new(r, 0), new(r - .7f, .16f), new(1.3f, .75f) };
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
        void Shadow(float length, float radius)
        {
            var dims = new Vector2(length, radius);
            var tint = new Color32(0, 0, 0, 0);
            float margin = Board.Hub + 9;
            Vertex(new Vector3(-margin, -margin, .1f), Vector3.back, tint, dims);
            Vertex(new Vector3(-margin, margin, .1f), Vector3.back, tint, dims);
            Vertex(new Vector3(length + margin, margin, .1f), Vector3.back, tint, dims);
            Vertex(new Vector3(length + margin, -margin, .1f), Vector3.back, tint, dims);
            Triangle(0, 1, 2);
            Triangle(0, 2, 3);
        }

    }
}
