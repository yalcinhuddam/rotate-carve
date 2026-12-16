using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace RotateCarve
{
    // Render the 3D parts between the paint and debris layers of the Canvas.
    internal sealed class WiperView
    {
        const int ModelLayer = 1; // TransparentFX, excluded by the main camera.
        readonly Transform root;
        readonly Camera camera;
        readonly Material normal, selected, contact, silver;
        readonly Dictionary<(float radius, bool hub), Mesh> meshes = new();
        readonly Dictionary<(float length, int slot), ChainMesh> chains = new();
        readonly ChainMesh[] links = new ChainMesh[2];
        readonly Part[] ropes = new Part[2];
        readonly MechanismView mechanisms;
        readonly List<PaintCurls> curls = new();
        readonly List<Part[]> models = new();
        readonly List<IceShell> ice = new();
        readonly Shader curlShader;
        readonly Texture paint;
        readonly PaintMask mask;
        readonly Shader iceShader;
        Board current;
        public RenderTexture Texture { get; }

        public WiperView(Transform parent, Shader shader, Shader curlShader, Shader iceShader, Texture paint, PaintMask mask)
        {
            this.mask = mask;
            this.iceShader = iceShader;
            root = new GameObject("3D Wipers").transform;
            root.SetParent(parent, false);
            camera = new GameObject("Wiper Camera").AddComponent<Camera>();
            // In the Editor the Inspector can change meshes, materials and transforms
            // independently of the puzzle. Players only render when a part changes.
            camera.enabled = Application.isEditor;
            camera.transform.SetParent(root, false);
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.clear;
            camera.cullingMask = 1 << ModelLayer;
            camera.allowHDR = false;
            camera.useOcclusionCulling = false;
            camera.nearClipPlane = 1;
            camera.farClipPlane = 250;

            // A small tilt exposes the sides. Compensate Y foreshortening on the paint plane.
            const float tilt = 11;
            float foreshortening = Cos(tilt * Deg2Rad);
            camera.transform.localRotation = Quaternion.Euler(-tilt, 0, 0);
            camera.transform.localPosition = new Vector3(Board.Width * .5f, -Board.Height * .5f, 0)
                - camera.transform.localRotation * Vector3.forward * 120;
            camera.orthographicSize = Board.Height * .5f * foreshortening;
            camera.aspect = Board.Width / (Board.Height * foreshortening);

            var desc = new RenderTextureDescriptor(PaintMask.Size, PaintMask.Height, RenderTextureFormat.ARGB32, 16)
            {
                msaaSamples = 2
            };
            desc.msaaSamples = SystemInfo.GetRenderTextureSupportedMSAASampleCount(desc);
            Texture = new RenderTexture(desc) { name = "Wipers", wrapMode = TextureWrapMode.Clamp };
            camera.targetTexture = Texture;

            Material Finish(string label, Color32 color)
            {
                var material = new Material(shader) { name = label };
                material.SetColor("_Enamel", color);
                material.SetFloat("_Hub", Board.Hub);
                material.SetFloat("_GripRadius", WiperMesh.GripRadius);
                return material;
            }
            normal = Finish("Turquoise", new Color32(9, 201, 194, 255));
            selected = Finish("Amber", new Color32(255, 180, 23, 255));
            contact = Finish("Impact", new Color32(255, 67, 27, 255));
            silver = Finish("Chain steel", new Color32(161, 180, 197, 255));
            for (int i = 0; i < ropes.Length; i++) ropes[i] = new Part(root, "Chain " + (i + 1));
            mechanisms = new MechanismView(root, silver);
            this.curlShader = curlShader;
            this.paint = paint;
        }

        // The pivot belongs to the puzzle. The child transform belongs to the artist.
        internal sealed class Part
        {
            readonly Transform pivot;
            readonly MeshFilter filter;
            readonly MeshRenderer renderer;
            Material lastFinish;
            MaterialPropertyBlock fade;
            float lastOpacity = 1;
            public Transform Model => filter.transform;

            public Part(Transform parent, string name)
            {
                pivot = new GameObject(name + " Pivot").transform;
                pivot.SetParent(parent, false);
                var item = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
                item.layer = ModelLayer;
                item.transform.SetParent(pivot, false);
                filter = item.GetComponent<MeshFilter>();
                renderer = item.GetComponent<MeshRenderer>();
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }

            public void Bind(Mesh mesh, Vector2 origin, float lift = 0)
            {
                if (filter.sharedMesh != mesh)
                {
                    filter.sharedMesh = mesh;
                    pivot.hasChanged = true;
                }
                Position(origin, lift);
            }

            public void Position(Vector2 origin, float lift = 0)
            {
                var position = new Vector3(origin.x, -origin.y, -lift);
                if (pivot.localPosition != position) pivot.localPosition = position;
            }

            public bool Hide()
            {
                if (!pivot.gameObject.activeSelf) return false;
                pivot.gameObject.SetActive(false);
                return true;
            }

            public bool Show(Quaternion rotation, Vector3 scale, Material finish, float opacity = 1)
            {
                bool changed = false;
                if (lastOpacity != opacity)
                {
                    fade ??= new MaterialPropertyBlock();
                    fade.SetFloat("_Opacity", opacity);
                    renderer.SetPropertyBlock(fade);
                    lastOpacity = opacity;
                    changed = true;
                }
                if (!pivot.gameObject.activeSelf)
                {
                    pivot.gameObject.SetActive(true);
                    changed = true;
                }
                if (lastFinish != finish)
                {
                    renderer.sharedMaterial = lastFinish = finish;
                    changed = true;
                }
                if (pivot.localRotation != rotation) pivot.localRotation = rotation;
                if (pivot.localScale != scale) pivot.localScale = scale;
                var model = filter.transform;
                changed |= model.hasChanged || pivot.hasChanged;
                model.hasChanged = pivot.hasChanged = false;
                return changed;
            }
        }

        // Gear partners and multiple blades need independent rolls, even on the same frame.
        public void Sweep(Board board, Board.Arm arm, int blade, float from, float to, int count)
        {
            int id = System.Array.IndexOf(board.Arms, arm);
            int slot = board.Coupled(id) ? id : blade;
            curls[slot].Sweep(arm, blade, models[id][blade].Model, from, to, count);
        }

        void Bind(Board board)
        {
            foreach (var source in curls) source.Clear();
            mechanisms.Bind(board);
            current = board;
            foreach (var shell in ice) shell.Hide();
            if (board.Frozen)
            {
                var frozen = board.Arms[board.IceIndex];
                for (int j = 0; j < frozen.Blades; j++)
                {
                    if (j == ice.Count) ice.Add(new IceShell(root, ModelLayer, iceShader));
                    ice[j].Bind(frozen);
                }
            }
            for (int i = 0; i < links.Length; i++)
            {
                var tether = i == 0 ? board.Chain : board.SecondChain;
                links[i] = null;
                if (tether == null) continue;
                if (!chains.TryGetValue((tether.Length, i), out links[i]))
                {
                    links[i] = new ChainMesh(tether.Length);
                    chains.Add((tether.Length, i), links[i]);
                }
                links[i].Reset(tether);
                ropes[i].Bind(links[i].Mesh, links[i].Origin);
            }
            int sources = board.Coupled(0) ? 2 : 1;
            for (int i = 0; i < board.Arms.Length; i++)
            {
                var arm = board.Arms[i];
                sources = Max(sources, arm.Blades);
                if (i == models.Count) models.Add(new Part[Board.Arm.MaxBlades]);
                for (int j = 0; j < arm.Blades; j++)
                {
                    var key = (arm.Radius, j == 0);
                    if (!meshes.TryGetValue(key, out var mesh))
                    {
                        mesh = new WiperMesh().Build(arm.Radius, j == 0);
                        meshes.Add(key, mesh);
                    }
                    var model = models[i][j] ??= new Part(root, "Wiper " + (i + 1) + (j == 0 ? "" : " Blade " + (j + 1)));
                    model.Bind(mesh, arm.Origin);
                }
                for (int j = arm.Blades; j < models[i].Length; j++) models[i][j]?.Hide();
            }
            for (int i = board.Arms.Length; i < models.Count; i++)
                foreach (var model in models[i]) model?.Hide();
            while (curls.Count < sources) curls.Add(new PaintCurls(root, ModelLayer, curlShader, paint));
        }

        public void Render(Board board, float now, bool flash, Vector3 wiperScale, Vector3 chainScale)
        {
            bool redraw = current != board || !Texture.IsCreated();
            if (current != board) Bind(board);
            redraw |= mechanisms.Render(board, now);
            for (int i = 0; i < links.Length; i++)
            {
                var tether = i == 0 ? board.Chain : board.SecondChain;
                if (links[i] != null && now - tether.ReleasedAt < ChainMesh.FallTime)
                {
                    redraw |= links[i].Update(tether, now);
                    ropes[i].Position(links[i].Origin);
                    var finish = flash && board.Hit == -1 && board.Taut == tether ? contact : silver;
                    redraw |= ropes[i].Show(Quaternion.identity, chainScale, finish);
                }
                else redraw |= ropes[i].Hide();
            }
            for (int i = 0; i < board.Arms.Length; i++)
            {
                var arm = board.Arms[i];
                if (board.PrototypeIndex == 10 && i == 0) models[i][0].Position(arm.Origin);
                float opacity = arm.Done ? 1 - SmoothStep(0, 1, (now - arm.Removed) / .29f) : 1;
                var finish = flash && (board.Hit == i || board.Owner == i) ? contact
                    : board.Selected == i ? selected : normal;
                for (int j = 0; j < arm.Blades; j++)
                {
                    var model = models[i][j];
                    var rotation = Quaternion.AngleAxis(-arm.BladeAngle(j) * Rad2Deg, Vector3.forward);
                    redraw |= opacity > 0 ? model.Show(rotation, wiperScale, finish, opacity) : model.Hide();
                    if (i == board.IceIndex) redraw |= ice[j].Render(model.Model, now - board.IceBrokenAt);
                }
            }
            foreach (var source in curls) redraw |= source.Render(mask, now);
            if (redraw && !camera.enabled) camera.Render();
        }

        public void Dispose()
        {
            foreach (var shell in ice) shell.Dispose();
            foreach (var source in curls) source.Dispose();
            mechanisms.Dispose();
            if (camera) camera.targetTexture = null;
            Texture.Release();
            Object.Destroy(Texture);
            foreach (var mesh in meshes.Values) Object.Destroy(mesh);
            foreach (var chainMesh in chains.Values) Object.Destroy(chainMesh.Mesh);
            Object.Destroy(silver);
            Object.Destroy(normal);
            Object.Destroy(selected);
            Object.Destroy(contact);
        }
    }
}
