using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace RotateCarve
{
    // Attached and falling strips share a single dynamic mesh in board space.
    internal sealed class PaintCurls
    {
        const int Rows = 16, Columns = 10, Stride = Rows + 1 + 3;
        const int SheetVertices = (Columns + 1) * (Rows + 1);
        const int MaxFalling = 24;
        const float ReleaseDelay = .2f;
        const float RadiusScale = .88f;

        sealed class Roll
        {
            public int first = -1;
            public float middle, width, start, born, regrowAt;
        }

        sealed class Falling
        {
            public readonly Vector3[] vertices = new Vector3[SheetVertices];
            public readonly Vector2[] uv = new Vector2[SheetVertices];
            public readonly Color32[] colors = new Color32[SheetVertices];
            public Vector3 center, velocity, axis;
            public float released, spin;
        }

        readonly Mesh mesh = new() { name = "Lifted paint" };
        readonly MeshRenderer renderer;
        readonly Material material;
        readonly List<Vector3> points = new(6400);
        readonly List<Vector2> uv = new(6400);
        readonly List<Color32> colors = new(6400);
        readonly List<int> triangles = new(32000);
        readonly List<Roll> rolls = new();
        readonly Falling[] falling = new Falling[MaxFalling];
        int count, pieces;
        Board.Arm arm;
        int blade;
        Transform model;
        int direction;
        float angle, travel, lastMove, step, nextDrop;
        bool dirty, restart;
        Matrix4x4 pose;
        Vector3 tangent;

        public PaintCurls(Transform root, int layer, Shader shader, Texture paint)
        {
            mesh.MarkDynamic();
            var item = new GameObject("Paint curls", typeof(MeshFilter), typeof(MeshRenderer));
            item.layer = layer;
            item.transform.SetParent(root, false);
            item.GetComponent<MeshFilter>().sharedMesh = mesh;
            material = new Material(shader) { mainTexture = paint };
            renderer = item.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.enabled = false;
        }

        public void Sweep(Board.Arm source, int bladeIndex, Transform bladeModel, float from, float to, int fresh)
        {
            int sign = to > from ? 1 : -1;
            float now = Time.unscaledTime;
            if (fresh == 0)
            {
                // Sub-pixel drags may not cross a new cell every frame. Let the existing
                // roll move with the edge, without feeding it more paint or extending its life.
                if (source == arm && direction == sign && Abs(to - from) * arm.Radius < 1)
                    angle = to;
                return;
            }
            if (source != arm || direction != sign || now - lastMove >= ReleaseDelay || Abs(from - angle) > .001f)
            {
                restart = true;
                travel = 0;
            }
            arm = source;
            blade = bladeIndex;
            model = bladeModel;
            angle = to;
            direction = sign;
            // Limit growth on partially overlapping sweeps to the paint actually removed.
            travel += Min(Abs(to - from), 2f * fresh / (arm.Radius * arm.Radius));
            lastMove = now;
            dirty = true;
        }

        public void Clear()
        {
            renderer.enabled = false;
            arm = null;
            model = null;
            count = pieces = 0;
            dirty = restart = false;
        }

        void BeginRolls()
        {
            nextDrop = 0;
            float start = Board.Hub + 1;
            // Leave a little space between curls without widening the remaining rolls.
            int fullCount = Max(3, RoundToInt((arm.Radius - start) / 13));
            pieces = Max(3, fullCount - 1);
            float span = arm.Radius - 3 - start;
            step = span / fullCount;
            float left = start;
            for (int i = 0; i < pieces; i++)
            {
                float split = i == pieces - 1 ? 0 : .26f * Sin(2.44f * i + arm.Radius);
                float right = start + span * (i + 1 + split) / pieces;
                if (i == rolls.Count) rolls.Add(new Roll());
                var roll = rolls[i];
                roll.middle = (left + right) * .5f;
                roll.width = (right - left) * pieces / fullCount;
                roll.first = -1;
                roll.start = roll.regrowAt = 0;
                left = right;
            }
        }

        public bool Render(PaintMask mask, float now)
        {
            if (arm == null && count == 0) return false;
            bool stop = arm == null || arm.Done || arm.BladeAngle(blade) != angle || now - lastMove >= ReleaseDelay || !model;
            var nextPose = stop ? Matrix4x4.identity : renderer.transform.worldToLocalMatrix * model.localToWorldMatrix;
            if (!stop && !dirty && count == 0 && pose == nextPose) return false;

            // Detach from the last displayed pose, before moving or hiding the scraper.
            if (stop || restart)
            {
                for (int i = 0; i < pieces; i++) Drop(rolls[i], now);
                pieces = 0;
                if (stop) arm = null;
                else BeginRolls();
            }
            Vector2 axis = Board.Direction(angle);
            Vector2 forward = Vector2.Perpendicular(axis) * direction;
            // Shed one roll at a time on fresh paint. Age lets the slower inner rolls
            // take their turn even when the scraper is moving very slowly.
            Roll candidate = null;
            float best = 1;
            for (int i = 0; i < pieces; i++)
            {
                var roll = rolls[i];
                bool gap = mask.IsCleared(arm.Origin + axis * roll.middle + forward * (Board.Rail + 3));
                if (gap || now < roll.regrowAt)
                {
                    Drop(roll, now);
                    roll.start = travel;
                    continue;
                }
                if (!dirty || roll.first < 0 || now < nextDrop) continue;
                float age = now - roll.born;
                float length = (travel - roll.start) * roll.middle;
                float score = age / .55f + length / 24f;
                if (age >= .08f && score >= best)
                {
                    candidate = roll;
                    best = score;
                }
            }
            if (candidate != null)
            {
                Drop(candidate, now);
                candidate.start = travel;
                // Leave a visible gap before new paint curls up in the same spot.
                float variation = Sin(candidate.middle + now * 8);
                candidate.regrowAt = now + .105f + .025f * variation;
                nextDrop = now + .12f + .035f * variation;
            }
            dirty = restart = false;

            points.Clear(); uv.Clear(); colors.Clear(); triangles.Clear();
            pose = nextPose;
            tangent = new Vector3(forward.x, -forward.y, 0);
            for (int i = 0; i < pieces; i++)
            {
                var roll = rolls[i];
                float distance = (travel - roll.start) * roll.middle;
                float size = Sqrt(Clamp01(distance / (11 + i % 3 * 3)));
                float radius = (3 + .75f * Sin(i * 4.1f + .13f * distance)) * size * Sqrt(roll.width / step) * RadiusScale;
                if (radius < .18f) continue;
                if (roll.first < 0) roll.born = now;
                roll.first = points.Count;
                Strip(roll.middle, roll.width, radius, size, i, axis, forward);
            }
            DrawFalling(now);

            mesh.Clear();
            renderer.enabled = points.Count > 0;
            if (renderer.enabled)
            {
                mesh.SetVertices(points);
                mesh.SetUVs(0, uv);
                mesh.SetColors(colors);
                mesh.SetTriangles(triangles, 0);
            }
            return true;
        }

        void Drop(Roll roll, float now)
        {
            int first = roll.first;
            roll.first = -1;
            if (first < 0 || count == MaxFalling) return;
            var flake = falling[count] ??= new Falling();
            count++;
            flake.released = now;
            flake.center = (points[first] + points[first + Columns * Stride + Rows]) * .5f;
            flake.axis = (points[first + Columns * Stride] - points[first]).normalized;
            float variation = Sin(roll.middle * 1.73f + now * 7);
            flake.velocity = tangent * (39 + 13 * variation) + new Vector3(22 * variation, 26, 0);
            flake.spin = (variation < 0 ? -1 : 1) * (240 + 125 * Abs(variation));

            // Freeze the actual curled surface and paint UVs, leaving the contact shadow behind.
            int dst = 0;
            for (int j = 0; j <= Columns; j++)
                for (int row = 0; row <= Rows; row++)
                {
                    int src = first + j * Stride + row;
                    flake.vertices[dst] = points[src] - flake.center;
                    flake.uv[dst] = uv[src];
                    flake.colors[dst++] = colors[src];
                }
        }

        void DrawFalling(float now)
        {
            for (int i = count - 1; i >= 0; i--)
            {
                var f = falling[i];
                float t = now - f.released;
                Vector3 p = f.center + f.velocity * t;
                p.y -= 390 * t * t;
                if (p.y < -Board.Height - 25 || t > 1.2f)
                {
                    falling[i] = falling[--count];
                    falling[count] = f;
                    continue;
                }
                // Lift away from the board, then tumble independently of subsequent turns.
                p.z -= 16 * (1 - Exp(-14 * t));
                var rotation = Quaternion.AngleAxis(f.spin * t * .48f, Vector3.forward)
                    * Quaternion.AngleAxis(f.spin * t, f.axis);
                var transform = Matrix4x4.TRS(p, rotation, Vector3.one);
                for (int k = 0; k < SheetVertices; k++)
                {
                    points.Add(transform.MultiplyPoint3x4(f.vertices[k]));
                    uv.Add(f.uv[k]);
                    colors.Add(f.colors[k]);
                    if (k > Rows && k % (Rows + 1) != 0) Quad(points.Count - 1, Rows + 1);
                }
            }
        }

        void Strip(float middle, float width, float radius, float size, int seed, Vector2 axis, Vector2 forward)
        {
            // A lifted sheet starts flat on the paint, curves back over the lip, then turns inward.
            for (int j = 0; j <= Columns; j++)
            {
                float u = j / (float)Columns;
                float wave = Sin(seed * 6.7f + j * 1.74f);
                float torn = .65f * wave + .38f * Cos(j * 4.72f + seed);
                float edge = Sin(PI * u);
                float r = radius * (.77f + .23f * edge + .06f * wave);
                float arc = (1.15f + 3.8f * size) * (.84f + .16f * edge) + .35f * torn;
                float baseY = Board.Rail + 1.95f + .52f * torn;
                float x = middle + (u - .5f) * width;
                int index = points.Count;
                for (int row = 0; row <= Rows; row++)
                {
                    float t = row / (float)Rows;
                    float a = t * arc;
                    float along = x + (.5f - u) * t * (2.8f + 1.6f * Sin(seed + a)) + .35f * torn * t;
                    float y = baseY - r * Sin(a);
                    float height = .06f + r * (1 - Cos(a)) + .22f * t * wave * size;
                    Vector2 source = arm.Origin + axis * along + forward * (baseY - a * r);
                    float light = .76f - .24f * Cos(a) - .13f * Sin(a) + .055f * wave;
                    if (row == Rows) light += .16f;
                    points.Add(pose.MultiplyPoint3x4(new Vector3(along, -direction * y, -height)));
                    uv.Add(new Vector2(source.x / Board.Width, 1 - source.y / Board.Height));
                    colors.Add(new Color(light, light, light, 1));
                    if (j > 0 && row > 0) Quad(index + row);
                }

                // Soft contact shadow on the still-painted side, beneath this strip.
                int shadow = points.Count;
                for (int k = 0; k < 3; k++)
                {
                    float y = baseY + (k - .5f) * r * 1.35f;
                    points.Add(pose.MultiplyPoint3x4(new Vector3(x + .6f, -direction * y - .65f, .05f)));
                    uv.Add(Vector2.zero);
                    colors.Add(new Color(.19f, .09f, .025f, k == 1 ? .46f * size * (.4f + .6f * edge) : 0));
                    if (j > 0 && k > 0) Quad(shadow + k);
                }
            }
        }

        void Quad(int i, int stride = Stride)
        {
            int prev = i - stride;
            triangles.Add(prev - 1); triangles.Add(prev); triangles.Add(i);
            triangles.Add(prev - 1); triangles.Add(i); triangles.Add(i - 1);
        }

        public void Dispose()
        {
            Object.Destroy(material);
            Object.Destroy(mesh);
        }
    }
}
