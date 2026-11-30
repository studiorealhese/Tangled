using System.Collections.Generic;
using System.IO;
using Tangled.CameraSystem;
using Tangled.Characters;
using Tangled.DebugTools;
using Tangled.Input;
using Tangled.Playground;
using Tangled.Progress;
using Tangled.Tangling;
using Tangled.UI;
using Tangled.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Tangled.EditorTools
{
    /// <summary>
    /// Menu: Tangled > Build v0.1 Playground Scene.
    /// Builds a small, self-contained playground "diorama" from primitives, framed by a fixed camera
    /// so the whole world is always on one screen. Rebuilding overwrites Playground_v01.unity.
    /// </summary>
    public static class PlaygroundSceneBuilder
    {
        private const string Root = "Assets/Tangled";
        public const string ScenePath = Root + "/Scenes/Playground_v01.unity";
        /// <summary>Bump when the generated layout changes, so the first-open bootstrap rebuilds it.</summary>
        public const int LayoutVersion = 4;
        public const string LayoutVersionFile = Root + "/Scenes/Playground_v01.layout.txt";
        private const string ProfilePath = Root + "/Profiles/Boy_Profile.asset";
        private const string MaterialsDir = Root + "/Materials";

        // World size (half-extents of the ground ellipse) and the fixed camera angle.
        private const float RadiusX = 7f;
        private const float RadiusZ = 4.2f;
        private const float CameraYaw = -35f;
        private const float CameraPitch = 38f;

        [MenuItem("Tangled/Build v0.1 Playground Scene")]
        public static void Build()
        {
            if (File.Exists(ScenePath) &&
                !EditorUtility.DisplayDialog("Tangled", "Playground_v01 already exists. Rebuild it from scratch?", "Rebuild", "Cancel"))
                return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            BuildInternal();
        }

        /// <summary>Builds without any dialogs (used by the first-open bootstrap and batch mode).</summary>
        public static void BuildSilently() => BuildInternal();

        public static bool LayoutIsCurrent()
        {
            if (!File.Exists(ScenePath) || !File.Exists(LayoutVersionFile)) return false;
            return File.ReadAllText(LayoutVersionFile).Trim() == LayoutVersion.ToString();
        }

        private static void BuildInternal()
        {
            EnsureFolder(Root, "Scenes");
            EnsureFolder(Root, "Profiles");
            EnsureFolder(Root, "Materials");
            ConfigureLandscape();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // ---------- Materials (flat placeholder colours) ----------
            var outerGrass = Mat("FieldGrass", new Color(0.47f, 0.66f, 0.42f));
            var grass = Mat("Grass", new Color(0.58f, 0.76f, 0.48f));
            var path = Mat("Path", new Color(0.9f, 0.82f, 0.66f));
            var wildflowers = new[]
            {
                Mat("Wildflower_Pink", new Color(0.96f, 0.6f, 0.7f)),
                Mat("Wildflower_Yellow", new Color(0.98f, 0.86f, 0.42f)),
                Mat("Wildflower_White", new Color(0.97f, 0.96f, 0.92f)),
            };
            var wood = Mat("Wood", new Color(0.72f, 0.54f, 0.4f));
            var seat = Mat("SwingSeat", new Color(0.97f, 0.76f, 0.42f));
            var blocks = Mat("PlayBlocks", new Color(0.62f, 0.76f, 0.96f));
            var leaves = Mat("Leaves", new Color(0.44f, 0.66f, 0.48f));
            var bush = Mat("Bush", new Color(0.5f, 0.72f, 0.5f));
            var paper = Mat("Paper", new Color(0.98f, 0.97f, 0.93f));
            var setbackMat = Mat("Setback", new Color(0.36f, 0.35f, 0.44f));
            var stem = Mat("FlowerStem", new Color(0.36f, 0.6f, 0.36f));
            var petal = Mat("FlowerPetal", new Color(0.55f, 0.6f, 0.5f));
            var boy = new BoyMaterials
            {
                Skin = Mat("Boy_Skin", new Color(0.96f, 0.8f, 0.68f)),
                Hair = Mat("Boy_Hair", new Color(0.36f, 0.25f, 0.19f)),
                Shirt = Mat("Boy_Shirt", new Color(0.98f, 0.79f, 0.4f)),
                Shorts = Mat("Boy_Shorts", new Color(0.36f, 0.5f, 0.76f)),
                Shoes = Mat("Boy_Shoes", new Color(0.93f, 0.93f, 0.96f)),
                Eyes = Mat("Boy_Eyes", new Color(0.16f, 0.13f, 0.13f)),
                Strings = Mat("Boy_Strings", new Color(0.33f, 0.31f, 0.42f)),
            };

            // ---------- Light ----------
            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.95f, 0.88f);
            sun.intensity = 1.05f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.6f;
            sunGo.transform.rotation = Quaternion.Euler(52f, 20f, 0f);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.6f, 0.66f, 0.76f);
            RenderSettings.ambientEquatorColor = new Color(0.52f, 0.55f, 0.52f);
            RenderSettings.ambientGroundColor = new Color(0.36f, 0.34f, 0.3f);

            // ---------- Systems ----------
            var systems = new GameObject("GameSystems");
            systems.AddComponent<ProgressTracker>();

            // ---------- World root: its X axis runs across the screen ----------
            var world = new GameObject("World").transform;
            world.rotation = Quaternion.Euler(0f, CameraYaw, 0f);
            var frame = world.gameObject.AddComponent<DioramaFrame>();
            Set(frame, "radiusX", RadiusX);
            Set(frame, "radiusZ", RadiusZ);
            Set(frame, "baseDepth", 0f);
            Set(frame, "height", 2.2f);

            BuildGround(world, outerGrass, grass, path);
            BuildBoundary(world);
            BuildDecor(world, wood, leaves, bush, wildflowers);

            // ---------- Activities ----------
            BuildSwing(world, new Vector2(-4.3f, 1.4f), wood, seat);
            BuildDrawingCorner(world, new Vector2(-0.4f, 2.4f), wood, paper);
            BuildJumpingArea(world, new Vector2(3.9f, 1.1f), blocks);
            BuildSetback(world, new Vector2(-3.1f, -2.0f), setbackMat);

            var flowers = new GameObject("FlowerBed").transform;
            flowers.SetParent(world, false);
            BuildFlower(world, flowers, new Vector2(2.0f, -1.9f), 0.9f, new[] { 1, 2 }, stem, petal);
            BuildFlower(world, flowers, new Vector2(2.65f, -1.55f), 1.0f, new[] { 2, 4 }, stem, petal);
            BuildFlower(world, flowers, new Vector2(2.5f, -2.35f), 0.8f, new[] { 3, 6 }, stem, petal);

            // ---------- Player ----------
            var profile = LoadOrUpdateProfile();
            var player = BuildBoy(At(world, new Vector2(0f, -1.6f), 0.02f), profile, boy);

            // ---------- Fixed camera ----------
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.86f, 0.9f, 0.95f);
            camGo.AddComponent<AudioListener>();
            TryAddUrpCameraData(camGo);
            var dio = camGo.AddComponent<DioramaCamera>();
            Set(dio, "frame", frame);
            Set(dio, "pitch", CameraPitch);
            Set(dio, "yaw", CameraYaw);
            Set(dio, "padding", 0.03f);
            dio.Fit();
            Set(player.GetComponent<PlayerCharacter>(), "cameraTransform", camGo.transform);

            // ---------- UI ----------
            var ui = new GameObject("UI");
            var hud = ui.AddComponent<TangledHUD>();
            Set(hud, "player", player.GetComponent<PlayerCharacter>());
            var debug = systems.AddComponent<TangleDebugHUD>();
            Set(debug, "player", player.GetComponent<PlayerCharacter>());

            // ---------- Save ----------
            EditorSceneManager.SaveScene(scene, ScenePath);
            File.WriteAllText(LayoutVersionFile, LayoutVersion.ToString());
            AssetDatabase.ImportAsset(LayoutVersionFile);
            AddToBuildSettings(ScenePath);
            Selection.activeGameObject = player;
            GameViewResolution.SetTo1080p();
            Debug.Log($"[Tangled] Built {ScenePath} (layout v{LayoutVersion}). Press Play.");
        }

        // ------------------------------------------------------------------ world

        private static void BuildGround(Transform world, Material outer, Material grass, Material path)
        {
            var g = new GameObject("Ground").transform;
            g.SetParent(world, false);

            // Ground reaches far past the screen edges, so the world fills the whole frame at any ratio.
            var field = Prim(PrimitiveType.Cube, "Field", g, At(world, Vector2.zero, -0.1f), new Vector3(140f, 0.2f, 140f), outer);
            field.transform.rotation = world.rotation;

            // Lighter lawn marking the playable area (visual only; the invisible walls do the limiting).
            var lawn = Prim(PrimitiveType.Cylinder, "PlayLawn", g, At(world, Vector2.zero, 0.002f), new Vector3(RadiusX * 2f + 0.6f, 0.002f, RadiusZ * 2f + 0.6f), grass);
            lawn.transform.rotation = world.rotation;
            Object.DestroyImmediate(lawn.GetComponent<Collider>());

            // Soft walking area in the middle.
            var walk = Prim(PrimitiveType.Cylinder, "WalkingArea", g, At(world, new Vector2(0f, -0.2f), 0.005f), new Vector3(8.4f, 0.003f, 4.4f), path);
            walk.transform.rotation = world.rotation;
            Object.DestroyImmediate(walk.GetComponent<Collider>());
        }

        /// <summary>Invisible walls just inside the ellipse edge.</summary>
        private static void BuildBoundary(Transform world)
        {
            var b = new GameObject("Boundary (invisible)").transform;
            b.SetParent(world, false);
            const int segments = 40;
            const float inset = 0.35f;
            float rx = RadiusX - inset, rz = RadiusZ - inset;
            for (int i = 0; i < segments; i++)
            {
                float a0 = i * Mathf.PI * 2f / segments, a1 = (i + 1) * Mathf.PI * 2f / segments;
                var p0 = new Vector3(Mathf.Cos(a0) * rx, 0f, Mathf.Sin(a0) * rz);
                var p1 = new Vector3(Mathf.Cos(a1) * rx, 0f, Mathf.Sin(a1) * rz);
                var seg = new GameObject($"Wall_{i:00}");
                seg.transform.SetParent(b, false);
                Vector3 mid = (p0 + p1) * 0.5f;
                Vector3 dir = p1 - p0;
                // Push the wall outward by half its thickness so the inside face sits on the ellipse.
                Vector3 outward = new Vector3(dir.z, 0f, -dir.x).normalized;
                if (Vector3.Dot(outward, mid) < 0f) outward = -outward;
                seg.transform.localPosition = mid + outward * 0.15f + Vector3.up * 1.5f;
                seg.transform.localRotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
                var col = seg.AddComponent<BoxCollider>();
                col.size = new Vector3(0.3f, 3f, dir.magnitude + 0.1f);
            }
        }

        private static void BuildDecor(Transform world, Material trunk, Material leaves, Material bush, Material[] wildflowers)
        {
            var d = new GameObject("Decor").transform;
            d.SetParent(world, false);

            // A few trees just inside the far edge of the play area.
            Tree(world, d, new Vector2(-6.0f, 1.6f), 1.0f, trunk, leaves);
            Tree(world, d, new Vector2(2.0f, 3.6f), 0.85f, trunk, leaves);
            Tree(world, d, new Vector2(6.1f, 1.3f), 0.9f, trunk, leaves);

            // Low bushes along the edge so the boundary reads naturally.
            for (int i = 0; i < 22; i++)
            {
                float a = i * Mathf.PI * 2f / 22f + 0.12f;
                bool front = Mathf.Sin(a) < -0.2f;
                if (front && i % 2 == 0) continue; // sparser at the front
                float s = front ? 0.35f : 0.55f + 0.15f * Mathf.Sin(i * 2.3f);
                var pos = new Vector2(Mathf.Cos(a) * (RadiusX + 0.1f), Mathf.Sin(a) * (RadiusZ + 0.1f));
                Bush(world, d, pos, s, bush);
            }

            // The park around the playground, filling the rest of the screen.
            // Tall things only behind or beside the play area, never in front of it.
            var rng = new System.Random(7);
            float R(float min, float max) => min + (float)rng.NextDouble() * (max - min);
            for (int i = 0; i < 420; i++)
            {
                var pos = new Vector2(R(-22f, 22f), R(-12f, 16f));
                float e = (pos.x * pos.x) / (RadiusX * RadiusX) + (pos.y * pos.y) / (RadiusZ * RadiusZ);
                if (e < 1.35f) continue;                       // keep clear of the playground
                bool behind = pos.y > 0.5f || Mathf.Abs(pos.x) > RadiusX + 2.5f;
                double roll = rng.NextDouble();
                if (behind && roll < 0.16) Tree(world, d, pos, R(0.8f, 1.25f), trunk, leaves);
                else if (roll < 0.45) Bush(world, d, pos, behind ? R(0.5f, 0.9f) : R(0.25f, 0.4f), bush);
                else if (roll < 0.62)
                {
                    var f = Prim(PrimitiveType.Sphere, "Wildflower", d, At(world, pos, 0.06f), Vector3.one * 0.12f, wildflowers[rng.Next(wildflowers.Length)]);
                    Object.DestroyImmediate(f.GetComponent<Collider>());
                }
            }
        }

        private static void Bush(Transform world, Transform parent, Vector2 pos, float s, Material mat)
        {
            var b = Prim(PrimitiveType.Sphere, "Bush", parent, At(world, pos, s * 0.3f), new Vector3(s * 1.4f, s, s * 1.2f), mat);
            Object.DestroyImmediate(b.GetComponent<Collider>());
        }

        private static void Tree(Transform world, Transform parent, Vector2 pos, float size, Material trunk, Material leaves)
        {
            var t = new GameObject("Tree").transform;
            t.SetParent(parent, false);
            t.position = At(world, pos, 0f);
            var tr = Prim(PrimitiveType.Cylinder, "Trunk", t, t.position + Vector3.up * 0.6f * size, new Vector3(0.22f, 0.6f, 0.22f) * size, trunk);
            Object.DestroyImmediate(tr.GetComponent<Collider>());
            var c1 = Prim(PrimitiveType.Sphere, "Crown", t, t.position + Vector3.up * 1.6f * size, new Vector3(1.4f, 1.2f, 1.4f) * size, leaves);
            Object.DestroyImmediate(c1.GetComponent<Collider>());
            var c2 = Prim(PrimitiveType.Sphere, "Crown2", t, t.position + new Vector3(0.35f, 2.05f, 0.1f) * size, new Vector3(0.9f, 0.8f, 0.9f) * size, leaves);
            Object.DestroyImmediate(c2.GetComponent<Collider>());
        }

        // ------------------------------------------------------------------ activities

        private static void BuildSwing(Transform world, Vector2 at, Material wood, Material seat)
        {
            var root = new GameObject("Activity_Swing");
            root.transform.SetParent(world, false);
            Vector3 pos = At(world, at, 0f);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, 10f, 0f);
            var t = root.transform;
            Local(Prim(PrimitiveType.Cube, "Post_L", t, pos, new Vector3(0.12f, 1.9f, 0.12f), wood), new Vector3(-0.95f, 0.95f, 0f));
            Local(Prim(PrimitiveType.Cube, "Post_R", t, pos, new Vector3(0.12f, 1.9f, 0.12f), wood), new Vector3(0.95f, 0.95f, 0f));
            Local(Prim(PrimitiveType.Cube, "TopBar", t, pos, new Vector3(2.1f, 0.12f, 0.12f), wood), new Vector3(0f, 1.9f, 0f));

            var pivot = new GameObject("SeatPivot").transform;
            pivot.SetParent(t, false);
            pivot.localPosition = new Vector3(0f, 1.85f, 0f);
            foreach (var (name, localPos, scale, mat) in new[]
            {
                ("Rope_L", new Vector3(-0.3f, -0.62f, 0f), new Vector3(0.025f, 1.24f, 0.025f), wood),
                ("Rope_R", new Vector3(0.3f, -0.62f, 0f), new Vector3(0.025f, 1.24f, 0.025f), wood),
                ("Seat", new Vector3(0f, -1.25f, 0f), new Vector3(0.75f, 0.07f, 0.34f), seat),
            })
            {
                var p = GameObject.CreatePrimitive(PrimitiveType.Cube);
                p.name = name;
                Object.DestroyImmediate(p.GetComponent<Collider>());
                p.transform.SetParent(pivot, false);
                p.transform.localPosition = localPos;
                p.transform.localScale = scale;
                p.GetComponent<Renderer>().sharedMaterial = mat;
            }

            var area = root.AddComponent<BoxCollider>();
            area.isTrigger = true;
            area.center = new Vector3(0f, 1f, 0f);
            area.size = new Vector3(2f, 2f, 1.8f);

            var activity = root.AddComponent<PlaygroundActivity>();
            Set(activity, "prompt", "Swing");
            Set(activity, "activityName", "Swing");
            Set(activity, "animatedPart", pivot);
        }

        private static void BuildDrawingCorner(Transform world, Vector2 at, Material wood, Material paperMat)
        {
            var root = new GameObject("Activity_Drawing");
            root.transform.SetParent(world, false);
            Vector3 pos = At(world, at, 0f);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, -15f, 0f);
            var t = root.transform;

            // Simple easel: two legs leaning back, a board, and paper facing the play area.
            var legL = Prim(PrimitiveType.Cube, "Leg_L", t, pos, new Vector3(0.06f, 1.3f, 0.06f), wood);
            Local(legL, new Vector3(-0.35f, 0.62f, 0f), new Vector3(-10f, 0f, 0f));
            var legR = Prim(PrimitiveType.Cube, "Leg_R", t, pos, new Vector3(0.06f, 1.3f, 0.06f), wood);
            Local(legR, new Vector3(0.35f, 0.62f, 0f), new Vector3(-10f, 0f, 0f));
            var back = Prim(PrimitiveType.Cube, "Leg_Back", t, pos, new Vector3(0.06f, 1.2f, 0.06f), wood);
            Local(back, new Vector3(0f, 0.58f, 0.32f), new Vector3(18f, 0f, 0f));
            var board = Prim(PrimitiveType.Cube, "Board", t, pos, new Vector3(0.9f, 0.7f, 0.04f), wood);
            Local(board, new Vector3(0f, 0.98f, -0.08f), new Vector3(-10f, 0f, 0f));
            Object.DestroyImmediate(board.GetComponent<Collider>());
            var paper = Prim(PrimitiveType.Cube, "Paper", t, pos, new Vector3(0.78f, 0.58f, 0.01f), paperMat);
            Local(paper, new Vector3(0f, 0.985f, -0.105f), new Vector3(-10f, 0f, 0f));
            Object.DestroyImmediate(paper.GetComponent<Collider>());
            // A little crayon box.
            var crayons = Prim(PrimitiveType.Cube, "Crayons", t, pos, new Vector3(0.3f, 0.08f, 0.16f), Mat("Crayons", new Color(0.95f, 0.55f, 0.5f)));
            Local(crayons, new Vector3(0.55f, 0.04f, -0.35f), Vector3.zero);
            Object.DestroyImmediate(crayons.GetComponent<Collider>());

            var area = root.AddComponent<BoxCollider>();
            area.isTrigger = true;
            area.center = new Vector3(0f, 0.8f, -0.4f);
            area.size = new Vector3(1.6f, 1.6f, 1.4f);

            var activity = root.AddComponent<PlaygroundActivity>();
            Set(activity, "prompt", "Draw");
            Set(activity, "activityName", "Drawing");
            Set(activity, "motion", (int)PlaygroundActivity.Motion.None);
            Set(activity, "loosenAmount", 10f);
            var drawing = root.AddComponent<DrawingBoard>();
            Set(drawing, "paper", paper.transform);
        }

        private static void BuildJumpingArea(Transform world, Vector2 at, Material blocksMat)
        {
            var root = new GameObject("PlayArea_Jumping").transform;
            root.SetParent(world, false);
            root.position = At(world, at, 0f);
            // Three blocks like stairs (0.35 m steps) so jumping has somewhere to go.
            var steps = new[] { (new Vector2(-0.9f, -0.4f), 0.35f), (new Vector2(0.1f, 0.2f), 0.7f), (new Vector2(1.1f, 0.8f), 1.05f) };
            int i = 0;
            foreach (var (offset, h) in steps)
            {
                Prim(PrimitiveType.Cube, $"Block_{++i}", root, At(world, at + offset, h * 0.5f), new Vector3(0.95f, h, 0.95f), blocksMat)
                    .transform.rotation = Quaternion.Euler(0f, 0f, 0f);
            }
        }

        private static void BuildSetback(Transform world, Vector2 at, Material mat)
        {
            var root = new GameObject("SetbackZone (placeholder)");
            root.transform.SetParent(world, false);
            root.transform.position = At(world, at, 0f);
            var disc = Prim(PrimitiveType.Cylinder, "ShadowPatch", root.transform, root.transform.position + Vector3.up * 0.006f, new Vector3(2.4f, 0.004f, 2.0f), mat);
            disc.transform.rotation = world.rotation;
            Object.DestroyImmediate(disc.GetComponent<Collider>());
            var trigger = root.AddComponent<CapsuleCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 1f, 0f);
            trigger.radius = 0.95f;
            trigger.height = 2.5f;
            var rb = root.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            var zone = root.AddComponent<SetbackZone>();
            Set(zone, "setbackName", "Setback (test)");
        }

        private static void BuildFlower(Transform world, Transform parent, Vector2 at, float size, int[] thresholds, Material stemMat, Material petalMat)
        {
            var root = new GameObject("ProgressFlower");
            root.transform.SetParent(parent, false);
            Vector3 pos = At(world, at, 0f);
            root.transform.position = pos;
            root.transform.localScale = Vector3.one * size;

            var stem = Prim(PrimitiveType.Cylinder, "Stem", root.transform, pos + Vector3.up * 0.3f * size, new Vector3(0.05f, 0.3f, 0.05f), stemMat);
            Object.DestroyImmediate(stem.GetComponent<Collider>());
            var leaf = Prim(PrimitiveType.Sphere, "Leaf", root.transform, pos + new Vector3(0.08f, 0.22f, 0f) * size, new Vector3(0.16f, 0.04f, 0.08f), stemMat);
            Object.DestroyImmediate(leaf.GetComponent<Collider>());
            var head = new GameObject("Head").transform;
            head.SetParent(root.transform, false);
            head.localPosition = new Vector3(0f, 0.62f, 0f);
            var centre = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            centre.name = "Centre";
            Object.DestroyImmediate(centre.GetComponent<Collider>());
            centre.transform.SetParent(head, false);
            centre.transform.localScale = Vector3.one * 0.12f;
            centre.GetComponent<Renderer>().sharedMaterial = Mat("FlowerCentre", new Color(0.98f, 0.85f, 0.45f));

            const int petals = 5;
            var pivots = new Transform[petals];
            var renderers = new Renderer[petals];
            for (int i = 0; i < petals; i++)
            {
                var pv = new GameObject($"PetalPivot_{i}").transform;
                pv.SetParent(head, false);
                pv.localRotation = Quaternion.Euler(8f, i * 360f / petals, 0f);
                var p = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                p.name = $"Petal_{i}";
                Object.DestroyImmediate(p.GetComponent<Collider>());
                p.transform.SetParent(pv, false);
                p.transform.localPosition = new Vector3(0f, 0.14f, 0f);
                p.transform.localScale = new Vector3(0.13f, 0.28f, 0.04f);
                p.GetComponent<Renderer>().sharedMaterial = petalMat;
                pivots[i] = pv;
                renderers[i] = p.GetComponent<Renderer>();
            }

            var col = root.AddComponent<CapsuleCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, 0.5f, 0f);
            col.radius = 0.45f;
            col.height = 1.2f;

            var flower = root.AddComponent<ProgressFlower>();
            Set(flower, "prompt", "Look");
            var so = new SerializedObject(flower);
            var pp = so.FindProperty("petalPivots");
            var rr = so.FindProperty("petalRenderers");
            var th = so.FindProperty("stageThresholds");
            pp.arraySize = petals; rr.arraySize = petals; th.arraySize = thresholds.Length;
            for (int i = 0; i < petals; i++)
            {
                pp.GetArrayElementAtIndex(i).objectReferenceValue = pivots[i];
                rr.GetArrayElementAtIndex(i).objectReferenceValue = renderers[i];
            }
            for (int i = 0; i < thresholds.Length; i++) th.GetArrayElementAtIndex(i).intValue = thresholds[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ------------------------------------------------------------------ the boy

        private struct BoyMaterials
        {
            public Material Skin, Hair, Shirt, Shorts, Shoes, Eyes, Strings;
        }

        /// <summary>
        /// A simple stylised seven-year-old built from primitives (about 1.2 m tall, big head,
        /// short limbs). All parts hang off one hierarchy so they move together.
        /// </summary>
        private static GameObject BuildBoy(Vector3 position, CharacterProfile profile, BoyMaterials m)
        {
            var go = new GameObject("Player_Boy");
            go.transform.position = position;
            go.transform.rotation = Quaternion.Euler(0f, CameraYaw + 180f, 0f); // start facing the camera

            var cc = go.AddComponent<CharacterController>();
            cc.height = 1.22f;
            cc.radius = 0.22f;
            cc.center = new Vector3(0f, 0.61f, 0f);
            cc.stepOffset = 0.25f;
            cc.slopeLimit = 45f;
            cc.skinWidth = 0.02f;

            var visual = Child(go.transform, "Visual", Vector3.zero);
            // Legs (pivot at the hip).
            var legL = Child(visual, "Leg_L", new Vector3(-0.075f, 0.5f, 0f));
            var legR = Child(visual, "Leg_R", new Vector3(0.075f, 0.5f, 0f));
            foreach (var leg in new[] { legL, legR })
            {
                Part(leg, PrimitiveType.Capsule, "Leg", new Vector3(0f, -0.23f, 0f), new Vector3(0.11f, 0.23f, 0.11f), m.Skin);
                Part(leg, PrimitiveType.Cube, "Shoe", new Vector3(0f, -0.465f, 0.035f), new Vector3(0.12f, 0.07f, 0.2f), m.Shoes);
            }

            // Upper body (bobs a little while walking).
            var body = Child(visual, "UpperBody", Vector3.zero);
            Part(body, PrimitiveType.Cube, "Shorts", new Vector3(0f, 0.55f, 0f), new Vector3(0.29f, 0.16f, 0.19f), m.Shorts);
            Part(body, PrimitiveType.Capsule, "Torso", new Vector3(0f, 0.76f, 0f), new Vector3(0.3f, 0.2f, 0.2f), m.Shirt);

            var armL = Child(body, "Arm_L", new Vector3(-0.185f, 0.9f, 0f));
            var armR = Child(body, "Arm_R", new Vector3(0.185f, 0.9f, 0f));
            foreach (var arm in new[] { armL, armR })
            {
                Part(arm, PrimitiveType.Capsule, "Sleeve", new Vector3(0f, -0.06f, 0f), new Vector3(0.1f, 0.08f, 0.1f), m.Shirt);
                Part(arm, PrimitiveType.Capsule, "Arm", new Vector3(0f, -0.2f, 0f), new Vector3(0.075f, 0.15f, 0.075f), m.Skin);
                Part(arm, PrimitiveType.Sphere, "Hand", new Vector3(0f, -0.355f, 0f), Vector3.one * 0.085f, m.Skin);
            }

            Part(body, PrimitiveType.Cylinder, "Neck", new Vector3(0f, 0.97f, 0f), new Vector3(0.08f, 0.04f, 0.08f), m.Skin);
            var head = Child(body, "Head", new Vector3(0f, 1.09f, 0f));
            Part(head, PrimitiveType.Sphere, "Face", Vector3.zero, new Vector3(0.29f, 0.3f, 0.28f), m.Skin);
            Part(head, PrimitiveType.Sphere, "Hair_Top", new Vector3(0f, 0.065f, -0.015f), new Vector3(0.31f, 0.2f, 0.3f), m.Hair);
            Part(head, PrimitiveType.Sphere, "Hair_Back", new Vector3(0f, 0.01f, -0.06f), new Vector3(0.3f, 0.25f, 0.2f), m.Hair);
            Part(head, PrimitiveType.Sphere, "Ear_L", new Vector3(-0.142f, -0.01f, 0f), new Vector3(0.04f, 0.07f, 0.05f), m.Skin);
            Part(head, PrimitiveType.Sphere, "Ear_R", new Vector3(0.142f, -0.01f, 0f), new Vector3(0.04f, 0.07f, 0.05f), m.Skin);
            Part(head, PrimitiveType.Sphere, "Eye_L", new Vector3(-0.055f, 0.005f, 0.13f), new Vector3(0.035f, 0.045f, 0.02f), m.Eyes);
            Part(head, PrimitiveType.Sphere, "Eye_R", new Vector3(0.055f, 0.005f, 0.13f), new Vector3(0.035f, 0.045f, 0.02f), m.Eyes);

            // Placeholder strings: thin loops around the torso only.
            var loops = new List<Transform>();
            var loopData = new[] { (0.66f, 6f), (0.76f, -7f), (0.86f, 4f) };
            foreach (var (y, tilt) in loopData)
            {
                var loop = Part(body, PrimitiveType.Cylinder, "StringLoop", new Vector3(0f, y, 0f), new Vector3(0.34f, 0.006f, 0.24f), m.Strings);
                loop.transform.localRotation = Quaternion.Euler(tilt, 0f, tilt * 0.6f);
                loops.Add(loop.transform);
            }

            go.AddComponent<KeyboardGamepadInput>();
            go.AddComponent<CharacterMotor>();
            var character = go.AddComponent<PlayerCharacter>();
            Set(character, "profile", profile);
            go.AddComponent<GroundMoveAbility>();
            go.AddComponent<JumpAbility>();
            go.AddComponent<InteractAbility>();
            go.AddComponent<TangleSystem>();
            go.AddComponent<TangleMovementInfluence>();

            var visualTangle = go.AddComponent<TangleVisualPlaceholder>();
            var so = new SerializedObject(visualTangle);
            var lp = so.FindProperty("loops");
            lp.arraySize = loops.Count;
            for (int i = 0; i < loops.Count; i++) lp.GetArrayElementAtIndex(i).objectReferenceValue = loops[i];
            so.ApplyModifiedPropertiesWithoutUndo();

            var anim = go.AddComponent<PrimitiveCharacterAnimator>();
            Set(anim, "body", body);
            Set(anim, "leftLeg", legL);
            Set(anim, "rightLeg", legR);
            Set(anim, "leftArm", armL);
            Set(anim, "rightArm", armR);
            return go;
        }

        private static Transform Child(Transform parent, string name, Vector3 localPos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = localPos;
            return t;
        }

        private static GameObject Part(Transform parent, PrimitiveType type, string name, Vector3 localPos, Vector3 scale, Material mat)
        {
            var p = GameObject.CreatePrimitive(type);
            p.name = name;
            Object.DestroyImmediate(p.GetComponent<Collider>());
            p.transform.SetParent(parent, false);
            p.transform.localPosition = localPos;
            p.transform.localScale = scale;
            p.GetComponent<Renderer>().sharedMaterial = mat;
            return p;
        }

        // ------------------------------------------------------------------ helpers

        /// <summary>World position for a point given in the world-root's local XZ (X across the screen, Z into it).</summary>
        private static Vector3 At(Transform world, Vector2 xz, float y) => world.TransformPoint(new Vector3(xz.x, y, xz.y));

        private static void Local(GameObject go, Vector3 localPos, Vector3 localEuler = default)
        {
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(localEuler);
        }

        private static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 worldPos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            if (parent != null) go.transform.SetParent(parent, true);
            go.transform.position = worldPos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static Material Mat(string name, Color color)
        {
            string path = $"{MaterialsDir}/{name}.mat";
            // URP Lit only renders when a URP asset is active; otherwise use Built-in Standard.
            Shader shader = GraphicsSettings.defaultRenderPipeline != null ? Shader.Find("Universal Render Pipeline/Lit") : null;
            if (shader == null) shader = Shader.Find("Standard");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader) mat.shader = shader;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.12f);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.12f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static CharacterProfile LoadOrUpdateProfile()
        {
            var profile = AssetDatabase.LoadAssetAtPath<CharacterProfile>(ProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<CharacterProfile>();
                AssetDatabase.CreateAsset(profile, ProfilePath);
            }
            profile.displayName = "The Little Boy";
            profile.walkSpeed = 2.2f;   // tuned for the small diorama
            profile.runSpeed = 3.9f;
            profile.jumpHeight = 1.0f;
            profile.startingEntanglement = 60f;
            profile.maxEntanglement = 100f;
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        /// <summary>Tangled is designed for landscape on every platform.</summary>
        private static void ConfigureLandscape()
        {
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
        }

        private static void Set(Object target, string field, object value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null) { Debug.LogError($"[Tangled] Field '{field}' not found on {target.GetType().Name}"); return; }
            switch (value)
            {
                case Object o: prop.objectReferenceValue = o; break;
                case string s: prop.stringValue = s; break;
                case float f: prop.floatValue = f; break;
                case int i when prop.propertyType == SerializedPropertyType.Enum: prop.enumValueIndex = i; break;
                case int i: prop.intValue = i; break;
                case bool b: prop.boolValue = b; break;
                case Vector3 v: prop.vector3Value = v; break;
                default: Debug.LogError($"[Tangled] Unsupported value type for {field}"); return;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void TryAddUrpCameraData(GameObject cam)
        {
            var type = System.Type.GetType("UnityEngine.Rendering.Universal.UniversalAdditionalCameraData, Unity.RenderPipelines.Universal.Runtime");
            if (type != null && cam.GetComponent(type) == null) cam.AddComponent(type);
        }

        private static void EnsureFolder(string parent, string child)
        {
            if (!AssetDatabase.IsValidFolder($"{parent}/{child}")) AssetDatabase.CreateFolder(parent, child);
        }

        private static void AddToBuildSettings(string path)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (scenes.Exists(s => s.path == path)) return;
            scenes.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
