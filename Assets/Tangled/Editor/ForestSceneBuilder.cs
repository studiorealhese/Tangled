using System.Collections.Generic;
using System.IO;
using Tangled.CameraSystem;
using Tangled.Characters;
using Tangled.Input;
using Tangled.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Tangled.EditorTools
{
    /// <summary>
    /// Menu: Tangled > Build Forest Scene 01.
    /// Builds Assets/Tangled/Scenes/Forest_01.unity from Assets/Tangled/Layouts/Forest_01_Layout.json and the
    /// kit's OBJ models in Assets/Tangled/Models: continuous grass ground, two low wooden decks, crate,
    /// ladder, plank, rocks, foliage, a surrounding forest fading into haze, warm dappled sunlight,
    /// the placeholder boy with simple procedural motion, keyboard + touch controls and the fixed camera
    /// at the user's chosen angle (orthographic, Euler 30 / -23 / 0).
    /// Everything generated (meshes, materials, textures, scene) goes to Assets/Tangled/Generated/Forest
    /// and Assets/Tangled/Scenes; rebuilding overwrites it.
    /// </summary>
    public static class ForestSceneBuilder
    {
        private const string Root = "Assets/Tangled";
        public const string ScenePath = Root + "/Scenes/Forest_01.unity";
        public const string LayoutPath = Root + "/Layouts/Forest_01_Layout.json";
        private const string ModelsDir = Root + "/Models";
        private const string GenDir = Root + "/Generated/Forest";
        private const string StampPath = Root + "/Scenes/Forest_01.layout.txt";
        private const string ProfilePath = Root + "/Profiles/Boy_Forest_Profile.asset";
        /// <summary>Bump when the builder itself changes, so open projects rebuild the scene once.</summary>
        public const int BuilderVersion = 2;

        private static readonly HashSet<string> NoShadowModels = new HashSet<string> { "Grass_Clump", "Flower_Clump" };

        [MenuItem("Tangled/Build Forest Scene 01")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            BuildInternal();
        }

        public static void BuildSilently() => BuildInternal();

        /// <summary>True if the saved scene was built from the current layout JSON and builder version.</summary>
        public static bool IsCurrent()
        {
            if (!File.Exists(ScenePath) || !File.Exists(StampPath) || !File.Exists(LayoutPath)) return false;
            return File.ReadAllText(StampPath).Trim() == Stamp();
        }

        private static string Stamp() => $"{BuilderVersion}:{Hash128.Compute(File.ReadAllText(LayoutPath))}";

        // ------------------------------------------------------------------ build

        private static void BuildInternal()
        {
            if (!File.Exists(LayoutPath)) { Debug.LogError($"[Tangled] Missing {LayoutPath}"); return; }
            var layout = ForestLayoutData.FromJson(File.ReadAllText(LayoutPath));

            TangledProjectBootstrap.SetupUrp();
            ConfigurePipelineForForest();
            if (PlayerSettings.colorSpace != ColorSpace.Linear)
            {
                PlayerSettings.colorSpace = ColorSpace.Linear;
                Debug.Log("[Tangled] Switched the project to Linear colour space (needed for the forest lighting).");
            }

            EnsureFolder(Root, "Scenes");
            EnsureFolder(Root, "Profiles");
            EnsureFolder(Root, "Generated");
            EnsureFolder(Root + "/Generated", "Forest");
            foreach (var sub in new[] { "Meshes", "Materials", "Textures" }) EnsureFolder(GenDir, sub);

            var ctx = new Context(layout);
            ctx.GroundTex = ForestTextures.Ground(GenDir + "/Textures");
            ctx.CookieTex = ForestTextures.CanopyCookie(GenDir + "/Textures");
            ctx.ShaftTex = ForestTextures.LightShaft(GenDir + "/Textures");
            ctx.HazeTex = ForestTextures.Haze(GenDir + "/Textures");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            BuildLighting(ctx);
            var env = new GameObject("Environment").transform;
            BuildGround(ctx, env);
            BuildObjects(ctx, env);
            BuildBounds(ctx);
            BuildAtmosphere(ctx, env);
            var player = BuildBoy(ctx);
            var cam = BuildCamera(ctx);
            SetField(player.GetComponent<PlayerCharacter>(), "cameraTransform", cam.transform);
            new GameObject("Touch Controls").AddComponent<TouchControls>();
            BuildPostProcessing(ctx);

            EditorSceneManager.SaveScene(scene, ScenePath);
            File.WriteAllText(StampPath, Stamp());
            AssetDatabase.ImportAsset(StampPath);
            AddToBuildSettingsFirst(ScenePath);
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = player;
            GameViewResolution.SetTo1080p();
            Debug.Log($"[Tangled] Built {ScenePath}: {layout.objects.Length} placed objects, camera Euler({layout.camera.pitch}, {layout.camera.yaw}, 0), " +
                      $"orthographic size {layout.camera.orthoSize} at 16:9. Press Play.");
        }

        private class Context
        {
            public readonly ForestLayoutData Layout;
            public Texture2D GroundTex, CookieTex, ShaftTex, HazeTex;
            public readonly Dictionary<string, ObjModelBaker> Models = new Dictionary<string, ObjModelBaker>();
            public readonly Dictionary<string, (Mesh mesh, List<string> mats)> Meshes = new Dictionary<string, (Mesh, List<string>)>();
            public readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();
            public Context(ForestLayoutData layout) { Layout = layout; }
        }

        // ------------------------------------------------------------------ lighting

        private static void BuildLighting(Context ctx)
        {
            var l = ctx.Layout.lighting;
            var sunGo = new GameObject("Sun (warm, dappled)");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = l.sunColor;
            sun.intensity = l.sunIntensity;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.88f;
            sun.shadowNormalBias = 0.3f;
            sun.cookie = ctx.CookieTex;
            sunGo.transform.rotation = Quaternion.Euler(l.sunEuler);
            sunGo.transform.position = Vector3.zero; // the cookie pattern is anchored to the light's position
            // (Not "??": in the Editor a missing component comes back as a fake-null object.)
            if (!sunGo.TryGetComponent(out UniversalAdditionalLightData sunData)) sunData = sunGo.AddComponent<UniversalAdditionalLightData>();
            sunData.lightCookieSize = new Vector2(l.cookieSize, l.cookieSize);
            sunData.lightCookieOffset = Vector2.zero;
            RenderSettings.sun = sun;

            // Cool green/teal ambient: shadows stay readable but coloured, never black.
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = l.ambientSky;
            RenderSettings.ambientEquatorColor = l.ambientEquator;
            RenderSettings.ambientGroundColor = l.ambientGround;
            RenderSettings.skybox = null;
            // URP's built-in fog is unreliable with orthographic cameras; haze cards + per-object haze do this job.
            RenderSettings.fog = false;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.reflectionIntensity = 0.3f;
        }

        private static void ConfigurePipelineForForest()
        {
            if (!(GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset urp)) return;
            urp.shadowDistance = 70f;
            urp.shadowCascadeCount = 2;
            urp.supportsHDR = true;
            var so = new SerializedObject(urp);
            SetIfExists(so, "m_MainLightShadowmapResolution", 2048);
            SetIfExists(so, "m_SoftShadowsSupported", true);
            SetIfExists(so, "m_SupportsLightCookies", true);
            SetIfExists(so, "m_MainLightShadowsSupported", true);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(urp);
        }

        private static void SetIfExists(SerializedObject so, string name, object value)
        {
            var p = so.FindProperty(name);
            if (p == null) return;
            if (value is bool b && p.propertyType == SerializedPropertyType.Boolean) p.boolValue = b;
            else if (value is int i && (p.propertyType == SerializedPropertyType.Integer || p.propertyType == SerializedPropertyType.Enum)) p.intValue = i;
        }

        private static void BuildPostProcessing(Context ctx)
        {
            string path = GenDir + "/Forest_Volume.asset";
            AssetDatabase.DeleteAsset(path);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);

            T Add<T>() where T : VolumeComponent
            {
                var c = profile.Add<T>(true);
                c.name = typeof(T).Name;
                AssetDatabase.AddObjectToAsset(c, profile);
                return c;
            }

            var tone = Add<Tonemapping>();
            tone.mode.Override(TonemappingMode.Neutral);
            var bloom = Add<Bloom>();          // low bloom, only the brightest sun spots
            bloom.intensity.Override(0.35f);
            bloom.threshold.Override(0.95f);
            bloom.scatter.Override(0.6f);
            bloom.tint.Override(new Color(1f, 0.9f, 0.75f));
            var color = Add<ColorAdjustments>();
            color.postExposure.Override(0.35f);
            color.contrast.Override(8f);
            color.saturation.Override(-6f);
            var split = Add<SplitToning>();    // cool green/teal shadows, warm highlights, restrained
            split.shadows.Override(new Color(0.44f, 0.56f, 0.55f));
            split.highlights.Override(new Color(0.58f, 0.52f, 0.44f));
            split.balance.Override(-15f);
            var vignette = Add<Vignette>();
            vignette.intensity.Override(0.2f);
            vignette.smoothness.Override(0.45f);
            vignette.color.Override(new Color(0.02f, 0.08f, 0.07f));
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();

            var go = new GameObject("Post Processing (global)");
            var volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

        // ------------------------------------------------------------------ ground

        private static void BuildGround(Context ctx, Transform env)
        {
            float h = ForestTextures.GroundSize * 0.5f;
            var mesh = new Mesh { name = "Forest_Ground" };
            mesh.SetVertices(new List<Vector3> { new Vector3(-h, 0, -h), new Vector3(-h, 0, h), new Vector3(h, 0, h), new Vector3(h, 0, -h) });
            mesh.SetUVs(0, new List<Vector2> { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) });
            mesh.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            mesh = ObjModelBaker.SaveMesh(mesh, GenDir + "/Meshes/Forest_Ground.asset");

            var mat = LitMaterial("Forest_Ground", Color.white, Color.black, ctx.GroundTex);
            var go = new GameObject("Ground (continuous grass)");
            go.transform.SetParent(env, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, -0.5f, 0f);
            col.size = new Vector3(ForestTextures.GroundSize, 1f, ForestTextures.GroundSize);
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
        }

        // ------------------------------------------------------------------ placed objects

        private static void BuildObjects(Context ctx, Transform env)
        {
            var groups = new Dictionary<string, Transform>();
            foreach (var o in ctx.Layout.objects)
            {
                if (!groups.TryGetValue(o.group, out var parent))
                {
                    parent = new GameObject(GroupLabel(o.group)).transform;
                    parent.SetParent(env, false);
                    groups[o.group] = parent;
                }
                var (mesh, mats) = GetMesh(ctx, o.model, o.parts);
                if (mesh == null) continue;

                var go = new GameObject(o.model);
                go.transform.SetParent(parent, false);
                go.transform.SetPositionAndRotation(o.position, Quaternion.Euler(o.rotation));
                go.transform.localScale = o.scale;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                var model = ctx.Models[o.model];
                var shared = new Material[mats.Count];
                for (int i = 0; i < mats.Count; i++) shared[i] = ModelMaterial(ctx, mats[i], model.ColorOf(mats[i]), o.tint <= 0f ? 1f : o.tint, o.haze);
                mr.sharedMaterials = shared;
                bool noShadow = NoShadowModels.Contains(o.model) || o.haze > 0.35f;
                mr.shadowCastingMode = noShadow ? ShadowCastingMode.Off : ShadowCastingMode.On;
                AddCollider(go, o, mesh);
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            }
        }

        private static string GroupLabel(string g)
        {
            switch (g)
            {
                case "key": return "Key props (decks, plank, crate, ladder, rocks)";
                case "grass": return "Grass clumps";
                case "flowers": return "Flowers";
                case "border": return "Border shrubs (hide the bounds)";
                case "foreground": return "Foreground framing";
                default: return g.StartsWith("forest") ? $"Forest ({g})" : g;
            }
        }

        private static void AddCollider(GameObject go, PlacedObject o, Mesh mesh)
        {
            switch (o.collider)
            {
                case "deck":
                {
                    // Walkable plank surface (top at 0.23, a small step up from the grass)...
                    var top = go.AddComponent<BoxCollider>();
                    top.center = new Vector3(0f, 0.13f, 0f);
                    top.size = new Vector3(2.98f, 0.2f, 1.62f);
                    // ...and the two rope rails along the long sides; get on and off at the short ends.
                    foreach (float z in new[] { -0.675f, 0.675f })
                    {
                        var rail = go.AddComponent<BoxCollider>();
                        rail.center = new Vector3(0f, 0.6f, z);
                        rail.size = new Vector3(2.9f, 0.9f, 0.16f);
                    }
                    break;
                }
                case "box":
                {
                    var b = go.AddComponent<BoxCollider>();
                    b.center = mesh.bounds.center;
                    b.size = mesh.bounds.size;
                    break;
                }
                case "rock":
                {
                    var b = go.AddComponent<BoxCollider>();
                    var bounds = mesh.bounds;
                    float top = bounds.max.y;
                    b.center = new Vector3(bounds.center.x, top * 0.5f, bounds.center.z);
                    b.size = new Vector3(bounds.size.x * 0.8f, top, bounds.size.z * 0.8f);
                    break;
                }
                case "trunk":
                {
                    var c = go.AddComponent<CapsuleCollider>();
                    c.radius = 0.3f;
                    c.height = 4f;
                    c.center = new Vector3(0f, 2f, 0f);
                    break;
                }
            }
        }

        private static (Mesh, List<string>) GetMesh(Context ctx, string model, string partsFilter)
        {
            string key = string.IsNullOrEmpty(partsFilter) ? model : $"{model}_{partsFilter}";
            if (ctx.Meshes.TryGetValue(key, out var cached)) return cached;
            var baker = LoadModel(ctx, model);
            if (baker == null) return (null, null);
            var mesh = baker.BuildMesh(key, (i, p) => string.IsNullOrEmpty(partsFilter) || p.Material == partsFilter, Vector3.zero, out var mats);
            mesh = ObjModelBaker.SaveMesh(mesh, $"{GenDir}/Meshes/{key}.asset");
            ctx.Meshes[key] = (mesh, mats);
            return (mesh, mats);
        }

        private static ObjModelBaker LoadModel(Context ctx, string model)
        {
            if (ctx.Models.TryGetValue(model, out var m)) return m;
            string path = $"{ModelsDir}/{model}/{model}.obj";
            if (!File.Exists(path)) { Debug.LogError($"[Tangled] Model not found: {path}"); return null; }
            m = ObjModelBaker.Load(path);
            ctx.Models[model] = m;
            return m;
        }

        // ------------------------------------------------------------------ bounds

        private static void BuildBounds(Context ctx)
        {
            var root = new GameObject("Playable Bounds (invisible walls)").transform;
            float hw = ctx.Layout.playable.halfWidth, hd = ctx.Layout.playable.halfDepth;
            const float t = 0.4f, height = 4f;
            void Wall(string name, Vector3 c, Vector3 size)
            {
                var go = new GameObject(name);
                go.transform.SetParent(root, false);
                go.transform.position = c;
                go.AddComponent<BoxCollider>().size = size;
            }
            Wall("Left", new Vector3(-hw - t / 2, height / 2, 0f), new Vector3(t, height, hd * 2 + t * 2));
            Wall("Right", new Vector3(hw + t / 2, height / 2, 0f), new Vector3(t, height, hd * 2 + t * 2));
            Wall("Back", new Vector3(0f, height / 2, hd + t / 2), new Vector3(hw * 2 + t * 2, height, t));
            Wall("Front", new Vector3(0f, height / 2, -hd - t / 2), new Vector3(hw * 2 + t * 2, height, t));
        }

        // ------------------------------------------------------------------ haze and light shafts

        private static void BuildAtmosphere(Context ctx, Transform env)
        {
            var root = new GameObject("Atmosphere (haze cards, light shafts)").transform;
            root.SetParent(env, false);
            var cam = ctx.Layout.camera;
            var l = ctx.Layout.lighting;
            Quaternion camRot = Quaternion.Euler(cam.pitch, cam.yaw, 0f);

            int i = 0;
            foreach (var h in ctx.Layout.hazeCards)
            {
                var mesh = Quad($"HazeCard_{i}", h.width, h.height, bottomAnchored: true);
                var c = l.hazeColor; c.a = h.alpha;
                var mat = TransparentMaterial($"Forest_Haze_{i}", c, ctx.HazeTex, additive: false);
                var go = Renderable($"Haze {i++}", root, mesh, mat);
                go.transform.SetPositionAndRotation(h.position, camRot);
            }

            Vector3 axis = Quaternion.Euler(l.sunEuler) * Vector3.forward;   // direction the light travels
            Vector3 camFwd = camRot * Vector3.forward;
            Vector3 n = Vector3.ProjectOnPlane(camFwd, axis).normalized;
            Quaternion shaftRot = Quaternion.LookRotation(n, -axis);
            i = 0;
            foreach (var s in ctx.Layout.lightShafts)
            {
                var mesh = Quad($"LightShaft_{i}", s.width, s.length, bottomAnchored: false);
                var c = l.sunColor * (s.alpha * 2.2f); c.a = 1f;
                var mat = TransparentMaterial($"Forest_Shaft_{i}", c, ctx.ShaftTex, additive: true);
                var go = Renderable($"Light Shaft {i++}", root, mesh, mat);
                go.transform.SetPositionAndRotation(s.position, shaftRot);
            }
        }

        private static GameObject Renderable(string name, Transform parent, Mesh mesh, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return go;
        }

        private static Mesh Quad(string name, float w, float h, bool bottomAnchored)
        {
            float y0 = bottomAnchored ? 0f : -h / 2, y1 = bottomAnchored ? h : h / 2;
            var mesh = new Mesh { name = name };
            mesh.SetVertices(new List<Vector3> { new Vector3(-w / 2, y0, 0), new Vector3(-w / 2, y1, 0), new Vector3(w / 2, y1, 0), new Vector3(w / 2, y0, 0) });
            mesh.SetUVs(0, new List<Vector2> { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) });
            mesh.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return ObjModelBaker.SaveMesh(mesh, $"{GenDir}/Meshes/{name}.asset");
        }

        // ------------------------------------------------------------------ the boy

        /// <summary>
        /// The kit's Boy_Placeholder (no rig) split into body, two legs and two arms so the existing
        /// PrimitiveCharacterAnimator can swing the limbs. Temporary until a rigged, animated character exists.
        /// </summary>
        private static GameObject BuildBoy(Context ctx)
        {
            var layout = ctx.Layout;
            float s = layout.characterScale <= 0f ? 1f : layout.characterScale;
            var baker = LoadModel(ctx, "Boy_Placeholder");

            var go = new GameObject("Player_Boy");
            go.transform.SetPositionAndRotation(layout.spawn + Vector3.up * 0.02f, Quaternion.Euler(0f, layout.spawnYaw, 0f));

            var cc = go.AddComponent<CharacterController>();
            cc.height = 1.3f * s;
            cc.radius = 0.2f;
            cc.center = new Vector3(0f, cc.height * 0.5f, 0f);
            cc.stepOffset = 0.3f;     // deck planks are 0.23 high: step straight on from the short ends
            cc.slopeLimit = 45f;
            cc.skinWidth = 0.02f;

            var visual = new GameObject("Visual").transform;
            visual.SetParent(go.transform, false);
            visual.localScale = Vector3.one * s;

            // Part indices in Boy_Placeholder.obj: 0 head, 1 hair, 2 torso, 3/4 leg+shoe, 5/6 arm+hand,
            // 7/8 other leg+shoe, 9/10 other arm+hand, 11/12 eyes.
            var legA = new HashSet<int> { 3, 4 }; var legB = new HashSet<int> { 7, 8 };
            var armA = new HashSet<int> { 5, 6 }; var armB = new HashSet<int> { 9, 10 };
            var body = new GameObject("UpperBody").transform;
            body.SetParent(visual, false);
            AddPart(ctx, baker, body, "Boy_Body", (i, p) => !legA.Contains(i) && !legB.Contains(i) && !armA.Contains(i) && !armB.Contains(i), Vector3.zero);

            Transform Limb(string name, HashSet<int> set, Transform parent, bool arm)
            {
                var b = baker.BoundsOf((i, p) => set.Contains(i));
                var pivot = new Vector3(b.center.x, arm ? b.max.y - 0.04f : b.max.y - 0.02f, b.center.z);
                var t = new GameObject(name).transform;
                t.SetParent(parent, false);
                t.localPosition = pivot;
                AddPart(ctx, baker, t, $"Boy_{name}", (i, p) => set.Contains(i), pivot);
                return t;
            }
            // Unity mirrors X on import, so the OBJ's -X limbs end up on the character's right (+X).
            var rightLeg = Limb("Leg_R", legA, visual, false);
            var leftLeg = Limb("Leg_L", legB, visual, false);
            var rightArm = Limb("Arm_R", armA, body, true);
            var leftArm = Limb("Arm_L", armB, body, true);

            go.AddComponent<KeyboardGamepadInput>();
            go.AddComponent<CharacterMotor>();
            var character = go.AddComponent<PlayerCharacter>();
            SetField(character, "profile", LoadOrUpdateProfile());
            go.AddComponent<GroundMoveAbility>();
            go.AddComponent<JumpAbility>();

            var anim = go.AddComponent<PrimitiveCharacterAnimator>();
            SetField(anim, "body", body);
            SetField(anim, "leftLeg", leftLeg);
            SetField(anim, "rightLeg", rightLeg);
            SetField(anim, "leftArm", leftArm);
            SetField(anim, "rightArm", rightArm);
            return go;
        }

        private static void AddPart(Context ctx, ObjModelBaker baker, Transform parent, string meshName, System.Func<int, ObjModelBaker.Part, bool> include, Vector3 pivot)
        {
            var mesh = baker.BuildMesh(meshName, include, pivot, out var mats);
            mesh = ObjModelBaker.SaveMesh(mesh, $"{GenDir}/Meshes/{meshName}.asset");
            var go = new GameObject(meshName.Replace("Boy_", "") + " (mesh)");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            var shared = new Material[mats.Count];
            for (int i = 0; i < mats.Count; i++) shared[i] = ModelMaterial(ctx, mats[i], baker.ColorOf(mats[i]), 1f, 0f);
            mr.sharedMaterials = shared;
        }

        private static CharacterProfile LoadOrUpdateProfile()
        {
            var profile = AssetDatabase.LoadAssetAtPath<CharacterProfile>(ProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<CharacterProfile>();
                AssetDatabase.CreateAsset(profile, ProfilePath);
            }
            profile.displayName = "The Little Boy (forest)";
            profile.walkSpeed = 2.4f;
            profile.runSpeed = 4.2f;
            profile.jumpHeight = 0.8f;
            profile.startingEntanglement = 0f;
            EditorUtility.SetDirty(profile);
            return profile;
        }

        // ------------------------------------------------------------------ camera

        private static GameObject BuildCamera(Context ctx)
        {
            var c = ctx.Layout.camera;
            var go = new GameObject("Main Camera (fixed)");
            go.tag = "MainCamera";
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = ctx.Layout.lighting.background;
            go.AddComponent<AudioListener>();
            if (!go.TryGetComponent(out UniversalAdditionalCameraData data)) data = go.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.antialiasing = UnityEngine.Rendering.Universal.AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.renderShadows = true;
            var fixedCam = go.AddComponent<FixedAngleCamera>();
            fixedCam.Configure(c.pitch, c.yaw, c.target, c.distance, c.orthoSize, c.referenceAspect);
            return go;
        }

        // ------------------------------------------------------------------ materials

        private static Material ModelMaterial(Context ctx, string mtl, Color kd, float tint, float haze)
        {
            tint = Mathf.Round(tint * 20f) / 20f;
            haze = Mathf.Round(haze * 20f) / 20f;
            string key = $"{mtl}_t{Mathf.RoundToInt(tint * 100)}_h{Mathf.RoundToInt(haze * 100)}";
            if (ctx.Materials.TryGetValue(key, out var m)) return m;
            Color baseCol = kd * tint * (1f - haze); baseCol.a = 1f;
            Color emission = ctx.Layout.lighting.hazeColor * (haze * 0.9f); emission.a = 1f;
            m = LitMaterial("Forest_" + key, baseCol, emission, null);
            ctx.Materials[key] = m;
            return m;
        }

        private static Material LitMaterial(string name, Color color, Color emission, Texture2D map)
        {
            string path = $"{GenDir}/Materials/{name}.mat";
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
            else mat.shader = shader;
            mat.SetColor("_BaseColor", color);
            mat.SetTexture("_BaseMap", map);
            mat.SetFloat("_Smoothness", 0.08f);
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_EnvironmentReflections", 0f);
            mat.SetFloat("_SpecularHighlights", 0f);
            mat.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            mat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            if (emission.maxColorComponent > 0.001f)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            else
            {
                mat.DisableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", Color.black);
            }
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material TransparentMaterial(string name, Color color, Texture2D map, bool additive)
        {
            string path = $"{GenDir}/Materials/{name}.mat";
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
            else mat.shader = shader;
            mat.SetColor("_BaseColor", color);
            mat.SetTexture("_BaseMap", map);
            mat.SetFloat("_Surface", 1f);                      // transparent
            mat.SetFloat("_Blend", additive ? 2f : 0f);        // additive / alpha
            mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)(additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
            mat.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            mat.SetFloat("_DstBlendAlpha", (float)(additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
            mat.SetFloat("_ZWrite", 0f);
            mat.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Off);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent + (additive ? 10 : 0);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // ------------------------------------------------------------------ helpers

        private static void SetField(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null) { Debug.LogError($"[Tangled] Field '{field}' not found on {target.GetType().Name}"); return; }
            prop.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void EnsureFolder(string parent, string child)
        {
            if (!AssetDatabase.IsValidFolder($"{parent}/{child}")) AssetDatabase.CreateFolder(parent, child);
        }

        private static void AddToBuildSettingsFirst(string path)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(s => s.path == path);
            scenes.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
