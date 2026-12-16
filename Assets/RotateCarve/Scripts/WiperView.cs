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
        readonly Dictionary<float, Mesh> meshes = new();
        readonly Dictionary<int, ChainMesh> chains = new();
        ChainMesh links;
        readonly List<Part> models = new();
        readonly Part chain;
        readonly PaintMask mask;
        readonly Shader iceShader;
        IceShell ice;
        public PaintCurls Curls { get; }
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
            camera.transform.localPosition = new Vector3(160, -160, 0)
                - camera.transform.localRotation * Vector3.forward * 120;
            camera.orthographicSize = 160 * foreshortening;
            camera.aspect = 1 / foreshortening;

            var desc = new RenderTextureDescriptor(960, 960, RenderTextureFormat.ARGB32, 16)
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
                return material;
            }
            normal = Finish("Turquoise", new Color32(9, 201, 194, 255));
            selected = Finish("Amber", new Color32(255, 180, 23, 255));
            contact = Finish("Impact", new Color32(255, 67, 27, 255));
            silver = Finish("Chain steel", new Color32(161, 180, 197, 255));
            chain = new Part(root, "Chain");
            Curls = new PaintCurls(root, ModelLayer, curlShader, paint);
        }

        // The pivot belongs to the puzzle. The child transform belongs to the artist.
        sealed class Part
        {
            readonly Transform pivot;
            readonly MeshFilter filter;
            readonly MeshRenderer renderer;
            Material lastFinish;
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

            public void Bind(Mesh mesh, Vector2 origin)
            {
                filter.sharedMesh = mesh;
                Position(origin);
            }

            public void Position(Vector2 origin)
            {
                var position = new Vector3(origin.x, -origin.y, 0);
                if (pivot.localPosition != position) pivot.localPosition = position;
            }

            public bool Hide()
            {
                if (!pivot.gameObject.activeSelf) return false;
                pivot.gameObject.SetActive(false);
                return true;
            }

            public bool Show(Quaternion rotation, Vector3 scale, Material finish)
            {
                bool changed = false;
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

        void Bind(Board board)
        {
            Curls.Clear();
            current = board;
            ice?.Hide();
            if (board.Frozen)
            {
                ice ??= new IceShell(root, ModelLayer, iceShader);
                ice.Bind(board.Arms[board.IceIndex]);
            }
            links = null;
            if (board.Chained)
            {
                if (!chains.TryGetValue(board.Level, out links))
                {
                    links = new ChainMesh(board.Chain.Length);
                    chains.Add(board.Level, links);
                }
                links.Reset(board.Chain);
                chain.Bind(links.Mesh, links.Origin);
            }
            for (int i = 0; i < board.Arms.Length; i++)
            {
                var arm = board.Arms[i];
                if (!meshes.TryGetValue(arm.Radius, out var mesh))
                {
                    mesh = new WiperMesh().Build(arm.Radius);
                    meshes.Add(arm.Radius, mesh);
                }
                if (i == models.Count) models.Add(new Part(root, "Wiper " + (i + 1)));
                models[i].Bind(mesh, arm.Origin);
            }
            for (int i = board.Arms.Length; i < models.Count; i++) models[i].Hide();
        }

        public void Render(Board board, float now, bool flash, Vector3 wiperScale, Vector3 chainScale)
        {
            bool redraw = current != board || !Texture.IsCreated();
            if (current != board) Bind(board);
            if (links != null && now - board.Chain.ReleasedAt < ChainMesh.FallTime)
            {
                redraw |= links.Update(board.Chain, now);
                chain.Position(links.Origin);
                var chainFinish = flash && board.Hit == -1 ? contact : silver;
                redraw |= chain.Show(Quaternion.identity, chainScale, chainFinish);
            }
            else redraw |= chain.Hide();
            Transform moving = null;
            for (int i = 0; i < board.Arms.Length; i++)
            {
                var arm = board.Arms[i];
                var model = models[i];
                if (arm == Curls.Source) moving = model.Model;
                float scale = arm.Done ? 1 - SmoothStep(0, 1, (now - arm.Removed) / .29f) : 1;
                var finish = flash && (board.Hit == i || board.Owner == i) ? contact
                    : board.Selected == i ? selected : normal;
                var rotation = Quaternion.AngleAxis(-arm.Angle * Rad2Deg, Vector3.forward);
                redraw |= scale > 0 ? model.Show(rotation, wiperScale * scale, finish) : model.Hide();
            }
            if (board.IceIndex >= 0 && ice != null)
                redraw |= ice.Render(models[board.IceIndex].Model, now - board.IceBrokenAt);
            redraw |= Curls.Render(moving, mask, now);
            if (redraw && !camera.enabled) camera.Render();
        }

        public void Dispose()
        {
            ice?.Dispose();
            Curls.Dispose();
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
