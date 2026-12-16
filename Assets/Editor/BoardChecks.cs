using System;
using UnityEditor;
using UnityEngine;
using RotateCarve;

public static class BoardChecks
{
    static void Check(bool ok, string label) { if (!ok) throw new Exception(label); }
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
                int index = Math.Abs(step) - 1;
                for (int j = 0; j < 73; j++) b.Move(index, Math.Sign(step) * Mathf.Deg2Rad * 5, 1);
                Check(b.Arms[index].Done && !b.Chained, "route " + k + " step " + step + " hit " + b.Hit);
            }
            Check(b.Won && Mathf.Approximately(b.Progress, 1), "win " + k);
        }
        Debug.Log("ROTATE_CARVE: Board checks passed");
    }
}
