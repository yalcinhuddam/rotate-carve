using UnityEngine;
using UnityEngine.UI;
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
        public Texture2D paint;
        public Texture2D[] paintings;
        public Shader restoration, wiperShader, curlShader, iceShader;
        [Header("Scraped Background")]
        [SerializeField] bool showPaintings;
        [SerializeField, ColorUsage(false)] Color backgroundColor = new Color32(16, 36, 73, 255);
#if UNITY_EDITOR
        [Header("Editor preview (Play Mode)")]
        [SerializeField] bool prototypeBoards;
        [SerializeField, Min(1)] int startLevel = 1;
#endif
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
        static readonly string[] PrototypeNames = { "Temel", "Zincir", "Gergin zincir", "Buz", "Dişliler",
            "Düğme ve bariyer", "Altın anahtar", "Tek yön", "Kilit halkası", "Mıknatıslı uçlar", "Raylı vida", "Çoklu zincir" };
        const string SaveKey = "RotateCarve.Campaign";
        const float ContinueAfter = 1.15f;
        WiperView wipers;
        RectTransform root, hud, menu;
        Canvas canvas;
        Font font;
        Material layer;
        PaintMask mask;
        Chips chips;
        Text title, message, volume, iceCount;
        int displayedIce;
        float icePulseAt;
        Pill iceBadge, pause;
        CanvasGroup notice, stageTag;
        TurnGuide guide;
        float noticeUntil, stageUntil;
        bool ExpandedBoard => !Puzzle.IsPrototype;
        int drag = -1, pointer = -1;
        enum Grip { Arm, Ring, Screw }
        Grip grip;
        float gripOffset;
        ScraperDrag gesture;
        float nextKey;
        bool dirty;
        Rect safe;
        Vector2 screen;
        int Count => Puzzle.IsPrototype ? PrototypeNames.Length : Campaign.Count;
        int ArtIndex => Puzzle.Level % Titles.Length;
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
        Pill Shape(Transform parent, string name, float x, float y, float w, float h, float radius, string hex)
        {
            var p = Box(parent, name, x, y, w, h).gameObject.AddComponent<Pill>();
            p.Radius = radius;
            p.color = Hex(hex);
            p.raycastTarget = false;
            return p;
        }
        Pill Button(Transform parent, string label, float x, float y, float w, float h, UnityEngine.Events.UnityAction action)
        {
            var p = Shape(parent, label, x, y, w, h, h * .5f, "113d40ed");
            p.raycastTarget = true;
            var button = p.gameObject.AddComponent<Button>();
            button.targetGraphic = p;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(action);
            Label(label, 0, 0, w, h, 14, "fff2d3", TextAnchor.MiddleCenter, p.transform);
            return p;
        }

        // Fit the full turning circles in the safe area. The paint extends underneath
        // the system bars. Camera, touch input and cut mask use the same transform.
        void Layout() => FitScreen(new Vector2(Screen.width, Screen.height), Screen.safeArea);

        void FitScreen(Vector2 size, Rect safeArea)
        {
            screen = size;
            safe = safeArea;
            if (safe.width < 1 || safe.height < 1) safe = new Rect(Vector2.zero, screen);
            canvas.scaleFactor = Min(safe.width / 320, safe.height / 510);
            Vector2 units = safe.size / canvas.scaleFactor;
            Vector2 center = (safe.center - screen * .5f) / canvas.scaleFactor;
            hud.sizeDelta = new Vector2(320, units.y);
            hud.anchoredPosition = center;
            Vector2 lo = new(Board.Width, Board.Height), hi = Vector2.zero;
            foreach (var arm in Puzzle.Arms)
            {
                Vector2 reach = Vector2.one * (arm.Radius + 7);
                lo = Vector2.Min(lo, arm.Origin - reach);
                hi = Vector2.Max(hi, arm.Origin + reach);
            }
            if (Puzzle.IsPrototype) { lo = Vector2.zero; hi = Vector2.one * Board.Width; }
            Vector2 span = hi - lo, mid = (hi + lo) * .5f;
            // Campaign boards use temporary labels and can reach the safe edges.
            float verticalPadding = ExpandedBoard ? 10 : 58;
            float zoom = Min((Min(units.x, 370) - 8) / span.x, (units.y - verticalPadding) / span.y);
            // A single introductory arm should not be magnified to fill the whole width.
            if (Puzzle.Arms.Length == 1) zoom = Min(zoom, 1.1f);
            dirty = true;
            root.localScale = Vector3.one * zoom;
            root.anchoredPosition = center + new Vector2(-mid.x, mid.y) * zoom;
            Vector2 window = screen / (canvas.scaleFactor * zoom);
            Vector2 topLeft = new Vector2(-root.anchoredPosition.x, root.anchoredPosition.y) / zoom - window * .5f;
            layer.SetVector("_Window", new Vector4(window.x / Board.Width, window.y / Board.Height,
                topLeft.x / Board.Width, topLeft.y / Board.Height));
        }

        void BuildInterface()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var ui = new GameObject("Sır Altı", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            ui.transform.SetParent(transform, false);
            canvas = ui.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            mask = new PaintMask();
            layer = new Material(restoration);
            layer.SetTexture("_CutTex", mask.Texture);
            var paper = Box(ui.transform, "Paint", 0, 0, 0, 0).gameObject.AddComponent<RawImage>();
            paper.rectTransform.anchorMin = Vector2.zero;
            paper.rectTransform.anchorMax = Vector2.one;
            paper.texture = paint;
            paper.material = layer;
            paper.raycastTarget = false;
            root = Box(ui.transform, "Board", 0, 0, Board.Width, Board.Height);
            root.anchorMin = root.anchorMax = Vector2.one * .5f;
            wipers = new WiperView(transform, wiperShader, curlShader, iceShader, paint, mask);
            Image("Wipers", wipers.Texture, 0, 0, Board.Width, Board.Height);
            chips = Box(root, "Chips", 0, 0, Board.Width, Board.Height).gameObject.AddComponent<Chips>();
            chips.raycastTarget = false;
            guide = Box(root, "First turn", 0, 0, Board.Width, Board.Height).gameObject.AddComponent<TurnGuide>();
            guide.raycastTarget = false;
            iceBadge = Shape(root, "Ice counter", 0, 0, 18, 18, 6, "163e63");
            iceBadge.Border = Hex("eafbff");
            iceCount = Label("", 0, 0, 18, 18, 14, "ffffff", TextAnchor.MiddleCenter, iceBadge.transform);

            hud = Box(ui.transform, "HUD", 0, 0, 320, 510);
            hud.anchorMin = hud.anchorMax = hud.pivot = Vector2.one * .5f;
            var tag = Shape(hud, "Stage", 64, 4, 192, 27, 14, "10383de6");
            stageTag = tag.gameObject.AddComponent<CanvasGroup>();
            title = Label("", 2, 0, 188, 27, 13, "fff3d7", TextAnchor.MiddleCenter, tag.transform);
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            title.resizeTextForBestFit = true;
            title.resizeTextMinSize = 10;
            title.resizeTextMaxSize = 13;
            pause = Button(hud, "II", 276, 6, 35, 35, () => ShowMenu(true));
            var banner = Shape(hud, "Prompt", 15, -48, 290, 42, 18, "10383de8");
            banner.rectTransform.anchorMin = banner.rectTransform.anchorMax = Vector2.zero;
            notice = banner.gameObject.AddComponent<CanvasGroup>();
            message = Label("", 9, 0, 272, 42, 13, "fff4db", TextAnchor.MiddleCenter, banner.transform);
            message.rectTransform.anchorMin = Vector2.zero;
            message.rectTransform.anchorMax = Vector2.one;
            message.rectTransform.sizeDelta = new Vector2(-18, 0);
            menu = Box(hud, "Pause", 0, 0, 188, 216);
            menu.anchorMin = menu.anchorMax = menu.pivot = Vector2.one * .5f;
            Shape(menu, "Panel", 0, 0, 188, 216, 24, "fff2d9");
            Button(menu, "Devam et", 16, 16, 156, 40, () => ShowMenu(false));
            Button(menu, "İpucu", 16, 64, 156, 40, () => { ShowMenu(false); Puzzle.Hint(); ShowNotice(Puzzle.Message); });
            Button(menu, "Baştan", 16, 112, 156, 40, () => Load(Puzzle.Level));
            volume = Button(menu, "Ses açık", 16, 160, 156, 40, () =>
            {
                Sound.Toggle();
                volume.text = Sound.Muted ? "Ses kapalı" : "Ses açık";
            }).GetComponentInChildren<Text>();
        }
        void ShowMenu(bool open)
        {
            drag = pointer = -1;
            menu.gameObject.SetActive(open);
            pause.gameObject.SetActive(!open && !Puzzle.Won);
        }
        void PlaceNotice(bool atTop, bool compact = false)
        {
            var rect = (RectTransform)notice.transform;
            rect.anchorMin = rect.anchorMax = atTop ? Vector2.up : Vector2.zero;
            float width = compact && atTop ? 224 : 290;
            float height = compact ? 28 : 42;
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2((320 - width) * .5f, atTop ? (compact ? -35 : -44) : height + 6);
        }
        void ShowNotice(string text, bool opening = false)
        {
            // Keep the opening grip and its guide visible near the lower edge.
            var arm = Puzzle.Arms[Puzzle.Selected];
            bool atTop = ExpandedBoard && arm.Tip(arm.Angle).y > Board.Height * .75f;
            PlaceNotice(atTop, ExpandedBoard && opening);
            message.text = text;
            noticeUntil = Time.unscaledTime + 3.6f;
            notice.alpha = 1;
        }

        void Awake()
        {
            Application.targetFrameRate = 60;
            Sound = gameObject.AddComponent<CarveSound>();
            BuildInterface();
#if UNITY_EDITOR
            Load(Clamp(startLevel - 1, 0, (prototypeBoards ? PrototypeNames.Length : Campaign.Count) - 1));
#else
            Load(Clamp(PlayerPrefs.GetInt(SaveKey, 0), 0, Campaign.Count - 1));
#endif
        }

#if UNITY_EDITOR
        [ContextMenu("Seçili bölümü yükle (Play Mode)")]
        void Preview()
        {
            if (Application.isPlaying)
                Load(Clamp(startLevel - 1, 0, (prototypeBoards ? PrototypeNames.Length : Campaign.Count) - 1));
        }
#endif
        public void Load(int level)
        {
            Sound.ResetSounds(); chips.Clear(); drag = pointer = -1;
            displayedIce = 0;
            icePulseAt = float.NegativeInfinity;
#if UNITY_EDITOR
            Puzzle = new Board(level, prototypeBoards);
#else
            Puzzle = new Board(level);
#endif
            Puzzle.Carved += (arm, a, b) =>
            {
                dirty = true;
                int fresh = 0;
                for (int blade = 0; blade < arm.Blades; blade++)
                {
                    float offset = blade * arm.Pitch;
                    int count = chips.Sweep(arm, a + offset, b + offset);
                    wipers.Sweep(Puzzle, arm, blade, a + offset, b + offset, count);
                    fresh += count;
                }
                Sound.Scratch(fresh * .68f);
            };
            Puzzle.RailStroke += (arm, from, to) =>
            {
                mask.TrackStroke(Puzzle, arm, from, to);
                dirty = true;
            };
            Puzzle.Impact += (a, b, d) => Sound.OnImpact(Puzzle, a, b, d);
            Puzzle.Finished += Sound.Complete;
            Layout();
            ShowMenu(false);
            ShowNotice(Puzzle.Message, opening: true);
            stageUntil = Time.unscaledTime + 2.1f;
            guide.enabled = !Puzzle.IsPrototype && Campaign.GuideArm(level) >= 0;
            if (guide.enabled) guide.Bind(Puzzle.Arms[Puzzle.Selected]);
            title.text = Puzzle.IsPrototype ? "Test · " + PrototypeNames[level] : "Bölüm " + (level + 1) + "  ·  " + Campaign.Get(level).Name;
            dirty = true; Refresh(); Render();
        }

        void Refresh()
        {
            Board b = Puzzle;
            iceBadge.gameObject.SetActive(b.Frozen);
            if (b.Frozen)
            {
                if (displayedIce != b.IceRemaining)
                {
                    if (displayedIce > 0) icePulseAt = Time.unscaledTime;
                    displayedIce = b.IceRemaining;
                    iceCount.text = displayedIce.ToString();
                }
                var arm = b.Arms[b.IceIndex];
                var middle = arm.Blades > 1 ? arm.Origin : (arm.Origin + arm.Tip(arm.Angle)) * .5f;
                iceBadge.rectTransform.anchoredPosition = new Vector2(middle.x - 9, -middle.y + 10);
            }
            if (guide.enabled && b.Progress > 0) guide.enabled = false;
            if (b.Won)
            {
                pause.gameObject.SetActive(false);
                PlaceNotice(false);
                title.text = showPaintings ? Titles[ArtIndex] : "Bölüm " + (b.Level + 1) + " tamamlandı!";
                message.text = (showPaintings ? Credits[ArtIndex] + "\n" : "") +
                    (b.Level == Count - 1 ? "Başa dönmek için dokun" : "Devam etmek için dokun");
#if !UNITY_EDITOR
                PlayerPrefs.SetInt(SaveKey, (b.Level + 1) % Count);
                PlayerPrefs.Save();
#endif
            }
            else if (b.Hit != -3 || b.IsPrototype || b.IceBrokenAt == Time.unscaledTime)
                ShowNotice(b.Message);
        }

        void Render()
        {
            var b = Puzzle; float now = Time.unscaledTime;
            if (b.Frozen)
            {
                float pulse = Sin(PI * Clamp01((now - icePulseAt) / .34f));
                iceBadge.rectTransform.localScale = Vector3.one * (1 + .32f * pulse);
            }
            if (dirty) { mask.Refresh(b); dirty = false; }
            float elapsed = b.Won ? now - b.CompletedAt : 0;
            stageTag.alpha = !ExpandedBoard || b.Won ? 1 : Clamp01((stageUntil - now) * 3);
            notice.alpha = b.Won ? SmoothStep(0, 1, (elapsed - .75f) / .4f) : Clamp01((noticeUntil - now) * 3);
            layer.SetFloat("_UsePainting", showPaintings ? 1 : 0);
            if (showPaintings)
            {
                var art = paintings[ArtIndex];
                layer.SetTexture("_ArtTex", art);
                float aspect = (float)art.width / art.height * screen.y / screen.x;
                Vector2 crop = new Vector2(Min(1, 1 / aspect), Min(1, aspect));
                crop *= Lerp(.95f, 1, SmoothStep(0, 1, elapsed / 1.1f));
                Vector2 offset = Vector2.Scale(Vector2.one - crop, Focus[ArtIndex]);
                layer.SetVector("_Crop", new Vector4(crop.x, crop.y, offset.x, offset.y));
            }
            else layer.SetColor("_BackgroundColor", backgroundColor);
            layer.SetFloat("_Reveal", SmoothStep(0, 1, (elapsed - .2f) / .65f));
            bool flash = b.Hit != -3 && now - b.HitAt < .43f;
            wipers.Render(b, now, flash, wiperScale, chainScale);
        }

        Vector2 Local(Vector2 screenPoint)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screenPoint, null, out var local);
            return new Vector2(local.x, -local.y);
        }
        public void Press(Vector2 p)
        {
            if (menu.gameObject.activeSelf || Puzzle.Won || p.x < 0 || p.y < 0 || p.x > Board.Width || p.y > Puzzle.PlayHeight) return;
            drag = -1;
            grip = Grip.Arm;
            var main = Puzzle.Arms[0];
            Vector2 offset = p - main.Origin;
            int id = Puzzle.Pick(p, includeFrozen: true);
            if (Puzzle.HasRing && Abs(offset.magnitude - Board.RingRadius) < 14 &&
                Abs(Mathf.DeltaAngle(main.Angle * Rad2Deg, Atan2(offset.y, offset.x) * Rad2Deg)) > 12)
            {
                id = 0; grip = Grip.Ring;
                gripOffset = Atan2(offset.y, offset.x);
            }
            if (Puzzle.OnTrack && offset.magnitude < 16)
            {
                id = 0; grip = Grip.Screw;
                gripOffset = offset.x;
            }
            if (id < 0) return;
            if (!Puzzle.CanMove(id))
            {
                drag = -1;
                Puzzle.Message = Puzzle.Frozen ? Puzzle.IceHint : Puzzle.Instruction;
                Sound.Click();
                ShowNotice(Puzzle.Message);
                Refresh();
                return;
            }
            drag = Puzzle.Selected = Puzzle.Meter = id; Puzzle.Hit = -3;
            if (!Puzzle.IsPrototype) noticeUntil = 0;
            if (ExpandedBoard) stageUntil = 0;
            gesture = new ScraperDrag(Puzzle.Arms[id], p);
            Puzzle.Message = grip == Grip.Ring ? "Halkayı çevirerek kola yer aç." :
                Puzzle.Ratchet(id) != 0 ? Puzzle.DirectionHint(id) :
                Puzzle.PrototypeIndex < 4 || Puzzle.Unlocked || Puzzle.GateOpen && Puzzle.PrototypeIndex == 9
                ? "Kazıyıcıyı iki yönde de döndürebilirsin." : Puzzle.Instruction;
            Refresh();
        }
        public void Slide(Vector2 p)
        {
            if (drag < 0) return;
            if (grip == Grip.Screw)
            {
                var arm = Puzzle.Arms[0];
                float x = arm.Origin.x;
                Puzzle.SlidePivot(p.x - gripOffset);
                if (FloorToInt(x / 12) != FloorToInt(arm.Origin.x / 12)) Sound.Click();
                Refresh(); return;
            }
            if (grip == Grip.Ring)
            {
                Vector2 v = p - Puzzle.Arms[0].Origin;
                if (v.magnitude < 10) return;
                float a = Atan2(v.y, v.x);
                float previous = Puzzle.RingAngle;
                Puzzle.TurnRing(DeltaAngle(gripOffset * Rad2Deg, a * Rad2Deg) * Deg2Rad);
                gripOffset = a;
                if (FloorToInt(previous * 4) != FloorToInt(Puzzle.RingAngle * 4)) Sound.Click();
                Refresh(); return;
            }
            float amount = gesture.Advance(p);
            if (Abs(amount) > 1e-6f)
            {
                Turn(drag, amount);
                if (drag >= 0 && (Puzzle.Ratchet(drag) != 0 || Puzzle.PrototypeIndex == 9))
                    gesture = new ScraperDrag(Puzzle.Arms[drag], p);
            }
        }
        void Turn(int id, float amount)
        {
            bool frozen = Puzzle.Frozen;
            bool open = Puzzle.GateOpen, flying = Puzzle.Flying;
            float angle = Puzzle.Arms[id].Angle;
            Puzzle.Move(id, amount, Time.unscaledTime);
            if (!flying && Puzzle.Flying) Sound.Key();
            if (open != Puzzle.GateOpen)
            {
                if (Puzzle.PrototypeIndex == 9) drag = -1;
                Sound.Gate(Puzzle.GateOpen);
                chips.Spark(Puzzle.PrototypeIndex == 9 ? new Vector2(160, 155) : Board.Button);
            }
            if ((Puzzle.Ratchet(id) != 0 || Puzzle.Coupled(id)) &&
                FloorToInt(angle * 2.5f) != FloorToInt(Puzzle.Arms[id].Angle * 2.5f)) Sound.Click();
            if (frozen && !Puzzle.Frozen) Sound.BreakIce();
            if (Puzzle.Hit != -3) chips.Spark(Puzzle.Contact);
            if (Puzzle.Arms[id].Done) drag = -1;
            Refresh();
        }
        void Update()
        {
            if (screen.x != Screen.width || screen.y != Screen.height || safe != Screen.safeArea) Layout();
            if (Puzzle.Won)
            {
                bool tap = Input.touchCount > 0 ? Input.GetTouch(0).phase == TouchPhase.Began : Input.GetMouseButtonDown(0);
                if (Time.unscaledTime - Puzzle.CompletedAt >= ContinueAfter && (tap || Input.GetKeyDown(KeyCode.Return)))
                    Load((Puzzle.Level + 1) % Count);
                return;
            }
            if (Input.GetKeyDown(KeyCode.Escape)) ShowMenu(!menu.gameObject.activeSelf);
            if (menu.gameObject.activeSelf) return;
            if (Puzzle.Tick(Time.unscaledTime))
            {
                chips.Spark(Puzzle.Arms[1].Origin);
                Sound.Gate(true); Refresh();
            }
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
                Puzzle.Selected = Puzzle.NextAvailable(Puzzle.Selected);
                Puzzle.Meter = Puzzle.Selected; Refresh();
            }
            int direction = Input.GetKey(KeyCode.RightArrow) ? 1 : Input.GetKey(KeyCode.LeftArrow) ? -1 : 0;
            if (direction == 0) nextKey = 0;
            else if (Time.unscaledTime >= nextKey)
            {
                if (Input.GetKey(KeyCode.LeftShift) && Puzzle.HasRing) Puzzle.TurnRing(direction * 5 * Deg2Rad);
                else if (Input.GetKey(KeyCode.LeftShift) && Puzzle.OnTrack) Puzzle.SlidePivot(Puzzle.Arms[0].Origin.x + direction * 4);
                else Turn(Puzzle.Selected, direction * 5 * Deg2Rad);
                Refresh();
                nextKey = Time.unscaledTime + (nextKey == 0 ? .27f : .035f);
            }
        }
        void LateUpdate() => Render();
        void OnApplicationFocus(bool focus) { if (!focus) drag = pointer = -1; }
        void OnDestroy() { wipers?.Dispose(); mask?.Dispose(); Destroy(layer); }
    }
}
