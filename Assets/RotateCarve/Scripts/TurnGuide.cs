using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;

namespace RotateCarve
{
    // Highlight the suggested grip without indicating a turn direction.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class TurnGuide : MaskableGraphic
    {
        internal System.Func<Vector2, Vector2> Project;
        internal RawImage Hand;
        Board.Arm arm;
        float start;
        const float Transfer = .34f;
        Vector2 from;
        float fromAngle;

        internal void Bind(Board board)
        {
            int id = board.IsPrototype ? -1 : Campaign.GuideArm(board.Level);
            enabled = id >= 0;
            Hand.enabled = enabled && board.Level == 0 && Hand.texture;
            arm = enabled ? board.Arms[id] : null;
            start = Time.unscaledTime;
            SetVerticesDirty();
        }

        internal void Refresh(Board board)
        {
            if (!Hand.enabled)
            {
                if (board.Progress > 0) enabled = false;
                return;
            }

            // Follow the untouched cutter as soon as a turn starts, in either order.
            foreach (var next in board.Arms)
            {
                if (next.Moving || next.Done) continue;
                if (arm != next)
                {
                    from = Hand.rectTransform.anchoredPosition;
                    fromAngle = Hand.rectTransform.localEulerAngles.z;
                    arm = next;
                    start = Time.unscaledTime + Transfer;
                }
                return;
            }
            Hand.enabled = enabled = false;
        }

        Vector2 Grip => arm.Origin + Board.Direction(arm.Angle) * (arm.Radius - WiperMesh.GripInset);
        float TapPhase => Repeat(Time.unscaledTime - start, 1.12f);

        void LateUpdate()
        {
            SetVerticesDirty();
            if (!Hand.enabled) return;
            float phase = TapPhase;
            float lift = 1 - SmoothStep(0, 1, (phase - .16f) / .21f)
                           + SmoothStep(0, 1, (phase - .44f) / .31f);
            float travel = SmoothStep(0, 1, 1 + (Time.unscaledTime - start) / Transfer);
            float tilt = Grip.x > arm.Origin.x ? 22 : -16;
            var hand = Hand.rectTransform;
            hand.localRotation = Quaternion.Euler(0, 0, LerpAngle(fromAngle, tilt, travel));
            hand.localScale = Vector3.one * Lerp(.88f, 1, lift);
            Vector2 rest = Project(Grip) + new Vector2(Sign(tilt) * 5, -10) * lift;
            hand.anchoredPosition = Vector2.Lerp(from, rest, travel) + Vector2.up * (24 * Sin(PI * travel));
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (arm == null) return;
            float t = Repeat((Time.unscaledTime - start) * .65f, 1);
            void Vertex(Vector2 p, Color32 tint) => vh.AddVert(Project(p), tint, Vector2.zero);
            Color32 shadow = new(16, 55, 58, 205), light = new(255, 248, 209, 255);
            var grip = Grip;
            void Ring(float radius, float width, Color32 tint)
            {
                for (int j = 0; j <= 48; j++)
                {
                    Vector2 dir = Board.Direction(j * Board.Tau / 48);
                    int k = vh.currentVertCount;
                    Vertex(grip + dir * (radius - width), tint);
                    Vertex(grip + dir * (radius + width), tint);
                    if (j == 0) continue;
                    vh.AddTriangle(k - 2, k - 1, k);
                    vh.AddTriangle(k, k - 1, k + 1);
                }
            }
            if (Hand.enabled)
            {
                if (Time.unscaledTime < start) return;
                float pulse = Clamp01((TapPhase - .37f) / .49f);
                float r = WiperMesh.GripRadius + 6;
                Ring(r, 2.2f, shadow);
                Ring(r, 1.1f, light);
                if (pulse > 0 && pulse < 1)
                {
                    light.a = (byte)(255 * (1 - pulse));
                    Ring(r + 18 * pulse, 1.9f - pulse, light);
                }
                return;
            }
            float radius = WiperMesh.GripRadius + 5 + 1.5f * Sin(t * Board.Tau);
            Ring(radius, 2.3f, shadow);
            Ring(radius, 1.25f, light);
        }
    }
}
