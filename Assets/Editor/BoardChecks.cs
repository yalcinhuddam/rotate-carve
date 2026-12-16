using System;
using UnityEditor;
using UnityEngine;
using RotateCarve;

public static class BoardChecks
{
    static void Check(bool ok, string label) { if (!ok) throw new Exception(label); }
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

    [MenuItem("Rotate Carve/Check puzzles")]
    public static void Run()
    {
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
        int[][] routes = { new[] { -2, 1, -4, 3 }, new[] { 3, -1, 4, -2 }, new[] { -1, 3, 2, 6, -5, 4 } };
        for (int k = 0; k < 3; k++)
        {
            b = new Board(k);
            Check(b.Chained == (k > 0), "chain");
            foreach (var a in b.Arms) Check(b.Pick(a.Tip(a.Angle)) == Array.IndexOf(b.Arms, a), "selection");
            b.Hint(); Check(b.Progress == 0, "hint mutation");
            if (k == 2) b.Move(1, 120 * Mathf.Deg2Rad, 0);
            foreach (int step in routes[k])
            {
                // Move the far attachment into the window where the short arm can turn.
                if (k == 1 && step == -1) b.Move(1, -25 * Mathf.Deg2Rad, .5f);
                if (k == 2 && step == 3) b.Move(5, -20 * Mathf.Deg2Rad, .5f);
                int index = Math.Abs(step) - 1;
                for (int j = 0; j < 73; j++) b.Move(index, Math.Sign(step) * Mathf.Deg2Rad * 5, 1);
                Check(b.Chained == (k > 0 && b.Cleared == 1), "only a linked arm releases the chain");
                Check(b.Arms[index].Done, "route " + k + " step " + step + " hit " + b.Hit);
            }
            Check(b.Won && Mathf.Approximately(b.Progress, 1), "win " + k);
        }
        Debug.Log("ROTATE_CARVE: Board checks passed");
    }
}
