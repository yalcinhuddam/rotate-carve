using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;

namespace RotateCarve
{
    // One dynamic mesh for all airborne leaves. Only impact sparks stay in UI space.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class Chips : MaskableGraphic
    {
        internal System.Func<Vector2, Vector2> Project;
        struct Clipping
        {
            public Vector3 pos, velocity;
            public Vector2 root;
            public float scale, angle, spin, tilt, curl;
        }
        const int Capacity = 1024;
        const int LeafVertices = 6, LeafIndices = 12;
        readonly Clipping[] clippings = new Clipping[Capacity];
        readonly Vector3[] vertices = new Vector3[Capacity * LeafVertices];
        readonly Vector2[] roots = new Vector2[Capacity * LeafVertices];
        readonly Color32[] colors = new Color32[Capacity * LeafVertices];
        readonly int[] triangles = new int[Capacity * LeafIndices];
        Mesh mesh;
        Camera fieldCamera;
        GrassField field;
        internal void Bind(GrassField grass, Camera camera)
        {
            fieldCamera = camera;
            field = grass;
            mesh = field.Debris;
            // Two spans give each clipping a crease as it tumbles.
            for (int i = 0; i < Capacity * 2; i++)
            {
                int j = i * 6, k = i / 2 * LeafVertices + i % 2 * 2;
                triangles[j] = k; triangles[j + 1] = k + 1; triangles[j + 2] = k + 2;
                triangles[j + 3] = k + 2; triangles[j + 4] = k + 1; triangles[j + 5] = k + 3;
            }
            mesh.vertices = vertices;
            mesh.bounds = new Bounds(new Vector3(Board.Width / 2, -Board.Height / 2, -60),
                new Vector3(Board.Width + 220, Board.Height + 220, 180));
        }
        readonly bool[] clean = new bool[Board.Width * Board.Height];
        int count;
        float flash = -1;
        Vector2 origin;
        public void Clear()
        {
            System.Array.Clear(clean, 0, clean.Length);
            count = 0; flash = -1;
            mesh.SetTriangles(triangles, 0, 0, 0, false);
            SetVerticesDirty();
        }
        public void Spark(Vector2 p)
        {
            flash = Time.unscaledTime; origin = p;
        }
        public int Sweep(Board.Arm t, float from, float to)
        {
            Vector3 eye = fieldCamera.transform.position;
            bool trial = field.CutTrial;
            int armCapacity = trial ? 848 : 512;
            float rotorRate = trial ? .145f : .068f;
            float railRate = trial ? .041f : .016f;
            float radius = t.CutRadius;
            float tipSpeed = Abs(to - from) * radius / Max(1, Time.unscaledDeltaTime * 60);
            int fresh = 0, n = CeilToInt(Abs(to - from) * radius);
            for (int j = 0; j < n; j++)
            {
                float angle = Lerp(from, to, (j + .5f) / n);
                var v = Board.Direction(angle);
                Vector2 tangent = Vector2.Perpendicular(v) * Sign(to - from);
                for (float r = Board.Hub; r < radius; r++)
                {
                    var p = t.Origin + v * r;
                    if (p.x < 0 || p.x >= Board.Width || p.y < 0 || p.y >= Board.Height) continue;
                    int index = (int)p.x + Board.Width * (int)p.y;
                    if (clean[index]) continue;
                    clean[index] = true; fresh++;
                    // Thin the spray gradually instead of filling the pool in
                    // one burst and starving later cutters of flying grass.
                    float radial = r - (t.Radius - WiperMesh.GripInset);
                    bool rotor = Abs(radial) < WiperMesh.GripRadius;
                    float room = 1 - (float)count / armCapacity;
                    if (room <= 0 || Random.value >= room * (rotor ? rotorRate : railRate)) continue;
                    float kick = Clamp01(tipSpeed * r / (radius * 12));
                    Vector2 speed = v * Random.Range(-60, 75) - tangent * Random.Range(25, 95) * (.7f + kick);
                    if (trial) speed -= tangent * Random.Range(20, 53);
                    if (!rotor)
                    {
                        float loft = trial ? Random.Range(156, 244) : Random.Range(122, 217);
                        Toss(eye, p, speed, loft, offset: tangent * Board.Rail);
                        continue;
                    }

                    // Throw cut tips along the spinning tooth's tangent, even
                    // when the carrier sweeps backwards through fresh grass.
                    float reach = Sqrt(WiperMesh.GripRadius * WiperMesh.GripRadius - radial * radial);
                    Vector2 rim = v * radial + tangent * reach;
                    speed += Vector2.Perpendicular(rim) * Random.Range(2f, 5f);
                    bool high = Random.value < (trial ? .39f : .27f);
                    float lift = high ? Random.Range(225, 292) : Random.Range(148, 208);
                    float length = high ? Random.Range(3.5f, 5.1f) : Random.Range(1.8f, 3.7f);
                    if (trial)
                    {
                        lift *= 1.12f;
                        length *= 1.22f;
                    }
                    Toss(eye, p, speed, lift, length, tangent * reach);
                }
            }
            return fresh;
        }

        public void ComboBurst(Board.Arm arm, int combo)
        {
            // Spread the bonus spray across all blades. Leave room in the shared
            // mesh for the finishing mower, even with six simultaneous cutters.
            int amount = Min(88, 40 + combo * 8);
            Vector3 eye = fieldCamera.transform.position;
            for (int i = 0; i < amount && count < Capacity - 160; i++)
            {
                Vector2 axis = Board.Direction(arm.BladeAngle(i % arm.Blades));
                Vector2 tangent = Vector2.Perpendicular(axis) * (arm.ReverseNext ? -1 : 1);
                Vector2 p = arm.Origin + axis * Random.Range(Board.Hub, arm.Radius);
                Vector2 speed = axis * Random.Range(-95, 100) - tangent * Random.Range(-38, 155);
                Toss(eye, p, speed, Random.Range(160, 295), Random.Range(3.1f, 6.4f));
            }
        }

        public int MowRow(PaintMask mask)
        {
            Rect view = field.Viewport;
            float y = field.CutLine;
            if (y < view.yMin || y > view.yMax) return 0;
            const int heads = WiperMesh.HeadCount;
            float scale = view.width / WiperMesh.MowerWidth;
            Vector3 eye = fieldCamera.transform.position;
            // The longer fall from the canopy keeps more cuttings in flight.
            bool trial = field.CutTrial;
            int samples = Clamp(RoundToInt(Time.unscaledDeltaTime * (trial ? 2350 : 1850)), heads, 144);
            // Spread the remaining slots across the bar when a dense burst is still airborne.
            if (trial) samples = Min(samples, Capacity - count);
            int fresh = 0;
            for (int i = 0; i < samples; i++)
            {
                // Sample every head across the advancing edge. Throw cuttings
                // in a fan behind each axle, with a lighter spray on the second cut.
                float offset = (i + Random.value) * WiperMesh.MowerWidth / samples;
                float axle = Clamp(RoundToInt((offset - WiperMesh.MowerRadius) / WiperMesh.HeadSpacing), 0, heads - 1);
                float side = (offset - (WiperMesh.MowerRadius + axle * WiperMesh.HeadSpacing)) / WiperMesh.MowerRadius;
                float x = view.xMin + offset * scale;
                var p = new Vector2(x, y);
                Vector2 cut = field.CutPoint(p);
                bool shortGrass = cut.x >= 0 && cut.x < Board.Width && cut.y >= 0 && cut.y < Board.Height && mask.IsCleared(cut);
                if (shortGrass && Random.value > (trial ? .65f : .42f)) continue;
                fresh++;
                if (count >= Capacity) continue;
                float lateral = side * 165 + Random.Range(-85, 65);
                // Mix a close spray of small tips with longer, higher arcs.
                bool high = Random.value < .36f;
                float lift = high ? Random.Range(205, 300) : Random.Range(105, 195);
                float length = high ? Random.Range(4.6f, 7.4f) : Random.Range(2f, 4.6f);
                if (shortGrass)
                {
                    lift *= trial ? .78f : .65f;
                    length *= trial ? .7f : .5f;
                }
                Toss(eye, p, new Vector2(lateral, Random.Range(-130, 35)), lift, length, mower: true);
            }
            return fresh;
        }

        void Toss(Vector3 eye, Vector2 p, Vector2 speed, float lift, float length = 0, Vector2 offset = default, bool mower = false)
        {
            // Launch at the leading edge, but sample colour at the cut root.
            Vector2 edge = p + offset;
            float height = mower ? WiperMesh.CanopyHeight : WiperMesh.KnifeHeight;
            Vector3 hit = Vector3.Lerp(new Vector3(edge.x, -edge.y, 0), eye, height / -eye.z);
            float size = length > 0 ? length : Random.Range(1.35f, 3.1f);
            if (field.CutTrial && length == 0) size *= 1.28f;
            clippings[count++] = new Clipping
            {
                root = mower ? p : field.GrassRoot(p),
                pos = hit,
                velocity = new Vector3(speed.x, -speed.y, -lift),
                scale = size,
                curl = length > 0 ? Random.Range(.25f, .65f) : 0,
                angle = Random.value * Board.Tau,
                spin = Random.Range(-16f, 16f),
                tilt = Random.value * PI
            };
        }
        // The board sweeps in Update. Upload its newest cuttings before this
        // frame is drawn so the spray stays against the moving teeth.
        void LateUpdate()
        {
            if (count > 0) Advance(Min(Time.unscaledDeltaTime, .05f));
            if (flash < 0) return;
            if (Time.unscaledTime - flash > .43f) flash = -1;
            SetVerticesDirty();
        }

        void Advance(float dt)
        {
            int i = 0;
            while (i < count)
            {
                ref var f = ref clippings[i];
                if (f.curl > 0)
                {
                    // Air resistance slows the initial sideways kick before landing.
                    float drag = 1 / (1 + 3 * dt);
                    f.velocity.x *= drag;
                    f.velocity.y *= drag;
                }
                f.velocity.z += 1170 * dt;
                f.pos += f.velocity * dt;
                if (f.pos.z >= 0) { f = clippings[--count]; continue; }
                f.angle += f.spin * dt;
                f.tilt += dt * 14;
                float size = f.scale * Clamp01(-f.pos.z / (f.curl > 0 ? 16 : 8));
                Vector3 axis = new Vector3(Cos(f.angle), Sin(f.angle), 0);
                Vector3 side = new Vector3(-axis.y, axis.x, 0);
                Vector3 u = axis * size;
                Vector3 across = side * Cos(f.tilt) + Vector3.forward * Sin(f.tilt);
                Vector3 v = across * size * (f.curl > 0 ? .32f : .55f);
                int k = LeafVertices * i++;
                for (int j = 0; j < LeafVertices; j++) roots[k+j] = f.root;
                vertices[k] = f.pos - u - v;
                vertices[k+1] = f.pos - u + v;
                Vector3 crease = f.pos + Vector3.Cross(u, across) * f.curl;
                vertices[k+2] = crease - v;
                vertices[k+3] = crease + v;
                vertices[k+4] = f.pos + u - .5f * v;
                vertices[k+5] = f.pos + u * 1.55f + v * (f.curl > 0 ? .15f : 1);
                float light = .5f + .5f * Cos(f.tilt);
                Color tint = Color.Lerp(new Color32(55, 119, 12, 255), new Color32(121, 197, 61, 255), light);
                Color tip = Color.Lerp(tint, new Color32(207, 246, 132, 255), f.curl > 0 ? .8f : .56f);
                if (f.curl > 0) tint = Color.Lerp(new Color32(24, 87, 15, 255), tint, .55f);
                colors[k] = colors[k+1] = tint;
                colors[k+2] = colors[k+3] = Color.Lerp(tint, tip, .45f);
                colors[k+4] = colors[k+5] = tip;
            }
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, roots);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0, count * LeafIndices, 0, false);
        }

        void Vertex(VertexHelper vh, Vector2 p, Color tint)
        {
            vh.AddVert(Project(p), tint, Vector2.zero);
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (flash < 0) return;
            float age = Clamp01((Time.unscaledTime - flash) / .43f);
            for (int j = 0; j < 6; j++)
            {
                int k = vh.currentVertCount;
                Vector2 u = Board.Direction(j * Board.Tau / 6), v = Vector2.Perpendicular(u);
                Vector2 a = origin + u * (5 + age * 6), b = origin + u * 13;
                Color tint = new Color32(255, 206, 121, 255);
                Vertex(vh, a - v, tint); Vertex(vh, a + v, tint); Vertex(vh, b + v, tint); Vertex(vh, b - v, tint);
                vh.AddTriangle(k, k + 1, k + 2); vh.AddTriangle(k, k + 2, k + 3);
            }
        }
    }
}
