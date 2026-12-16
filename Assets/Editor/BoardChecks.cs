using System;
using UnityEditor;
using UnityEngine;
using RotateCarve;

public static class BoardChecks
{
    static void Check(bool ok, string label) { if (!ok) throw new Exception(label); }
    static void CheckDrag()
    {
        var arm = new Board.Arm(100, 100, 80, 0);
        Vector2 Point(float degrees, float fraction = 1) =>
            arm.Origin + Board.Direction(degrees * Mathf.Deg2Rad) * (arm.Radius * fraction);
        void Expect(float radians, float degrees, string label) =>
            Check(Mathf.Abs(radians * Mathf.Rad2Deg - degrees) < .001f, label);

        var drag = new ScraperDrag(arm, Point(175));
        Expect(drag.Advance(Point(-175, .85f)), 10, "wrap at full speed");
        arm.Angle = 10 * Mathf.Deg2Rad;
        Expect(drag.Advance(Point(165, .425f)), -10, "reverse at half speed");
        arm.Angle = 0;
        Expect(drag.Advance(Point(175, .085f)), 1, "fine input near pivot");
        arm.Angle = Mathf.Deg2Rad;
        Expect(drag.Advance(arm.Origin), 0, "pivot");
        Expect(drag.Advance(Point(0)), 0, "exit pivot without jumping");

        var b = new Board(0, prototype: true);
        arm = b.Arms[0];
        float start = arm.Angle * Mathf.Rad2Deg;
        drag = new ScraperDrag(arm, Point(start));
        b.Move(0, drag.Advance(Point(start - 150)), 0);
        Check(b.Hit == 1, "drag stops at other arm");
        float stop = arm.Angle * Mathf.Rad2Deg;
        Expect(drag.Advance(Point(stop - 10)), 0, "pointer still beyond stop");
        Expect(drag.Advance(Point(stop + 5)), 5, "pointer clears stop");
        drag = new ScraperDrag(arm, Point(stop - 3));
        Expect(drag.Advance(Point(stop + 2)), 5, "new grip resets target");
    }

    static void CheckTether(int level, int upper, int lower)
    {
        var b = new Board(level, prototype: true);
        var chain = b.Chain;
        float Distance() => Vector2.Distance(chain.Start, chain.End);
        Check(Distance() < chain.Length, "initial slack");
        Vector2 start = chain.Start, end = chain.End;
        b.Move(lower, -Board.Tau, 0);
        Check(b.Hit == -1 && b.Owner == lower && b.Chained, "fast drag reaches chain limit");
        Check(chain.Start == start && chain.End != end && b.Contact == chain.End, "moving end");
        Check(Mathf.Abs(Distance() - chain.Length) < .001f, "taut length");
        b.Move(lower, .12f, .1f);
        Check(b.Hit == -3 && Distance() < chain.Length, "backing away restores slack");
        b.Move(upper, .04f, .2f);
        Check(chain.Start != start && Distance() <= chain.Length, "moving short attachment");
        start = chain.Start; end = chain.End;
        b.Hint();
        Check(chain.Start == start && chain.End == end && b.Chained, "hint preserves attachments");
    }

    static void CheckIce()
    {
        var b = new Board(3, prototype: true);
        int id = b.IceIndex;
        var ice = b.Arms[id];
        float start = ice.Angle;
        int sweeps = 0;
        b.Carved += (arm, from, to) => sweeps++;
        Check(b.Frozen && !b.CanMove(id) && b.Pick(ice.Tip(start)) == -1, "ice selection");
        b.Move(id, Board.Tau, 0);
        b.Hint();
        Check(ice.Angle == start && b.Progress == 0 && sweeps == 0 && b.Selected != id, "ice lock");
        b.Move(2, -Board.Tau, .1f);
        Check(b.Hit == id && b.Frozen, "frozen scraper blocks movement");
        b.Move(0, Board.Tau * .9f, .2f);
        Check(b.Frozen && b.Cleared == 0, "partial sweep keeps ice");
        b.Move(0, Board.Tau, .3f);
        Check(!b.Frozen && b.IceBrokenAt == .3f && b.CanMove(id) && b.Pick(ice.Tip(start)) == id, "ice release");
        b.Move(id, .1f, .4f);
        Check(ice.Angle > start && b.IceBrokenAt == .3f && new Board(3, prototype: true).Frozen, "thaw and reset");
    }

    static void CheckMechanisms()
    {
        const float deg = Mathf.Deg2Rad;
        Board b = null;
        void Start(int level)
        {
            b = new Board(level, prototype: true);
            b.Hint();
            Check(b.Progress == 0 && !b.Won, "hint changed level " + (level + 1));
            for (int i = 0; i < b.Arms.Length; i++)
            {
                var arm = b.Arms[i];
                Check(b.Pick(arm.Tip(arm.Angle), true) == i, $"initial grip {level + 1}/{i}");
            }
        }
        void Finish(params int[] order)
        {
            foreach (int n in order)
            {
                int id = Math.Abs(n) - 1;
                b.Move(id, Math.Sign(n) * Board.Tau, 3);
                Check(b.Arms[id].Done, $"level {b.Level + 1} arm {id} blocked by {b.Hit}");
            }
            Check(b.Won && Mathf.Approximately(b.Progress, 1), "incomplete " + (b.Level + 1));
        }

        Start(4);
        b.Move(1, .7f, 0);
        Check(Mathf.Abs(b.Arms[0].Angle + b.Arms[1].Angle) < 1e-6f &&
            Mathf.Approximately(b.Arms[0].Extent, .7f), "gears reverse");
        b.Move(0, .7f, 0);
        b.Move(0, Board.Tau, .1f);
        Check(b.Hit >= 2 && Mathf.Approximately(b.Arms[0].Angle, -b.Arms[1].Angle), "both gears stop");
        b.Move(0, 135 * deg - b.Arms[0].Angle, .2f);
        Finish(3, 4, 1);

        Start(5);
        b.Move(1, Board.Tau, 0);
        Check(b.Hit == -7 && !b.GateOpen, "raised barrier");
        b.Move(0, -48 * deg, .2f);
        Check(b.ButtonDown && b.GateOpen, "press");
        b.Move(1, 90 * deg - b.Arms[1].Angle, .3f);
        b.Move(0, 48 * deg, .4f);
        Check(!b.ButtonDown && b.GateOpen, "no crushing");
        b.Move(1, 60 * deg, .5f);
        Check(!b.GateOpen, "barrier returns");
        b.Move(0, -48 * deg, .6f);
        Finish(2, 1, 3, 4);

        // Releasing the button above a parked arm allows it to leave,
        // but a single large move must not carry it through a second time.
        Start(5);
        b.Move(0, -48 * deg, 0);
        b.Move(1, 135 * deg, .1f);
        b.Move(0, 48 * deg, .2f);
        b.Move(1, -Board.Tau, .3f);
        Check(!b.GateOpen && b.Hit == -7 && !b.Arms[1].Done, "rapid return to raised barrier");

        Start(6);
        b.Move(1, Board.Tau, 0);
        Check(!b.CanMove(1) && b.Progress == 0, "locked");
        b.Move(0, 160 * deg, .1f);
        Check(b.Flying && !b.Tick(.4f) && b.Tick(.8f) && !b.Tick(1), "key timing");
        Finish(2, 3, 1, 4);

        Start(7);
        b.Move(0, -2, 0); b.Move(1, 2, 0);
        Check(b.Progress == 0 && b.Hit == -4, "wrong way");
        Finish(1, -2, 3);

        Start(8);
        b.Move(0, Board.Tau, 0);
        Check(b.Hit == -5 && Mathf.Abs(b.Arms[0].Extent - Board.RingTravel) < .001f, "ring stop");
        b.Move(1, Board.Tau, 0); b.Move(2, Board.Tau, 0);
        for (int i = 0; i < 8; i++) { b.TurnRing(Board.Tau); b.Move(0, Board.Tau, 1); }
        Finish();

        Start(9);
        b.Move(2, Board.Tau, 0);
        Check(b.Hit == -7, "bolt");
        b.Move(0, Board.Tau, .1f);
        Check(!b.GateOpen && !b.Arms[0].Done, "one magnet insufficient");
        b.Move(1, -Board.Tau, .2f);
        Check(b.GateOpen && Mathf.Approximately(b.Arms[1].Angle, Mathf.PI), "magnetic snap");
        Finish(3, 4, 1, 2);

        Start(10);
        using (var paint = new PaintMask())
        {
            paint.Refresh(b);
            b.RailStroke += (arm, from, to) => paint.TrackStroke(b, arm, from, to);
            b.Move(0, -Board.Tau, 0);
            Check(b.Hit == -8, "stop pin");
            b.Move(0, -b.Arms[0].Angle, .1f);
            b.SlidePivot(-100);
            Check(b.Arms[0].Origin.x == Board.TrackLeft, "rail end");
            paint.Refresh(b);
            Check(paint.IsCleared(new Vector2(215, 142)) && !paint.IsCleared(new Vector2(135, 142)), "stroke follows paint");
            Finish(2, 3, 1);
        }

        Start(11);
        Check(Vector2.Distance(b.SecondChain.Start, b.SecondChain.End) < b.SecondChain.Length, "initial second tether");
        b.Move(1, -Board.Tau, 0);
        Check(b.Hit == -1 && b.Taut == b.Chain, "first tether");
        b.Move(1, -b.Arms[1].Angle, .1f);
        b.Move(2, -Board.Tau, .2f);
        Check(b.Hit == -1 && b.Taut == b.SecondChain && b.Chained, "second tether");
        b.Move(2, Mathf.PI - b.Arms[2].Angle, .3f);
        Finish(1, 2, 3);
        Check(!b.Chained && !b.SecondChain.Attached, "both released");
    }

    static void CheckMultiBladeTurns()
    {
        foreach (var (level, id, count) in new[] {
            (5, 4, 2), (8, 4, 3), (10, 2, 4), (11, 2, 2), (13, 2, 3),
            (15, 4, 4), (21, 3, 2), (22, 4, 2) })
        {
            var stage = new Board(level - 1);
            var group = stage.Arms[id];
            Check(group.Blades == count, $"blade count {level}");
            if (stage.IceIndex == id)
            {
                for (int k = 0; k < count; k++)
                    Check(stage.Pick(group.Tip(group.BladeAngle(k))) == -1, "frozen blade");
                stage.Move(id, Board.Tau, 0);
                Check(group.Extent == 0, "frozen group moved");
            }
            // Isolate one shared screw and drag it by each tip, across the angle wrap.
            for (int k = 0; k < count; k++)
            {
                var b = new Board(0);
                var arm = b.Arms[0] = new Board.Arm(160, 190, 110, 175, count);
                float start = arm.BladeAngle(k);
                var grip = arm.Tip(start);
                Check(b.Pick(grip) == 0, "multi-blade grip");
                var drag = new ScraperDrag(arm, grip);
                int sign = k % 2 == 0 ? 1 : -1;
                void Pull(float fraction) => b.Move(0, drag.Advance(arm.Tip(start + sign * fraction * arm.Pitch)), 0);
                Pull(.5f);
                Check(Mathf.Abs(b.Progress - .25f) < .0001f && !arm.Done, "shared half sweep");
                Pull(.1f); Pull(.5f);
                Check(Mathf.Abs(b.Progress - .25f) < .0001f, "repeated sector");
                Pull(.99f);
                Check(!arm.Done, "early group removal");
                Pull(1.05f);
                Check(arm.Done && b.Cleared == 1 && b.Degrees == 360 / count, "one pitch removes one group");
            }
        }

        // Only the opposite blade can hit the lower-left scraper in this setup.
        var pair = new Board(0);
        pair.Arms[0] = new Board.Arm(160, 230, 105, 0, 2);
        pair.Arms[1] = new Board.Arm(60, 310, 54, -90);
        pair.Move(0, -Mathf.PI, 0);
        Check(pair.Hit == 1 && pair.Contact.x < 160 && !pair.Arms[0].Done, "moving secondary blade");
        pair.Move(0, -pair.Arms[0].Angle, 0);
        pair.Arms[1] = new Board.Arm(60, 280, 65, 0);
        pair.Move(1, -Board.Tau, 0);
        Check(pair.Hit == 0 && pair.Contact.x < 160 && !pair.Arms[1].Done, "stationary secondary blade");
    }

    static void CheckMultiBladePaint()
    {
        using var paint = new PaintMask();
        for (int blades = 2; blades <= 4; blades++)
        {
            var b = new Board(0);
            var arm = b.Arms[0] = new Board.Arm(160, 190, 110, 0, blades);
            b.Move(0, arm.Pitch / 2, 0);
            paint.Refresh(b);
            for (int k = 0; k < blades; k++)
            {
                Vector2 Sample(float phase) => arm.Origin + Board.Direction((k + phase) * arm.Pitch) * 90;
                Check(paint.IsCleared(Sample(.25f)) && !paint.IsCleared(Sample(.75f)), "paint sectors");
            }
            b.Move(0, arm.Pitch / 2, 0);
            paint.Refresh(b);
            for (int d = 0; d < 360; d++)
                Check(paint.IsCleared(arm.Origin + Board.Direction(d * Mathf.Deg2Rad) * 90), "gap after full sweep");
        }
    }

    static void CheckCampaignConstraints(int number, Board board)
    {
        int iceGoal = number switch
        {
            8 => 1,
            10 or 13 or 22 => 2,
            9 or 12 or 20 => 3,
            15 or 23 => 4,
            _ => 0
        };
        Check(board.IceRemaining == iceGoal && board.Frozen == (iceGoal > 0), $"initial ice {number}");
        // Two irreversible turns can pinch a third arm. Keep their sweep areas
        // separate and avoid sharing a neighbour in the introductory arrow levels.
        if (number >= 16 && number <= 25 && number != 21)
        {
            int[] arrows = { 2, 1, 2, 2, 2, 0, 1, 1, 2, 3 };
            Check(Array.FindAll(board.Arms, a => a.TurnSign != 0).Length == arrows[number - 16], $"arrows {number}");
            foreach (var a in board.Arms)
            {
                int nearby = 0;
                foreach (var other in board.Arms)
                    if (other.TurnSign != 0 && Vector2.Distance(a.Origin, other.Origin) <
                        a.Radius + other.Radius + Board.Rail * 2) nearby++;
                Check(nearby <= 1, $"opposing stops {number}");
            }
        }
        if (number < 26 || number > 30) return;
        var copy = new Board(number - 1);
        var link = copy.Chain;
        int far = Array.IndexOf(copy.Arms, link.B);
        float angle = link.B.Angle;
        // Pull the distant anchor away. Reversing should immediately restore slack.
        float sign = number == 28 || number == 30 ? 1 : -1;
        copy.Move(far, sign * Board.Tau, 0);
        Check(copy.Hit == -1 && copy.Taut == link && copy.Chained, $"tension {number}");
        copy.Move(far, angle - link.B.Angle, 1);
        Check(Vector2.Distance(link.Start, link.End) < link.Length && copy.Chained, $"slack {number}");
        Check(board.Chain.Attached && board.Progress == 0, $"fresh chain {number}");
    }

    public static void CheckCampaign()
    {
        CheckMultiBladeTurns();
        Board b = null;
        int[] counts = { 2, 3, 4, 7, 7, 9, 7, 9, 12, 6, 6, 9, 7, 14, 9,
                              2, 5, 8, 4, 9, 4, 7, 9, 8, 11, 2, 5, 8, 5, 10 };
        int[] openers = { 2, 3, 2, 2, 2, 1, 0, 1, 2, 0, 1, 1, 2, 1, 0,
                              2, 2, 1, 1, 0, 3, 2, 0, 1, 1, 1, 2, 1, 1, 0 };
        Check(Campaign.Count == counts.Length, "campaign length");
        void StartLevel(int number)
        {
            b = new Board(number - 1);
            Check(b.Level == number - 1 && !b.IsPrototype && b.Progress == 0, $"fresh campaign {number}");
            Check(b.Arms.Length == counts[number - 1], $"arm count {number}");
            int guide = Campaign.GuideArm(b.Level);
            Check(b.CanMove(b.Selected), $"initial selection {number}");
            if (guide >= 0) Check(b.Selected == guide, $"guided arm {number}");
            Check(b.Chained == (number >= 26 && number <= 30), $"chain {number}");
            if (b.Chained)
                Check(Vector2.Distance(b.Chain.Start, b.Chain.End) < b.Chain.Length, $"initial slack {number}");
            CheckCampaignConstraints(number, b);
            int free = 0;
            for (int i = 0; i < b.Arms.Length; i++)
            {
                var a = b.Arms[i];
                for (int j = 0; j < i; j++)
                {
                    var other = b.Arms[j];
                    if (number <= 2)
                        Check(Vector2.Distance(a.Origin, other.Origin) > a.Radius + other.Radius + 2 * Board.Rail,
                            "intro turning circles must stay separate");
                    for (int k = 0; k < a.Blades; k++)
                        for (int l = 0; l < other.Blades; l++)
                            Check(Vector2.Distance(a.Tip(a.BladeAngle(k)), other.Tip(other.BladeAngle(l))) > 36,
                                $"grip spacing {number}/{i}/{j}");
                }
                for (int k = 0; k < a.Blades; k++)
                    Check(b.Pick(a.Tip(a.BladeAngle(k)), true) == i, $"grip {number}/{i}/{k}");
                for (int deg = 0; deg < 360; deg += 5)
                {
                    Vector2 tip = a.Tip(deg * Mathf.Deg2Rad);
                    Check(Mathf.Abs(Vector2.Distance(tip, a.Origin) - a.Radius) < .0001f,
                        $"length changed at {deg} degrees, level {number}, arm {i}");
                    Check(tip.x >= Board.Rail && tip.y >= Board.Rail && tip.x + Board.Rail <= Board.Width &&
                        tip.y + Board.Rail <= Board.Height, $"edge {number}/{i}");
                }
                if (number == 3) Check(a.Radius >= 88, "long arms for first contact");
                if (b.CanMove(i))
                {
                    foreach (int sign in new[] { -1, 1 })
                    {
                        var copy = new Board(number - 1);
                        copy.Move(i, sign * Board.Tau, 0);
                        if (b.Ratchet(i) == -sign)
                        {
                            Check(copy.Hit == -4 && copy.Arms[i].Extent == 0, $"wrong direction {number}/{i}");
                            continue;
                        }
                        Check(copy.Arms[i].Extent > .001f, $"overlap {number}/{i}");
                        if (number <= 2 || i == guide) Check(copy.Arms[i].Done, $"tutorial free turn {number}/{i}");
                        if (sign == (b.Ratchet(i) == -1 ? -1 : 1) && copy.Arms[i].Done) free++;
                    }
                }
            }
            Check(free == openers[number - 1], $"opening choices {number} got {free}");
            b.Hint();
            Check(b.Progress == 0 && b.CanMove(b.Selected), $"hint {number}");
        }
        void Park(int arm, int degrees)
        {
            int remaining = b.IceRemaining;
            var a = b.Arms[arm - 1];
            float target = a.Angle + degrees * Mathf.Deg2Rad;
            Check(b.Pick(a.Tip(a.Angle)) == arm - 1, $"park grip {b.Level+1}/{arm}");
            var gesture = new ScraperDrag(a, a.Tip(a.Angle));
            float start = a.Angle;
            for (int j = 5; j <= Math.Abs(degrees); j += 5)
                b.Move(arm - 1, gesture.Advance(a.Tip(start + j * Math.Sign(degrees) * Mathf.Deg2Rad)), 0);
            Check(Mathf.Abs(a.Angle - target) < .001f, $"park {b.Level+1}/{arm} hit {b.Hit}");
            Check(remaining == b.IceRemaining, $"partial turn changed ice {b.Level+1}");
        }
        void FinishOne(int n)
        {
            int id = Math.Abs(n) - 1;
            var a = b.Arms[id];
            Check(b.Pick(a.Tip(a.Angle)) == id, $"pick {b.Level+1}/{n}");
            var gesture = new ScraperDrag(a, a.Tip(a.Angle));
            float start = a.Angle;
            bool keepChain = b.Chained && a != b.Chain.A && a != b.Chain.B;
            int remaining = Math.Max(0, b.IceRemaining - 1);
            float brokenAt = b.IceBrokenAt;
            for (int j = 1; j <= 73 && !a.Done; j++)
                b.Move(id, gesture.Advance(a.Tip(start + j * Math.Sign(n) * 5 * Mathf.Deg2Rad)), j);
            Check(b.IceRemaining == remaining && b.Frozen == (remaining > 0), $"ice counter {b.Level+1}/{n}");
            if (b.IceIndex >= 0)
            {
                Check(float.IsPositiveInfinity(b.IceBrokenAt) == b.Frozen, $"ice timing {b.Level+1}/{n}");
                if (b.Frozen)
                {
                    var ice = b.Arms[b.IceIndex];
                    b.Move(b.IceIndex, Board.Tau, 0);
                    Check(!b.CanMove(b.IceIndex) && ice.Extent == 0 && b.Pick(ice.Tip(ice.Angle)) == -1,
                        $"still frozen {b.Level+1}");
                }
                else if (float.IsPositiveInfinity(brokenAt))
                    Check(b.CanMove(b.IceIndex) && b.Selected == b.IceIndex, $"ice unlocked {b.Level+1}");
                else Check(brokenAt == b.IceBrokenAt, $"ice broke twice {b.Level+1}");
            }
            Check(a.Done, $"finish {b.Level+1}/{n} hit {b.Hit}, extent {a.Extent * Mathf.Rad2Deg}");
            Check(b.Chained == keepChain, $"chain release {b.Level+1}/{n}");
        }
        void Sweep(params int[] order)
        {
            foreach (int n in order) FinishOne(n);
        }
        void Finish(params int[] order)
        {
            Sweep(order);
            Check(b.Won && !b.Chained && Mathf.Approximately(b.Progress, 1), $"win {b.Level + 1}");
        }
        // One-based arm IDs. Use negative numbers for counterclockwise turns.
        StartLevel(1); Finish(1, 2);
        StartLevel(1); Finish(-2, -1);
        StartLevel(2); Finish(1, 2, 3);
        StartLevel(2); Finish(-3, -2, -1);
        StartLevel(3); Finish(1, 4, 3, 2);
        StartLevel(4); Sweep(6, 7, 5, 4); Park(2, 65); Finish(1, 3, 2);
        StartLevel(5); Sweep(7, 5, 3, 4, 6); Park(2, 55); Finish(1, 2);
        StartLevel(6); Sweep(7, 9); Park(3, -90); Sweep(1, 2, 4, 5, 3); Park(8, -55); Finish(6, 8);
        StartLevel(7); Park(3, 80); Sweep(1, 2, 4, 5, 3); Park(7, 55); Finish(6, 7);
        StartLevel(8); Sweep(8, 1, 2, 4); Park(5, -45); Sweep(6, 5, 3); Park(9, 55); Finish(7, 9);
        StartLevel(9); Sweep(2, 4, 5, 7); Park(3, 35); Sweep(1, 3); Park(8, 35);
        Sweep(6, 8); Park(11, 45); Sweep(9, 11); Park(12, -60); Finish(10, 12);
        StartLevel(10); Park(4, -65); Park(5, -90); Sweep(6, 4); Park(3, 45); Sweep(1, 5); Park(3, -45); Finish(2, 3);
        StartLevel(11); Sweep(1); Park(3, -40); Sweep(2, 3); Park(5, -50); Finish(4, 6, 5);
        StartLevel(12); Sweep(3); Park(2, -40); Sweep(1, 2, 5, 4); Park(8, 40); Sweep(6, 8);
        Park(9, -40); Finish(7, 9);
        StartLevel(13); Sweep(2, 6, 7, 5); Park(3, -40); Finish(1, 3, 4);
        StartLevel(14); Sweep(14); Park(4, -40); Sweep(1); Park(3, -40); Sweep(2, 3); Park(5, 45);
        Sweep(4, 6, 9, 7); Park(8, 40); Sweep(5); Park(11, 45); Sweep(10, 8, 11); Park(13, -40); Finish(12, 13);
        StartLevel(15); Park(3, -40); Sweep(1); Park(4, 40); Sweep(2); Park(6, 60); Park(9, -55);
        Sweep(8); Park(7, -65); Finish(9, 5, 6, 7, 3, 4);
        StartLevel(16); Finish(1, -2);
        StartLevel(17); Sweep(4, 5); Park(1, -70); Finish(2, -3, 1);
        StartLevel(18); Sweep(3, 4); Park(2, -60); Sweep(1, 2); Park(8, 40); Sweep(6, 8);
        Park(5, -40); Finish(-7, 5);
        StartLevel(19); Sweep(1, 2); Park(3, 65); Finish(-4, 3);
        StartLevel(20); Park(2, 45); Sweep(1); Park(8, -40); Sweep(6, -8, 5, 3, 4, 2); Park(9, -40);
        Finish(7, 9);
        StartLevel(21); Finish(2, 3, 1, 4);
        StartLevel(22); Sweep(-1, 6, 2, 4); Park(5, 40); Finish(3, 5, 7);
        StartLevel(23); Park(3, 50); Sweep(1); Park(6, 55); Sweep(8); Park(4, -40); Sweep(2, 4, 5, 6, 3);
        Park(9, -40); Finish(7, 9);
        StartLevel(24); Sweep(1, 2); Park(4, -40); Sweep(3, -4); Park(8, 40); Sweep(6, 8);
        Park(7, 40); Finish(5, 7);
        StartLevel(25); Sweep(9); Park(3, -40); Sweep(1, 2, 4, 3); Park(7, -40); Sweep(5, 7);
        Park(8, -40); Sweep(-6, 8); Park(11, 40); Finish(10, 11);
        StartLevel(26); Finish(1, 2);
        StartLevel(27); Sweep(4, 5); Park(2, 25); Sweep(1); Park(3, 40); Finish(2, 3);
        StartLevel(28); Sweep(1); Park(4, -20); Sweep(3, 2, 4); Park(5, -40); Sweep(6, 5);
        Park(8, -40); Finish(7, 8);
        StartLevel(29); Sweep(1); Park(3, 20); Sweep(2, 3); Park(5, -50); Finish(4, 5);
        StartLevel(30); Park(4, 65); Sweep(2); Park(3, -60); Sweep(1, 3); Park(6, -20); Sweep(5, 6, 4);
        Park(8, 50); Finish(7, 9, 10, 8);
    }

    [MenuItem("Rotate Carve/Check puzzles")]
    public static void Run()
    {
        CheckCampaign();
        CheckMultiBladePaint();
        CheckDrag();
        CheckMechanisms();
        var b = new Board(0, prototype: true);
        int hits = 0;
        b.Impact += (a, c, d) => hits++;
        b.Move(0, -5, 0); Check(b.Hit == 1 && !b.Arms[0].Done, "wiper collision");
        for (int j = 0; j < 10; j++) b.Move(0, -.1f, .1f);
        Check(hits == 1, "held contact");
        b.Move(0, .2f, .3f); b.Move(0, -.4f, .5f); Check(hits == 2, "second contact");
        b = new Board(0, prototype: true); b.Move(1, 1, 0); b.Move(1, -.8f, 0);
        Check(Mathf.Abs(b.Arms[1].Extent - 1) < .0001f, "backtracking");
        CheckTether(1, 0, 1);
        CheckTether(2, 2, 5);
        CheckIce();
        int[][] routes = { new[] { -2, 1, -4, 3 }, new[] { 3, -1, 4, -2 }, new[] { -1, 3, 2, 6, -5, 4 }, new[] { 1, 2, 5, 4, 3 } };
        for (int k = 0; k < routes.Length; k++)
        {
            b = new Board(k, prototype: true);
            Check(b.Chained == (k == 1 || k == 2), "chain");
            foreach (var a in b.Arms) Check(b.Pick(a.Tip(a.Angle), includeFrozen: true) == Array.IndexOf(b.Arms, a), "selection");
            b.Hint(); Check(b.Progress == 0, "hint mutation");
            if (k == 2) b.Move(1, 120 * Mathf.Deg2Rad, 0);
            foreach (int step in routes[k])
            {
                // Move the far attachment into the window where the short arm can turn.
                if (k == 1 && step == -1) b.Move(1, -25 * Mathf.Deg2Rad, .5f);
                if (k == 2 && step == 3) b.Move(5, -20 * Mathf.Deg2Rad, .5f);
                if (k == 3 && step == 5) b.Move(2, -100 * Mathf.Deg2Rad, 2);
                int index = Math.Abs(step) - 1;
                for (int j = 0; j < 73; j++) b.Move(index, Math.Sign(step) * Mathf.Deg2Rad * 5, 1);
                Check(b.Chained == ((k == 1 || k == 2) && b.Cleared == 1), "only a linked arm releases the chain");
                Check(b.Arms[index].Done, "route " + k + " step " + step + " hit " + b.Hit);
            }
            Check(b.Won && Mathf.Approximately(b.Progress, 1), "win " + k);
        }
        Debug.Log("ROTATE_CARVE: Board checks passed");
    }
}
