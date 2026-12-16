using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using static UnityEngine.Mathf;

namespace RotateCarve
{
    // One pointer gesture. The target keeps following the pointer even at a stop.
    public struct ScraperDrag
    {
        readonly Board.Arm arm;
        float target;
        float? previousAngle;

        public ScraperDrag(Board.Arm arm, Vector2 point)
        {
            this.arm = arm;
            target = arm.Angle;
            Vector2 offset = point - arm.Origin;
            previousAngle = offset.sqrMagnitude > 0 ? Atan2(offset.y, offset.x) : null;
        }

        public float Advance(Vector2 point)
        {
            Vector2 offset = point - arm.Origin;
            if (offset.sqrMagnitude == 0)
            {
                // There is no direction at the exact pivot.
                previousAngle = null;
                return 0;
            }
            float angle = Atan2(offset.y, offset.x);
            float delta = angle - (previousAngle ?? angle);
            previousAngle = angle;
            if (delta > PI) delta -= Board.Tau;
            if (delta <= -PI) delta += Board.Tau;

            float pending = target - arm.Angle;
            target += delta * Clamp01(offset.magnitude / (.85f * arm.Radius));
            float remaining = target - arm.Angle;
            // Obstacles are stationary during a drag. Don't replay the same impact.
            if (Abs(pending) > 1e-6f && pending * remaining > 0) return 0;
            return remaining;
        }
    }

    public sealed class RotateCarveGame : MonoBehaviour
    {
        public Texture2D paint, frame, logo;
        public Texture2D[] paintings;
        public Shader restoration, wiperShader, curlShader, iceShader;
        [Header("3D Model Scale")]
        [Tooltip("Görsel ölçek. X uzunluk, Y genişlik, Z yükseklik. Kazıma ve çarpışma ölçülerini değiştirmez.")]
        [SerializeField] Vector3 wiperScale = Vector3.one;
        [Tooltip("Zincirin iki bağlantı noktasının ortasına göre görsel ölçeği. Çarpışma eğrisini değiştirmez.")]
        [SerializeField] Vector3 chainScale = Vector3.one;
        public Board Puzzle { get; private set; }
        public CarveSound Sound { get; private set; }
        static readonly string[] Titles = { "Yıldızlı Gece", "İnci Küpeli Kız", "Öpücük" };
        static readonly string[] Credits = { "Vincent van Gogh · 1889", "Johannes Vermeer · yaklaşık 1665", "Gustav Klimt · 1907–1908" };
        static readonly Vector2[] Focus = { new(.79f, .5f), new(.5f, .2f), new(.5f, .5f) };
        const float ArtY = 125;
        WiperView wipers;
        // The ice test reuses Starry Night.
        static readonly int[] ArtByLevel = { 0, 1, 2, 0 };
        readonly Pill[] levels = new Pill[ArtByLevel.Length];
        Pill iceBadge;
        RectTransform root;
        Canvas canvas;
        Font font;
        Material layer;
        PaintMask mask;
        Chips chips;
        Text title, total, message, degrees;
        Pill bar, meter, next, volume;
        Texture2D gradient;
        int drag = -1, pointer = -1;
        ScraperDrag gesture;
        float nextKey;
        bool dirty;
        Rect safe;
        Vector2 screen;
        static Color Hex(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out var c); return c; }

        static RectTransform Box(Transform parent, string name, float x, float y, float w, float h)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false); r.anchorMin = r.anchorMax = r.pivot = Vector2.up;
            r.sizeDelta = new Vector2(w, h); r.anchoredPosition = new Vector2(x, -y);
            return r;
        }
        RawImage Image(string label, Texture tex, float x, float y, float w, float h)
        {
            var o = Box(root, label, x, y, w, h).gameObject.AddComponent<RawImage>();
            o.texture = tex; o.raycastTarget = false; return o;
        }
        Text Label(string str, float x, float y, float w, float h, int size, string hex = "fff2d3", TextAnchor align = TextAnchor.MiddleLeft, Transform parent = null)
        {
            var t = Box(parent ? parent : root, str, x, y, w, h).gameObject.AddComponent<Text>();
            t.raycastTarget = false; t.font = font; t.fontSize = size; t.fontStyle = FontStyle.Bold;
            t.color = Hex(hex); t.text = str; t.alignment = align; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = false; return t;
        }
        Pill Shape(string label, float x, float y, float w, float h, float radius, string hex, string edge = null)
        {
            var p = Box(root, label, x, y, w, h).gameObject.AddComponent<Pill>();
            p.Radius = radius; p.color = Hex(hex); if (edge != null) p.Border = Hex(edge);
            p.raycastTarget = false; return p;
        }
        Pill Button(string label, float x, float y, float w, float h, UnityEngine.Events.UnityAction action)
        {
            var p = Shape(label, x, y, w, h, Min(15, w * .5f), "103d44", "77a49a");
            p.Shadow = true; p.raycastTarget = true;
            var button = p.gameObject.AddComponent<Button>(); button.targetGraphic = p;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(action);
            Label(label, 0, 0, w, h, 14, "ffedcd", TextAnchor.MiddleCenter, p.transform);
            return p;
        }
        static void Light(Pill p, bool lit)
        {
            p.color = Hex(lit ? "ffcc7e" : "103d44"); p.Border = Hex(lit ? "ffde98" : "77a49a");
            p.GetComponentInChildren<Text>().color = Hex(lit ? "193838" : "ffedcd"); p.SetVerticesDirty();
        }
        void Layout()
        {
            safe = Screen.safeArea; screen = new Vector2(Screen.width, Screen.height);
            if (safe.width < 1 || safe.height < 1) safe = new Rect(Vector2.zero, screen);
            canvas.scaleFactor = Min(safe.width / 392, safe.height / 615);
            root.anchoredPosition = (safe.center - screen * .5f) / canvas.scaleFactor;
        }
        void BuildInterface()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var ui = new GameObject("Atölye", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            ui.transform.SetParent(transform, false); canvas = ui.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var bg = Box(ui.transform, "Background", 0, 0, 0, 0);
            bg.anchorMin = Vector2.zero; bg.anchorMax = Vector2.one;
            gradient = new Texture2D(160, 240, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            Color c0 = Hex("2f7272"), c1 = Hex("164d50"), c2 = Hex("0a343b");
            for (int y = 0; y < 240; y++) for (int x = 0; x < 160; x++)
                {
                    float d = new Vector2((x / 160f - .5f) / .71f, (y / 240f - .77f) / 1.09f).magnitude;
                    gradient.SetPixel(x, y, d < .55f ? Color.Lerp(c0, c1, d / .55f) : Color.Lerp(c1, c2, (d - .55f) / .45f));
                }
            gradient.Apply(false, true);
            var back = bg.gameObject.AddComponent<RawImage>(); back.texture = gradient; back.raycastTarget = false;
            root = Box(ui.transform, "Game", 0, 0, 384, 586);
            root.anchorMin = root.anchorMax = root.pivot = Vector2.one * .5f;
            Layout();
            Label("K A Z I M A   A T Ö L Y E S İ    ·   360°", 21, 0, 220, 14, 10, "b9e3cf");
            Image("Logo", logo, 21, 17, 172, 43);
            for (int i = 0; i < levels.Length; i++)
            {
                int level = i;
                levels[i] = Button((i + 1).ToString(), 207 + 40 * i, 13, 36, 36, () => Load(level));
                levels[i].Radius = 18;
            }
            title = Label("Tablo", 21, 70, 145, 20, 13);
            total = Label("0 / 4", 320, 70, 43, 20, 13, "fff2d3", TextAnchor.MiddleRight);
            track = Shape("Track", 84, 75, 225, 10, 5, "0b3437");
            bar = Shape("Progress", 84, 75, 225, 10, 5, "ffca62");
            mask = new PaintMask(); layer = new Material(restoration);
            layer.SetTexture("_CutTex", mask.Texture);
            Image("Paint", paint, 32, ArtY, 320, 320).material = layer;
            wipers = new WiperView(transform, wiperShader, curlShader, iceShader, paint, mask);
            Image("Wipers", wipers.Texture, 32, ArtY, 320, 320);
            Image("Frame", frame, 0, ArtY - 32, 384, 384);
            chips = Box(root, "Chips", 32, ArtY, 320, 320).gameObject.AddComponent<Chips>(); chips.raycastTarget = false;
            iceBadge = Shape("Ice counter", 0, 0, 18, 18, 5, "163e63", "eafbff");
            Label("1", 0, 0, 18, 18, 14, "ffffff", TextAnchor.MiddleCenter, iceBadge.transform);
            meter = Shape("Meter", 21, 480, 62, 39, 13, "0c3a3f", "77a49a");
            degrees = Label("0°", 21, 480, 62, 39, 17, "ffdd91", TextAnchor.MiddleCenter);
            message = Label("Message", 94, 476, 269, 49, 14, "fff4db");
            Button("↻ Baştan", 21, 543, 99, 40, () => Load(Puzzle.Level));
            volume = Button("Ses açık", 141, 543, 103, 40, () =>
            {
                Sound.Toggle(); volume.GetComponentInChildren<Text>().text = Sound.Muted ? "Ses kapalı" : "Ses açık";
            });
            next = Button("İpucu", 264, 543, 99, 40, () =>
            {
                if (Puzzle.Won) Load((Puzzle.Level + 1) % levels.Length);
                else { Puzzle.Hint(); Refresh(); }
            });
        }
        Pill track;
        void Awake()
        {
            Application.targetFrameRate = 60;
            Sound = gameObject.AddComponent<CarveSound>();
            BuildInterface(); Load(0);
        }
        public void Load(int level)
        {
            Sound.ResetSounds(); chips.Clear(); drag = pointer = -1;
            Puzzle = new Board(level);
            Puzzle.Carved += (arm, a, b) =>
            {
                dirty = true;
                int fresh = chips.Sweep(arm, a, b);
                wipers.Curls.Sweep(arm, a, b, fresh);
                Sound.Scratch(fresh * .68f);
            };
            Puzzle.Impact += (a, b, d) => Sound.OnImpact(Puzzle, a, b, d);
            Puzzle.Finished += Sound.Complete;
            layer.SetTexture("_ArtTex", paintings[ArtByLevel[level]]);
            for (int i = 0; i < levels.Length; i++) Light(levels[i], level == i);
            dirty = true; Refresh(); Render();
        }
        void Refresh()
        {
            Board b = Puzzle;
            iceBadge.gameObject.SetActive(b.Frozen);
            if (b.Frozen)
            {
                var arm = b.Arms[b.IceIndex];
                var middle = (arm.Origin + arm.Tip(arm.Angle)) * .5f;
                iceBadge.rectTransform.anchoredPosition = new Vector2(32 + middle.x - 9, -ArtY - middle.y + 10);
            }
            title.text = b.Won ? Titles[ArtByLevel[b.Level]] : "Tablo " + (b.Level + 1);
            float start = Min(198, 35 + title.preferredWidth);
            track.rectTransform.anchoredPosition = bar.rectTransform.anchoredPosition = new Vector2(start, -75);
            track.rectTransform.sizeDelta = new Vector2(309 - start, 10);
            bar.rectTransform.sizeDelta = new Vector2((309 - start) * b.Progress, 10);
            total.text = b.Cleared + " / " + b.Arms.Length;
            degrees.text = b.Degrees + "°";
            meter.color = Hex(b.Degrees == 360 ? "ffe5a6" : "0c3a3f");
            degrees.color = Hex(b.Degrees == 360 ? "13534b" : "ffdd91");
            message.text = b.Won ? Credits[ArtByLevel[b.Level]] : b.Message;
            next.GetComponentInChildren<Text>().text = b.Won ? (b.Level == levels.Length - 1 ? "İlk tablo" : "Sonraki →") : "İpucu";
            Light(next, b.Won);
        }
        void Render()
        {
            var b = Puzzle; float now = Time.unscaledTime;
            if (dirty) { mask.Refresh(b); dirty = false; }
            float elapsed = b.Won ? now - b.CompletedAt : 0;
            float zoom = SmoothStep(0, 1, (elapsed - 1) / .62f);
            int artIndex = ArtByLevel[b.Level];
            var art = paintings[artIndex];
            var size = new Vector2(art.width, art.height);
            var cover = size / Min(size.x, size.y); var fit = size / Max(size.x, size.y);
            var offset = Vector2.Lerp(Vector2.Scale(Vector2.one - cover, Focus[artIndex]), (Vector2.one - fit) * .5f, zoom);
            var scale = Vector2.Lerp(cover, fit, zoom);
            layer.SetVector("_Crop", new Vector4(1 / scale.x, 1 / scale.y, -offset.x / scale.x, -offset.y / scale.y));
            layer.SetFloat("_Reveal", SmoothStep(0, 1, (elapsed - .32f) / .68f));
            bool flash = b.Hit != -3 && now - b.HitAt < .43f;
            wipers.Render(b, now, flash, wiperScale, chainScale);
        }
        Vector2 Local(Vector2 screenPoint)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screenPoint, null, out var local);
            return new Vector2(local.x + 192 - 32, 293 - local.y - ArtY);
        }
        public void Press(Vector2 p)
        {
            if (Puzzle.Won || p.x < 0 || p.y < 0 || p.x > 320 || p.y > 320) return;
            int id = Puzzle.Pick(p, includeFrozen: true);
            if (id < 0) return;
            if (!Puzzle.CanMove(id))
            {
                drag = -1;
                Puzzle.Message = Board.IceHint;
                Refresh();
                return;
            }
            drag = Puzzle.Selected = Puzzle.Meter = id; Puzzle.Hit = -3;
            gesture = new ScraperDrag(Puzzle.Arms[id], p);
            Puzzle.Message = "Kazıyıcıyı iki yönde de döndürebilirsin."; Refresh();
        }
        public void Slide(Vector2 p)
        {
            if (drag < 0) return;
            float amount = gesture.Advance(p);
            if (Abs(amount) > 1e-6f) Turn(drag, amount);
        }
        void Turn(int id, float amount)
        {
            bool frozen = Puzzle.Frozen;
            Puzzle.Move(id, amount, Time.unscaledTime);
            if (frozen && !Puzzle.Frozen) Sound.BreakIce();
            if (Puzzle.Hit != -3) chips.Spark(Puzzle.Contact);
            if (Puzzle.Arms[id].Done) drag = -1;
            Refresh();
        }
        void Update()
        {
            if (screen.x != Screen.width || screen.y != Screen.height || safe != Screen.safeArea) Layout();
            if (Puzzle.Won) return;
            if (Input.touchCount > 0)
            {
                for (int i = 0; i < Input.touchCount; i++)
                {
                    var t = Input.GetTouch(i);
                    if (t.phase == TouchPhase.Began && pointer < 0)
                    {
                        Press(Local(t.position)); if (drag >= 0) pointer = t.fingerId;
                    }
                    if (t.fingerId != pointer) continue;
                    if (t.phase == TouchPhase.Moved) Slide(Local(t.position));
                    if (t.phase == TouchPhase.Canceled || t.phase == TouchPhase.Ended) pointer = drag = -1;
                }
            }
            else
            {
                if (pointer >= 0) pointer = drag = -1;
                if (Input.GetMouseButtonDown(0)) Press(Local(Input.mousePosition));
                else if (Input.GetMouseButton(0)) Slide(Local(Input.mousePosition));
                if (Input.GetMouseButtonUp(0)) drag = -1;
            }
            if (drag >= 0) return;
            if (Input.GetKeyDown(KeyCode.Space))
            {
                do Puzzle.Selected = (Puzzle.Selected + 1) % Puzzle.Arms.Length;
                while (!Puzzle.CanMove(Puzzle.Selected));
                Puzzle.Meter = Puzzle.Selected; Refresh();
            }
            int direction = Input.GetKey(KeyCode.RightArrow) ? 1 : Input.GetKey(KeyCode.LeftArrow) ? -1 : 0;
            if (direction == 0) nextKey = 0;
            else if (Time.unscaledTime >= nextKey)
            {
                Turn(Puzzle.Selected, direction * 5 * Deg2Rad);
                nextKey = Time.unscaledTime + (nextKey == 0 ? .27f : .035f);
            }
        }
        void LateUpdate() => Render();
        void OnApplicationFocus(bool focus) { if (!focus) drag = pointer = -1; }
        void OnDestroy() { wipers?.Dispose(); mask?.Dispose(); Destroy(layer); Destroy(gradient); }
    }
}
