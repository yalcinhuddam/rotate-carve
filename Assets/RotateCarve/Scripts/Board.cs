using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace RotateCarve
{
    // Screen-independent units, positive Y down. The original test boards stay square.
    public sealed partial class Board
    {
        public const float Tau = 2 * PI, Hub = 8.5f, Rail = 5.5f, ChainRadius = 4;
        public sealed class Arm
        {
            public Vector2 Origin { get; internal set; }
            public const int MaxBlades = 4;
            public readonly int Blades, TurnSign;
            // Equally spaced blades share one unwrapped angle. One pitch clears the disc.
            public readonly float Radius, Pitch;
            public float Angle, Low, High;
            public bool Done;
            public float Removed;
            public float Extent => Done ? Pitch : High - Low;
            public float Progress => Extent / Pitch;
            public Arm(int x, int y, int radius, int degrees, int blades = 1, int turnSign = 0)
            {
                if (blades < 1 || blades > MaxBlades) throw new ArgumentOutOfRangeException(nameof(blades));
                Blades = blades;
                TurnSign = turnSign;
                Pitch = Tau / blades;
                Origin = new Vector2(x, y);
                Radius = radius;
                Angle = Low = High = degrees * Deg2Rad;
            }
            public float BladeAngle(int blade) => Angle + blade * Pitch;
            public Vector2 Tip(float a) => Origin + Direction(a) * Radius;
        }

        public static Vector2 Direction(float a) => new Vector2(Cos(a), Sin(a));
        public const int Width = 320, Height = 720;
        public readonly int Level;
        // Legacy fixture rules use their own index, never the campaign level number.
        public int PrototypeIndex { get; } = -1;
        public bool IsPrototype => PrototypeIndex >= 0;
        public int PlayHeight => IsPrototype ? Width : Height;
        public readonly Arm[] Arms;
        public readonly int IceIndex = -1;
        public readonly int IceGoal;
        public int IceRemaining => Max(0, IceGoal - Cleared);
        public bool Frozen => IceRemaining > 0;
        public float IceBrokenAt { get; private set; } = float.PositiveInfinity;
        public bool CanMove(int id) => !Arms[id].Done && !(Frozen && id == IceIndex) && !(Locked && id == 1);
        public string IceHint => IceRemaining == 1 ? "Buzu kırmak için bir kazıyıcı daha bitir." :
            $"Buzu kırmak için {IceRemaining} kazıyıcı daha bitir.";
        // The short attachment turns with the first arm, the long one with the second.
        // Gameplay uses the straight-line limit, independent of the visual simulation.
        public sealed class Tether
        {
            public readonly Arm A, B;
            public readonly float Length;
            public float ReleasedAt { get; private set; } = float.PositiveInfinity;
            public bool Attached => float.IsPositiveInfinity(ReleasedAt);
            public Vector2 Start => Anchor(A, A.Angle);
            public Vector2 End => Anchor(B, B.Angle);
            public Tether(Arm a, Arm b, float length) { A = a; B = b; Length = length; }
            Vector2 Anchor(Arm arm, float angle)
                => arm.Origin + Direction(angle) * (arm == A ? 14 : arm.Radius - 13);

            public bool Limits(Arm arm, float angle)
            {
                if (!Attached || (arm != A && arm != B)) return false;
                Vector2 point = Anchor(arm, angle);
                return (point - (arm == A ? End : Start)).sqrMagnitude > Length * Length;
            }

            public bool Release(Arm arm, float now)
            {
                if (!Attached || (arm != A && arm != B)) return false;
                ReleasedAt = now;
                return true;
            }
        }
        public readonly Tether Chain, SecondChain;
        public Tether Taut { get; private set; }
        public bool Chained => Chain != null && Chain.Attached;
        public bool Won => Cleared == Arms.Length;
        public int Cleared { get; private set; }
        public int Selected, Meter;
        public float CompletedAt;
        public string Message;
        public int Hit = -3, Owner = -1;
        public float HitAt = -1;
        public Vector2 Contact;
        public event Action<Arm, float, float> Carved;
        public event Action<Arm, float, float> RailStroke;
        public event Action<int, int, float> Impact;
        public event Action<bool> Finished;
        readonly Dictionary<(int, int), Vector2> contacts = new();
        float lastThud = -1;

        public Board(int level, bool prototype = false)
        {
            Level = level;
            if (!prototype)
            {
                var stage = Campaign.Get(level);
                Arms = stage.CreateArms();
                Chain = stage.CreateChain(Arms);
                IceIndex = stage.Ice;
                IceGoal = stage.IceGoal;
                Selected = Meter = Max(0, Campaign.GuideArm(level));
                Message = stage.Prompt;
                return;
            }
            PrototypeIndex = level;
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
                    IceGoal = 1;
                    Message = IceHint;
                    break;
                case 4:
                    Arms = new Arm[] { new(106,160,82,135), new(214,160,82,-135), new(65,65,54,25), new(255,255,54,205) };
                    break;
                case 5:
                    Arms = new Arm[] { new(106,97,83,138), new(199,97,72,-45), new(73,246,60,-46), new(247,246,60,225) };
                    break;
                case 6:
                    Arms = new Arm[] { new(94,98,81,134), new(233,91,72,-42), new(81,236,71,-50), new(236,236,70,180) };
                    break;
                case 7:
                    Arms = new Arm[] { new(89,154,78,-35), new(241,81,67,59), new(235,239,68,182) };
                    break;
                case 8:
                    Arms = new Arm[] { new(160,160,91,-33), new(65,65,53,29), new(255,255,53,210) };
                    RingAngle = Arms[0].Angle;
                    break;
                case 9:
                    Arms = new Arm[] { new(83,155,71,-28), new(237,155,71,208), new(160,243,65,32), new(160,64,53,-42) };
                    break;
                case 10:
                    Arms = new Arm[] { new(170,162,82,-32), new(76,65,51,28), new(245,251,56,183) };
                    break;
                case 11:
                    Arms = new Arm[] { new(160,159,70,-45), new(68,81,60,-9), new(252,237,60,162) };
                    Chain = new Tether(Arms[0], Arms[1], 106);
                    SecondChain = new Tether(Arms[0], Arms[2], 110);
                    break;
                default: throw new ArgumentOutOfRangeException(nameof(level));
            }
            if (PrototypeIndex >= 4) Message = Instruction;
        }

        public float Progress
        {
            get { float sum = 0; foreach (var t in Arms) sum += t.Progress; return sum / Arms.Length; }
        }
        public int Degrees => FloorToInt(Arms[Meter].Extent * Rad2Deg + .002f);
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
                for (int blade = 0; blade < a.Blades; blade++)
                {
                    float d = Vector2.Distance(p, Nearest(p, a.Origin, a.Tip(a.BladeAngle(blade))));
                    if (d < minimum) { best = i; minimum = d; }
                }
            }
            return best >= 0 && !includeFrozen && !CanMove(best) ? -1 : best;
        }

        static bool Touch(Vector2 a, Vector2 b, float r, float s, out Vector2 point)
        {
            point = a + (b - a) * (r / (r + s));
            return (a - b).sqrMagnitude < (r + s) * (r + s);
        }

        // Non-negative values identify the other wiper. -1 chain, -2 edge,
        // -3 clear, -4 ratchet, -5 ring, -6 magnet stop, -7 gate, -8 pin.
        int Blocked(int id, float angle, out Vector2 point)
        {
            int result = CheckArm(id, angle, out point);
            if (result != -3 || !Coupled(id)) return result;
            return CheckArm(1 - id, -angle, out point);
        }

        int CheckArm(int id, float angle, out Vector2 point)
        {
            Arm t = Arms[id];
            for (int blade = 0; blade < t.Blades; blade++)
            {
                int hit = CheckBlade(id, t.Tip(angle + blade * t.Pitch), out point);
                if (hit != -3) return hit;
            }
            if (Chain != null && Chain.Limits(t, angle) || SecondChain != null && SecondChain.Limits(t, angle))
            {
                point = default;
                return -1;
            }
            return MechanismStop(id, angle, out point);
        }

        int CheckBlade(int id, Vector2 p, out Vector2 point)
        {
            Vector2 o = Arms[id].Origin;
            point = p;
            if (p.x < Rail || p.y < Rail || p.x > Width - Rail || p.y > PlayHeight - Rail) return -2;
            for (int i = 0; i < Arms.Length; i++)
            {
                Arm other = Arms[i];
                if (other.Done || i == id || (Coupled(id) && i < 2)) continue;
                Vector2 u = other.Origin;
                float frost = Frozen && i == IceIndex ? 3 : 0;
                if (Touch(u, Nearest(u, o, p), Hub + frost, Rail, out point)) return i;
                for (int blade = 0; blade < other.Blades; blade++)
                {
                    Vector2 q = other.Tip(other.BladeAngle(blade));
                    if (Touch(p, Nearest(p, u, q), Rail, Rail + frost, out point) ||
                        Touch(q, Nearest(q, o, p), Rail + frost, Rail, out point) ||
                        Touch(o, Nearest(o, u, q), Hub, Rail + frost, out point)) return i;
                }
            }
            return -3;
        }

        public void Move(int id, float delta, float now)
        {
            Arm t = Arms[id];
            if (Won || !CanMove(id) || Abs(delta) < 1e-7f) return;
            float from = t.Angle;
            float target = delta > 0 ? Min(t.Low + t.Pitch, from + delta) : Max(t.High - t.Pitch, from + delta);
            int steps = Max(1, CeilToInt(Abs(target - from) * (t.Radius + Rail) / .55f));
            bool wasOpen = GateOpen;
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
                    if (obstacle == -1)
                    {
                        Taut = Chain.Limits(t, a) ? Chain : SecondChain;
                        point = t == Taut.A ? Taut.Start : Taut.End;
                    }
                    break;
                }
                t.Angle = a;
                if (Locked && !Flying && TouchesKey(t)) KeyAt = now;
                // Once the trailing edge clears the gate it must stop the next
                // crossing, even during a single fast, nearly full-circle move.
                if (PrototypeIndex == 5 && id == 1 && !ButtonDown && GateOpen && !AcrossGate(t, a, out _))
                {
                    GateOpen = false;
                    GateAt = now;
                }
            }
            for (int j = 0; j < Arms.Length; j++)
            {
                int first = Min(id, j), second = Max(id, j);
                var key = (first, second);
                if (!contacts.TryGetValue(key, out var at)) continue;
                var a = Arms[first]; var b = Arms[second];
                if (Abs(a.Angle - at.x) * a.Radius + Abs(b.Angle - at.y) * b.Radius > 1.2f) contacts.Remove(key);
            }
            // Unwrapped extreme angles count each sector once, including reversals.
            bool fresh = Record(t, delta);
            if (OnTrack && id == 0 && from != t.Angle)
                RailStroke?.Invoke(t, from, t.Angle);
            Arm pair = Coupled(id) ? Arms[1 - id] : null;
            if (pair != null)
            {
                pair.Angle = -t.Angle;
                Record(pair, -delta);
            }
            AfterTurn(id, now);
            bool snapped = PrototypeIndex == 9 && !wasOpen && GateOpen;
            if (snapped) obstacle = -3;
            Selected = Meter = id;

            if (t.Extent >= t.Pitch - .00001f)
            {
                bool wasFrozen = Frozen;
                bool freed = Chained && Chain.Release(t, now);
                if (SecondChain != null) freed |= SecondChain.Release(t, now);
                Remove(t, now);
                if (pair != null) Remove(pair, now);
                bool brokeIce = wasFrozen && !Frozen;
                if (brokeIce) IceBrokenAt = now;
                if (PrototypeIndex == 5 && id == 1) ButtonDown = GateOpen = false;
                Hit = -3;
                if (Won) CompletedAt = now;
                else
                {
                    Selected = brokeIce ? IceIndex : NextAvailable(Arms.Length - 1);
                    Message = brokeIce ? "Buz kırıldı! Donan kol artık serbest." :
                        Frozen ? IceHint :
                        freed && SecondChain != null ? "İki zincir de koptu! Kalan kollar serbest." :
                        freed ? "Tam tur! Zincir koptu." : "Tamamlandı! Sıradaki kazıyıcıyı seç.";
                }
                Finished?.Invoke(Won);
            }
            else if (obstacle != -3)
            {
                if (obstacle >= 0)
                {
                    int a = Min(id, obstacle), b = Max(id, obstacle);
                    if (contacts.TryAdd((a, b), new(Arms[a].Angle, Arms[b].Angle))) Impact?.Invoke(id, obstacle, delta);
                }
                else if (Hit != obstacle || now - lastThud > .34f)
                {
                    Impact?.Invoke(id, obstacle, delta); lastThud = now;
                }
                Hit = obstacle; Owner = id; Contact = point; HitAt = now;
                Message = Hit == -4 ? DirectionHint(id) : Hit <= -4 ? Instruction : Frozen && Hit == IceIndex ? IceHint :
                    Hit == -1 ? "Zincir gerildi. Diğer bağlı kazıyıcıyı yaklaştır." :
                    Hit == -2 ? "Çerçeveye dayandın." : "Temas! Diğer kazıyıcıyı geri çekip geçidi aç.";
            }
            else
            {
                Hit = -3;
                Message = fresh ? "Bitirmek için " + Max(1, CeilToInt((t.Pitch - t.Extent) * Rad2Deg - .002f)) + "° kaldı." : "Bu kısım temiz. Kalan boyayı kazı.";
            }
            if (snapped) Message = Instruction;
            if (!Won && NeedsGuidance && (Hit < 0 || PrototypeIndex == 5)) Message = Instruction;
        }

        void Remove(Arm arm, float now)
        {
            arm.Done = true;
            arm.Removed = now;
            Cleared++;
        }

        bool Record(Arm arm, float delta)
        {
            float old = arm.Extent, edge = delta > 0 ? arm.High : arm.Low;
            arm.Low = Min(arm.Low, arm.Angle);
            arm.High = Max(arm.High, arm.Angle);
            if (arm.Extent <= old) return false;
            Carved?.Invoke(arm, edge, arm.Angle);
            return true;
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
            if (Guide()) return;
            var live = new List<int>();
            for (int i = 0; i < Arms.Length; i++) if (CanMove(i)) live.Add(i);
            live.Sort((a, b) => Arms[a].Progress == Arms[b].Progress ? a.CompareTo(b) : Arms[b].Progress.CompareTo(Arms[a].Progress));
            foreach (int i in live)
            {
                Arm t = Arms[i];
                float a = t.Low + t.Pitch - t.Angle, b = t.High - t.Pitch - t.Angle;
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
                            if (m == i || !(Clear(m, other.Low + other.Pitch - other.Angle) || Clear(m, other.High - other.Pitch - other.Angle))) continue;
                            t.Angle = start; Selected = Meter = i;
                            Message = "Işıklı kazıyıcıyı " + (sign > 0 ? "saat yönünde" : "ters yönde") + " " + (j * 5) + "° çevir. Sonra yeniden ipucu al.";
                            return;
                        }
                    }
                    t.Angle = start;
                }
            Message = !IsPrototype && Frozen ? Campaign.Get(Level).Prompt : "Bir kazıyıcıyı geri çekip diğerine yol aç.";
        }
    }
}
