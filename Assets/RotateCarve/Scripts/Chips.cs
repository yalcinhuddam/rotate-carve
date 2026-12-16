using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;

namespace RotateCarve
{
    // All debris uses one UI mesh. The grid suppresses sparks on an already clean overlap.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class Chips : MaskableGraphic
    {
        struct Flake { public Vector2 pos, velocity; public float scale, angle, life, spin, tilt; }
        readonly Flake[] flakes = new Flake[240];
        readonly bool[] clean = new bool[Board.Width * Board.Height];
        int count;
        float flash = -1;
        Vector2 origin;
        public void Clear()
        {
            System.Array.Clear(clean, 0, clean.Length); count = 0; flash = -1;
            SetVerticesDirty();
        }
        public void Spark(Vector2 p)
        {
            flash = Time.unscaledTime; origin = p;
        }
        public int Sweep(Board.Arm t, float from, float to)
        {
            float radius = t.Radius + Board.Rail;
            int fresh = 0, n = CeilToInt(Abs(to - from) * radius);
            for (int j = 0; j < n; j++)
            {
                float angle = Lerp(from, to, (j + .5f) / n);
                var v = Board.Direction(angle);
                for (float r = Board.Hub; r < radius; r++)
                {
                    var p = t.Origin + v * r;
                    int index = (int)p.x + Board.Width * (int)p.y;
                    if (index < 0 || index >= clean.Length || clean[index]) continue;
                    clean[index] = true; fresh++;
                    if (count >= flakes.Length || Random.value >= .023f) continue;
                    var speed = Vector2.Perpendicular(v) * Sign(to - from) * Random.Range(.55f, 1.8f);
                    speed += new Vector2(Random.Range(-.4f, .4f), Random.Range(-1.7f, -.7f));
                    flakes[count++] = new Flake
                    {
                        pos = p,
                        velocity = speed,
                        scale = .52f + Pow(Random.value, 2) * 2.16f,
                        angle = Random.value * Board.Tau,
                        life = Random.Range(35, 54),
                        spin = Random.Range(-.26f, .26f),
                        tilt = Random.value * PI
                    };
                }
            }
            return fresh;
        }
        void Update()
        {
            if (count == 0 && flash < 0) return;
            float dt = Clamp(Time.unscaledDeltaTime * 60, .3f, 2);
            for (int j = count - 1; j >= 0; j--)
            {
                ref var p = ref flakes[j];
                p.velocity.y += .25f * dt; p.pos += p.velocity * dt; p.velocity.x *= Pow(.975f, dt);
                p.angle += p.spin * dt; p.tilt += .17f * dt; p.life -= dt;
                if (p.pos.y > Board.Height + 28 || p.life <= 0) flakes[j] = flakes[--count];
            }
            if (Time.unscaledTime - flash > .43f) flash = -1;
            SetVerticesDirty();
        }
        static readonly Vector2[] corners = { new(-1.5f, -.58f), new(.4f, -1), new(1.62f, .1f), new(.56f, 1.24f), new(-1.06f, .76f) };
        static void Vertex(VertexHelper vh, Vector2 p, Color tint)
        {
            vh.AddVert(new Vector3(p.x, -p.y, 0), tint, Vector2.zero);
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            for (int i = 0; i < count; i++)
            {
                var f = flakes[i]; float tilt = Cos(f.tilt);
                Vector2 u = Board.Direction(f.angle) * f.scale, v = Vector2.Perpendicular(u) * (.22f + .78f * Abs(tilt));
                Color tint = tilt > 0 ? new Color32(255, 242, 218, 255) : new Color32(188, 152, 110, 255);
                tint.a = Clamp01(f.life / 8);
                int k = vh.currentVertCount;
                foreach (var corner in corners) Vertex(vh, f.pos + u * corner.x + v * corner.y, tint);
                for (int j = 1; j < 4; j++) vh.AddTriangle(k, k + j, k + j + 1);
            }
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
