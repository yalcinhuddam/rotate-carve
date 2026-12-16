using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace RotateCarve
{
    // Geometry stays in the prototype's 320 by 320 space, positive Y down.
    public sealed class Board
    {
        public const float Tau = 2 * PI, Hub = 8.5f, Rail = 5.5f, ChainRadius = 4;
        public sealed class Arm
        {
            public readonly Vector2 Origin;
            public readonly float Radius;
            public float Angle, Low, High;
            public bool Done;
            public float Removed;
            public float Extent => Done ? Tau : High - Low;
            public Arm(int x, int y, int radius, int degrees)
            {
                Origin = new Vector2(x, y);
                Radius = radius;
                Angle = Low = High = degrees * Deg2Rad;
            }
            public Vector2 Tip(float a) => Origin + Direction(a) * Radius;
        }

        public static Vector2 Direction(float a) => new Vector2(Cos(a), Sin(a));
        public readonly int Level;
        public readonly Arm[] Arms;
        public readonly int IceIndex = -1;
        public bool Frozen => IceIndex >= 0 && Cleared == 0;
        public float IceBrokenAt { get; private set; } = float.PositiveInfinity;
        public bool CanMove(int id) => !Arms[id].Done && !(Frozen && id == IceIndex);
        public const string IceHint = "Buzu kırmak için başka bir kazıyıcıyla tam tur at.";
        // The short attachment turns with the first arm, the long one with the second.
        // Gameplay uses the straight-line limit, independent of the visual simulation.
        public sealed class Tether
        {
            public readonly Arm A, B;
            public readonly float Length;
            public float ReleasedAt { get; private set; } = float.PositiveInfinity;
            public Vector2 Start => Anchor(A, A.Angle);
            public Vector2 End => Anchor(B, B.Angle);
            public Tether(Arm a, Arm b, float length) { A = a; B = b; Length = length; }
            Vector2 Anchor(Arm arm, float angle)
                => arm.Origin + Direction(angle) * (arm == A ? 14 : arm.Radius - 13);

            public bool Limits(Arm arm, float angle)
            {
                if (arm != A && arm != B) return false;
                Vector2 point = Anchor(arm, angle);
                return (point - (arm == A ? End : Start)).sqrMagnitude > Length * Length;
            }

            public bool Release(Arm arm, float now)
            {
                if (arm != A && arm != B) return false;
                ReleasedAt = now;
                return true;
            }
        }
        public readonly Tether Chain;
        public bool Chained => Chain != null && float.IsPositiveInfinity(Chain.ReleasedAt);
        public bool Won => Cleared == Arms.Length;
        public int Cleared { get; private set; }
        public int Selected, Meter;
        public float CompletedAt;
        public string Message;
        public int Hit = -3, Owner = -1;
        public float HitAt = -1;
        public Vector2 Contact;
        public event Action<Arm, float, float> Carved;
        public event Action<int, int, float> Impact;
        public event Action<bool> Finished;
        readonly Dictionary<int, Vector2> contacts = new();
        float lastThud = -1;

        public Board(int level)
        {
            Level = level;
            switch (level)
            {
                case 0:
                    Arms = new Arm[] { new(85, 94, 77, 118), new(235, 91, 76, 175), new(89, 232, 79, 176), new(228, 230, 82, 210) };
                    Message = "Kazıyıcıyı ucundan tutup vida etrafında döndür. Tam turda kaybolur.";
                    return;
                case 1:
                    Arms = new Arm[] { new(100, 135, 83, 160), new(83, 235, 71, 226), new(222, 88, 78, 39), new(215, 229, 81, 148) };
                    Chain = new Tether(Arms[0], Arms[1], 126);
                    Message = "Zinciri gevşet. Bağlı kazıyıcılardan biri tam tur atınca zincir kopar.";
                    break;
                case 2:
                    Arms = new Arm[] { new(77,81,68,140), new(164,65,56,114), new(246,94,65,199),
                        new(78,220,69,139), new(171,248,64,159), new(243,198,67,236) };
                    Chain = new Tether(Arms[2], Arms[5], 108);
                    Message = "Sağdaki zinciri gevşetip bağlı kazıyıcılardan biriyle tam tur at.";
                    break;
                case 3:
                    Arms = new Arm[] { new(80,82,72,142), new(233,91,69,-47), new(173,151,69,32),
                        new(83,237,73,300), new(235,234,74,185) };
                    IceIndex = 1;
                    Message = IceHint;
                    break;
                default: throw new ArgumentOutOfRangeException(nameof(level));
            }
        }

        public float Progress
        {
            get { float sum = 0; foreach (var t in Arms) sum += t.Extent; return sum / (Tau * Arms.Length); }
        }
        public int Degrees => Arms[Meter].Done ? 360 : Min(359, FloorToInt(Arms[Meter].Extent * Rad2Deg + .002f));
        static Vector2 Nearest(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 d = b - a;
            return a + d * Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude);
        }
        public int Pick(Vector2 p, bool includeFrozen = false)
        {
            float minimum = 17 + Rail;
            int best = -1;
            for (int i = 0; i < Arms.Length; i++)
            {
                var a = Arms[i];
                if (a.Done) continue;
                float d = Vector2.Distance(p, Nearest(p, a.Origin, a.Tip(a.Angle)));
                if (d < minimum) { best = i; minimum = d; }
            }
            return best == IceIndex && Frozen && !includeFrozen ? -1 : best;
        }

        static bool Touch(Vector2 a, Vector2 b, float r, float s, out Vector2 point)
        {
            point = a + (b - a) * (r / (r + s));
            return (a - b).sqrMagnitude < (r + s) * (r + s);
        }

        // Non-negative values identify the other wiper. -1 chain, -2 edge, -3 clear.
        int Blocked(int id, float angle, out Vector2 point)
        {
            Arm t = Arms[id];
            Vector2 p = t.Tip(angle), o = t.Origin;
            point = p;
            if (p.x < Rail || p.y < Rail || p.x > 320 - Rail || p.y > 320 - Rail) return -2;
            for (int i = 0; i < Arms.Length; i++)
            {
                Arm other = Arms[i];
                if (other.Done || i == id) continue;
                Vector2 q = other.Tip(other.Angle), u = other.Origin;
                float frost = Frozen && i == IceIndex ? 3 : 0;
                if (Touch(p, Nearest(p, u, q), Rail, Rail + frost, out point) ||
                   Touch(q, Nearest(q, o, p), Rail + frost, Rail, out point) ||
                   Touch(u, Nearest(u, o, p), Hub + frost, Rail, out point) ||
                   Touch(o, Nearest(o, u, q), Hub, Rail + frost, out point)) return i;
            }
            if (Chained && Chain.Limits(t, angle)) return -1;
            return -3;
        }

        public void Move(int id, float delta, float now)
        {
            Arm t = Arms[id];
            if (Won || !CanMove(id) || Abs(delta) < 1e-7f) return;
            float from = t.Angle;
            float target = delta > 0 ? Min(t.Low + Tau, from + delta) : Max(t.High - Tau, from + delta);
            int steps = Max(1, CeilToInt(Abs(target - from) * (t.Radius + Rail) / .55f));
            int obstacle = -3;
            Vector2 point = default;
            for (int j = 1; j <= steps; j++)
            {
                float a = Lerp(from, target, (float)j / steps);
                obstacle = Blocked(id, a, out point);
                if (obstacle != -3)
                {
                    float lo = t.Angle, hi = a;
                    for (int k = 0; k < 16; k++)
                    {
                        float mid = (lo + hi) * .5f;
                        if (Blocked(id, mid, out _) == -3) lo = mid; else hi = mid;
                    }
                    t.Angle = lo;
                    if (obstacle == -1) point = t == Chain.A ? Chain.Start : Chain.End;
                    break;
                }
                t.Angle = a;
            }
            for (int j = 0; j < Arms.Length; j++)
            {
                int first = Min(id, j), second = Max(id, j), key = first * 10 + second;
                if (!contacts.TryGetValue(key, out var at)) continue;
                var a = Arms[first]; var b = Arms[second];
                if (Abs(a.Angle - at.x) * a.Radius + Abs(b.Angle - at.y) * b.Radius > 1.2f) contacts.Remove(key);
            }
            // Unwrapped extreme angles count each sector once, including reversals.
            float old = t.Extent, edge = delta > 0 ? t.High : t.Low;
            t.Low = Min(t.Low, t.Angle); t.High = Max(t.High, t.Angle);
            Selected = Meter = id;
            bool fresh = t.Extent > old;
            if (fresh) Carved?.Invoke(t, edge, t.Angle);
            if (t.Extent >= Tau - .00001f)
            {
                bool brokeIce = Frozen;
                if (brokeIce) IceBrokenAt = now;
                bool freed = Chained && Chain.Release(t, now);
                t.Done = true; t.Removed = now; Cleared++; Hit = -3;
                if (Won) CompletedAt = now;
                else
                {
                    Selected = brokeIce ? IceIndex : Array.FindIndex(Arms, a => !a.Done);
                    Message = brokeIce ? "Buz kırıldı! Sağ üstteki kazıyıcı artık serbest." :
                        freed ? "Tam tur! Zincir koptu." : "Tam tur! Sıradaki kazıyıcıyı seç.";
                }
                Finished?.Invoke(Won);
            }
            else if (obstacle != -3)
            {
                if (obstacle >= 0)
                {
                    int a = Min(id, obstacle), b = Max(id, obstacle);
                    if (contacts.TryAdd(a * 10 + b, new(Arms[a].Angle, Arms[b].Angle))) Impact?.Invoke(id, obstacle, delta);
                }
                else if (Hit != obstacle || now - lastThud > .34f)
                {
                    Impact?.Invoke(id, obstacle, delta); lastThud = now;
                }
                Hit = obstacle; Owner = id; Contact = point; HitAt = now;
                Message = Frozen && Hit == IceIndex ? IceHint :
                    Hit == -1 ? "Zincir gerildi. Diğer bağlı kazıyıcıyı yaklaştır." :
                    Hit == -2 ? "Çerçeveye dayandın." : "Temas! Diğer kazıyıcıyı geri çekip geçidi aç.";
            }
            else
            {
                Hit = -3;
                Message = fresh ? "Tam tura " + Max(1, CeilToInt((Tau - t.Extent) * Rad2Deg - .002f)) + "° kaldı." : "Bu kısım temiz. Kalan boyayı kazı.";
            }
        }

        bool Clear(int id, float amount)
        {
            var t = Arms[id];
            int n = CeilToInt(Abs(amount) * (t.Radius + Rail) / .65f);
            for (int j = 1; j <= n; j++) if (Blocked(id, t.Angle + amount * j / n, out _) != -3) return false;
            return true;
        }
        public void Hint()
        {
            if (Won) return;
            var live = new List<int>();
            for (int i = 0; i < Arms.Length; i++) if (CanMove(i)) live.Add(i);
            live.Sort((a, b) => Arms[a].Extent == Arms[b].Extent ? a.CompareTo(b) : Arms[b].Extent.CompareTo(Arms[a].Extent));
            foreach (int i in live)
            {
                Arm t = Arms[i];
                float a = t.Low + Tau - t.Angle, b = t.High - Tau - t.Angle;
                if (Abs(a) > Abs(b)) (a, b) = (b, a);
                foreach (float d in new[] { a, b }) if (Clear(i, d))
                    {
                        Selected = Meter = i;
                        Message = "Işıklı kazıyıcıyı " + (d > 0 ? "saat yönünde" : "saat yönünün tersine") + " döndür.";
                        return;
                    }
            }
            foreach (int i in live) foreach (int sign in new[] { 1, -1 })
                {
                    var t = Arms[i]; float start = t.Angle;
                    for (int j = 1; j <= 24; j++)
                    {
                        float step = sign * 5 * Deg2Rad;
                        if (!Clear(i, step)) break;
                        t.Angle += step;
                        foreach (int m in live)
                        {
                            var other = Arms[m];
                            if (m == i || !(Clear(m, other.Low + Tau - other.Angle) || Clear(m, other.High - Tau - other.Angle))) continue;
                            t.Angle = start; Selected = Meter = i;
                            Message = "Işıklı kazıyıcıyı " + (sign > 0 ? "saat yönünde" : "ters yönde") + " " + (j * 5) + "° çevir. Sonra yeniden ipucu al.";
                            return;
                        }
                    }
                    t.Angle = start;
                }
            Message = "Bir kazıyıcıyı geri çekip diğerine yol aç.";
        }
    }
}
