using UnityEngine;
using static UnityEngine.Mathf;

namespace RotateCarve
{
    // A level-wide pattern in board coordinates. No cutter positions or radii
    // are involved, so a single sweep can cross both colour boundaries.
    public readonly struct GrassPattern
    {
        public const float HalfBand = 54f;
        readonly int shape;
        readonly float centreY, flip;

        public GrassPattern(int level, int playHeight)
        {
            shape = level % 6;
            centreY = playHeight * .5f;
            flip = (level / 6) % 2 == 0 ? 1 : -1;
        }

        // Values between -HalfBand and +HalfBand form the middle colour.
        public float Sample(Vector2 point)
        {
            float x = (point.x - Board.Width * .5f) * flip;
            float y = point.y - centreY;
            return shape switch
            {
                0 => x - 65 * Sin(y / 84),                              // Winding ribbon
                1 => .42f * x + .48f * y,                               // Diagonal
                2 => new Vector2(x + 42, y - 25).magnitude - 166,        // Offset ring
                3 => .53f * y - .58f * Abs(x - 24) + 46,                // Chevron
                4 => .89f * Abs(x + 12) + .61f * Abs(y) - 139,           // Diamond
                _ => .52f * y + 47 * Sin(x / 61)                         // Wave
            };
        }

        public static int Region(float sample) => sample < -HalfBand ? 0 : sample < HalfBand ? 1 : 2;
    }
}
