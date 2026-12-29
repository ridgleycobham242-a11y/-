#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using StrikeZero.Combat;
using StrikeZero.Presentation;
using StrikeZero.Loadout;
using StrikeZero.AI;
using StrikeZero.Data;
using StrikeZero.Core;

namespace StrikeZero.Editor
{
    /// <summary>
    /// One-click & batchmode builder:
    /// 1) Creates URP HighFidelity asset (4x MSAA requested, HDR) + ACES/Bloom Global Volume
    /// 2) Creates assets for Strike, four packs, two preview enemies and a narrative channel.
    /// 3) Builds StrikeZero_Main.unity with NASA Earth + Rayleigh Atmosphere + ESO Skybox + Catapult Deck + real .glb models
    /// 4) Requires a real graphics device for URP captures, builds a Player, and leaves inspection to QA.
    /// </summary>
    public static class StrikeZeroAutoBuilder
    {
        private static readonly string ProjectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        private static readonly string ShotDir = Out("Builds/VerifyShots");
        private const string MainScene = "Assets/_Project/Scenes/StrikeZero_Main.unity";
        private static string Out(string relative) => Path.Combine(ProjectRoot, relative);
        private static System.InvalidOperationException Failure(string what) =>
            new System.InvalidOperationException("[STRIKE-ZERO] " + what);

        [MenuItem("STRIKE-ZERO/Setup URP & Build Demo Scene")]
        public static void BuildDemoScene()
        {
            foreach (var folder in new[] { "Scenes", "Art/Materials", "Data/Suits", "Data/Packs", "Data/Enemies", "Data/Biomes", "Data/Narrative" })
                Directory.CreateDirectory(Out("Assets/_Project/" + folder));
            AssetDatabase.Refresh();

            // 1. URP HighFidelity asset (4x MSAA + HDR)
            const string urpPath = "Assets/_Project/URP_HighFidelity.asset";
            var rendererData = CreateOrLoad<UniversalRendererData>("Assets/_Project/URP_Renderer.asset");
            var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(urpPath);
            if (urp == null)
            {
                urp = UniversalRenderPipelineAsset.Create(rendererData);
                AssetDatabase.CreateAsset(urp, urpPath);
            }
            // Repair a pre-P1 pipeline asset without losing its GUID.
            var serialized = new SerializedObject(urp);
            var list = serialized.FindProperty("m_RendererDataList");
            if (list == null) throw Failure("Unknown URP renderer list; expected URP 17");
            if (list.arraySize == 0) list.arraySize = 1;
            if (list.GetArrayElementAtIndex(0).objectReferenceValue == null)
                list.GetArrayElementAtIndex(0).objectReferenceValue = rendererData;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            urp.supportsHDR = true;
            urp.msaaSampleCount = 4;
            urp.supportsCameraDepthTexture = true;
            urp.supportsCameraOpaqueTexture = true;
            EditorUtility.SetDirty(urp);
            GraphicsSettings.defaultRenderPipeline = urp;
            QualitySettings.renderPipeline = urp;

            // 2. ScriptableObject Data Assets
            var channel = CreateOrLoad<NarrativeEventChannelSO>("Assets/_Project/Data/Narrative/NarrativeEventChannel.asset");
            var packAile = CreatePack("AILE", "AQM/E-X01", "空战强袭", 1.0f, 100f, 0, 1.0f, 29f, "Assets/_Project/Art/Models/strike.glb");
            var packSword = CreatePack("SWORD", "AQM/E-X02", "剑装强袭", 0.95f, 100f, 0, 0.65f, 24f, "Assets/_Project/Art/Models/sword_strike.glb");
            var packLauncher = CreatePack("LAUNCHER", "AQM/E-X03", "炮装强袭", 1.18f, 100f, 0, 1.45f, 36f, "Assets/_Project/Art/Models/launcher_strike.glb");
            CreatePack("PERFECT", "AQM/E-YM1", "完美强袭", 1.22f, 100f, 4, 1.25f, 35f, "Assets/_Project/Art/Models/strike.glb");
            var strikeSo = CreateOrLoad<MobileSuitDataSO>("Assets/_Project/Data/Suits/GAT_X105_Strike.asset");
            strikeSo.defaultPack = packAile;
            strikeSo.modelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Models/strike.glb");
            EditorUtility.SetDirty(strikeSo);

            // 3. Create fresh scene
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 4. Camera + ACES/Bloom Global Volume
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.transform.position = new Vector3(1.75f, 1.5f, 3.8f);
            cam.transform.LookAt(new Vector3(-0.35f, 0.92f, 0f));
            cam.fieldOfView = 38f;
            cam.allowHDR = true;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.backgroundColor = new Color(0.03f, 0.06f, 0.14f);
            camGo.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;

            var volGo = new GameObject("Global PostProcess Volume");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            const string profPath = "Assets/_Project/PostProcess_Space.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profPath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                var tone = profile.Add<Tonemapping>();
                tone.mode.overrideState = true;
                tone.mode.value = TonemappingMode.ACES;
                var bloom = profile.Add<Bloom>();
                bloom.threshold.overrideState = true;
                bloom.threshold.value = 1.15f;
                bloom.intensity.overrideState = true;
                bloom.intensity.value = 0.28f;
                bloom.scatter.overrideState = true;
                bloom.scatter.value = 0.62f;
                AssetDatabase.CreateAsset(profile, profPath);
                foreach (var component in profile.components) AssetDatabase.AddObjectToAsset(component, profile);
                EditorUtility.SetDirty(profile);
            }
            vol.sharedProfile = profile;

            // 5. Three-point orbital lighting
            var sunGo = new GameObject("Sun Key Light");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.97f, 0.92f);
            sun.intensity = 1.2f;
            sunGo.transform.rotation = Quaternion.Euler(40f, 32f, 0f);

            var rimGo = new GameObject("Earthshine Rim Light");
            var rim = rimGo.AddComponent<Light>();
            rim.type = LightType.Directional;
            rim.color = new Color(0.22f, 0.74f, 0.97f);
            rim.intensity = 0.4f;
            rimGo.transform.rotation = Quaternion.Euler(-25f, -140f, 0f);

            // 6. ESO Milky Way Skybox + NASA Blue Marble Earth + Rayleigh Atmosphere Shell
            var skyShader = Shader.Find("Skybox/Panoramic");
            var spaceTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Textures/space_bg.jpg");
            if (skyShader == null || spaceTex == null) throw Failure("Missing sky shader or space_bg.jpg");
            var skyMat = CreateOrLoadMaterial("Assets/_Project/Art/Materials/Mat_SpaceSkybox.mat", skyShader);
            skyMat.SetTexture("_MainTex", spaceTex);
            EditorUtility.SetDirty(skyMat);
            RenderSettings.skybox = skyMat;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.12f, 0.16f, 0.24f);
            RenderSettings.ambientEquatorColor = new Color(0.08f, 0.11f, 0.17f);
            RenderSettings.ambientGroundColor = new Color(0.09f, 0.14f, 0.19f);

            var earth = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            earth.name = "Earth_BlueMarble";
            earth.transform.position = new Vector3(-24f, -26f, -52f);
            earth.transform.localScale = Vector3.one * 54f;
            var earthTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Textures/earth_albedo.jpg");
            if (earthTex == null || Shader.Find("Universal Render Pipeline/Lit") == null) throw Failure("Missing Earth texture or URP Lit");
            var litShader = Shader.Find("Universal Render Pipeline/Lit");
            if (litShader == null || ShaderUtil.ShaderHasError(litShader)) throw Failure("URP Lit shader absent or invalid");
            var em = CreateOrLoadMaterial("Assets/_Project/Art/Materials/Mat_Earth.mat", litShader);
            em.SetTexture("_BaseMap", earthTex);
            em.SetFloat("_Smoothness", 0.18f);
            EditorUtility.SetDirty(em);
            earth.GetComponent<Renderer>().sharedMaterial = em;

            var atmoShader = Shader.Find("StrikeZero/AtmosphereRim");
            if (atmoShader == null) throw Failure("Missing atmosphere shader");
            var atmo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            atmo.name = "Earth_RayleighAtmosphere";
            atmo.transform.SetParent(earth.transform, false);
            atmo.transform.localScale = Vector3.one * 1.045f;
            atmo.GetComponent<Renderer>().sharedMaterial = CreateOrLoadMaterial("Assets/_Project/Art/Materials/Mat_Atmosphere.mat", atmoShader);

            // 7. Illuminated Archangel Catapult Deck
            var deckRoot = new GameObject("Archangel_CatapultDeck");
            var deckPlate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            deckPlate.transform.SetParent(deckRoot.transform, false);
            deckPlate.transform.position = new Vector3(0f, -0.15f, 0f);
            deckPlate.transform.localScale = new Vector3(4.6f, 0.3f, 14f);
            var deckMat = CreateOrLoadMaterial("Assets/_Project/Art/Materials/Mat_Deck.mat", litShader);
            deckMat.SetColor("_BaseColor", new Color(0.14f, 0.20f, 0.29f));
            deckMat.SetFloat("_Metallic", 0.45f);
            deckMat.SetFloat("_Smoothness", 0.42f);
            deckPlate.GetComponent<Renderer>().sharedMaterial = deckMat;

            var cyanGlow = CreateEmissiveMat("Assets/_Project/Art/Materials/Mat_DeckCyan.mat", new Color(0.22f, 0.74f, 0.97f) * 0.85f);
            var amberGlow = CreateEmissiveMat("Assets/_Project/Art/Materials/Mat_DeckAmber.mat", new Color(0.98f, 0.75f, 0.14f) * 0.70f);
            for (int s = -1; s <= 1; s += 2)
            {
                var strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
                strip.transform.SetParent(deckRoot.transform, false);
                strip.transform.position = new Vector3(s * 1.75f, 0.01f, 0f);
                strip.transform.localScale = new Vector3(0.08f, 0.02f, 13.5f);
                strip.GetComponent<Renderer>().sharedMaterial = cyanGlow;
            }
            for (int z = -5; z <= 5; z += 2)
            {
                var bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
                bar.transform.SetParent(deckRoot.transform, false);
                bar.transform.position = new Vector3(0f, 0.01f, z);
                bar.transform.localScale = new Vector3(1.8f, 0.02f, 0.18f);
                bar.GetComponent<Renderer>().sharedMaterial = amberGlow;
            }

            // 8. Hero Strike Root (+ optional MechaURPToon lossless map upgrade!)
            var strikeGo = new GameObject("GAT_X105_Strike");
            var glbStrike = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Models/strike.glb");
            if (glbStrike == null) throw Failure("glTFast did not import strike.glb as a prefab");
            if (glbStrike != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(glbStrike, strikeGo.transform);
                if (inst == null) inst = Object.Instantiate(glbStrike, strikeGo.transform);
                PatchToMechaToon(inst, "Strike");
            }
            strikeGo.AddComponent<MechaProceduralPose>();
            var suit = strikeGo.AddComponent<MobileSuitController>();
            suit.suitData = strikeSo;
            suit.narrativeChannel = channel;
            var loadout = strikeGo.AddComponent<LoadoutController>();
            loadout.primaryPack = packAile;
            loadout.secondaryPack = packSword;
            loadout.narrativeChannel = channel;

            // 9. Background Duel & Aegis Showcase References (toggled or visible in arena shot)
            var duelGo = SpawnShowcaseEnemy("Boss_Duel_Preview", "Assets/_Project/Art/Models/duel.glb", new Vector3(-2.6f, 0.45f, -4.2f), Quaternion.Euler(0, 22, 0));
            var aegisGo = SpawnShowcaseEnemy("Boss_Aegis_Preview", "Assets/_Project/Art/Models/aegis.glb", new Vector3(2.8f, 0.7f, -4.6f), Quaternion.Euler(0, -24, 0));
            duelGo.SetActive(false);
            aegisGo.SetActive(false);

            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene, MainScene)) throw Failure("Scene save failed");
            Debug.Log("[STRIKE-ZERO] Unity 6 URP HighFidelity + StrikeZero_Main.unity built cleanly!");
        }

        public static void BatchBuildAndCapture()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                throw Failure("No graphics device; run with Xvfb/Mesa or a GPU and without -nographics");
            BuildDemoScene();
            Directory.CreateDirectory(ShotDir);
            var cam = Camera.main;
            if (cam == null) throw Failure("MainCamera missing");
            var roots = cam.gameObject.scene.GetRootGameObjects(); // includes inactive roots
            var hero = roots.Single(go => go.name == "GAT_X105_Strike");
            var duel = roots.Single(go => go.name == "Boss_Duel_Preview");
            var aegis = roots.Single(go => go.name == "Boss_Aegis_Preview");
            var position = cam.transform.position;
            var rotation = cam.transform.rotation;
            try
            {
                if (duel.activeSelf || aegis.activeSelf) throw Failure("Preview enemies active during hero shot");
                CaptureCamera(cam, Path.Combine(ShotDir, "unity_01_hero_strike.png"), 1280, 720, hero);
                duel.SetActive(true);
                aegis.SetActive(true);
                cam.transform.position = new Vector3(0.4f, 2.3f, 5.8f);
                cam.transform.LookAt(new Vector3(0f, 1.0f, -2.5f));
                CaptureCamera(cam, Path.Combine(ShotDir, "unity_02_boss_lineup.png"), 1280, 720, hero, duel, aegis);
            }
            finally
            {
                duel.SetActive(false);
                aegis.SetActive(false);
                cam.transform.SetPositionAndRotation(position, rotation);
            }
            var target = EditorUserBuildSettings.activeBuildTarget;
            if (target != BuildTarget.WebGL && target != BuildTarget.StandaloneWindows64)
                throw Failure("Unexpected target: " + target);
            var folder = Out("Builds/Player/" + target);
            Directory.CreateDirectory(folder);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = new[] { MainScene }, target = target,
                locationPathName = target == BuildTarget.WebGL ? folder : Path.Combine(folder, "StrikeZero.exe"),
                options = BuildOptions.StrictMode
            });
            if (report == null || report.summary.result != BuildResult.Succeeded || report.summary.totalErrors != 0)
                throw Failure("Player build failed: " + target);
            Debug.Log("[STRIKE-ZERO] Built demonstration scene for " + target + "; inspect images in " + ShotDir);
        }

        private static GameObject SpawnShowcaseEnemy(string name, string assetPath, Vector3 pos, Quaternion rot)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefab == null) throw Failure("Cannot import " + assetPath);
            var go = Object.Instantiate(prefab);
            go.name = name;
            go.transform.position = pos;
            go.transform.rotation = rot;
            PatchToMechaToon(go, name);
            return go;
        }

        private static void PatchToMechaToon(GameObject root, string key)
        {
            var toonShader = Shader.Find("StrikeZero/MechaURPToon");
            if (toonShader == null || ShaderUtil.ShaderHasError(toonShader)) throw Failure("MechaURPToon absent or invalid");
            var cache = new System.Collections.Generic.Dictionary<Material, Material>();
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var oldMat = mats[i];
                    if (oldMat == null) throw Failure("Missing material on " + r.name);
                    if (cache.TryGetValue(oldMat, out var existing)) { mats[i] = existing; continue; }
                    // glTFast's built-in PBR shader calls its properties baseColorTexture / baseColorFactor.
                    // Reading only Standard/URP names silently loses every imported map and tint.
                    var tex = oldMat.HasProperty("_BaseMap") ? oldMat.GetTexture("_BaseMap")
                            : oldMat.HasProperty("_MainTex") ? oldMat.GetTexture("_MainTex")
                            : oldMat.HasProperty("baseColorTexture") ? oldMat.GetTexture("baseColorTexture") : null;
                    var path = $"Assets/_Project/Art/Materials/{key}_{cache.Count:D3}.mat";
                    var nm = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (nm == null) { nm = new Material(toonShader); AssetDatabase.CreateAsset(nm, path); }
                    nm.shader = toonShader;
                    if (tex != null) nm.SetTexture("_BaseMap", tex);
                    if (oldMat.HasProperty("_BaseColor")) nm.SetColor("_BaseColor", oldMat.GetColor("_BaseColor"));
                    else if (oldMat.HasProperty("baseColorFactor")) nm.SetColor("_BaseColor", oldMat.GetColor("baseColorFactor"));
                    if (oldMat.HasProperty("_Smoothness")) nm.SetFloat("_Smoothness", oldMat.GetFloat("_Smoothness"));
                    else if (oldMat.HasProperty("roughnessFactor")) nm.SetFloat("_Smoothness", 1f - Mathf.Clamp01(oldMat.GetFloat("roughnessFactor")));
                    if (oldMat.HasProperty("_Metallic")) nm.SetFloat("_Metallic", oldMat.GetFloat("_Metallic"));
                    else if (oldMat.HasProperty("metallicFactor")) nm.SetFloat("_Metallic", Mathf.Clamp01(oldMat.GetFloat("metallicFactor")));
                    var normal = oldMat.HasProperty("_BumpMap") ? oldMat.GetTexture("_BumpMap")
                               : oldMat.HasProperty("normalTexture") ? oldMat.GetTexture("normalTexture") : null;
                    if (normal != null) nm.SetTexture("_BumpMap", normal);
                    EditorUtility.SetDirty(nm);
                    cache.Add(oldMat, nm);
                    mats[i] = nm;
                }
                r.sharedMaterials = mats;
            }
        }

        private static void CaptureCamera(Camera cam, string outPath, int w, int h, params GameObject[] expected)
        {
            var oldTarget = cam.targetTexture;
            var oldActive = RenderTexture.active;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            try
            {
                if (!rt.Create()) throw Failure("RenderTexture unavailable");
                cam.targetTexture = rt;
                var planes = GeometryUtility.CalculateFrustumPlanes(cam);
                foreach (var go in expected)
                    if (!go.activeInHierarchy || !go.GetComponentsInChildren<Renderer>().Any(r =>
                        r.enabled && r.bounds.size.sqrMagnitude > 0 && GeometryUtility.TestPlanesAABB(planes, r.bounds)))
                        throw Failure("No active renderer in view: " + go.name);
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                tex.Apply();
                var png = tex.EncodeToPNG();
                if (png == null || png.Length < 64 || tex.width != w || tex.height != h) throw Failure("Bad capture: " + outPath);
                File.WriteAllBytes(Path.IsPathRooted(outPath) ? outPath : Out(outPath), png);
            }
            finally
            {
                cam.targetTexture = oldTarget;
                RenderTexture.active = oldActive;
                rt.Release();
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(tex);
            }
        }

        private static Material CreateEmissiveMat(string path, Color emissive)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) throw Failure("URP Lit unavailable");
            var m = CreateOrLoadMaterial(path, shader);
            m.SetColor("_BaseColor", emissive);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emissive);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material CreateOrLoadMaterial(string path, Shader shader)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            else material.shader = shader;
            return material;
        }

        private static StrikerPackDataSO CreatePack(string id, string code, string name, float mass, float maxBat, int ext, float drain, float redLock, string modelPath)
        {
            var p = CreateOrLoad<StrikerPackDataSO>($"Assets/_Project/Data/Packs/Pack_{id}.asset");
            p.packId = (StrikerPackId)System.Enum.Parse(typeof(StrikerPackId), id);
            p.modelCode = code;
            p.displayName = name;
            p.massMult = mass;
            p.maxBattery = maxBat;
            p.externalBatteryCount = ext;
            p.drainRate = drain;
            p.redLockRange = redLock;
            p.suitVariantPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (p.suitVariantPrefab == null) throw Failure("Pack import failed: " + modelPath);
            EditorUtility.SetDirty(p);
            return p;
        }

        private static T CreateOrLoad<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }
            return asset;
        }
    }
}
#endif
