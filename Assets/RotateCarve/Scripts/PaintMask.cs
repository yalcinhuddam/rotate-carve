using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace RotateCarve
{
    // Scan-convert the same chipped outline at 2.5 pixels per board unit.
    // The artwork and the shadow are composited by the shader, never read back.
    public sealed class PaintMask : IDisposable
    {
        public const int Size = 800;
        public readonly Texture2D Texture;
        readonly byte[] data = new byte[Size * Size];
        readonly List<int>[] lines = new List<int>[Size];
        Vector2 first, last;
        int top, bottom;
        public PaintMask()
        {
            Texture = new Texture2D(Size, Size, TextureFormat.R8, false, true)
            {
                wrapMode = TextureWrapMode.Clamp,
                name = "Carved sectors"
            };
            for (int i = 0; i < Size; i++) lines[i] = new List<int>(8);
        }
        public void Dispose() => UnityEngine.Object.Destroy(Texture);

        public bool IsCleared(Vector2 p)
        {
            int x = FloorToInt(p.x * Size / 320), y = FloorToInt(p.y * Size / 320);
            return x < 0 || y < 0 || x >= Size || y >= Size || data[y * Size + x] != 0;
        }

        void Start(Vector2 p)
        {
            first = last = p * 2.5f; top = Size; bottom = -1;
        }
        void Edge(Vector2 p)
        {
            Vector2 a = last, b = last = p * 2.5f;
            int dir = a.y < b.y ? 1 : 0;
            if (dir == 0) (a, b) = (b, a);
            int begin = Max(0, CeilToInt(a.y - .5f)), end = Min(Size, CeilToInt(b.y - .5f));
            for (int y = begin; y < end; y++)
            {
                int x = Clamp(RoundToInt(a.x + (y + .5f - a.y) * (b.x - a.x) / (b.y - a.y)), 0, Size);
                lines[y].Add(2 * x + dir);
            }
            top = Min(top, begin); bottom = Max(bottom, end - 1);
        }
        void Close()
        {
            Edge(first / 2.5f);
            for (int y = top; y <= bottom; y++)
            {
                var row = lines[y]; row.Sort();
                int winding = 0, start = 0;
                foreach (int cross in row)
                {
                    int x = cross >> 1;
                    if (winding == 0) start = x;
                    winding += (cross & 1) == 1 ? 1 : -1;
                    if (winding == 0 && x > start) Array.Fill(data, (byte)255, y * Size + start, x - start);
                }
                row.Clear();
            }
        }
        void Sector(Board.Arm arm, int id, int level)
        {
            float r = arm.Radius + Board.Rail;
            int n = CeilToInt(Board.Tau * r / 1.58f);
            float step = Board.Tau / n;
            float Chip(int i)
            {
                double v = Math.Sin((i + 1) * 71.134 + (id + 1) * 137.78 + level * 5.218) * 43356.73;
                return (float)(v - Math.Floor(v));
            }
            Vector2 Rim(float a, int i)
            {
                i = (i % n + n) % n;
                float radius = r + .45f + 1.45f * Sin(15 * a + id) * Cos(9 * a) + Chip(i) * 2.1f + (Chip(i + 485) > .87f ? Chip(i + 935) * 3.3f : 0);
                return arm.Origin + Board.Direction(a) * radius;
            }
            void Side(float a, int sign)
            {
                var axis = Board.Direction(a);
                for (int j = 0; j <= 36; j++)
                {
                    float d = 4 + (r - 6) * (sign == 1 ? 1 - j / 36f : j / 36f);
                    Edge(arm.Origin + axis * d + new Vector2(-axis.y, axis.x) * (sign * (Board.Rail + .18f + Chip(j + 647) * 2.2f)));
                }
            }
            if (arm.Done)
            {
                Start(Rim(0, 0));
                for (int i = 1; i < n; i++) Edge(Rim(i * step, i));
                Close();
                return;
            }
            int begin = CeilToInt(arm.Low / step), end = FloorToInt(arm.High / step) + 1;
            Start(arm.Origin); Side(arm.Low, -1); Edge(Rim(arm.Low, begin));
            for (int i = begin; i < end; i++) Edge(Rim(i * step, i));
            Edge(Rim(arm.High, end - 1)); Side(arm.High, 1); Close();
            Start(arm.Origin + Vector2.right * Board.Hub);
            for (int i = 1; i < 36; i++) Edge(arm.Origin + Board.Direction(i * Board.Tau / 36) * Board.Hub);
            Close();
        }
        public void Refresh(Board board)
        {
            Array.Clear(data, 0, data.Length);
            for (int i = 0; i < board.Arms.Length; i++)
                if (board.Arms[i].Extent > 0) Sector(board.Arms[i], i, board.Level);
            Texture.SetPixelData(data, 0);
            Texture.Apply(false, false);
        }
    }
}
