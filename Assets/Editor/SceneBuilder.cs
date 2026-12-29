// Builds the whole game scene from code: Unity -executeMethod SceneBuilder.BuildAll, and the APK: SceneBuilder.BuildApk
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SnowVR;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

public static class SceneBuilder
{
    const string PH = "Assets/ThirdParty/PolyHaven", RB = "Assets/ThirdParty/Rocketbox", Out = "Assets/Generated", ScenePath = "Assets/Scenes/Snow.unity";
    static readonly string[] Skies = { "pizzo_pernice_puresky", "kloofendal_overcast_puresky", "belfast_sunset_puresky", "qwantani_night_puresky" };
    static readonly float[] SunAt = { 216.2f, 210.2f, 216.2f, 223f };
    static readonly string[] People = { "Male_Adult_08", "Male_Adult_14", "Female_Adult_01", "Female_Adult_14" };

    public static void BuildAll()
    {
        try { Build(); Debug.Log("[Scene] done"); if (Application.isBatchMode) EditorApplication.Exit(0); }
        catch (Exception e) { Debug.LogError("[Scene] FAILED " + e); if (Application.isBatchMode) EditorApplication.Exit(1); }
    }

    static T Load<T>(string path) where T : Object { var o = AssetDatabase.LoadAssetAtPath<T>(path); if (o == null) throw new Exception("missing " + path); return o; }
    static Texture2D Tex(string id, string kind) => Load<Texture2D>($"{PH}/Textures/{id}/{id}_{kind}.jpg");

    static void Build()
    {
        foreach (var d in new[] { Out, Out + "/Meshes", Out + "/Materials", Out + "/People", "Assets/Scenes" }) Directory.CreateDirectory(d);
        AssetDatabase.Refresh(); Importers(); Quality();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var art = new GameObject("Art").AddComponent<Art>(); Materials(art); Meshes(art); PeopleModels(art);
        art.skies = Skies.Select(s => Load<Texture2D>($"{PH}/SkyPictures/{s}.jpg")).ToArray();
        art.face = Load<Font>("Assets/Art/Lato-Regular.ttf"); art.clips = Directory.GetFiles("Assets/Sounds", "*.wav").Select(f => Load<AudioClip>(f.Replace('\\', '/'))).ToArray();
        const string hands = "Packages/com.meta.xr.sdk.core/Meshes/HandTracking/OculusHand_"; art.handLeft = Load<GameObject>(hands + "L.fbx"); art.handRight = Load<GameObject>(hands + "R.fbx");

        var sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.shadows = LightShadows.Soft; sun.transform.rotation = Quaternion.Euler(33, 228, 0); RenderSettings.sun = sun;
        // These also tell Unity which shader versions the APK needs.
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogDensity = 0.0003f; RenderSettings.skybox = art.sky; RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = Color.gray; RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom; RenderSettings.reflectionIntensity = 0;

        var world = new GameObject("World").AddComponent<World>(); world.tracks = new GameObject[Track.All.Length]; world.near = new Renderer[Strips * Track.All.Length]; world.far = new Renderer[Strips * Track.All.Length];
        for (int k = 0; k < Track.All.Length; k++) { Mountain.Use(k); suffix = "_" + Track.All[k].name; var root = world.tracks[k] = new GameObject("Track " + Track.All[k].name); root.transform.SetParent(world.transform); Terrain(world, art, root.transform, k * Strips); Buildings(root.transform, art); root.SetActive(false); }
        Mountain.Use(0); suffix = "";
        var weather = new GameObject("Weather").AddComponent<Weather>(); weather.sun = sun; weather.sunAzimuth = SunAt;
        new GameObject("Lift").AddComponent<Lift>();

        var rig = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>("Packages/com.meta.xr.sdk.core/Prefabs/OVRCameraRig.prefab")); rig.name = "Player";
        var ovr = new SerializedObject(rig.GetComponent<OVRManager>()); ovr.FindProperty("_trackingOriginType").intValue = (int)OVRManager.TrackingOrigin.FloorLevel; ovr.ApplyModifiedPropertiesWithoutUndo();
        var ts = rig.transform.Find("TrackingSpace"); var body = rig.AddComponent<Body>(); body.space = ts; body.head = ts.Find("CenterEyeAnchor"); body.left = ts.Find("LeftHandAnchor"); body.right = ts.Find("RightHandAnchor");
        foreach (var c in rig.GetComponentsInChildren<Camera>(true)) { c.nearClipPlane = 0.08f; c.farClipPlane = 9000; c.clearFlags = CameraClearFlags.Skybox; }
        var comfort = rig.AddComponent<Comfort>(); comfort.head = body.head;
        var game = new GameObject("Game").AddComponent<Game>(); game.body = body;

        EditorSceneManager.SaveScene(scene, ScenePath); EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) }; AssetDatabase.SaveAssets();
    }

    // ---------- settings ----------

    static void Quality()
    {
        PlayerSettings.companyName = "Manel"; PlayerSettings.productName = "SnowVR"; PlayerSettings.SplashScreen.show = false; if (File.Exists("Assets/Art/icon.png")) PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { Load<Texture2D>("Assets/Art/icon.png") }, IconKind.Any);
        var u = Load<UniversalRenderPipelineAsset>("Assets/Settings/QuestURP.asset"); u.shadowDistance = 38; u.shadowCascadeCount = 1; u.msaaSampleCount = 4; u.maxAdditionalLightsCount = 4;
        var so = new SerializedObject(u); so.FindProperty("m_MainLightShadowmapResolution").intValue = 2048; so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(u);
    }

    static void Importers()
    {
        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture", new[] { "Assets/ThirdParty" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid); if (AssetImporter.GetAtPath(path) is not TextureImporter ti) continue; var file = Path.GetFileNameWithoutExtension(path);
                bool normal = file.EndsWith("_nor") || file.EndsWith("_normal"), sky = path.Contains("SkyPictures"), tree = path.Contains("/Trees/"); int max = sky || tree ? 2048 : 1024;
                var type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default; var wrap = tree ? TextureWrapMode.Clamp : TextureWrapMode.Repeat; int aniso = sky || tree || normal && file.Contains("body") ? 1 : 4;
                if (ti.textureType == type && ti.maxTextureSize == max && ti.wrapMode == wrap && ti.mipMapsPreserveCoverage == tree && ti.mipmapEnabled == !sky && ti.anisoLevel == aniso) continue;
                ti.textureType = type; ti.maxTextureSize = max; ti.wrapMode = wrap; ti.mipmapEnabled = !sky; ti.anisoLevel = aniso; if (tree) { ti.alphaIsTransparency = true; ti.mipMapsPreserveCoverage = true; ti.alphaTestReferenceValue = 0.42f; } if (sky) ti.wrapModeV = TextureWrapMode.Clamp;
                var a = ti.GetPlatformTextureSettings("Android"); a.overridden = true; a.maxTextureSize = max; a.format = sky ? TextureImporterFormat.ASTC_4x4 : normal || tree ? TextureImporterFormat.ASTC_5x5 : TextureImporterFormat.ASTC_6x6; ti.SetPlatformTextureSettings(a); ti.SaveAndReimport();
            }
            foreach (var f in new[] { "ridge_mask.png", "ridge_shade.png", "ridge_normal.png" }) if (AssetImporter.GetAtPath("Assets/Mountains/" + f) is TextureImporter ri && (ri.wrapMode != TextureWrapMode.Clamp || ri.sRGBTexture)) { ri.wrapMode = TextureWrapMode.Clamp; ri.sRGBTexture = false; ri.maxTextureSize = 2048; ri.anisoLevel = 4; var ra = ri.GetPlatformTextureSettings("Android"); ra.overridden = true; ra.maxTextureSize = 2048; ra.format = TextureImporterFormat.ASTC_5x5; ri.SetPlatformTextureSettings(ra); ri.SaveAndReimport(); }
            foreach (var p in People) if (AssetImporter.GetAtPath($"{RB}/{p}/{p}.fbx") is ModelImporter m && (m.animationType != ModelImporterAnimationType.Human || !m.isReadable)) { m.importAnimation = m.importBlendShapes = m.importCameras = m.importLights = false; m.isReadable = true; m.animationType = ModelImporterAnimationType.Human; m.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel; m.materialImportMode = ModelImporterMaterialImportMode.ImportStandard; m.SaveAndReimport(); }
            foreach (var f in Directory.GetFiles("Assets/Sounds", "*.wav")) if (AssetImporter.GetAtPath(f.Replace('\\', '/')) is AudioImporter ai && ai.defaultSampleSettings.compressionFormat != AudioCompressionFormat.Vorbis) { var s = ai.defaultSampleSettings; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = 0.6f; s.loadType = new FileInfo(f).Length > 700000 ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad; ai.defaultSampleSettings = s; ai.SaveAndReimport(); }
        }
        finally { AssetDatabase.StopAssetEditing(); }
    }

    // ---------- materials and pictures ----------

    static Material Mat(string name, string shader, Action<Material> set)
    {
        string path = $"{Out}/Materials/{name}.mat"; var s = Shader.Find("SnowVR/" + shader); if (s == null || ShaderUtil.ShaderHasError(s)) throw new Exception("shader " + shader + " is broken");
        var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (m == null) { m = new Material(s); AssetDatabase.CreateAsset(m, path); } m.shader = s; m.enableInstancing = true; set(m); EditorUtility.SetDirty(m); return m;
    }

    static Texture2D Draw(string name, int w, int h, Func<float, float, Color> pixel, bool repeat = false)
    {
        string path = $"{Out}/{name}.png"; var t = new Texture2D(w, h, TextureFormat.RGBA32, false); var px = new Color[w * h]; for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = pixel((x + 0.5f) / w, (y + 0.5f) / h);
        t.SetPixels(px); File.WriteAllBytes(path, t.EncodeToPNG()); Object.DestroyImmediate(t); AssetDatabase.ImportAsset(path);
        var ti = (TextureImporter)AssetImporter.GetAtPath(path); var wrap = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp; if (ti.wrapMode != wrap || !ti.alphaIsTransparency) { ti.wrapMode = wrap; ti.alphaIsTransparency = true; ti.SaveAndReimport(); } return Load<Texture2D>(path);
    }

    static void Materials(Art a)
    {
        a.snow = Mat("Snow", "Snow", m => { m.SetTexture("_Bumps", Tex("snow_02", "nor")); m.SetTexture("_Drift", Tex("snow_04", "nor")); m.SetColor("_Tint", new Color(0.70f, 0.735f, 0.80f)); m.SetTexture("_Aerial", Tex("snow_field_aerial", "diff")); m.SetTexture("_Rock", Tex("rock_face_03", "diff")); });
        a.rockSnow = Mat("RockSnow", "Snow", m => { m.CopyPropertiesFromMaterial(a.snow); m.SetFloat("_RockScale", 0.35f); });
        a.firs = new Material[3]; for (int i = 0; i < 3; i++) { int k = i; a.firs[i] = Mat("Fir" + i, "Tree", m => m.SetTexture("_BaseMap", Load<Texture2D>($"{PH}/Trees/fir_{k}.png"))); }
        a.ridge = Mat("Ridge", "Ridge", m => { m.SetTexture("_Mask", Load<Texture2D>("Assets/Mountains/ridge_mask.png")); m.SetTexture("_Shade", Load<Texture2D>("Assets/Mountains/ridge_shade.png")); m.SetTexture("_RockBump", Tex("rock_face_03", "nor")); m.SetTexture("_Shape", Load<Texture2D>("Assets/Mountains/ridge_normal.png")); m.SetTexture("_Rock", Tex("rock_face_03", "diff")); });
        void Bumps(Material m, Texture2D t, float s, float tile) { m.SetTexture("_BumpMap", t); m.SetFloat("_Bump", s); m.SetFloat("_Bumps", 1); m.EnableKeyword("_BUMPS"); m.SetTextureScale("_BaseMap", Vector2.one * tile); }
        a.paint = Mat("Paint", "Paint", m => { }); a.wood = Mat("Wood", "Paint", m => { m.SetTexture("_BaseMap", Tex("weathered_planks", "diff")); m.SetFloat("_Smooth", 0.35f); m.SetColor("_Color", new Color(1.0f, 0.93f, 0.84f)); Bumps(m, Tex("weathered_planks", "nor"), 1.3f, 1); }); a.glow = Mat("Glow", "Paint", m => m.SetColor("_Glow", new Color(0.12f, 0.09f, 0.05f)));
        a.pants = Mat("Pants", "Paint", m => { m.SetTexture("_BaseMap", Tex("denim_fabric", "diff")); m.SetColor("_Color", new Color(0.30f, 0.32f, 0.36f)); m.SetFloat("_Cull", 0); Bumps(m, Tex("denim_fabric", "nor"), 0.8f, 1); });
        a.glove = Mat("Glove", "Paint", m => { m.SetTexture("_BaseMap", Tex("fabric_leather_01", "diff")); m.SetColor("_Color", new Color(0.24f, 0.24f, 0.27f)); Bumps(m, Tex("fabric_leather_01", "nor"), 1.2f, 3); m.SetFloat("_Smooth", 0.35f); });
        foreach (var (f, normal) in new[] { ("stone", false), ("stone_nor", true) }) if (AssetImporter.GetAtPath($"Assets/Art/{f}.png") is TextureImporter ti && ti.anisoLevel != 5) { ti.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default; ti.anisoLevel = 5; ti.maxTextureSize = 1024; var ta = ti.GetPlatformTextureSettings("Android"); ta.overridden = true; ta.maxTextureSize = 1024; ta.format = normal ? TextureImporterFormat.ASTC_5x5 : TextureImporterFormat.ASTC_6x6; ti.SetPlatformTextureSettings(ta); ti.SaveAndReimport(); }
        a.stone = Mat("Stone", "Paint", m => { m.SetTexture("_BaseMap", Load<Texture2D>("Assets/Art/stone.png")); m.SetFloat("_Smooth", 0.2f); Bumps(m, Load<Texture2D>("Assets/Art/stone_nor.png"), 1.2f, 1); });
        a.sky = Mat("Sky", "Sky", m => m.SetTexture("_Tex", Load<Texture2D>($"{PH}/SkyPictures/{Skies[0]}.jpg"))); a.flakes = Mat("Flakes", "Flakes", m => { });
        float N(float x, float y) => Mountain.Noise(x, y) * 0.5f + 0.5f; float S(float p, float q, float x) => Mountain.Smooth(p, q, x);
        var puff = Draw("puff", 64, 64, (x, y) => { float d = new Vector2(x - 0.5f, y - 0.5f).magnitude * 2; return new Color(1, 1, 1, S(1, 0.15f, d) * (0.35f + 0.65f * N(x * 9, y * 9)) * 0.8f); });
        var track = Draw("track", 32, 32, (x, y) => { float d = Mathf.Abs(x - 0.5f) * 2, dark = S(0.9f, 0.55f, d); return new Color(0.66f, 0.74f, 0.88f, dark * (0.8f + 0.2f * N(x * 20, y * 6))); });
        a.veilTrack = Mat("Track", "Veil", m => { m.SetTexture("_BaseMap", track); m.SetFloat("_Mode", 1); m.SetFloat("_Src", (float)BlendMode.DstColor); m.SetFloat("_Dst", (float)BlendMode.Zero); m.SetFloat("_Push", -2); m.renderQueue = 2900; });
        var shade = Draw("shade", 128, 256, (x, y) => { float half = 0.46f * Mathf.Pow(1 - y, 0.85f) * (0.80f + 0.25f * Mathf.Abs(Mathf.Repeat(y * 11, 1) * 2 - 1)) + 0.02f, d = Mathf.Abs(x - 0.5f); return new Color(0.42f, 0.52f, 0.76f, S(half + 0.03f, half - 0.07f, d) * (0.72f + 0.28f * N(x * 14, y * 26)) * S(0, 0.03f, y)); });
        a.treeShade = Mat("TreeShade", "Veil", m => { m.SetTexture("_BaseMap", shade); m.SetFloat("_Mode", 1); m.SetFloat("_Src", (float)BlendMode.DstColor); m.SetFloat("_Dst", (float)BlendMode.Zero); m.SetFloat("_Push", -3); m.SetFloat("_From", 27); m.renderQueue = 2890; });
        // Steel cable: six strands that wind around each other.
        float Strand(float x, float y) { float s = Mathf.Repeat(x * 6 + y * 2, 1) - 0.5f; return Mathf.Sqrt(Mathf.Max(0, 1 - s * s * 3.9f)); }
        var cable = Draw("cable", 128, 128, (x, y) => { float h = Strand(x, y), wire = 0.86f + 0.14f * Mathf.Sin((x * 6 - y * 7) * Mathf.PI * 2 * 2), v = Mathf.Lerp(0.07f, 0.62f, h * h) * wire; return new Color(v, v * 1.01f, v * 1.03f, 1); }, true);
        a.rope = Mat("Rope", "Paint", m => { m.SetTexture("_BaseMap", cable); m.SetFloat("_Smooth", 0.55f); });
        a.net = Mat("Net", "Net", m => { });
        a.words = Mat("Words", "Words", m => { });
        a.fire = Mat("Fire", "Fire", m => { });
        a.veilSpray = Mat("Spray", "Veil", m => m.SetTexture("_BaseMap", puff));
        void Over(Material m, int q) { m.SetFloat("_ZTest", (float)CompareFunction.Always); m.renderQueue = q; }
        a.veilEdge = Mat("Edges", "Tunnel", m => m.renderQueue = 4000); a.veilFade = Mat("Fade", "Veil", m => Over(m, 4010)); a.veilLine = Mat("Line", "Veil", m => m.SetColor("_Color", new Color(1, 0.8f, 0.25f, 0.8f))); a.veilGlow = Mat("Halo", "Veil", m => { m.SetTexture("_BaseMap", puff); m.SetFloat("_Mode", 2); m.SetFloat("_Src", 1); m.SetFloat("_Dst", 1); });

        if (AssetImporter.GetAtPath("Assets/Art/logo.png") is TextureImporter li && li.wrapMode != TextureWrapMode.Clamp) { li.wrapMode = TextureWrapMode.Clamp; li.sRGBTexture = false; li.maxTextureSize = 1024; li.anisoLevel = 1; var la = li.GetPlatformTextureSettings("Android"); la.overridden = true; la.maxTextureSize = 1024; la.format = TextureImporterFormat.ASTC_5x5; li.SetPlatformTextureSettings(la); li.SaveAndReimport(); }
        a.logo = Load<Texture2D>("Assets/Art/logo.png"); a.wear = Mat("Wear", "Paint", m => { m.SetTexture("_Logo", a.logo); m.SetTexture("_Cloth", Tex("fabric_leather_01", "diff")); m.SetFloat("_Deco", 1); m.EnableKeyword("_DECO"); });
        a.wearSoft = Mat("WearSoft", "Paint", m => { m.CopyPropertiesFromMaterial(a.wear); m.SetFloat("_Cull", 0); });
    }

    // ---------- shapes ----------

    static Mesh Keep(Mesh m, string name)
    {
        string path = $"{Out}/Meshes/{name}.asset"; m.name = name; var old = AssetDatabase.LoadAssetAtPath<Mesh>(path); if (old != null) { EditorUtility.CopySerialized(m, old); Object.DestroyImmediate(m); return old; } AssetDatabase.CreateAsset(m, path); return m;
    }
    static Mesh Keep(MeshKit k, string name) => Keep(k.Build(name + suffix), name + suffix); // every colour has its own shapes

    [Serializable] class TreeFile { public TreeInfo[] trees; } [Serializable] class TreeInfo { public float height, radius; public Tier[] tiers; } [Serializable] class Tier { public float r, y0, slope; }

    static void Meshes(Art a)
    {
        a.houseStone = new Mesh[Houses.Kinds * 2]; a.housePaint = new Mesh[Houses.Kinds * 2]; a.houseGlow = new Mesh[Houses.Kinds * 2]; for (int i = 0; i < Houses.Kinds * 2; i++) { var (s, k, g) = Houses.Make(i % Houses.Kinds, i >= Houses.Kinds); a.houseStone[i] = Keep(s, "HouseStone" + i); a.housePaint[i] = Keep(k, "HousePaint" + i); a.houseGlow[i] = Keep(g, "HouseGlow" + i); Debug.Log($"[Scene] house {i}: {(s.t.Count + k.t.Count + g.t.Count) / 3} triangles"); } a.cabin = Keep(Houses.Cabin(), "Cabin"); Debug.Log($"[Scene] cabin: {a.cabin.GetIndexCount(0) / 3} triangles");
        var info = JsonUtility.FromJson<TreeFile>(File.ReadAllText($"{PH}/Trees/trees.json")).trees; a.firNear = new Mesh[3]; a.firFar = new Mesh[3];
        for (int i = 0; i < 3; i++)
        {
            var t = info[i]; var far = new MeshKit(); var near = new MeshKit();
            for (int s = 0; s < 8; s++)
            {
                // Half of a tree, seen from the side, standing at its own angle.
                var k = s % 2 == 0 ? far : near; float ang = s * Mathf.PI / 4; var d = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)); int f = k.v.Count; const float pad = 0.016f;
                for (int j = 0; j < 4; j++) { float x = j % 2 == 0 ? -0.1f : t.radius, y = j < 2 ? 0 : t.height; k.v.Add(d * x + Vector3.up * y); k.n.Add((d * (j % 2 == 0 ? 0.2f : 1) + Vector3.up * 0.45f).normalized); k.c.Add(new Color(j % 2 == 0 ? 0 : 0.6f, j % 2 == 0 ? 0.62f : 1.0f, 0, 1)); k.uv.Add(new Vector2((s + (j % 2 == 0 ? pad : 1 - pad)) / 8f, j < 2 ? 0.502f : 0.998f)); }
                k.t.AddRange(new[] { f, f + 2, f + 1, f + 1, f + 2, f + 3 });
            }
            for (int q = 0; q < t.tiers.Length; q++)
            {
                var r = t.tiers[q]; var c = new Vector2((q % 4 + 0.5f) / 4f, q < 4 ? 0.375f : 0.125f); int f = near.v.Count; const int seg = 12; const float R = 0.246f;
                for (int ring = 0; ring < 3; ring++) for (int j = 0; j < seg; j++) { float m = ring * 0.5f, b = j * 2 * Mathf.PI / seg; var d = new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)); near.v.Add(d * (m * r.r) + Vector3.up * (r.y0 + r.slope * m * r.r)); near.n.Add((d * m * 0.6f + Vector3.up).normalized); near.c.Add(new Color(m * 0.8f, 0.55f + 0.45f * m, 0, 1)); near.uv.Add(c + new Vector2(d.x * m * R * 0.5f, d.z * m * R * 0.5f)); }
                for (int ring = 0; ring < 2; ring++) for (int j = 0; j < seg; j++) { int x = f + ring * seg + j, y = f + ring * seg + (j + 1) % seg; if (ring > 0) near.t.AddRange(new[] { x, y, x + seg }); near.t.AddRange(new[] { y, y + seg, x + seg }); }
            }
            a.firNear[i] = Keep(near, "FirNear" + i); a.firFar[i] = Keep(far, "FirFar" + i);
        }
        a.rocks = new[] { Keep(Props.Rock(1), "Rock0"), Keep(Props.Rock(5), "Rock1") };
        a.planks = Gear.All.Select((g, i) => Keep(Props.Plank(g), "Plank" + i)).ToArray(); MeshKit b0 = new(), b1 = new(); a.boots = new[] { Keep(Props.Boot(true, new Color(0.10f, 0.10f, 0.11f), new Color(0.62f, 0.27f, 0.03f), b0), "BootBoard"), Keep(Props.Boot(false, new Color(0.70f, 0.71f, 0.74f), new Color(0.55f, 0.05f, 0.03f), b1), "BootSki") }; a.bindings = new[] { Keep(b0, "BindBoard"), Keep(b1, "BindSki") };
        a.pole = Keep(Props.Pole(new Color(0.75f, 0.09f, 0.05f)), "Pole"); Mesh[] Four(string n, Func<int, MeshKit> f) => Track.All.Select((_, i) => Keep(f(i), n + i)).ToArray(); a.chairs = Four("Chair", Props.Chair); a.chairsMid = Four("ChairMid", Props.ChairMid); a.chairsFar = Four("ChairFar", Props.ChairFar); a.stations = Four("Station", i => Props.Station(i, 0)); a.stationsMid = Four("StationMid", i => Props.Station(i, 1)); a.stationsFar = Four("StationFar", i => Props.Station(i, 2)); a.towerBases = Four("TowerBase", Props.TowerBase); a.towerLadder = Keep(Props.TowerLadder(), "TowerLadder"); a.guests = Four("Guest", i => Props.Guest(i, true)); a.guestsFar = Four("GuestFar", i => Props.Guest(i, false)); a.gates = Four("Gate", i => Props.Gate(i, true)); a.gatesFar = Four("GateFar", i => Props.Gate(i, false)); a.towerFar = Keep(Props.TowerFar(), "TowerFar"); a.bar = Keep(Props.Bar(), "Bar"); a.towerTop = Keep(Props.TowerTop(), "TowerTop"); a.towerPole = Keep(Props.TowerPole(), "TowerPole");
        a.edgePoles = Track.All.Select((k, n) => Keep(Props.EdgePole(k.paint), "EdgePole" + n)).ToArray();
        var glow = new MeshKit(); a.lamp = Keep(Props.Lamp(glow), "Lamp"); a.lampGlow = Keep(glow, "LampGlow");
        var fl = new MeshKit(); var rnd = new System.Random(4); for (int i = 0; i < 5000; i++) { var p = new Vector3((float)rnd.NextDouble(), (float)rnd.NextDouble(), (float)rnd.NextDouble()); int f = fl.v.Count; foreach (var q in new[] { new Vector2(-1, -1), new Vector2(-1, 1), new Vector2(1, 1), new Vector2(1, -1) }) { fl.v.Add(p); fl.n.Add(Vector3.up); fl.c.Add(Color.white); fl.uv.Add(q); } fl.t.AddRange(new[] { f, f + 1, f + 2, f, f + 2, f + 3 }); }
        var fm = fl.Build("Flakes"); fm.bounds = new Bounds(Vector3.zero, Vector3.one * 60); a.flakeMesh = Keep(fm, "Flakes");
    }

    // ---------- the mountain ----------

    static Color SnowPaint(float x, float z, float e) { var n = Mountain.Normal(x, z, e); return new Color(Mountain.Powder(x, z), Mountain.Smooth(0.80f, 0.62f, n.y), 0, 0); }

    const int Strips = 47; static string suffix = "";

    static void Terrain(World w, Art a, Transform root, int at)
    {
        const float first = -300, len = 50; const int strips = Strips; w.firstZ = first; w.strip = len;
        List<float> Us(float fine) { var l = new List<float> { 0 }; float u = 0; while (u < 330) { u += u < 46 ? fine : u < 80 ? fine * 2 : fine * Mathf.Lerp(3, 9, (u - 80) / 250); l.Add(Mathf.Min(u, 330)); } var r = l.Skip(1).Select(x => -x).Reverse().ToList(); r.AddRange(l); return r; }
        for (int s = 0; s < strips; s++)
            foreach (bool near in new[] { true, false })
            {
                var us = Us(near ? 1.15f : 4.6f); int rows = near ? 44 : 10; var k = new MeshKit(); float z0 = first + s * len;
                for (int i = -1; i <= rows + 1; i++) foreach (float u in us)
                {
                    float z = z0 + len * Mathf.Clamp(i, 0, rows) / rows, x = Mountain.Center(z) + u, skirt = i < 0 || i > rows ? 1.2f : 0; if (Mathf.Abs(u) >= 330) skirt += 14;
                    k.v.Add(new Vector3(x, Mountain.Height(x, z) - skirt, z)); k.n.Add(Mountain.Normal(x, z, near ? 0.6f : 2)); k.c.Add(SnowPaint(x, z, 1.5f)); k.uv.Add(new Vector2(u, z));
                }
                int c = us.Count; for (int i = 0; i < rows + 2; i++) for (int j = 0; j + 1 < c; j++) { int p = i * c + j; k.t.AddRange(new[] { p, p + c, p + 1, p + 1, p + c, p + c + 1 }); }
                var go = Art.Show((near ? "Snow " : "FarSnow ") + s, Keep(k, (near ? "Near" : "Far") + s), a.snow, root, false); (near ? w.near : w.far)[at + s] = go.GetComponent<Renderer>(); go.GetComponent<Renderer>().enabled = !near;
            }

        // The big mountains around, up to 6 km away.
        var raw = File.ReadAllBytes("Assets/Mountains/ridge.bytes"); var high = new float[1024 * 1024]; Buffer.BlockCopy(raw, 0, high, 0, raw.Length); var ring = new MeshKit(); var xs = Lines(-6000, -320, 320, 6000); var zs = Lines(-4200, -290, 2040, 7500); int nx = xs.Count;
        float Far(float x, float z)
        {
            float dx = Mathf.Max(0, Mathf.Abs(x) - 300), dz = z < -280 ? -280 - z : z > 2030 ? z - 2030 : 0, d = Mathf.Sqrt(dx * dx + dz * dz), edge = Mountain.Height(Mathf.Clamp(x, -320, 320), Mathf.Clamp(z, -300, 2050));
            float gx = Mathf.Clamp((x + 6000) / 12000 * 1024 - 0.5f, 0, 1022.9f), gz = Mathf.Clamp((z + 4500) / 12000 * 1024 - 0.5f, 0, 1022.9f); int ix = (int)gx, iz = (int)gz; float H(int q, int s) => high[s * 1024 + q];
            float peak = Mathf.Lerp(Mathf.Lerp(H(ix, iz), H(ix + 1, iz), gx - ix), Mathf.Lerp(H(ix, iz + 1), H(ix + 1, iz + 1), gx - ix), gz - iz);
            
            peak += Mountain.LevelOf(Mountain.Now, Mathf.Clamp(z, 0, 1800)) - Mountain.LevelOf(1, Mathf.Clamp(z, 0, 1800)); // steeper tracks go down further, and the valley goes with them
            float y = Mathf.Lerp(edge - 6, peak, Mountain.Smooth(0, 650, d));
            return d <= 0 ? edge - 30 : y;
        }
        float bottom = Mountain.Height(0, 1700);
        foreach (float z in zs) foreach (float x in xs)
        {
            float y = Far(x, z); const float e = 30; var n = new Vector3(Far(x - e, z) - Far(x + e, z), 2 * e, Far(x, z - e) - Far(x, z + e)).normalized; float line = bottom + 330 + 140 * Mountain.Noise(x / 420, z / 420);
            ring.v.Add(new Vector3(x, y, z)); ring.n.Add(n); ring.c.Add(new Color(1, Mountain.Smooth(0.80f, 0.58f, n.y), 0, 0.62f * Mountain.Smooth(line + 90, line - 60, y) * Mountain.Smooth(0.6f, 0.75f, n.y))); ring.uv.Add(new Vector2(40, 0));
        }
        for (int i = 0; i + 1 < zs.Count; i++) for (int j = 0; j + 1 < nx; j++) { if (zs[i] >= -230 && zs[i + 1] <= 1980 && xs[j] >= -250 && xs[j + 1] <= 250) continue; int p = i * nx + j; ring.t.AddRange(new[] { p, p + nx, p + 1, p + 1, p + nx, p + nx + 1 }); }
        Art.Show("Mountains", Keep(ring, "Mountains"), a.ridge, root, false);
    }

    /// <summary>Close lines in the middle, wide ones far away.</summary>
    static List<float> Lines(float from, float a, float b, float to)
    {
        var l = new List<float>(); for (float x = a; x < b; x += 70) l.Add(x); l.Add(b); float s = 45; for (float x = b + s; x < to; s = Mathf.Min(s * 1.06f, 95), x += s) l.Add(x); s = 45; var r = new List<float>(); for (float x = a - s; x > from; s = Mathf.Min(s * 1.06f, 95), x -= s) r.Add(x); r.Reverse(); r.AddRange(l); return r;
    }

    // ---------- huts, stations, finish ----------

    static void Buildings(Transform world, Art a)
    {
        void Place(string name, MeshKit k, MeshKit wood, MeshKit glow, Vector3 at, float turn, MeshKit snow = null)
        {
            if (snow != null) { var sg = Art.Show(name + "Snow", Keep(snow, name + "Snow"), a.snow, world, false); sg.transform.SetPositionAndRotation(at, Quaternion.Euler(0, turn, 0)); }
            var g = new GameObject(name).transform; g.SetParent(world); g.SetPositionAndRotation(at, Quaternion.Euler(0, turn, 0)); Art.Show("Paint", Keep(k, name), a.paint, g, name != "Hall"); if (wood.v.Count > 0) Art.Show("Wood", Keep(wood, name + "Wood"), a.wood, g); if (glow.v.Count > 0) Art.Show("Glow", Keep(glow, name + "Glow"), a.glow, g, false);
        }
        void Hut(string name, float u, float z, float turn, float wide, float deep, float high) { var wood = new MeshKit { paint = MeshKit.C(2.3f, 1.75f, 1.25f, 0.3f) }; var glow = new MeshKit(); var snow = new MeshKit(); var k = Props.Hut(wood, glow, snow, wide, deep, high); Place(name, k, wood, glow, Mountain.On(u, z), turn, snow); }
        Hut("TopHut", -33, -15, 40, 9, 6, 3.4f);
        void Word(string w, float x, float z, float turn, float deep, float high) { var q = Quaternion.Euler(0, turn, 0); var t = Art.Text("Words", world, Mountain.On(x, z) + q * new Vector3(0, high + 0.42f, deep / 2 + 2.43f), 0.062f, new Color(1, 0.86f, 0.62f)); t.text = w; t.transform.rotation = q * Quaternion.Euler(0, 180, 0); t.gameObject.AddComponent<OneSided>(); }
        { float tx = Landmarks.TowerX, tz = Landmarks.TowerZ, foot = Mountain.Height(tx, tz); var glow = new MeshKit(); var k = Props.JumpTower(glow, (x, z) => Mountain.Height(tx + x, tz + z) - foot, Landmarks.TowerLong); foreach (var (n, m, mat) in new[] { ("SkiJump", k, a.paint), ("SkiJumpGlow", glow, a.glow) }) Art.Show(n, Keep(m, n), mat, world, false).transform.position = new Vector3(tx, foot, tz); var t = Art.Text("Words", world, new Vector3(tx, foot, tz) + new Vector3(0, Mathf.Max(30, Mountain.Height(tx, tz + Landmarks.TowerLong) - foot + 37.2f) + 5.0f, -0.28f), 0.16f, Color.white); t.text = "SNOWVR"; t.transform.rotation = Quaternion.Euler(0, 180, 0); t.transform.position += Vector3.forward * 0.6f - Vector3.forward * 0.56f; t.gameObject.AddComponent<OneSided>(); }
        Place("Helicopter", Props.Helicopter(), new MeshKit(), new MeshKit(), Landmarks.Pad + Vector3.up * 0.25f, -35);
        { const float sz = 17; Place("StartArch", Props.Arch(11, true), new MeshKit(), new MeshKit(), Mountain.On(0, sz), 0); var t = Art.Text("Words", world, Mountain.On(0, sz) + new Vector3(0, 5.72f, -0.80f), 0.115f, new Color(0.02f, 0.08f, 0.25f)); t.text = "START"; t.gameObject.AddComponent<OneSided>(); }
        Vector3 At(float x, float z) => new(x, Mountain.Height(x, z), z);
        for (int i = 0; i < Landmarks.Cafes.Length; i++)
        {
            var c = Landmarks.Cafe(i); float turn = Landmarks.Free < 0 ? 90 : -90; var q = Quaternion.Euler(0, turn, 0); MeshKit wood = new() { paint = MeshKit.C(2.3f, 1.75f, 1.25f, 0.3f) }, glow = new(), snow = new(); var hut = Props.Hut(wood, glow, snow, 10, 6, 3.6f); string n = "Cafe" + i;
            Place(n, hut, wood, glow, c + q * new Vector3(0, 0, -5.2f), turn, snow); Place(n + "Terrace", Village.Cafe(), new MeshKit(), new MeshKit(), c + q * new Vector3(0, 0.02f, 4.6f), turn); var g = new GameObject(n + "Walls").transform; g.SetParent(world); g.SetPositionAndRotation(c, q); Art.Show("Paint", Keep(Houses.Terrace(), "CafeWalls"), a.stone, g);
            var t = Art.Text("Words", world, c + q * new Vector3(0, 4.02f, -5.2f + 3 + 2.43f), 0.055f, new Color(1, 0.86f, 0.62f)); t.text = Landmarks.Cafes[i].name; t.transform.rotation = q * Quaternion.Euler(0, 180, 0); t.gameObject.AddComponent<OneSided>();
        }
        // The lodge stands in the village and looks up at the lifts.
        { MeshKit wood = new(), glow = new(), snow = new(); var k = Props.Hall(wood, glow, snow, 22, -4.8f, 1.6f); wood.Box(new Vector3(0, 3.62f, 1.535f), new Vector3(2.9f, 0.52f, 0.05f), null, 1); var at = At(Mountain.VillageX + 2.75f, Mountain.VillageZ); /* no post right in front of you */ var q = Quaternion.Euler(0, 180, 0); Place("Hall", k, wood, glow, at, 180, snow); var fire = new GameObject("Hearth").AddComponent<Hearth>(); fire.transform.SetParent(world); fire.transform.SetPositionAndRotation(at + q * new Vector3(-2.5f, 0.16f, -4.17f), q); var nm = Art.Text("LodgeName", world, at + q * new Vector3(0, 3.62f, 1.585f), 0.06f, new Color(0.95f, 0.80f, 0.5f)); nm.text = "SNOW LODGE"; nm.gameObject.AddComponent<OneSided>(); nm.transform.rotation = Quaternion.identity; }
        OldTracks(world, a); SafetyNets(world, a);
        var track = Mountain.Piste; var none = new MeshKit();
        { var glow = new MeshKit(); var k = Props.Groomer(glow); float u = Mountain.HalfWidth(9) + 4.5f; Place("Groomer", k, none, glow, Mountain.On(u, 9), -128); }
        for (float z = 95, side = 1; z < Mountain.Finish - 60; z += 205, side = -side) Place("SnowGun", Props.SnowGun(), none, none, Mountain.On(side * (Mountain.HalfWidth(z) + 3.4f), z), Mountain.Direction(z) + (side > 0 ? -62 : 62));
        void Sign(string words, Color c, float u, float z, float turn, float w, float h, float size) { var wood = new MeshKit { paint = MeshKit.C(0.7f, 0.58f, 0.45f, 0.2f) }; var k = Props.Board(c, w, h, 2.05f, wood); var q = Quaternion.Euler(0, Mountain.Direction(z) + turn, 0); Place("Sign" + words.Split('\n')[0].Replace(" ", ""), k, wood, none, Mountain.On(u, z), Mountain.Direction(z) + turn); var t = Art.Text("Words", world, Mountain.On(u, z) + q * new Vector3(0, 2.05f, -0.045f), size, Color.white); t.text = words; t.gameObject.AddComponent<OneSided>(); t.transform.rotation = q; }
        Sign(track.name, track.paint, -(Mountain.HalfWidth(17) + 0.6f), 17, -24, 2.5f, 0.85f, 0.075f);
        foreach (int s in new[] { -1, 1 }) Sign("SLOW", new Color(0.88f, 0.26f, 0.01f), s * (Mountain.HalfWidth(Mountain.Finish - 105) + 0.9f), Mountain.Finish - 105, s * 14, 2.2f, 0.85f, 0.085f);
        Hut("Village1", -72, 1803, 168, 9, 6, 3.4f); Hut("Village2", -36, 1805, 176, 11, 7, 4.6f); Hut("Village3", 2, 1804, 182, 9, 6, 3.4f); Hut("Village4", 38, 1805, 186, 11, 7, 4.4f); Hut("Village5", 74, 1803, 190, 9, 6, 3.6f); Hut("Village6", -112, 1805, 172, 11, 7, 4.4f); Hut("Village7", 150, 1804, 188, 10, 7, 4.2f);
        Word("RENTAL", -72, 1803, 168, 6, 3.4f); Word("SKI SCHOOL", -36, 1805, 176, 7, 4.6f); Word("BAKERY", 2, 1804, 182, 6, 3.4f); Word("HOTEL", 38, 1805, 186, 7, 4.4f); Word("CAFE", 74, 1803, 190, 6, 3.6f); Word("SKI PATROL", -112, 1805, 172, 7, 4.4f); Word("TICKETS", 150, 1804, 188, 7, 4.2f);
        for (int i = 0; i < Village.All.Length; i++) { var (x, z, turn, make) = Village.All[i]; var k = new MeshKit(); make(k); Place("Things" + i, k, none, none, At(x, z), turn); }
        { var p = At(Village.Map.x, Village.Map.y); var q = Quaternion.Euler(0, Village.MapTurn, 0); var t = Art.Text("Words", world, p + q * new Vector3(0, 3.28f, -0.09f), 0.052f, Color.white); t.text = "SnowVR resort"; t.transform.rotation = q; { var pic = new MeshKit { paint = MeshKit.C(1, 1, 1, 0.15f) }; const float hw = 1.43f, lo = 1.16f, hi = 3.0f; pic.Quad(new(-hw, lo, -0.042f), new(-hw, hi, -0.042f), new(hw, hi, -0.042f), new(hw, lo, -0.042f), true); var m = Mat("MapPicture", "Paint", x => { x.SetTexture("_BaseMap", Load<Texture2D>("Assets/Art/map.png")); x.SetFloat("_Smooth", 0.3f); }); Art.Show("MapPicture", Keep(pic, "MapPicture"), m, world, false).transform.SetPositionAndRotation(p, q); } t.gameObject.AddComponent<OneSided>(); var u = Art.Text("Words", world, p + q * new Vector3(0, 1.03f, -0.09f), 0.021f, new Color(0.16f, 0.20f, 0.28f)); u.text = "24 lifts   24 runs   green, blue, red, black"; u.transform.rotation = q; u.gameObject.AddComponent<OneSided>(); }
        float fz = Mountain.Finish; Place("FinishArch", Props.Arch(13), new MeshKit(), new MeshKit(), Mountain.On(0, fz), Mountain.Direction(fz));
        var sign = Art.Text("FinishWord", world, Mountain.On(0, fz) + Quaternion.Euler(0, Mountain.Direction(fz), 0) * new Vector3(0, 5.72f, -0.80f), 0.115f, new Color(0.05f, 0.06f, 0.10f)); sign.text = "VILLAGE"; sign.gameObject.AddComponent<OneSided>(); sign.transform.rotation = Quaternion.Euler(0, Mountain.Direction(fz), 0);
    }

    /// <summary>Orange nets on poles, following the snow.</summary>
    static void SafetyNets(Transform world, Art a)
    {
        int n = 0;
        foreach (var part in Nets.All)
            for (float z0 = part.from; z0 < part.to - 1; z0 += 60)
            {
                float z1 = Mathf.Min(z0 + 60, part.to), along = 0; MeshKit net = new(), poles = new() { paint = MeshKit.C(0.80f, 0.10f, 0.01f, 0.4f) }; Vector3 At(float z, float sag) { float u = part.side * Nets.Edge(z), x = Mountain.Center(z) + u + part.side * sag; return new Vector3(x, Mountain.Height(x, z), z); }
                Vector3 last = default; int k = 0;
                for (float z = z0; z <= z1 + 0.01f; z += 1.25f, k++)
                {
                    var p = At(z, k % 2 == 1 ? 0.10f : 0); float drop = k % 2 == 1 ? 0.05f : 0; if (k > 0) along += (p - last).magnitude; int f = net.v.Count; var side = new Vector3(part.side, 0, 0);
                    net.v.Add(p + Vector3.up * -0.02f); net.v.Add(p + Vector3.up * (Nets.High - drop)); net.n.Add(side); net.n.Add(side); net.c.Add(Color.white); net.c.Add(Color.white); net.uv.Add(new Vector2(along, 0)); net.uv.Add(new Vector2(along, Nets.High)); if (k > 0) net.t.AddRange(new[] { f - 2, f - 1, f, f, f - 1, f + 1 });
                    if (k % 2 == 0) poles.Cyl(p - Vector3.up * 0.4f, p + Vector3.up * (Nets.High + 0.08f), 0.019f, -1, 7); last = p;
                }
                Art.Show("Net", Keep(net, "Net" + n), a.net, world, false); Art.Show("NetPoles", Keep(poles, "NetPoles" + n), a.paint, world, false); n++;
            }
    }

    /// <summary>The lines other people have left on the run this morning.</summary>
    static void OldTracks(Transform world, Art a)
    {
        var kits = new Dictionary<int, MeshKit>(); var r = new System.Random(21); float R(float x, float y) => x + (float)r.NextDouble() * (y - x);
        for (int n = 0; n < 17; n++)
        {
            float wave = R(9, 22), phase = R(0, 6), wide = R(0.15f, 0.6f), drift = R(-0.45f, 0.45f), slow = R(60, 150), z0 = R(2, 30), z1 = Mountain.Finish + R(0, 25); bool board = r.Next(3) == 0;
            for (int k = 0; k < (board ? 1 : 2); k++)
            {
                Vector3 last = default; bool has = false;
                for (float z = z0; z < z1; z += 2.4f)
                {
                    float U(float q) => Mountain.HalfWidth(q) * Mathf.Clamp(drift + 0.35f * Mathf.Sin(q / slow + phase) + wide * 0.6f * Mathf.Sin(q / wave + phase), -0.93f, 0.93f); float slope = (U(z + 0.5f) - U(z - 0.5f)); var side = new Vector3(1, 0, -slope).normalized; float lean = Mathf.Abs(U(z + 2) + U(z - 2) - 2 * U(z)) / 4;
                    var c = new Vector3(Mountain.Center(z) + U(z), 0, z) + side * (k == 0 ? -0.13f : 0.13f) * (board ? 0 : 1); float w = board ? 0.09f : 0.04f; int key = Mathf.FloorToInt(z / 110); if (!kits.TryGetValue(key, out var kit)) kits[key] = kit = new MeshKit();
                    if (has) { int f = kit.v.Count; var cc = new Color(1, 1, 1, 0.15f + Mathf.Min(0.45f, lean * 5)); foreach (var (p, v) in new[] { (last, 0f), (c, 1f) }) foreach (int s in new[] { -1, 1 }) { var q = p + side * (s * w); q.y = Mountain.Height(q.x, q.z) + 0.018f; kit.v.Add(q); kit.n.Add(Vector3.up); kit.c.Add(cc); kit.uv.Add(new Vector2(s * 0.5f + 0.5f, v)); } kit.t.AddRange(new[] { f, f + 2, f + 1, f + 1, f + 2, f + 3 }); }
                    last = c; has = true;
                }
            }
        }
        foreach (var kv in kits) Art.Show("OldTracks", Keep(kv.Value, "Tracks" + kv.Key), a.veilTrack, world, false);
    }

    // ---------- people ----------

    static void PeopleModels(Art a)
    {
        a.riders = People.Select((p, n) =>
        {
            var dir = $"{RB}/{p}"; string id = Path.GetFileName(Directory.GetFiles(dir, "*_head_color.png")[0]).Split('_')[0]; Texture2D T(string s) => Load<Texture2D>($"{dir}/{id}_{s}.png");
            var suit = Mat("Suit" + n, "Paint", m => { m.SetTexture("_BumpMap", T("body_normal")); m.SetTexture("_Cloth", Tex("fabric_leather_01", "diff")); m.SetTexture("_Logo", a.logo); m.SetFloat("_Suit", 1); m.EnableKeyword("_SUIT"); m.SetFloat("_Smooth", 0.25f); }); var skin = Mat("Skin" + n, "Paint", m => { m.SetTexture("_BaseMap", T("head_color")); m.SetTexture("_BumpMap", T("head_normal")); m.SetTexture("_Cloth", Tex("denim_fabric", "diff")); m.SetFloat("_Suit", 1); m.EnableKeyword("_SUIT"); m.SetFloat("_Smooth", 0.3f); });
            var go = (GameObject)Object.Instantiate(Load<GameObject>($"{dir}/{p}.fbx")); go.name = p; var anim = go.GetComponent<Animator>(); if (anim == null || !anim.isHuman) throw new Exception(p + " is not a human"); Transform B(HumanBodyBones b) => anim.GetBoneTransform(b);
            var smr = go.GetComponentsInChildren<SkinnedMeshRenderer>().OrderByDescending(s => s.sharedMesh.vertexCount).First(); foreach (var s in go.GetComponentsInChildren<Renderer>()) if (s != smr) Object.DestroyImmediate(s.gameObject);
            var mesh = Object.Instantiate(smr.sharedMesh); var names = smr.sharedMaterials.Select(m => m != null ? m.name.ToLower() : "").ToArray(); Debug.Log($"[Scene] {p}: {mesh.vertexCount} points, parts {string.Join(", ", names)}");
            var kind = new Dictionary<Transform, Color>(); Color jacket = new(1, 0, 0, 0), pants = new(0, 1, 0, 0), black = new(0, 0, 1, 0), accent = new(1, 0, 0, 1);
            void Mark(HumanBodyBones b, Color c) { var t = B(b); if (t != null) foreach (var x in t.GetComponentsInChildren<Transform>()) kind[x] = c; }
            Mark(HumanBodyBones.Hips, pants); Mark(HumanBodyBones.Spine, jacket); Mark(HumanBodyBones.LeftUpperLeg, pants); Mark(HumanBodyBones.RightUpperLeg, pants); Mark(HumanBodyBones.LeftShoulder, jacket); Mark(HumanBodyBones.LeftHand, black); Mark(HumanBodyBones.RightHand, black); Mark(HumanBodyBones.LeftFoot, black); Mark(HumanBodyBones.RightFoot, black); kind[B(HumanBodyBones.Hips)] = pants;
            var v = mesh.vertices; var nn = mesh.normals; var bw = mesh.boneWeights; var col = new Color[v.Length]; var bones = smr.bones; var world = smr.localToWorldMatrix; var bake = new Mesh(); smr.BakeMesh(bake); var bv = bake.vertices; Vector3 W(int i) => smr.transform.TransformPoint(bv[i]);
            float chest = B(HumanBodyBones.Chest) != null ? B(HumanBodyBones.Chest).position.y : 1.3f, hip = B(HumanBodyBones.Hips).position.y; var bodyVerts = new HashSet<int>(); for (int s = 0; s < mesh.subMeshCount; s++) if (names[Mathf.Min(s, names.Length - 1)].Contains("body")) foreach (int i in mesh.GetTriangles(s)) bodyVerts.Add(i);
            float scale = 1 / Mathf.Max(0.0001f, smr.transform.lossyScale.x); var rest = new Vector4[v.Length]; float hem = hip - 0.15f, mx = B(HumanBodyBones.Hips).position.x, mz = B(HumanBodyBones.Hips).position.z;
            Vector3 sl = B(HumanBodyBones.LeftUpperArm).position, wl = B(HumanBodyBones.LeftHand).position, sr = B(HumanBodyBones.RightUpperArm).position, wr = B(HumanBodyBones.RightHand).position; float arm = Vector3.Distance(sl, wl); var arms = new HashSet<Transform>(); foreach (var b in new[] { HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm }) foreach (var x in B(b).GetComponentsInChildren<Transform>()) arms.Add(x);
            Debug.Log($"[Scene] {p}: shoulder {sl}, wrist {wl}, arm {arm:0.00}"); float topY = 0; for (int i = 0; i < v.Length; i++) topY = Mathf.Max(topY, W(i).y); float scarf = topY - 0.168f;
            for (int i = 0; i < v.Length; i++)
            {
                var at = W(i); var bone = bones[bw[i].boneIndex0]; bool isArm = arms.Contains(bone), left = Vector3.Distance(at, wl) < Vector3.Distance(at, wr); float along = isArm ? Vector3.Dot(at - (left ? sl : sr), (left ? wl - sl : wr - sr).normalized) : -0.1f; rest[i] = new Vector4(at.x - mx, at.y, at.z - mz, along);
                if (!bodyVerts.Contains(i)) { col[i] = new Color(1, 0, 0, 0); if (at.y < scarf + 0.01f) v[i] += nn[i] * 0.007f * scale; continue; }
                var c = kind.TryGetValue(bone, out var q) ? q : jacket; bool hand = c == black && isArm, foot = c == black && !isArm; col[i] = new Color(0, foot ? 1 : 0, hand ? 1 : 0, 0);
                float fat = hand ? 0.007f : foot ? 0.004f : isArm ? 0.022f : at.y > hem ? 0.024f + 0.014f * Mountain.Smooth(hem + 0.22f, hem, at.y) : at.y < 0.42f ? 0.012f + 0.034f * Mountain.Smooth(0.42f, 0.24f, at.y) : 0.012f; v[i] += nn[i] * fat * scale; // thick winter clothes, wide over the boots
            }
            mesh.SetUVs(1, rest); suit.SetVector("_Fit", new Vector4(hem, chest + 0.15f, arm, scarf)); skin.SetVector("_Fit", new Vector4(hem, chest + 0.15f, arm, scarf)); 
            mesh.vertices = v; mesh.colors = col; var heads = new List<int>(); int keep = 0; var subs = new List<(int[] t, Material m)>();
            for (int s = 0; s < mesh.subMeshCount; s++) { var nm = names[Mathf.Min(s, names.Length - 1)]; if (nm.Contains("opacity")) continue; bool hd = nm.Contains("head"); var t = mesh.GetTriangles(s); if (hd) heads.AddRange(t.Distinct()); subs.Add((t, hd ? skin : suit)); keep++; }
            mesh.subMeshCount = keep; for (int s = 0; s < keep; s++) mesh.SetTriangles(subs[s].t, s); mesh.RecalculateTangents(); mesh.bounds = new Bounds(mesh.bounds.center, mesh.bounds.size * 1.6f); smr.sharedMesh = Keep(mesh, "Person" + n); smr.sharedMaterials = subs.Select(s => s.m).ToArray();
            // Helmet and goggles that fit this head.
            var pts = heads.Select(W).ToList(); float top = pts.Max(q => q.y); var skull = pts.Where(q => q.y > top - 0.13f).ToList(); float x0 = skull.Min(q => q.x), x1 = skull.Max(q => q.x), z0 = skull.Min(q => q.z), z1 = skull.Max(q => q.z); var mid = new Vector3((x0 + x1) / 2, top - 0.115f, (z0 + z1) / 2);
            Debug.Log($"[Scene] {p} head: top {top:0.00}, wide {x1 - x0:0.000}, deep {z1 - z0:0.000}, tall chest {chest:0.00} hip {hip:0.00}");
            var hb = B(HumanBodyBones.Head); void Wear(string nm, MeshKit k, Vector3 at) { var o = Art.Show(nm, Keep(k, nm + n), a.wear, null).transform; o.position = at; o.SetParent(hb, true); }
            var half = new Vector3((x1 - x0) / 2 + 0.020f, 0.137f, (z1 - z0) / 2 + 0.020f); Wear("Helmet", Props.Helmet(new Color(1, 1, 1), half), mid); Wear("Goggles", Props.Goggles(Color.white, new Vector3((x1 - x0) / 2 + 0.004f, 0, (z1 - z0) / 2 + 0.004f)), mid + new Vector3(0, 0.002f, 0));
            { var neck = B(HumanBodyBones.Neck); var c = new MeshKit { paint = MeshKit.C(1, 1, 1, 0.3f) }; var rs = new (Vector3, Vector3, Vector3)[13]; for (int i = 0; i < 13; i++) { float a = i / 12f * Mathf.PI * 2 * 0.80f - 0.2f, y = -0.055f + 0.095f * i / 12f, r = 0.078f + 0.020f * Mathf.Abs(Mathf.Sin(i / 12f * Mathf.PI * 2)) + 0.03f * Mathf.Pow(1 - i / 12f, 2); rs[i] = (new Vector3(0, y, y * 0.25f + 0.012f), Vector3.right * r, Vector3.back * (r * 1.12f)); } c.Loft(rs, 20, false); var o = Art.Show("Collar", Keep(c, "Collar" + n), a.wear, null).transform; o.position = new Vector3(mid.x, neck.position.y + 0.01f, neck.position.z + 0.012f); o.SetParent(neck, true); }
            foreach (var f in new[] { HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot }) B(f).localScale = Vector3.one * 0.55f; // the big boots go over them
            var pre = PrefabUtility.SaveAsPrefabAsset(go, $"{Out}/People/{p}.prefab"); Object.DestroyImmediate(go); return pre;
        }).ToArray();
    }

    // ---------- the APK ----------

    public static void BuildApk()
    {
        Directory.CreateDirectory("Builds"); PlayerSettings.Android.useCustomKeystore = false;
        var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { ScenePath }, locationPathName = "Builds/SnowVR.apk", target = BuildTarget.Android, options = BuildOptions.None });
        Debug.Log($"[Build] {r.summary.result}, {r.summary.totalSize / (1024 * 1024)} MB, errors {r.summary.totalErrors}"); EditorApplication.Exit(r.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 1);
    }
}
