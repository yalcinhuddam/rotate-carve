using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;

namespace RotateCarve
{
    public sealed class RotateCarveGame : MonoBehaviour
    {
        [SerializeField] Camera fieldCamera;
        [SerializeField, Range(28, 52)] float cameraTilt = 39;
        [SerializeField, Range(15, 30)] float verticalFov = 23;
        public Texture2D grass, shortGrass, tapHand;
        public Shader restoration, wiperShader, iceShader;
#if UNITY_EDITOR
        [Header("Editor preview (Play Mode)")]
        [SerializeField] bool prototypeBoards;
        [SerializeField, Min(1)] int startLevel = 1;
#endif
        [Header("3D Model Scale")]
        [Tooltip("Görsel ölçek. X uzunluk, Y genişlik, Z yükseklik. Kesim ve çarpışma ölçülerini değiştirmez.")]
        [SerializeField] Vector3 wiperScale = Vector3.one;
        [Tooltip("Zincirin iki bağlantı noktasının ortasına göre görsel ölçeği. Çarpışma eğrisini değiştirmez.")]
        [SerializeField] Vector3 chainScale = Vector3.one;
        public Board Puzzle { get; private set; }
        public CarveSound Sound { get; private set; }
        static readonly string[] PrototypeNames = { "Temel", "Zincir", "Gergin zincir", "Buz", "Dişliler",
            "Düğme ve bariyer", "Altın anahtar", "Tek yön", "Kilit halkası", "Mıknatıslı uçlar", "Raylı vida", "Çoklu zincir" };
        const string SaveKey = "RotateCarve.Campaign";
        const float SweepDelay = .17f, SweepDuration = 2.6f;
        const float SweepEnd = SweepDelay + SweepDuration, ContinueAfter = SweepEnd + .1f;
        WiperView wipers;
        RectTransform root, hud, menu;
        Canvas canvas;
        Font font;
        GrassField field;
        PaintMask mask;
        Chips chips;
        // Simultaneous turns can take several physics steps per frame.
        // Keep only the latest contact for each blade, including linked arms.
        readonly Dictionary<(Board.Arm, int), int> edgeSlots = new(GrassField.MaxEdges);
        readonly Vector4[] cuttingEdges = new Vector4[GrassField.MaxEdges];
        int edgeFrame = -1;
        float bendUntil;
        const float BendDuration = .18f;

        void BendGrass(Board.Arm arm, int blade, float from, float to)
        {
            if (edgeFrame != Time.frameCount)
            {
                edgeFrame = Time.frameCount;
                edgeSlots.Clear();
            }
            if (!edgeSlots.TryGetValue((arm, blade), out int slot))
            {
                slot = edgeSlots.Count;
                if (slot >= cuttingEdges.Length) return;
                edgeSlots.Add((arm, blade), slot);
            }
            // Orient the segment so its left normal always points into fresh grass.
            Vector2 start = arm.Origin, end = arm.Tip(to);
            if (to < from) (start, end) = (end, start);
            cuttingEdges[slot] = new Vector4(start.x, start.y, end.x, end.y);
            bendUntil = Time.unscaledTime + BendDuration;
        }

        Text title, message, volume, iceCount;
        int displayedIce;
        float icePulseAt;
        Pill iceBadge, pause;
        CanvasGroup notice, stageTag;
        sealed class ComboBadge
        {
            public RectTransform Rect;
            public CanvasGroup Group;
            public Text Multiplier;
            public Vector2 Origin;
            public float Started;
        }
        readonly System.Collections.Generic.List<ComboBadge> comboBadges = new();
        const float ComboLifetime = .9f;
        Board.Arm previousFinish;
        float comboAt = float.NegativeInfinity;
        Matrix4x4 restingProjection;
        const float CuttingZoom = .02f;
        float zoom, zoomAtFinish, turnZoomProgress;
        TurnGuide guide;
        float noticeUntil, stageUntil;
        bool ExpandedBoard => !Puzzle.IsPrototype;
        int pointer = -1;
        enum Grip { None, Ring, Screw }
        Grip grip;
        float gripOffset;
        bool dirty;
        Rect safe;
        Vector2 screen;
        float fittedTilt, fittedFov;
        int Count => Puzzle.IsPrototype ? PrototypeNames.Length : Campaign.Count;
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

        // Fit the full turning circles in the safe area. The grass extends underneath
        // the system bars. Camera, touch input and cut mask use the same transform.
        void Layout() => FitScreen(new Vector2(Screen.width, Screen.height), Screen.safeArea);

        void FitScreen(Vector2 size, Rect safeArea)
        {
            fittedTilt = cameraTilt;
            fittedFov = verticalFov;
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
            dirty = true;
            // On tablets the raised rotor caps project above the top turning circle.
            float verticalPadding = ExpandedBoard ? 20 : 58;
            Vector2 room = new(Min(units.x, 380) - 4, units.y - verticalPadding);
            // Fit the whole turning circle at maximum zoom, including the outer teeth.
            field.Fit(Puzzle, new Rect(lo, hi - lo), screen / canvas.scaleFactor, center, room,
                      cameraTilt, verticalFov, CuttingZoom);
            restingProjection = fieldCamera.projectionMatrix;
            zoom = 0;
            wipers.Fit(fieldCamera);
            if (guide.enabled) guide.SetVerticesDirty();
            if (Puzzle.Frozen) PositionIceBadge();
        }

        // The HUD stays in screen space. Project gameplay markers onto that same canvas.
        Vector2 Project(Vector2 p)
        {
            Vector3 uv = fieldCamera.WorldToViewportPoint(new Vector3(p.x, -p.y, 0));
            return new Vector2(uv.x * screen.x, (uv.y - 1) * screen.y) / canvas.scaleFactor;
        }

        void PositionIceBadge()
        {
            var arm = Puzzle.Arms[Puzzle.IceIndex];
            var middle = arm.Blades > 1 ? arm.Origin : (arm.Origin + arm.Tip(arm.Angle)) * .5f;
            iceBadge.rectTransform.anchoredPosition = Project(middle) + new Vector2(-9, 10);
        }

        void BuildInterface()
        {
            // A scene already open during a script reload can predate the camera field.
            if (!fieldCamera) fieldCamera = Camera.main;
            if (!fieldCamera)
            {
                fieldCamera = new GameObject("Grass Camera").AddComponent<Camera>();
                fieldCamera.transform.SetParent(transform, false);
            }
#if UNITY_EDITOR
            // Keep an older in-memory scene playable without overwriting Inspector edits.
            const string art = "Assets/RotateCarve/Art/";
            if (!grass) grass = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(art + "Grass.png");
            if (!tapHand) tapHand = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(art + "TapHand.png");
            if (!shortGrass) shortGrass = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(art + "ShortGrass.png");
#endif
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var ui = new GameObject("Sır Altı", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            ui.transform.SetParent(transform, false);
            canvas = ui.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            mask = new PaintMask();
            field = new GrassField(transform, fieldCamera, restoration, wiperShader, mask, grass, shortGrass);
            root = Box(ui.transform, "Board", 0, 0, 0, 0);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            wipers = new WiperView(transform, wiperShader, iceShader);
            var overlay = Image("Puzzle fixtures", wipers.Texture, 0, 0, 0, 0).rectTransform;
            overlay.anchorMin = Vector2.zero;
            overlay.anchorMax = Vector2.one;
            chips = Box(root, "Chips", 0, 0, Board.Width, Board.Height).gameObject.AddComponent<Chips>();
            chips.raycastTarget = false;
            chips.Bind(field, fieldCamera);
            chips.Project = Project;
            guide = Box(root, "First turn", 0, 0, Board.Width, Board.Height).gameObject.AddComponent<TurnGuide>();
            guide.raycastTarget = false;
            guide.Project = Project;
            var hand = Box(guide.transform, "Tap hand", 0, 0, 60, 60).gameObject.AddComponent<RawImage>();
            hand.texture = tapHand;
            hand.raycastTarget = false;
            hand.rectTransform.pivot = new Vector2(.414f, .91f); // Fingertip
            guide.Hand = hand;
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
            comboBadges.Clear();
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
        ComboBadge GetComboBadge()
        {
            foreach (var item in comboBadges)
                if (!item.Rect.gameObject.activeSelf) return item;

            var pill = Shape(root, "Combo", 0, 0, 136, 36, 18, "103c3f");
            pill.Border = Hex("ffed99");
            pill.Shadow = true;
            var rect = pill.rectTransform;
            rect.pivot = Vector2.one * .5f;
            var group = pill.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            Label("Combo", 5, 0, 78, 36, 19, "fff8da", TextAnchor.MiddleCenter, rect);
            var badge = Shape(rect, "Multiplier", 84, 4, 48, 28, 14, "ffcf42");
            var multiplier = Label("", 0, 0, 48, 28, 20, "133c36", TextAnchor.MiddleCenter, badge.transform);
            for (int i = 0; i < 2; i++)
            {
                var diamond = Shape(rect, "Glint", i == 0 ? -14 : 146, 15, 7, 7, 1, "ffe477");
                diamond.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            }
            var created = new ComboBadge { Rect = rect, Group = group, Multiplier = multiplier };
            comboBadges.Add(created);
            return created;
        }

        void FinishCutter(Board.Arm arm)
        {
            dirty = true;
            int count = Puzzle.ComboCount;
            Sound.Complete(count, Puzzle.Won);
            if (count >= 2)
            {
                if (count == 2 && arm.Removed - previousFinish.Removed < .29f)
                    chips.ComboBurst(previousFinish, count);
                chips.ComboBurst(arm, count);
                var badge = GetComboBadge();
                badge.Origin = arm.Origin;
                badge.Started = arm.Removed;
                badge.Multiplier.text = "x" + count;
                badge.Rect.gameObject.SetActive(true);
                comboAt = arm.Removed;
                zoomAtFinish = zoom;
            }
            if (arm.stoppedByImpact) noticeUntil = 0;
            previousFinish = arm;
        }

        void RenderComboBadges(float now)
        {
            // Project each finish separately so rapid combos can float up together.
            foreach (var badge in comboBadges)
            {
                if (!badge.Rect.gameObject.activeSelf) continue;
                float t = (now - badge.Started) / ComboLifetime;
                if (t >= 1)
                {
                    badge.Rect.gameObject.SetActive(false);
                    continue;
                }

                float pop = Sin(PI * Clamp01(t * 4));
                float fade = SmoothStep(0, 1, (t - .52f) / .48f);
                badge.Group.alpha = menu.gameObject.activeSelf ? 0 : 1 - fade;
                badge.Rect.localScale = Vector3.one * (.66f + .055f * pop - .04f * fade);
                Vector2 p = Project(badge.Origin);
                // Keep the glints and shadow inside the device safe area.
                float scale = canvas.scaleFactor;
                p.x = Clamp(p.x, safe.xMin / scale + 60, safe.xMax / scale - 60);
                float top = (safe.yMax - screen.y) / scale - 16;
                p.y = Clamp(p.y, (safe.yMin - screen.y) / scale + 16, top);
                p.y += Min(36, top - p.y) * (1 - (1 - t) * (1 - t));
                badge.Rect.anchoredPosition = p;
            }
        }

        void RenderCamera(float now, float sweep)
        {
            // One continuous move for all active arms, even when a tap overlaps another.
            bool running = Puzzle.InMotion && !Puzzle.Won;
            turnZoomProgress = MoveTowards(turnZoomProgress, running ? 1 : 0,
                                          Time.unscaledDeltaTime / (running ? .20f : .32f));
            float age = now - comboAt;
            float impulse = 0;
            if (age < .315f)
            {
                float peak = Min(.018f, .006f + .002f * Puzzle.ComboCount);
                impulse = age < .075f ? SmoothStep(zoomAtFinish, peak, age / .075f)
                    : SmoothStep(peak, 0, (age - .075f) / .24f);
            }

            // Blend the combo pulse into the release without stacking magnifications.
            float nextZoom = SmoothStep(impulse, CuttingZoom, turnZoomProgress);
            bool moved = field.FrameSweep(sweep);
            if (!moved && zoom == nextZoom) return;
            zoom = nextZoom;
            // Use the same projection for the meadow, cutter overlay and input rays.
            var projection = restingProjection;
            projection.m00 *= 1 + zoom;
            projection.m11 *= 1 + zoom;
            fieldCamera.projectionMatrix = projection;
            wipers.Fit(fieldCamera);
            if (Puzzle.Frozen) PositionIceBadge();
        }

        void ShowMenu(bool open)
        {
            ReleaseGrip();
            menu.gameObject.SetActive(open);
            guide.gameObject.SetActive(!open);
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
        // Unity restores the scene objects on a script reload, but the board,
        // its callbacks and the GPU wrappers are managed objects lost on reload.
        int reloadLevel;
        bool rebuildAfterReload;

        void BeforeReload()
        {
            if (Puzzle == null) return;
            reloadLevel = Puzzle.Level;
            rebuildAfterReload = true;
            ReleaseViews();
            Destroy(canvas.gameObject);
        }

        void OnEnable()
        {
            if (!Application.isPlaying) return;
            UnityEditor.AssemblyReloadEvents.beforeAssemblyReload += BeforeReload;
            if (!rebuildAfterReload) return;
            rebuildAfterReload = false;
            BuildInterface();
            Load(reloadLevel);
        }

        void OnDisable() => UnityEditor.AssemblyReloadEvents.beforeAssemblyReload -= BeforeReload;

        [ContextMenu("Seçili bölümü yükle (Play Mode)")]
        void Preview()
        {
            if (Application.isPlaying)
                Load(Clamp(startLevel - 1, 0, (prototypeBoards ? PrototypeNames.Length : Campaign.Count) - 1));
        }
#endif
        public void Load(int level)
        {
            edgeSlots.Clear();
            Sound.ResetSounds(); chips.Clear(); ReleaseGrip();
            displayedIce = 0;
            icePulseAt = float.NegativeInfinity;
#if UNITY_EDITOR
            Puzzle = new Board(level, prototypeBoards);
#else
            Puzzle = new Board(level);
#endif
            // The prototype boards share the first lawn. Campaign stages each have their own.
            field.SetMotif(Campaign.Get(Puzzle.IsPrototype ? 0 : level).MotifPath);
            Puzzle.IsAreaCleared = arm =>
            {
                RefreshMask();
                return mask.Covers(arm);
            };
            Puzzle.Carved += (arm, a, b) =>
            {
                dirty = true;
                int fresh = 0;
                for (int blade = 0; blade < arm.Blades; blade++)
                {
                    float offset = blade * arm.Pitch;
                    int cut = chips.Sweep(arm, a + offset, b + offset);
                    if (cut > 0) BendGrass(arm, blade, a + offset, b + offset);
                    fresh += cut;
                }
                Sound.CutGrass(fresh * .68f);
            };
            Puzzle.RailStroke += (arm, from, to) =>
            {
                mask.TrackStroke(Puzzle, arm, from, to);
                dirty = true;
            };
            Puzzle.Impact += (a, b, d) =>
            {
                Sound.OnImpact(Puzzle, a, b, d);
                chips.Spark(Puzzle.Contact);
            };
            Puzzle.ToothClick += Sound.Click;
            foreach (var badge in comboBadges) badge.Rect.gameObject.SetActive(false);
            previousFinish = null;
            comboAt = float.NegativeInfinity;
            turnZoomProgress = 0;
            Puzzle.Finished += FinishCutter;
            Layout();
            ShowMenu(false);
            ShowNotice(Puzzle.Message, opening: true);
            stageUntil = Time.unscaledTime + 2.1f;
            guide.Bind(Puzzle);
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
                PositionIceBadge();
            }
            if (guide.enabled) guide.Refresh(b);
            if (b.Won)
            {
                pause.gameObject.SetActive(false);
                PlaceNotice(false);
                title.text = "Bölüm " + (b.Level + 1) + " tamamlandı!";
                message.text = b.Level == Count - 1 ? "Başa dönmek için dokun" : "Devam etmek için dokun";
#if !UNITY_EDITOR
                PlayerPrefs.SetInt(SaveKey, (b.Level + 1) % Count);
                PlayerPrefs.Save();
#endif
            }
            else if (b.HitAt == Time.unscaledTime || b.IsPrototype || b.IceBrokenAt == Time.unscaledTime)
                ShowNotice(b.Message);
        }

        void RefreshMask()
        {
            if (!dirty) return;
            mask.Rasterize(Puzzle);
            dirty = false;
        }

        void Render()
        {
            var b = Puzzle; float now = Time.unscaledTime;
            float elapsed = b.Won ? now - b.CompletedAt : 0;
            float sweep = Clamp01((elapsed - SweepDelay) / SweepDuration);
            RenderCamera(now, sweep);
            RenderComboBadges(now);
            if (b.Frozen)
            {
                float pulse = Sin(PI * Clamp01((now - icePulseAt) / .34f));
                iceBadge.rectTransform.localScale = Vector3.one * (1 + .32f * pulse);
            }
            RefreshMask();
            mask.Upload();
            if (now >= bendUntil) edgeSlots.Clear();
            // Let the bar clear the title area before showing the success message.
            stageTag.alpha = b.Won ? SmoothStep(0, 1, (sweep - .22f) / .12f)
                : !ExpandedBoard ? 1 : Clamp01((stageUntil - now) * 3);
            notice.alpha = b.Won ? SmoothStep(0, 1, (elapsed - SweepEnd) / .15f) : Clamp01((noticeUntil - now) * 3);
            float bend = SmoothStep(0, 1, (bendUntil - now) / BendDuration);
            field.UpdateGrass(b, cuttingEdges, edgeSlots.Count, bend, sweep);
            if (sweep > 0 && sweep < 1)
                Sound.CutGrass(chips.MowRow(mask) * 11);
            bool flash = b.Hit != -3 && now - b.HitAt < .43f;
            wipers.Render(b, now, flash, wiperScale, chainScale);
        }

        Vector2 Local(Vector2 screenPoint)
        {
            return field.BoardPoint(screenPoint.x / screen.x, screenPoint.y / screen.y);
        }
        void ReleaseGrip()
        {
            pointer = -1;
            grip = Grip.None;
        }

        Vector2 TapPoint(Vector2 screenPoint)
        {
            if (Puzzle.IsPrototype) return Local(screenPoint);
            var ray = fieldCamera.ViewportPointToRay(new Vector3(screenPoint.x / screen.x, screenPoint.y / screen.y, 0));
            Vector2 p = wipers.TouchPoint(ray);
            // Keep the outermost teeth tappable below the raised housing.
            return Puzzle.Pick(p, includeFrozen: true) >= 0 ? p : Local(screenPoint);
        }

        void PressScreen(Vector2 screenPoint)
        {
            if (!RectTransformUtility.RectangleContainsScreenPoint(pause.rectTransform, screenPoint))
                Press(TapPoint(screenPoint));
        }

        public void Press(Vector2 p)
        {
            if (menu.gameObject.activeSelf || Puzzle.Won || p.x < 0 || p.y < 0 || p.x > Board.Width || p.y > Puzzle.PlayHeight) return;
            ReleaseGrip();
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
                ReleaseGrip();
                Puzzle.Message = Puzzle.Frozen ? Puzzle.IceHint : Puzzle.Instruction;
                Sound.Click();
                ShowNotice(Puzzle.Message);
                Refresh();
                return;
            }
            if (grip == Grip.None)
            {
                if (!Puzzle.Tap(id)) return;
            }
            else if (Puzzle.Arms[id].Moving) { ReleaseGrip(); return; }
            else
            {
                Puzzle.Selected = Puzzle.Meter = id;
                Puzzle.Hit = -3;
            }
            if (!Puzzle.IsPrototype) noticeUntil = 0;
            if (ExpandedBoard) stageUntil = 0;
            Puzzle.Message = grip == Grip.Ring ? "Halkayı çevirerek kola yer aç." : Puzzle.Instruction;
            Refresh();
        }
        public void Slide(Vector2 p)
        {
            if (grip == Grip.None || Puzzle.Arms[0].Moving) return;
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
        }
        void DriveTurn()
        {
            bool frozen = Puzzle.Frozen;
            bool open = Puzzle.GateOpen, flying = Puzzle.Flying;
            Puzzle.AdvanceTurn(Min(.05f, Time.unscaledDeltaTime), Time.unscaledTime);
            if (!flying && Puzzle.Flying) Sound.Key();
            if (open != Puzzle.GateOpen)
            {
                Sound.Gate(Puzzle.GateOpen);
                chips.Spark(Puzzle.PrototypeIndex == 9 ? new Vector2(160, 155) : Board.Button);
            }
            if (frozen && !Puzzle.Frozen) Sound.BreakIce();
            Refresh();
        }
        void Update()
        {
            if (screen.x != Screen.width || screen.y != Screen.height || safe != Screen.safeArea ||
                cameraTilt != fittedTilt || verticalFov != fittedFov) Layout();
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
            if (Puzzle.InMotion) DriveTurn();
            if (Puzzle.Won) return;
            if (Input.touchCount > 0)
            {
                for (int i = 0; i < Input.touchCount; i++)
                {
                    var t = Input.GetTouch(i);
                    if (t.phase == TouchPhase.Began && pointer < 0)
                    {
                        PressScreen(t.position);
                        if (grip != Grip.None) pointer = t.fingerId;
                    }
                    if (t.fingerId != pointer) continue;
                    if (t.phase == TouchPhase.Moved) Slide(Local(t.position));
                    if (t.phase == TouchPhase.Canceled || t.phase == TouchPhase.Ended) ReleaseGrip();
                }
            }
            else
            {
                if (pointer >= 0) ReleaseGrip();
                if (Input.GetMouseButtonDown(0)) PressScreen(Input.mousePosition);
                else if (grip != Grip.None && Input.GetMouseButton(0)) Slide(Local(Input.mousePosition));
                if (Input.GetMouseButtonUp(0)) ReleaseGrip();
            }
            if (grip != Grip.None) return;
            if (Input.GetKeyDown(KeyCode.Space))
            {
                Puzzle.Selected = Puzzle.NextAvailable(Puzzle.Selected);
                Puzzle.Meter = Puzzle.Selected; Refresh();
            }
            int direction = Input.GetKeyDown(KeyCode.RightArrow) ? 1 : Input.GetKeyDown(KeyCode.LeftArrow) ? -1 : 0;
            if (direction != 0 || Input.GetKeyDown(KeyCode.Return))
            {
                if (direction != 0 && Input.GetKey(KeyCode.LeftShift) && Puzzle.HasRing) Puzzle.TurnRing(direction * 5 * Deg2Rad);
                else if (direction != 0 && Input.GetKey(KeyCode.LeftShift) && Puzzle.OnTrack) Puzzle.SlidePivot(Puzzle.Arms[0].Origin.x + direction * 4);
                else if (!Puzzle.Tap(Puzzle.Selected)) return;
                Refresh();
            }
        }
        void LateUpdate()
        {
            Render();
            field.DrawGrass();
        }
        void OnApplicationFocus(bool focus) { if (!focus) ReleaseGrip(); }
        void ReleaseViews() { wipers?.Dispose(); mask?.Dispose(); field?.Dispose(); }
        void OnDestroy() => ReleaseViews();
    }
}
