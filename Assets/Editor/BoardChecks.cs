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

        var b = new Board(0);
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
        var b = new Board(level);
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
        var b = new Board(3);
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
        Check(ice.Angle > start && b.IceBrokenAt == .3f && new Board(3).Frozen, "thaw and reset");
    }

    [MenuItem("Rotate Carve/Check puzzles")]
    public static void Run()
    {
        CheckDrag();
        var b = new Board(0);
        int hits = 0;
        b.Impact += (a, c, d) => hits++;
        b.Move(0, -5, 0); Check(b.Hit == 1 && !b.Arms[0].Done, "wiper collision");
        for (int j = 0; j < 10; j++) b.Move(0, -.1f, .1f);
        Check(hits == 1, "held contact");
        b.Move(0, .2f, .3f); b.Move(0, -.4f, .5f); Check(hits == 2, "second contact");
        b = new Board(0); b.Move(1, 1, 0); b.Move(1, -.8f, 0);
        Check(Mathf.Abs(b.Arms[1].Extent - 1) < .0001f, "backtracking");
        CheckTether(1, 0, 1);
        CheckTether(2, 2, 5);
        CheckIce();
        int[][] routes = { new[] { -2, 1, -4, 3 }, new[] { 3, -1, 4, -2 }, new[] { -1, 3, 2, 6, -5, 4 }, new[] { 1, 2, 5, 4, 3 } };
        for (int k = 0; k < routes.Length; k++)
        {
            b = new Board(k);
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
