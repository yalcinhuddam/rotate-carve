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
        public const int Size = Board.Width * 5 / 2, Height = Board.Height * 5 / 2;
        public readonly Texture2D Texture;
        readonly byte[] data = new byte[Size * Height];
        readonly List<int>[] lines = new List<int>[Height];
        Vector2 first, last;
        int top, bottom;
        public PaintMask()
        {
            Texture = new Texture2D(Size, Height, TextureFormat.R8, false, true)
            {
                wrapMode = TextureWrapMode.Clamp,
                name = "Carved sectors"
            };
            for (int i = 0; i < Height; i++) lines[i] = new List<int>(8);
        }
        public void Dispose()
        {
            if (Application.isPlaying) UnityEngine.Object.Destroy(Texture);
            else UnityEngine.Object.DestroyImmediate(Texture);
        }

        public bool IsCleared(Vector2 p)
        {
            int x = FloorToInt(p.x * Size / Board.Width), y = FloorToInt(p.y * Size / Board.Width);
            return x < 0 || y < 0 || x >= Size || y >= Height || data[y * Size + x] != 0;
        }

        void Start(Vector2 p)
        {
            first = last = p * 2.5f; top = Height; bottom = -1;
        }
        void Edge(Vector2 p)
        {
            Vector2 a = last, b = last = p * 2.5f;
            int dir = a.y < b.y ? 1 : 0;
            if (dir == 0) (a, b) = (b, a);
            int begin = Max(0, CeilToInt(a.y - .5f)), end = Min(Height, CeilToInt(b.y - .5f));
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
        void Sector(Board.Arm arm, int id, int level, float low, float high)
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
            int begin = CeilToInt(low / step), end = FloorToInt(high / step) + 1;
            Start(arm.Origin); Side(low, -1); Edge(Rim(low, begin));
            for (int i = begin; i < end; i++) Edge(Rim(i * step, i));
            Edge(Rim(high, end - 1)); Side(high, 1); Close();
            Start(arm.Origin + Vector2.right * Board.Hub);
            for (int i = 1; i < 36; i++) Edge(arm.Origin + Board.Direction(i * Board.Tau / 36) * Board.Hub);
            Close();
        }
        // Rail strokes stay where they were scraped, even if the screw moves
        // several times between rendered frames.
        Board owner;
        public void TrackStroke(Board board, Board.Arm arm, float from, float to)
        {
            if (board == owner && board.PrototypeIndex == 10 && arm == board.Arms[0])
                Sector(arm, 0, board.Level, Min(from, to), Max(from, to));
        }

        public void Refresh(Board board)
        {
            if (owner != board || board.PrototypeIndex != 10) Array.Clear(data, 0, data.Length);
            owner = board;
            for (int i = 0; i < board.Arms.Length; i++)
            {
                var arm = board.Arms[i];
                if (arm.Extent > 0 && (board.PrototypeIndex != 10 || i != 0))
                {
                    // A completed group is one disc. Before that, every blade cuts its own sector.
                    int sectors = arm.Done ? 1 : arm.Blades;
                    for (int j = 0; j < sectors; j++)
                    {
                        float offset = j * arm.Pitch;
                        Sector(arm, i, board.Level, arm.Low + offset, arm.High + offset);
                    }
                }
            }
            Texture.SetPixelData(data, 0);
            Texture.Apply(false, false);
        }
    }
}
