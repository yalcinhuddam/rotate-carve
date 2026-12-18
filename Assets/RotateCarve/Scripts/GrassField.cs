using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace RotateCarve
{
    // The board is the XY plane, with -Z pointing out of the ground. On devices
    // without compute and indirect drawing we tile a shared mesh instead.
    internal sealed class GrassField
    {
        internal const int Layer = 2;
        const int TileSize = 144;
        Rect groundBounds;
        Vector3 playFocus, revealFocus;
        float playDistance, revealDistance, playTilt, revealProgress;
        // One segment per blade, including idle arms. Matches GrassPalette.cginc.
        internal const int MaxEdges = 24;
        readonly Vector4[] arms = new Vector4[MaxEdges];
        readonly Transform root;
        readonly Camera camera;
        readonly Mesh plane, mowerMesh;
        Mesh patch, lushPatch;
        readonly Transform mower;
        readonly Material mowerFinish;
        readonly Vector4[] mowerEdge = new Vector4[MaxEdges];
        public Rect Viewport { get; private set; }
        public bool LushGrass { get; private set; }
        public float CutLine { get; private set; }
        readonly GrassComputeScript meadow;
        Vector2 meadowCorner, meadowSize;
        const float BoardScale = 24;
        readonly Material clippings;
        public readonly Mesh Debris;
        readonly Transform soil;
        readonly List<Transform> tiles = new();
        readonly Material leaves;
        readonly Material Ground;
        Texture2D motif;
        float motifMipBias;
        Matrix4x4 motifProjection;
        Vector4 cutProjection;
        ComputeShader boundShader;
        bool fullyCut;

        public GrassField(Transform parent, Camera camera, Shader shader, Shader wiperShader, PaintMask mask,
                          Texture grass, Texture shortGrass)
        {
            this.camera = camera;
            camera.cullingMask = 1 << Layer;
            camera.orthographic = false;
            camera.allowHDR = false;
            camera.useOcclusionCulling = false;
            root = new GameObject("Meadow").transform;
            root.SetParent(parent, false);
            Ground = new Material(shader) { name = "Clipped lawn", mainTexture = grass };
            Ground.SetTexture("_CutTex", mask.Texture);
            Ground.SetVector("_BoardSize", new Vector4(Board.Width, Board.Height, 0, 0));
            Ground.SetTexture("_ShortGrassTex", shortGrass);
            plane = new Mesh { name = "Lawn bed" };
            plane.vertices = new[] { Vector3.zero, Vector3.right, Vector3.right + Vector3.down, Vector3.down };
            plane.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            soil = Surface(plane, Ground);
            var preset = Resources.Load<SO_GrassSettings>("RotateCarveGrass");
            if (SystemInfo.supportsComputeShaders && SystemInfo.supportsIndirectArgumentsBuffer &&
                preset && preset.shaderToUse && preset.materialToUse && preset.materialToUse.shader.isSupported)
            {
                root.gameObject.layer = Layer;
                meadow = root.gameObject.AddComponent<GrassComputeScript>();
                meadow.currentPresets = preset;
            }
            else
            {
                leaves = new Material(Ground) { name = "Grass stems" };
                leaves.EnableKeyword("GRASS_STEMS");
            }
            clippings = new Material(Ground) { name = "Flying grass" };
            clippings.EnableKeyword("GRASS_CLIPPINGS");
            Debris = new Mesh { name = "Grass clippings" };
            Debris.MarkDynamic();
            Surface(Debris, clippings);

            // The finishing pass traverses the entire camera footprint.
            mowerMesh = new WiperMesh().BuildMower();
            mowerFinish = new Material(wiperShader) { name = "Finishing bar", renderQueue = 2450 };
            mowerFinish.SetColor("_Enamel", new Color32(255, 180, 23, 255));
            mowerFinish.SetFloat("_GripRadius", WiperMesh.MowerRadius);
            mower = Surface(mowerMesh, mowerFinish);
            mower.gameObject.SetActive(false);
        }

        Transform Surface(Mesh mesh, Material material)
        {
            var obj = new GameObject(mesh.name, typeof(MeshFilter), typeof(MeshRenderer));
            obj.layer = Layer;
            obj.transform.SetParent(root, false);
            obj.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = obj.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return obj.transform;
        }

        // Swap all three material inputs before Fit calculates the new projection.
        // DrawGrass also binds this texture on each compute dispatch.
        public void SetMotif(string path)
        {
            var next = Resources.Load<Texture2D>(path);
            if (!next)
            {
                Debug.LogError($"Missing lawn motif at Resources/{path}");
                next = Texture2D.blackTexture;
            }
            if (motif == next) return;

            // Match the apparent detail of the original 1536 px bunny on smaller imports.
            motifMipBias = Log(next.height / 1536f, 2);
            if (next != Texture2D.blackTexture && motifMipBias != 0) next.filterMode = FilterMode.Trilinear;
            void Bind(Material material)
            {
                material.SetTexture("_MotifTex", next);
                material.SetFloat("_MotifMipBias", motifMipBias);
            }
            Bind(Ground);
            Bind(clippings);
            if (leaves) Bind(leaves);
            ReleaseMotif();
            motif = next;
        }

        void ReleaseMotif()
        {
            if (motif && motif != Texture2D.blackTexture) Resources.UnloadAsset(motif);
        }

        // Same transform as CutPoint in GrassPalette.cginc. The mower samples
        // at the roots, whereas the puzzle arms emit clippings at knife height.
        public Vector2 CutPoint(Vector2 root) => root * cutProjection.z + (Vector2)cutProjection;
        public Vector2 GrassRoot(Vector2 cut) => (cut - (Vector2)cutProjection) / cutProjection.z;

        public Vector2 BoardPoint(float u, float v)
        {
            var ray = camera.ViewportPointToRay(new Vector3(u, v, 0));
            var hit = ray.GetPoint(-ray.origin.z / ray.direction.z);
            return new Vector2(hit.x, -hit.y);
        }

        void IncludeFootprint(ref Vector2 lo, ref Vector2 hi)
        {
            lo = Vector2.Min(lo, Vector2.Min(BoardPoint(0, 1), BoardPoint(0, 0)));
            hi = Vector2.Max(hi, Vector2.Max(BoardPoint(1, 1), BoardPoint(1, 0)));
        }

        public void Fit(Board board, Rect play, Vector2 screen, Vector2 offset, Vector2 room,
                        float tilt, float fov, float peakZoom)
        {
            // Materials are reused across levels, including when returning from the menu.
            LushGrass = !board.IsPrototype;
            float lush = LushGrass ? 1f : 0f;
            Ground.SetFloat("_LushGrass", lush);
            clippings.SetFloat("_LushGrass", lush);
            if (leaves) leaves.SetFloat("_LushGrass", lush);

            // Fit the projected turning circles, including the larger near side of
            // each circle. The support of a circle along a frustum plane is r * |n|.
            float sin = Sin(tilt * Deg2Rad), cos = Cos(tilt * Deg2Rad);
            float focal = screen.y * .5f * (1 + peakZoom) / Tan(fov * .5f * Deg2Rad);
            float slopeX = 2 * focal / room.x, slopeY = 2 * focal * cos / room.y;
            // Balance the near and far edges in projection, then centre the
            // outermost turning circles even when they lie at different depths.
            Vector2 focus = play.center + Vector2.up * (play.height * .5f * sin / slopeY);
            float left = float.NegativeInfinity, right = float.NegativeInfinity;
            float support = Sqrt(slopeX * slopeX + sin * sin);
            foreach (var arm in board.Arms)
            {
                Vector2 delta = arm.Origin - focus;
                float extent = delta.y * sin + (arm.Radius + 7) * support;
                left = Max(left, extent - delta.x * slopeX);
                right = Max(right, extent + delta.x * slopeX);
            }
            float distance = (left + right) * .5f;
            if (!board.IsPrototype) focus.x += (right - left) * .5f / slopeX;
            if (board.Arms.Length == 1) distance = Max(distance, focal / 1.15f);
            distance = Max(distance, (play.yMax - focus.y) * (slopeY + sin));
            distance = Max(distance, (focus.y - play.yMin) * (slopeY - sin));
            if (board.IsPrototype) distance = Max(distance, play.width * .5f * slopeX + (play.yMax - focus.y) * sin);

            playFocus = new Vector3(focus.x, -focus.y, 0);
            playTilt = tilt;
            playDistance = distance;
            // On stacked two-cutter boards, keep the eyes out of the uncut
            // strip between the discs. The final camera centres the same motif.
            float offsetY = board.Arms.Length == 2 && play.height > play.width * 1.5f ? .09f * play.height : 0;
            revealFocus = new Vector3(play.center.x, -play.center.y + offsetY, 0);
            revealDistance = distance * .94f;
            camera.nearClipPlane = distance * .1f;
            camera.farClipPlane = distance * 2;
            camera.fieldOfView = fov;
            camera.aspect = screen.x / screen.y;
            camera.ResetProjectionMatrix();
            var projection = camera.projectionMatrix;
            projection.m02 -= 2 * offset.x / screen.x;
            projection.m12 -= 2 * offset.y / screen.y;
            camera.projectionMatrix = projection;

            // Keep both ends of the camera move on the same patch of grass.
            Vector2 corner = focus, limit = focus;
            FrameLawn(1);
            // Anchor the motif to the lawn. Fit its proportions in the final
            // camera view once, then keep the same points through the sweep.
            float aspect = (float)motif.width / motif.height;
            float width = Min(room.x * .95f, room.y * .78f * aspect);
            var projectionForMotif = camera.projectionMatrix;
            projectionForMotif.m02 = projectionForMotif.m12 = 0;
            var scale = new Vector3(screen.x / width, screen.y * aspect / width, 1);
            motifProjection = motif == Texture2D.blackTexture ? Matrix4x4.zero :
                Matrix4x4.Scale(scale) * projectionForMotif * camera.worldToCameraMatrix;
            Ground.SetMatrix("_MotifProjection", motifProjection);
            clippings.SetMatrix("_MotifProjection", motifProjection);
            if (leaves) leaves.SetMatrix("_MotifProjection", motifProjection);
            IncludeFootprint(ref corner, ref limit);
            FrameLawn(0);
            // Intersect each upright stem with the knife plane, then project
            // that point back into the board mask. Freeze it for the final pan.
            Vector3 eye = camera.transform.position;
            float ratio = WiperMesh.KnifeHeight / (-eye.z - WiperMesh.KnifeHeight);
            cutProjection = new Vector4(-eye.x * ratio, eye.y * ratio, 1 + ratio, 0);
            Ground.SetVector("_CutProjection", cutProjection);
            if (leaves)
            {
                leaves.SetVector("_CutProjection", cutProjection);
                leaves.SetFloat("_CanopyHeight", WiperMesh.CanopyHeight);
                leaves.SetFloat("_KnifeHeight", WiperMesh.KnifeHeight);
                leaves.SetFloat("_RotorRadius", WiperMesh.GripRadius);
            }
            IncludeFootprint(ref corner, ref limit);
            Vector2 window = limit - corner;
            groundBounds = Viewport = new Rect(corner, window);
            soil.localPosition = new Vector3(corner.x, -corner.y, 0);
            soil.localScale = new Vector3(window.x, window.y, 1);
            if (meadow)
            {
                FitMeadow(corner, window);
                BindMeadow();
                return;
            }
            // Reuse one tile mesh per density when switching campaign levels.
            Mesh stems = LushGrass ? (lushPatch ??= BuildPatch(true)) : (patch ??= BuildPatch(false));
            int count = 0;
            // Include plants rooted below the screen whose tips lean into the view.
            int firstX = FloorToInt((corner.x - 36) / TileSize);
            int firstY = FloorToInt((corner.y - 24) / TileSize);
            for (int y = firstY; y * TileSize < corner.y + window.y + 128; y++)
                for (int x = firstX; x * TileSize < corner.x + window.x + 36; x++)
                {
                    if (count == tiles.Count) tiles.Add(Surface(stems, leaves));
                    var tile = tiles[count++];
                    var filter = tile.GetComponent<MeshFilter>();
                    if (filter.sharedMesh != stems) filter.sharedMesh = stems;
                    tile.gameObject.SetActive(true);
                    tile.localPosition = new Vector3(x * TileSize, -y * TileSize, 0);
                }
            for (; count < tiles.Count; count++) tiles[count].gameObject.SetActive(false);
        }

        // Let the last cutter fade before following the bar into an overhead view.
        public bool FrameSweep(float sweep)
        {
            float reveal = SmoothStep(0, 1, InverseLerp(.30f, 1, sweep));
            if (reveal == revealProgress) return false;
            FrameLawn(reveal);
            return true;
        }

        // Orbit the fixed lawn. The cut mask and motif stay anchored to the same roots.
        void FrameLawn(float reveal)
        {
            revealProgress = reveal;
            var rotation = Quaternion.Euler(-Lerp(playTilt, 0, reveal), 0, 0);
            Vector3 target = Vector3.Lerp(playFocus, revealFocus, reveal);
            float distance = Lerp(playDistance, revealDistance, reveal);
            camera.transform.SetPositionAndRotation(target - rotation * Vector3.forward * distance, rotation);
        }

        void FitMeadow(Vector2 corner, Vector2 window)
        {
            if (meadowSize == window && meadowCorner == corner && meadow.BoardShader) return;
            meadowSize = window;
            meadowCorner = corner;

            // Cap the triangle buffer on unusually wide or tall viewports.
            Vector2 origin = corner - new Vector2(40, 24);
            Vector2 span = window + new Vector2(80, 152);
            float step = Max(7.2f, Sqrt(span.x * span.y / 13500));
            int cols = CeilToInt(span.x / step), rows = CeilToInt(span.y / step);
            var points = new List<GrassData>(cols * rows);
            var random = new System.Random(6753);
            float Rand() => (float)random.NextDouble();
            for (int y = 0; y < rows; y++)
            for (int x = 0; x < cols; x++)
            {
                Vector2 p = origin + new Vector2(x + Rand(), y + Rand()) * step;
                float warmth = Mathf.PerlinNoise(p.x / 53, p.y / 53) - .5f;
                points.Add(new GrassData
                {
                    position = new Vector3(p.x, -p.y, 0),
                    normal = Vector3.up,
                    length = new Vector2(.125f + .061f * Rand(), (1.13f + .22f * Rand()) * WiperMesh.GrassHeightScale),
                    color = new Vector3(.98f + .68f * warmth, 1 + .23f * warmth, 1 - .34f * warmth)
                });
            }
            Vector2 center = origin + span * .5f;
            meadow.SetViewport(camera, new Bounds(new Vector3(center.x, -center.y, -40),
                new Vector3(span.x + 80, span.y + 80, 100)), points);
        }

        void BindMeadow()
        {
            boundShader = meadow.BoardShader;
            var shader = boundShader;
            shader.SetVector("_BoardSize", new Vector4(Board.Width, Board.Height, 0, 0));
            shader.SetMatrix("_MotifProjection", motifProjection);
            shader.SetFloat("_MotifMipBias", motifMipBias);
            shader.SetVector("_CutProjection", cutProjection);
            shader.SetFloat("_BoardScale", BoardScale);
            shader.SetFloat("_LushGrass", LushGrass ? 1f : 0f);
            meadow.BoardMaterial.SetFloat("_LushGrass", LushGrass ? 1f : 0f);
            shader.SetFloat("_CanopyHeight", WiperMesh.CanopyHeight);
            shader.SetFloat("_KnifeHeight", WiperMesh.KnifeHeight);
            shader.SetFloat("_RotorRadius", WiperMesh.GripRadius);
        }

        void MoveMower(float sweep)
        {
            bool running = sweep > 0 && sweep < 1;
            if (mower.gameObject.activeSelf != running) mower.gameObject.SetActive(running);

            if (!running)
            {
                CutLine = sweep >= 1 ? groundBounds.yMax + 160 : groundBounds.yMin - 160;
                return;
            }

            // Traverse at a constant screen speed. Use the visible width of this
            // row for the axles and the particle emission, even on notched screens.
            float v = Lerp(1.045f, -.09f, sweep);
            Vector2 left = BoardPoint(0, v), right = BoardPoint(1, v);
            Viewport = new Rect(left.x, groundBounds.y, right.x - left.x, groundBounds.height);
            CutLine = left.y;
            float scale = Viewport.width / WiperMesh.MowerWidth;
            float axle = CutLine - .92f * WiperMesh.MowerRadius * scale;
            WiperMesh.PlaceOnGrass(mower, camera.transform.position, new Vector3(left.x, -axle, 0),
                                   WiperMesh.CanopyHeight, scale, scale * .65f);
            mowerFinish.SetFloat("_Spin", -sweep * Board.Tau * 8);
        }

        int TraceArms(Board board)
        {
            int count = 0;
            foreach (var arm in board.Arms)
            {
                if (arm.Done) continue;
                for (int i = 0; i < arm.Blades && count < arms.Length; ++i)
                {
                    var head = arm.Origin + Board.Direction(arm.BladeAngle(i)) * (arm.Radius - WiperMesh.GripInset);
                    arms[count++] = new Vector4(arm.Origin.x, arm.Origin.y, head.x, head.y);
                }
            }
            return count;
        }

        public void UpdateGrass(Board board, Vector4[] edges, int edgeCount, float bend, float sweep)
        {
            int armCount = TraceArms(board);
            MoveMower(sweep);
            if (mower.gameObject.activeSelf)
            {
                // Feed the advancing bar to the same grass interaction as the puzzle arms.
                // Orient the segment left to right to press stems down-screen.
                float y = CutLine - 4;
                mowerEdge[0] = new Vector4(Viewport.xMin, y, Viewport.xMax, y);
                edges = mowerEdge;
                edgeCount = 1;
                bend = .58f;
            }
            Ground.SetFloat("_CutLine", CutLine);
            if (!meadow)
            {
                if (armCount > 0) leaves.SetVectorArray("_Arms", arms);
                leaves.SetInteger("_ArmCount", armCount);
                if (edgeCount > 0) leaves.SetVectorArray("_Edges", edges);
                leaves.SetInteger("_EdgeCount", edgeCount);
                leaves.SetFloat("_Bend", bend);
                leaves.SetFloat("_CutLine", CutLine);
                return;
            }

            // The package recreates its buffers when the component is re-enabled.
            fullyCut = sweep >= 1;
            if (!meadow.isActiveAndEnabled) return;
            if (boundShader != meadow.BoardShader) BindMeadow();
            if (armCount > 0) boundShader.SetVectorArray("_Arms", arms);
            boundShader.SetInt("_ArmCount", armCount);
            if (edgeCount > 0) boundShader.SetVectorArray("_Edges", edges);
            boundShader.SetInt("_EdgeCount", edgeCount);
            boundShader.SetFloat("_Bend", bend);
            boundShader.SetFloat("_CutLine", CutLine);
        }

        public void DrawGrass()
        {
            if (!meadow || !meadow.isActiveAndEnabled) return;
            // Editor startup can invalidate the bindings between layout and
            // the first dispatch. Bind all inputs after the mask upload.
            int kernel = meadow.BoardKernel;
            boundShader.SetTexture(kernel, "_CutTex", Ground.GetTexture("_CutTex"));
            boundShader.SetTexture(kernel, "_MotifTex", motif);
            boundShader.SetTexture(kernel, "_MainTex", Ground.mainTexture);
            meadow.DrawViewport(fullyCut);
        }

        static Mesh BuildPatch(bool lush)
        {
            const int cells = 25;
            // Six two-segment blades fit in the original four-blade budget.
            int blades = lush ? 6 : 4, segments = lush ? 2 : 3;
            int leaves = cells * cells * blades;
            const float step = (float)TileSize / cells;
            var vertices = new Vector3[leaves * (2 * segments + 1)];
            var data = new Vector4[vertices.Length];
            var shading = new Vector2[vertices.Length];
            var indices = new int[leaves * (2 * segments - 1) * 3];
            var random = new System.Random(6753);
            float Rand() => (float)random.NextDouble();
            int v = 0, t = 0;
            for (int y = 0; y < cells; y++)
            for (int x = 0; x < cells; x++)
            {
                var clump = new Vector3(x + Rand(), -(y + Rand()), 0) * step;
                float height = (56 + Rand() * 16) * WiperMesh.GrassHeightScale;
                float phase = Rand() * 2 * PI;
                for (int blade = 0; blade < blades; blade++)
                {
                    float angle = phase + (blade + Rand() * .65f) * (2 * PI / blades);
                    Vector3 outward = new(Cos(angle), Sin(angle), 0);
                    var origin = clump + outward * (.5f + 1.5f * Rand());
                    var lean = outward * (3 + 10 * Rand());
                    float length = height * (.75f + .34f * Rand());
                    float width = 2.45f + Rand() * 1.65f;
                    if (lush) width *= .84f;
                    float yaw = (Rand() - .5f) * 1.95f;
                    float twist = (Rand() - .5f) * 1.8f;
                    float variation = Rand();
                    int start = v;
                    // A twisting ribbon with a common mask coordinate for every vertex.
                    for (int row = 0; row <= segments; row++)
                    {
                        float h = (float)row / segments;
                        var center = origin + lean * (h * h);
                        center.z = -length * h * (1.1f - .1f * h);
                        float rotation = yaw + twist * h;
                        Vector3 across = new(Cos(rotation), Sin(rotation), 0);
                        across *= width * (1 - .78f * h * h);
                        bool tip = row == segments;
                        for (int side = tip ? 0 : -1; side <= 1; side += 2)
                        {
                            vertices[v] = center + side * across;
                            // Bake the light across the twisted face. Row 1 is the cut end.
                            shading[v] = new Vector2(.08f * across.y / width - .05f * side, row);
                            data[v++] = new Vector4(origin.x, origin.y, h, variation);
                        }
                    }
                    // Consecutive triplets form a strip ending in one pointed tip.
                    for (int j = start; j < v - 2; j++)
                    {
                        int flip = (j - start) & 1;
                        indices[t++] = j + flip;
                        indices[t++] = j + 1 - flip;
                        indices[t++] = j + 2;
                    }
                }
            }
            var mesh = new Mesh { name = "Curved grass blades", vertices = vertices };
            mesh.SetUVs(0, data);
            mesh.SetUVs(1, shading);
            mesh.triangles = indices;
            var bounds = mesh.bounds;
            bounds.Expand(56);
            mesh.bounds = bounds;
            mesh.UploadMeshData(true);
            return mesh;
        }

        public void Dispose()
        {
            Object.Destroy(root.gameObject);
            Object.Destroy(mowerMesh);
            Object.Destroy(mowerFinish);
            Object.Destroy(patch);
            Object.Destroy(lushPatch);
            Object.Destroy(plane);
            Object.Destroy(Debris);
            Object.Destroy(clippings);
            Object.Destroy(Ground);
            Object.Destroy(leaves);
            ReleaseMotif();
        }
    }
}
