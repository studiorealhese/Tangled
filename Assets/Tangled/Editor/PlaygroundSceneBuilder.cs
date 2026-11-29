using System.IO;
using Tangled.CameraSystem;
using Tangled.Characters;
using Tangled.DebugTools;
using Tangled.Input;
using Tangled.Playground;
using Tangled.Progress;
using Tangled.Tangling;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Tangled.EditorTools
{
    /// <summary>
    /// Menu: Tangled > Build v0.1 Playground Scene.
    /// Creates Assets/Tangled/Scenes/Playground_v01.unity from primitives, fully wired, so you can press Play.
    /// Safe to run again: it rebuilds the scene file (asks before overwriting).
    /// </summary>
    public static class PlaygroundSceneBuilder
    {
        private const string Root = "Assets/Tangled";
        public const string ScenePath = Root + "/Scenes/Playground_v01.unity";
        private const string ProfilePath = Root + "/Profiles/Boy_Profile.asset";
        private const string MaterialsDir = Root + "/Materials";

        [MenuItem("Tangled/Build v0.1 Playground Scene")]
        public static void Build()
        {
            if (File.Exists(ScenePath) &&
                !EditorUtility.DisplayDialog("Tangled", "Playground_v01 already exists. Rebuild it from scratch?", "Rebuild", "Cancel"))
                return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            BuildInternal();
        }

        /// <summary>Builds without any dialogs (used by the first-open bootstrap).</summary>
        public static void BuildSilently() => BuildInternal();

        private static void BuildInternal()
        {
            EnsureFolder(Root, "Scenes");
            EnsureFolder(Root, "Profiles");
            EnsureFolder(Root, "Materials");

#if !ENABLE_INPUT_SYSTEM
            Debug.LogWarning("[Tangled] The Input System package is not active. The prototype will fall back to the old Input Manager. " +
                             "Recommended: Edit > Project Settings > Player > Active Input Handling = Input System Package (New) or Both.");
#endif

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // ---------- Materials ----------
            var groundMat = Mat("Ground", new Color(0.62f, 0.74f, 0.55f));
            var pathMat = Mat("Path", new Color(0.86f, 0.8f, 0.68f));
            var wallMat = Mat("Boundary", new Color(0.78f, 0.74f, 0.7f));
            var woodMat = Mat("Wood", new Color(0.7f, 0.52f, 0.38f));
            var seatMat = Mat("SwingSeat", new Color(0.95f, 0.78f, 0.45f));
            var playMat = Mat("PlayBlocks", new Color(0.6f, 0.75f, 0.95f));
            var treeMat = Mat("Tree", new Color(0.42f, 0.62f, 0.45f));
            var setbackMat = Mat("Setback", new Color(0.32f, 0.31f, 0.38f));
            var bodyMat = Mat("Player", new Color(0.8f, 0.7f, 0.6f));
            var ringMat = Mat("TangleRing", new Color(0.35f, 0.33f, 0.45f));
            var stemMat = Mat("FlowerStem", new Color(0.35f, 0.6f, 0.35f));
            var petalMat = Mat("FlowerPetal", new Color(0.55f, 0.6f, 0.5f));

            // ---------- Lighting ----------
            var lightGo = new GameObject("Sun");
            var sun = lightGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.95f, 0.86f);
            sun.intensity = 1.2f;
            sun.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.75f, 0.8f, 0.9f);
            RenderSettings.ambientEquatorColor = new Color(0.7f, 0.72f, 0.7f);
            RenderSettings.ambientGroundColor = new Color(0.45f, 0.45f, 0.4f);

            // ---------- Systems ----------
            var systems = new GameObject("GameSystems");
            systems.AddComponent<ProgressTracker>();

            // ---------- Environment ----------
            var env = new GameObject("Environment").transform;
            var ground = Prim(PrimitiveType.Cube, "Ground", env, new Vector3(0, -0.5f, 0), new Vector3(24, 1, 24), groundMat);
            Prim(PrimitiveType.Cube, "Path", env, new Vector3(0, 0.005f, -2), new Vector3(2.2f, 0.01f, 16), pathMat).GetComponent<Collider>().enabled = false;
            Prim(PrimitiveType.Cube, "Wall_N", env, new Vector3(0, 0.4f, 12.25f), new Vector3(25, 0.8f, 0.5f), wallMat);
            Prim(PrimitiveType.Cube, "Wall_S", env, new Vector3(0, 0.4f, -12.25f), new Vector3(25, 0.8f, 0.5f), wallMat);
            Prim(PrimitiveType.Cube, "Wall_E", env, new Vector3(12.25f, 0.4f, 0), new Vector3(0.5f, 0.8f, 24), wallMat);
            Prim(PrimitiveType.Cube, "Wall_W", env, new Vector3(-12.25f, 0.4f, 0), new Vector3(0.5f, 0.8f, 24), wallMat);

            // A few placeholder trees for depth.
            Vector3[] trees = { new Vector3(-9, 0, 9), new Vector3(-6, 0, 10), new Vector3(9, 0, 8), new Vector3(10, 0, -6), new Vector3(-10, 0, -8), new Vector3(3, 0, 10) };
            foreach (var p in trees) Tree(env, p, woodMat, treeMat);

            // Jumping / playing area: blocks of increasing height.
            var play = new GameObject("PlayArea_Jumping").transform;
            play.SetParent(env);
            play.position = new Vector3(6, 0, 3);
            Prim(PrimitiveType.Cube, "Block_Low", play, play.position + new Vector3(-1.2f, 0.2f, 0), new Vector3(1.2f, 0.4f, 1.2f), playMat);
            Prim(PrimitiveType.Cube, "Block_Mid", play, play.position + new Vector3(0.2f, 0.4f, 0.6f), new Vector3(1.2f, 0.8f, 1.2f), playMat);
            Prim(PrimitiveType.Cube, "Block_High", play, play.position + new Vector3(1.6f, 0.6f, 1.4f), new Vector3(1.2f, 1.2f, 1.2f), playMat);
            Label(play.gameObject, "Jumping area (no mechanic yet)", 2f);

            // ---------- Positive interaction: Swing ----------
            var swing = BuildSwing(new Vector3(-5, 0, 3), woodMat, seatMat);

            // ---------- Negative interaction: Setback zone ----------
            var setback = new GameObject("SetbackZone (placeholder)");
            setback.transform.position = new Vector3(4, 0, -6);
            var disc = Prim(PrimitiveType.Cylinder, "ShadowDisc", setback.transform, setback.transform.position + Vector3.up * 0.01f, new Vector3(4.5f, 0.01f, 4.5f), setbackMat);
            Object.DestroyImmediate(disc.GetComponent<Collider>());
            var trigger = setback.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0, 1, 0);
            trigger.size = new Vector3(3.6f, 2f, 3.6f);
            var rb = setback.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            var zone = setback.AddComponent<SetbackZone>();
            Set(zone, "setbackName", "Setback (test)");
            Label(setback, "Setback zone (test)", 1.2f);

            // ---------- Flower ----------
            var flower = BuildFlower(new Vector3(-1.5f, 0, -3.5f), stemMat, petalMat);

            // ---------- Player ----------
            var profile = LoadOrCreateProfile();
            var player = BuildPlayer(new Vector3(0, 0.05f, -7), profile, bodyMat, ringMat);

            // ---------- Camera ----------
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.78f, 0.86f, 0.95f);
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 200f;
            camGo.AddComponent<AudioListener>();
            TryAddUrpCameraData(camGo);
            var follow = camGo.AddComponent<ThreeQuarterCamera>();
            follow.Target = player.transform;
            Set(player.GetComponent<PlayerCharacter>(), "cameraTransform", camGo.transform);

            // ---------- Debug HUD ----------
            var hud = systems.AddComponent<TangleDebugHUD>();
            Set(hud, "player", player.GetComponent<PlayerCharacter>());
            Set(hud, "flower", flower);

            // ---------- Save ----------
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuildSettings(ScenePath);
            Selection.activeGameObject = player;
            Debug.Log($"[Tangled] Built {ScenePath}. Press Play. (Ground: {ground.name}, swing: {swing.name})");
        }

        // ------------------------------------------------------------------ builders

        private static GameObject BuildPlayer(Vector3 position, CharacterProfile profile, Material bodyMat, Material ringMat)
        {
            var go = new GameObject("Player_Boy");
            go.transform.position = position;

            var cc = go.AddComponent<CharacterController>();
            cc.height = 1.2f;
            cc.radius = 0.3f;
            cc.center = new Vector3(0, 0.6f, 0);
            cc.stepOffset = 0.3f;
            cc.slopeLimit = 45f;
            cc.skinWidth = 0.03f;

            // Visual placeholder (no collider; the CharacterController is the collider).
            var body = Prim(PrimitiveType.Capsule, "Body", go.transform, position + new Vector3(0, 0.6f, 0), new Vector3(0.6f, 0.6f, 0.6f), bodyMat);
            Object.DestroyImmediate(body.GetComponent<Collider>());
            var nose = Prim(PrimitiveType.Cube, "FacingMarker", go.transform, position + new Vector3(0, 0.85f, 0.3f), new Vector3(0.12f, 0.12f, 0.12f), ringMat);
            Object.DestroyImmediate(nose.GetComponent<Collider>());
            var ring = Prim(PrimitiveType.Cylinder, "TangleRing (placeholder)", go.transform, position + new Vector3(0, 0.6f, 0), new Vector3(0.7f, 0.12f, 0.7f), ringMat);
            Object.DestroyImmediate(ring.GetComponent<Collider>());

            go.AddComponent<KeyboardGamepadInput>();
            go.AddComponent<CharacterMotor>();
            var character = go.AddComponent<PlayerCharacter>();
            Set(character, "profile", profile);
            go.AddComponent<GroundMoveAbility>();
            go.AddComponent<JumpAbility>();
            go.AddComponent<InteractAbility>();
            go.AddComponent<TangleSystem>();
            go.AddComponent<TangleMovementInfluence>();
            var visual = go.AddComponent<TangleVisualPlaceholder>();
            Set(visual, "bodyRenderer", body.GetComponent<Renderer>());
            Set(visual, "ring", ring.transform);
            return go;
        }

        private static GameObject BuildSwing(Vector3 pos, Material wood, Material seat)
        {
            var root = new GameObject("Activity_Swing");
            root.transform.position = pos;
            var t = root.transform;
            Prim(PrimitiveType.Cube, "Post_L", t, pos + new Vector3(-1.1f, 1.1f, 0), new Vector3(0.15f, 2.2f, 0.15f), wood);
            Prim(PrimitiveType.Cube, "Post_R", t, pos + new Vector3(1.1f, 1.1f, 0), new Vector3(0.15f, 2.2f, 0.15f), wood);
            Prim(PrimitiveType.Cube, "TopBar", t, pos + new Vector3(0, 2.2f, 0), new Vector3(2.4f, 0.15f, 0.15f), wood);

            var pivot = new GameObject("SeatPivot").transform;
            pivot.SetParent(t);
            pivot.position = pos + new Vector3(0, 2.15f, 0);
            var ropeL = Prim(PrimitiveType.Cube, "Rope_L", pivot, pos + new Vector3(-0.35f, 1.4f, 0), new Vector3(0.03f, 1.5f, 0.03f), wood);
            var ropeR = Prim(PrimitiveType.Cube, "Rope_R", pivot, pos + new Vector3(0.35f, 1.4f, 0), new Vector3(0.03f, 1.5f, 0.03f), wood);
            var seatGo = Prim(PrimitiveType.Cube, "Seat", pivot, pos + new Vector3(0, 0.62f, 0), new Vector3(0.9f, 0.08f, 0.4f), seat);
            Object.DestroyImmediate(ropeL.GetComponent<Collider>());
            Object.DestroyImmediate(ropeR.GetComponent<Collider>());
            Object.DestroyImmediate(seatGo.GetComponent<Collider>());

            // Trigger volume so the interaction is found from either side of the swing.
            var area = root.AddComponent<BoxCollider>();
            area.isTrigger = true;
            area.center = new Vector3(0, 1f, 0);
            area.size = new Vector3(2.2f, 2f, 1.6f);

            var activity = root.AddComponent<PlaygroundActivity>();
            Set(activity, "prompt", "Swing");
            Set(activity, "activityName", "Swing");
            Set(activity, "animatedPart", pivot);
            Label(root, "Swing (positive activity)", 2.8f);
            return root;
        }

        private static ProgressFlower BuildFlower(Vector3 pos, Material stem, Material petal)
        {
            var root = new GameObject("ProgressFlower");
            root.transform.position = pos;
            var stemGo = Prim(PrimitiveType.Cylinder, "Stem", root.transform, pos + new Vector3(0, 0.35f, 0), new Vector3(0.06f, 0.35f, 0.06f), stem);
            Object.DestroyImmediate(stemGo.GetComponent<Collider>());
            var head = new GameObject("Head").transform;
            head.SetParent(root.transform);
            head.position = pos + new Vector3(0, 0.72f, 0);
            var bud = Prim(PrimitiveType.Sphere, "Centre", head, head.position, Vector3.one * 0.14f, stem);
            Object.DestroyImmediate(bud.GetComponent<Collider>());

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
                p.transform.localPosition = new Vector3(0, 0.18f, 0);
                p.transform.localScale = new Vector3(0.16f, 0.36f, 0.05f);
                p.GetComponent<Renderer>().sharedMaterial = petal;
                pivots[i] = pv;
                renderers[i] = p.GetComponent<Renderer>();
            }

            var col = root.AddComponent<CapsuleCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0, 0.5f, 0);
            col.radius = 0.5f;
            col.height = 1.2f;

            var flower = root.AddComponent<ProgressFlower>();
            Set(flower, "prompt", "Look at the flower");
            var so = new SerializedObject(flower);
            var pp = so.FindProperty("petalPivots");
            var rr = so.FindProperty("petalRenderers");
            pp.arraySize = petals; rr.arraySize = petals;
            for (int i = 0; i < petals; i++)
            {
                pp.GetArrayElementAtIndex(i).objectReferenceValue = pivots[i];
                rr.GetArrayElementAtIndex(i).objectReferenceValue = renderers[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            Label(root, "Flower (opens with progress)", 1.4f);
            return flower;
        }

        private static void Tree(Transform parent, Vector3 pos, Material trunk, Material leaves)
        {
            var t = new GameObject("Tree").transform;
            t.SetParent(parent);
            t.position = pos;
            Prim(PrimitiveType.Cylinder, "Trunk", t, pos + new Vector3(0, 0.8f, 0), new Vector3(0.35f, 0.8f, 0.35f), trunk);
            var crown = Prim(PrimitiveType.Sphere, "Crown", t, pos + new Vector3(0, 2.2f, 0), new Vector3(1.8f, 1.6f, 1.8f), leaves);
            Object.DestroyImmediate(crown.GetComponent<Collider>());
        }

        // ------------------------------------------------------------------ helpers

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

        private static void Label(GameObject go, string text, float height)
        {
            var l = go.AddComponent<DebugWorldLabel>();
            l.Text = text;
            Set(l, "offset", new Vector3(0, height, 0));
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
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.15f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static CharacterProfile LoadOrCreateProfile()
        {
            var profile = AssetDatabase.LoadAssetAtPath<CharacterProfile>(ProfilePath);
            if (profile != null) return profile;
            profile = ScriptableObject.CreateInstance<CharacterProfile>();
            profile.displayName = "The Little Boy";
            profile.walkSpeed = 2.6f;
            profile.runSpeed = 4.8f;
            profile.jumpHeight = 1.0f;
            profile.startingEntanglement = 60f;
            profile.maxEntanglement = 100f;
            AssetDatabase.CreateAsset(profile, ProfilePath);
            AssetDatabase.SaveAssets();
            return profile;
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
                case int i: prop.intValue = i; break;
                case bool b: prop.boolValue = b; break;
                case Vector3 v: prop.vector3Value = v; break;
                default: Debug.LogError($"[Tangled] Unsupported value type for {field}"); return;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void TryAddUrpCameraData(GameObject cam)
        {
            // Added by type name so this file compiles even if URP isn't installed.
            var type = System.Type.GetType("UnityEngine.Rendering.Universal.UniversalAdditionalCameraData, Unity.RenderPipelines.Universal.Runtime");
            if (type != null && cam.GetComponent(type) == null) cam.AddComponent(type);
        }

        private static void EnsureFolder(string parent, string child)
        {
            if (!AssetDatabase.IsValidFolder($"{parent}/{child}")) AssetDatabase.CreateFolder(parent, child);
        }

        private static void AddToBuildSettings(string path)
        {
            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (scenes.Exists(s => s.path == path)) return;
            scenes.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
