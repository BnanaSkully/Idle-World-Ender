using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Build;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace WorldEnder.EditorTools
{
    /// <summary>
    /// Builds the whole first-playable scene from the assets in Assets/_Game.
    /// Menu: World Ender > Rebuild Prototype Scene. Safe to run again: it overwrites Main.unity, the troop assets and the prefabs.
    /// </summary>
    public static class PrototypeBuilder
    {
        const string G = "Assets/_Game";
        const string Art = G + "/Art";
        const string ScenePath = G + "/Scenes/Main.unity";

        // ------------------------------------------------------------------ entry points

        [MenuItem("World Ender/Rebuild Prototype Scene", priority = 0)]
        public static void BuildAll()
        {
            SetupImports();
            SetupRenderer();
            SetupPlayer();
            BuildScene();
        }

        [MenuItem("World Ender/Steps/1 Import settings")]
        public static void SetupImports()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Art }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var ti = AssetImporter.GetAtPath(path) as TextureImporter;
                if (ti == null) continue;
                bool changed = ti.textureType != TextureImporterType.Sprite || ti.spriteImportMode != SpriteImportMode.Single || ti.mipmapEnabled;
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.spritePixelsPerUnit = 100;
                ti.mipmapEnabled = false;
                ti.alphaIsTransparency = true;
                if (path.EndsWith("ui_panel.png")) { ti.spriteBorder = new Vector4(30, 30, 30, 30); changed = true; }
                if (path.EndsWith("sky_gradient.png")) { ti.wrapMode = TextureWrapMode.Clamp; }
                if (changed) ti.SaveAndReimport();
            }

            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { Art }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var mi = AssetImporter.GetAtPath(path) as ModelImporter;
                if (mi == null) continue;
                bool isProp = path.Contains("hammer_prop");
                var wantType = isProp ? ModelImporterAnimationType.None : ModelImporterAnimationType.Generic;
                bool dirty = mi.animationType != wantType;
                mi.animationType = wantType;
                mi.materialImportMode = ModelImporterMaterialImportMode.None;
                if (!isProp)
                {
                    if (dirty) { mi.SaveAndReimport(); dirty = false; }
                    var clips = mi.clipAnimations.Length > 0 ? mi.clipAnimations : mi.defaultClipAnimations;
                    foreach (var c in clips)
                    {
                        string n = (c.name + " " + c.takeName).ToLowerInvariant();
                        bool loop = n.Contains("run") || n.Contains("walk") || n.Contains("jump_loop") || n.Contains("forge") || n.Contains("idle")
                                    || path.Contains("forge") || path.Contains("walk") || path.Contains("run");
                        if (n.Contains("jump_start") || n.Contains("jump_end")) loop = false;
                        if (c.loopTime != loop) { c.loopTime = loop; dirty = true; }
                    }
                    if (dirty) mi.clipAnimations = clips;
                }
                if (dirty) mi.SaveAndReimport();
            }
            Debug.Log("World Ender: import settings done");
        }

        [MenuItem("World Ender/Steps/2 Switch to 3D (Universal) renderer")]
        public static void SetupRenderer()
        {
            const string rendererPath = "Assets/Settings/UniversalRenderer.asset";
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
            if (renderer == null)
            {
                renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                renderer.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
                AssetDatabase.CreateAsset(renderer, rendererPath);
            }
            foreach (var guid in AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset", new[] { "Assets" }))
            {
                var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(AssetDatabase.GUIDToAssetPath(guid));
                var so = new SerializedObject(urp);
                var list = so.FindProperty("m_RendererDataList");
                list.arraySize = 1;
                list.GetArrayElementAtIndex(0).objectReferenceValue = renderer;
                so.FindProperty("m_DefaultRendererIndex").intValue = 0;
                var hdr = so.FindProperty("m_SupportsHDR"); if (hdr != null) hdr.boolValue = true;
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(urp);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("World Ender: Universal renderer active");
        }

        [MenuItem("World Ender/Steps/3 Player settings")]
        public static void SetupPlayer()
        {
            PlayerSettings.companyName = "BnanaSkully";
            PlayerSettings.productName = "World Ender: Idle Wolf";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.BnanaSkully.WorldEnder");
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "com.BnanaSkully.WorldEnder");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.runInBackground = true; // keeps Play mode ticking when the Editor is not focused
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
        }

        // ------------------------------------------------------------------ data

        struct TroopDef
        {
            public string file, name, flavour, icon; public Element el; public TroopRole role;
            public int unlock; public double cost; public float growth; public double prod;
        }

        static readonly TroopDef[] Defs =
        {
            new TroopDef { file="00_Wolves", name="The Pack", flavour="Born in the Ironwood, raised on ash.", icon="icon_pack", el=Element.Bifrost, role=TroopRole.Damage, unlock=0, cost=15, growth=1.12f, prod=1 },
            new TroopDef { file="01_Trolls", name="Trolls", flavour="Slow, stupid, and they hit the sky with rocks.", icon="tab_troops", el=Element.Frost, role=TroopRole.Damage, unlock=3, cost=120, growth=1.12f, prod=6 },
            new TroopDef { file="02_FireGiants", name="Fire Giants", flavour="Muspelheim sends its sons.", icon="icon_fire_giants", el=Element.Fire, role=TroopRole.Damage, unlock=7, cost=1500, growth=1.13f, prod=45 },
            new TroopDef { file="03_FrostGiants", name="Frost Giants", flavour="Ice hurled at the burning eye.", icon="icon_frost_giants", el=Element.Frost, role=TroopRole.Damage, unlock=14, cost=20000, growth=1.13f, prod=380 },
            new TroopDef { file="04_RootDrakes", name="Nidhogg's Brood", flavour="They gnaw the roots and hoard the Light while you sleep. x2 idle Light.", icon="icon_brood", el=Element.None, role=TroopRole.Economy, unlock=21, cost=120000, growth=1.14f, prod=1400 },
            new TroopDef { file="05_Hellhounds", name="Hellhounds", flavour="Garm's litter, loosed from Gnipahellir.", icon="tab_skoll", el=Element.Fire, role=TroopRole.Damage, unlock=28, cost=600000, growth=1.14f, prod=9000 },
            new TroopDef { file="06_ForgeElves", name="Svartalfar Smiths", flavour="Every hammer-blow sharpens the hunt. +3% to all.", icon="icon_svartalfar", el=Element.Fire, role=TroopRole.Support, unlock=35, cost=2e6, growth=1.15f, prod=0 },
            new TroopDef { file="07_GraveWalkers", name="Grave Walkers", flavour="Naglfar's crew, still hungry.", icon="tab_ragnarok", el=Element.Rot, role=TroopRole.Damage, unlock=42, cost=1e7, growth=1.14f, prod=1e5 },
            new TroopDef { file="08_FireRiders", name="Fire Riders", flavour="Surtr's host crosses the bridge.", icon="tab_elements", el=Element.Fire, role=TroopRole.Damage, unlock=49, cost=1.5e8, growth=1.15f, prod=1e6 },
            new TroopDef { file="09_DarkValkyries", name="Dark Valkyries", flavour="They choose the sun.", icon="tab_talents", el=Element.None, role=TroopRole.Damage, unlock=56, cost=3e9, growth=1.15f, prod=1.2e7 },
        };

        static TroopData[] CreateTroops()
        {
            EnsureFolder(G + "/Data/Troops");
            var list = new List<TroopData>();
            foreach (var d in Defs)
            {
                string path = G + "/Data/Troops/" + d.file + ".asset";
                var t = AssetDatabase.LoadAssetAtPath<TroopData>(path);
                if (t == null) { t = ScriptableObject.CreateInstance<TroopData>(); AssetDatabase.CreateAsset(t, path); }
                t.displayName = d.name; t.flavourText = d.flavour; t.element = d.el; t.role = d.role;
                t.unlockAfterSuns = d.unlock; t.baseCost = d.cost; t.costGrowth = d.growth; t.baseProduction = d.prod;
                t.supportBonusPerUnit = 0.03; t.offlineIncomeMultiplier = 2; t.offlineCapHoursPerUnit = 0;
                t.icon = LoadSprite(Art + "/Icons/" + d.icon + ".png");
                EditorUtility.SetDirty(t);
                list.Add(t);
            }
            AssetDatabase.SaveAssets();
            return list.ToArray();
        }

        // ------------------------------------------------------------------ materials

        static Material silhouetteMat, glowMat, coronaMat, spriteMat;

        static void CreateMaterials()
        {
            EnsureFolder(Art + "/Materials");
            silhouetteMat = MakeMat("Silhouette", "World Ender/Silhouette", null);
            glowMat = MakeMat("Glow_Sun", "World Ender/Glow Additive", m => { m.SetColor("_Color", new Color(2f, 1.2f, 0.45f)); m.SetFloat("_Intensity", 1f); });
            coronaMat = MakeMat("Glow_Corona", "World Ender/Glow Additive", m => { m.SetColor("_Color", new Color(1.1f, 1f, 0.9f)); m.SetFloat("_Intensity", 1f); });
            spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");
        }

        static Material MakeMat(string name, string shader, System.Action<Material> init)
        {
            string path = Art + "/Materials/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            var sh = Shader.Find(shader);
            if (sh == null) { Debug.LogError("Missing shader " + shader); sh = Shader.Find("Universal Render Pipeline/Unlit"); }
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
            m.shader = sh;
            init?.Invoke(m);
            EditorUtility.SetDirty(m);
            return m;
        }

        // ------------------------------------------------------------------ UI helpers

        static Sprite panelSprite;
        static readonly Color Gold = new Color(1f, 0.82f, 0.4f);
        static readonly Color Bone = new Color(0.92f, 0.88f, 0.8f);

        static RectTransform UIRect(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = pivot;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            return rt;
        }

        static RectTransform Stretch(string name, Transform parent, float l = 0, float r = 0, float t = 0, float b = 0)
        {
            var rt = UIRect(name, parent, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            rt.offsetMin = new Vector2(l, b); rt.offsetMax = new Vector2(-r, -t);
            return rt;
        }

        static Image Img(RectTransform rt, Color c, bool panel = true, bool raycast = false)
        {
            var img = rt.gameObject.AddComponent<Image>();
            if (panel) { img.sprite = panelSprite; img.type = Image.Type.Sliced; }
            img.color = c; img.raycastTarget = raycast;
            return img;
        }

        static TextMeshProUGUI Txt(RectTransform rt, string text, float size, TextAlignmentOptions align, Color c, bool bold = false)
        {
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.text = text; t.fontSize = size; t.alignment = align; t.color = c; t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.Normal;
            if (bold) t.fontStyle = FontStyles.Bold;
            return t;
        }

        static TextMeshProUGUI TxtChild(string name, Transform parent, string text, float size, TextAlignmentOptions align, Color c, bool bold = false)
            => Txt(Stretch(name, parent), text, size, align, c, bold);

        static Button Btn(RectTransform rt, Color c, string label, float size, out TextMeshProUGUI labelText)
        {
            var img = Img(rt, c, true, true);
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var cb = b.colors; cb.disabledColor = new Color(0.35f, 0.35f, 0.38f, 1f); cb.pressedColor = new Color(0.8f, 0.8f, 0.8f); b.colors = cb;
            labelText = TxtChild("Label", rt, label, size, TextAlignmentOptions.Center, Color.white, true);
            return b;
        }

        static void Set(Object target, string field, object value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p == null) { Debug.LogError(target.GetType().Name + " has no field " + field); return; }
            switch (value)
            {
                case Object o: p.objectReferenceValue = o; break;
                case float f: p.floatValue = f; break;
                case int i: p.intValue = i; break;
                case bool bl: p.boolValue = bl; break;
                case string s: p.stringValue = s; break;
                case Object[] arr:
                    p.arraySize = arr.Length;
                    for (int k = 0; k < arr.Length; k++) p.GetArrayElementAtIndex(k).objectReferenceValue = arr[k];
                    break;
                default: Debug.LogError("Set: unsupported type for " + field); break;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ------------------------------------------------------------------ prefabs

        static GameObject SavePrefab(GameObject go, string name)
        {
            EnsureFolder(G + "/Prefabs");
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, G + "/Prefabs/" + name + ".prefab");
            Object.DestroyImmediate(go);
            return prefab;
        }

        static TroopRow MakeTroopRowPrefab()
        {
            var root = UIRect("TroopRow", null, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(0, 150));
            Img(root, new Color(0.13f, 0.11f, 0.16f, 1f));
            var group = root.gameObject.AddComponent<CanvasGroup>();
            var le = root.gameObject.AddComponent<LayoutElement>(); le.preferredHeight = 150; le.minHeight = 150;

            var iconBg = UIRect("IconFrame", root, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(18, 0), new Vector2(120, 120));
            Img(iconBg, new Color(0.05f, 0.04f, 0.07f, 1f));
            var icon = UIRect("Icon", iconBg, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-12, -12));
            var iconImg = icon.gameObject.AddComponent<Image>(); iconImg.preserveAspect = true; iconImg.raycastTarget = false;

            var name = UIRect("Name", root, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(156, -14), new Vector2(-480, 50));
            var nameT = Txt(name, "Troop", 40, TextAlignmentOptions.TopLeft, Bone, true);
            var stars = UIRect("Stars", root, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-330, -14), new Vector2(140, 50));
            var starsT = Txt(stars, "★2", 36, TextAlignmentOptions.TopRight, Gold, true);
            var count = UIRect("Count", root, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(156, 58), new Vector2(-480, 40));
            var countT = Txt(count, "0/250", 30, TextAlignmentOptions.BottomLeft, new Color(0.65f, 0.62f, 0.7f));
            var income = UIRect("Income", root, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(156, 16), new Vector2(-480, 40));
            var incomeT = Txt(income, "0/s", 30, TextAlignmentOptions.BottomLeft, Gold);

            var buy = UIRect("BuyButton", root, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-16, 0), new Vector2(290, 118));
            var buyB = Btn(buy, new Color(0.86f, 0.5f, 0.14f), "", 38, out var costT);
            costT.rectTransform.offsetMin = new Vector2(8, 6); costT.rectTransform.offsetMax = new Vector2(-8, -34);
            costT.alignment = TextAlignmentOptions.Bottom;
            var buyLabel = TxtChild("Buy", buy, "BUY", 26, TextAlignmentOptions.Top, new Color(1f, 0.95f, 0.85f, 0.9f), true);
            buyLabel.rectTransform.offsetMax = new Vector2(0, -10);

            var awaken = UIRect("AwakenButton", root, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-318, 0), new Vector2(170, 80));
            var awakenB = Btn(awaken, new Color(0.45f, 0.25f, 0.75f), "AWAKEN", 26, out _);

            var cover = Stretch("LockedCover", root);
            Img(cover, new Color(0.03f, 0.02f, 0.05f, 0.88f), true, true);
            var lockedT = TxtChild("LockedText", cover, "Locked", 34, TextAlignmentOptions.Center, new Color(0.7f, 0.66f, 0.75f), true);

            var row = root.gameObject.AddComponent<TroopRow>();
            Set(row, "icon", iconImg); Set(row, "nameText", nameT); Set(row, "countText", countT); Set(row, "costText", costT);
            Set(row, "incomeText", incomeT); Set(row, "buyButton", buyB); Set(row, "starsText", starsT); Set(row, "awakenButton", awakenB);
            Set(row, "lockedCover", cover.gameObject); Set(row, "lockedText", lockedT); Set(row, "canvasGroup", group);
            return SavePrefab(root.gameObject, "TroopRow").GetComponent<TroopRow>();
        }

        static Flare MakeFlarePrefab(string name, Color c)
        {
            var root = UIRect(name, null, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(150, 150));
            var img = root.gameObject.AddComponent<Image>();
            img.sprite = LoadSprite(Art + "/Generated/flare.png"); img.color = c; img.raycastTarget = true;
            root.gameObject.AddComponent<CanvasGroup>();
            var f = root.gameObject.AddComponent<Flare>();
            return SavePrefab(root.gameObject, name).GetComponent<Flare>();
        }

        static TMP_Text MakeTapPopupPrefab()
        {
            var root = UIRect("TapPopup", null, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(360, 90));
            var t = Txt(root, "+1", 52, TextAlignmentOptions.Center, new Color(1f, 0.9f, 0.55f), true);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.outlineWidth = 0.2f; t.outlineColor = new Color32(40, 10, 0, 255);
            return SavePrefab(root.gameObject, "TapPopup").GetComponent<TMP_Text>();
        }

        // ------------------------------------------------------------------ scene

        [MenuItem("World Ender/Steps/4 Build scene")]
        public static void BuildScene()
        {
            // New scene first: opening a scene unloads loose assets, which would empty the references below.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            panelSprite = LoadSprite(Art + "/Generated/ui_panel.png");
            CreateMaterials();
            var troops = CreateTroops();
            var rowPrefab = MakeTroopRowPrefab();
            var goldFlare = MakeFlarePrefab("Flare_Gold", new Color(1f, 0.85f, 0.35f));
            var wrathFlare = MakeFlarePrefab("Flare_Wrath", new Color(1f, 0.22f, 0.15f));
            var tapPopup = MakeTapPopupPrefab();
            AssetDatabase.SaveAssets();
            // Reload from disk so the scene stores real asset references.
            troops = troops.Select(t => AssetDatabase.LoadAssetAtPath<TroopData>(AssetDatabase.GetAssetPath(t))).ToArray();
            rowPrefab = LoadPrefab<TroopRow>("TroopRow"); goldFlare = LoadPrefab<Flare>("Flare_Gold");
            wrathFlare = LoadPrefab<Flare>("Flare_Wrath"); tapPopup = LoadPrefab<TMP_Text>("TapPopup");
            if (troops.Any(t => t == null) || rowPrefab == null || goldFlare == null || tapPopup == null)
                Debug.LogWarning("World Ender: some new assets were not ready yet. Run World Ender > Rebuild Prototype Scene once more.");


            // Camera + post
            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camGo.tag = "MainCamera";
            var cam = camGo.GetComponent<Camera>();
            cam.orthographic = true; cam.orthographicSize = 9.6f;
            cam.transform.position = new Vector3(0, 0, -20);
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.04f, 0.03f, 0.09f);
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 100f; cam.allowHDR = true;
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;

            var volGo = new GameObject("Global Volume");
            var vol = volGo.AddComponent<Volume>(); vol.isGlobal = true;
            vol.sharedProfile = MakeVolumeProfile();

            // World: sky, clouds, sun, mountains (sprites far back, troops at z 0..4)
            var world = new GameObject("World").transform;
            var sky = SpriteObj("Sky", world, Art + "/Generated/sky_gradient.png", new Vector3(0, 0, 60), -100);
            sky.transform.localScale = new Vector3(150f, 3.9f, 1f);

            var clouds = new GameObject("Clouds").transform; clouds.SetParent(world, false);
            for (int i = 0; i < 3; i++)
            {
                var c = SpriteObj("Cloud " + (i + 1), clouds, Art + "/Environment/cloud_wisp_" + (i + 1) + ".png", new Vector3(-3f + i * 3.5f, 2.2f + i * 1.9f, 50), -90 + i);
                c.color = new Color(1f, 1f, 1f, 0.55f - i * 0.1f);
                c.transform.localScale = Vector3.one * (0.9f - i * 0.15f);
                var d = c.gameObject.AddComponent<Drift>(); Set(d, "speed", 0.12f + i * 0.07f); Set(d, "wrapX", 12f);
            }

            var sunCtl = BuildSun(world);

            var far = SpriteObj("Mountains Far", world, Art + "/Generated/mountains_far.png", new Vector3(0, -0.2f, 40), -50);
            var near = SpriteObj("Mountains Near", world, Art + "/Generated/mountains_near.png", new Vector3(0, -3.0f, 30), -40);
            far.color = Color.white; near.color = Color.white;

            // Game manager
            var gmGo = new GameObject("GameManager");
            var gm = gmGo.AddComponent<GameManager>();
            Set(gm, "troops", troops.Cast<Object>().ToArray());
            gmGo.AddComponent<PhaseLighting>();
            gmGo.AddComponent<DevCheats>();

            var army = BuildArmy(world);
            var av = gmGo.AddComponent<ArmyView>();
            var avSo = new SerializedObject(av);
            var sq = avSo.FindProperty("squads"); sq.arraySize = army.Count;
            for (int i = 0; i < army.Count; i++)
            {
                var e = sq.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("troopIndex").intValue = army[i].Key;
                var m = e.FindPropertyRelative("members"); m.arraySize = army[i].Value.Count;
                for (int k = 0; k < army[i].Value.Count; k++) m.GetArrayElementAtIndex(k).objectReferenceValue = army[i].Value[k];
            }
            avSo.ApplyModifiedPropertiesWithoutUndo();

            BuildUI(rowPrefab, goldFlare, wrathFlare, tapPopup, sunCtl.transform);

            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            EnsureFolder(G + "/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("World Ender: prototype scene built at " + ScenePath);
        }

        static VolumeProfile MakeVolumeProfile()
        {
            string path = G + "/Art/Materials/PostFX.asset";
            AssetDatabase.DeleteAsset(path);
            var p = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(p, path);
            var bloom = p.Add<Bloom>(true);
            bloom.threshold.Override(0.95f); bloom.intensity.Override(1.4f); bloom.scatter.Override(0.72f);
            var vig = p.Add<Vignette>(true);
            vig.intensity.Override(0.28f); vig.smoothness.Override(0.5f);
            foreach (var c in p.components) { c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy; AssetDatabase.AddObjectToAsset(c, p); }
            EditorUtility.SetDirty(p);
            AssetDatabase.SaveAssets();
            return p;
        }

        static SpriteRenderer SpriteObj(string name, Transform parent, string spritePath, Vector3 pos, int order, Material mat = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = LoadSprite(spritePath);
            sr.sharedMaterial = mat != null ? mat : spriteMat;
            sr.sortingOrder = order;
            return sr;
        }

        static SunController BuildSun(Transform world)
        {
            var sun = new GameObject("Sun");
            sun.transform.SetParent(world, false);
            sun.transform.localPosition = new Vector3(0, 4.3f, 45);
            var glow = SpriteObj("Glow", sun.transform, Art + "/Generated/glow_dot.png", Vector3.zero, -85, glowMat);
            glow.transform.localScale = Vector3.one * 9f;
            // SunController scales the glow itself, so park it under a holder that sets the base size.
            var glowHolder = new GameObject("GlowHolder").transform; glowHolder.SetParent(sun.transform, false); glowHolder.localScale = Vector3.one * 9f;
            glow.transform.SetParent(glowHolder, false); glow.transform.localScale = Vector3.one;
            var coronaA = SpriteObj("Corona A", sun.transform, Art + "/Suns/sun_1_gold_corona.png", Vector3.zero, -84, coronaMat);
            var coronaB = SpriteObj("Corona B", sun.transform, Art + "/Suns/sun_2_orange_corona.png", Vector3.zero, -83, coronaMat);
            var ballA = SpriteObj("Ball A", sun.transform, Art + "/Suns/sun_1_gold_ball.png", Vector3.zero, -82);
            var ballB = SpriteObj("Ball B", sun.transform, Art + "/Suns/sun_2_orange_ball.png", Vector3.zero, -81);
            string[] names = { "1_gold", "2_orange", "3_red", "4_ember" };
            var balls = names.Select(n => (Object)LoadSprite(Art + "/Suns/sun_" + n + "_ball.png")).ToArray();
            var coronas = names.Select(n => (Object)LoadSprite(Art + "/Suns/sun_" + n + "_corona.png")).ToArray();
            var sc = sun.AddComponent<SunController>();
            Set(sc, "ballA", ballA); Set(sc, "ballB", ballB); Set(sc, "balls", balls);
            Set(sc, "coronaA", coronaA); Set(sc, "coronaB", coronaB); Set(sc, "coronas", coronas);
            Set(sc, "startScale", 0.42f); Set(sc, "maxScale", 1.05f);
            Set(sc, "sunGlow", glow);
            return sc;
        }

        // ------------------------------------------------------------------ army

        const float GroundY = -2.35f;

        static List<KeyValuePair<int, List<GameObject>>> BuildArmy(Transform world)
        {
            var result = new List<KeyValuePair<int, List<GameObject>>>();
            var armyRoot = new GameObject("Army").transform; armyRoot.SetParent(world, false);

            // troop index, model, element, height in world units, positions (x, z), facing
            void Squad(int index, string model, Element el, float height, Vector2[] spots, float yaw = 90f, float depthTint = 0f)
            {
                var members = new List<GameObject>();
                var squadRoot = new GameObject(Defs[index].name).transform; squadRoot.SetParent(armyRoot, false);
                foreach (var s in spots)
                {
                    var go = SpawnModel(model, squadRoot, height, new Vector3(s.x, GroundY + s.y * 0.32f, s.y), yaw, el, depthTint + s.y * 0.06f); // further back = higher on screen
                    if (go == null) break;
                    go.SetActive(false);
                    members.Add(go);
                }
                if (members.Count > 0) result.Add(new KeyValuePair<int, List<GameObject>>(index, members));
            }

            Squad(0, "Wolves/skoll_run", Element.Bifrost, 1.05f, new[] { new Vector2(-1.2f, 0), new Vector2(0.4f, 0.4f), new Vector2(-2.8f, 0.6f), new Vector2(2.0f, 0.2f), new Vector2(-4.2f, 0.3f), new Vector2(3.6f, 0.7f), new Vector2(-0.4f, 1.0f) });
            Squad(1, "Wolves/brute_run", Element.Frost, 1.35f, new[] { new Vector2(-3.4f, 1.6f), new Vector2(1.2f, 1.8f), new Vector2(4.2f, 1.5f), new Vector2(-1.4f, 2.1f) });
            Squad(2, "Troops/fire_giant_walk", Element.Fire, 2.7f, new[] { new Vector2(-2.4f, 3.0f), new Vector2(2.9f, 3.2f), new Vector2(0.2f, 3.6f) });
            Squad(3, "Troops/frost_giant_walk", Element.Frost, 3.0f, new[] { new Vector2(4.4f, 4.2f), new Vector2(-4.5f, 4.4f), new Vector2(1.5f, 4.8f) });
            Squad(4, "Troops/brood_rigged", Element.None, 1.1f, new[] { new Vector2(-4.6f, 2.4f), new Vector2(3.4f, 2.6f) });
            Squad(6, "Troops/svartalf_forge", Element.Fire, 1.25f, new[] { new Vector2(4.6f, 0.9f), new Vector2(-4.9f, 1.2f) }, -90f);
            return result;
        }

        static GameObject SpawnModel(string model, Transform parent, float height, Vector3 pos, float yaw, Element el, float depth)
        {
            string path = Art + "/" + model + ".fbx";
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null) { Debug.LogWarning("Missing model " + path); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);

            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var mats = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < mats.Length; i++) mats[i] = silhouetteMat;
                r.sharedMaterials = mats;
                if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = true;
            }

            // Size: scale so the model is `height` tall, feet on the ground.
            go.transform.localScale = Vector3.one;
            var b = CalcBounds(go);
            float s = b.size.y > 0.0001f ? height / b.size.y : 1f;
            go.transform.localScale = Vector3.one * s;
            b = CalcBounds(go);
            go.transform.position += new Vector3(pos.x - b.center.x, pos.y - b.min.y, pos.z - b.center.z);

            // Animation: play the model's own clip on loop.
            var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview"));
            var animator = go.GetComponent<Animator>();
            if (animator == null) animator = go.AddComponent<Animator>();
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            if (clip != null)
            {
                EnsureFolder(Art + "/Animators");
                string ctlPath = Art + "/Animators/" + System.IO.Path.GetFileNameWithoutExtension(path) + ".controller";
                var ctl = AssetDatabase.LoadAssetAtPath<AnimatorController>(ctlPath) ?? AnimatorController.CreateAnimatorControllerAtPathWithClip(ctlPath, clip);
                animator.runtimeAnimatorController = ctl;
            }

            if (model.Contains("brood")) go.AddComponent<ChainWave>();
            if (model.Contains("svartalf"))
            {
                var hp = go.AddComponent<HandProp>();
                var prop = AssetDatabase.LoadAssetAtPath<GameObject>(Art + "/Troops/svartalf_hammer_prop.fbx");
                if (prop != null) Set(hp, "propPrefab", prop);
            }

            var style = go.AddComponent<SilhouetteStyle>();
            style.Set(el, Mathf.Clamp01(depth));
            return go;
        }

        static Bounds CalcBounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            Bounds b = default; bool first = true;
            foreach (var r in rs)
            {
                Bounds rb;
                if (r is SkinnedMeshRenderer smr && smr.sharedMesh != null)
                {
                    // Bind-pose mesh bounds through the renderer's transform (edit-mode bounds of skinned meshes can be stale).
                    var mb = smr.sharedMesh.bounds;
                    rb = TransformBounds(smr.transform.localToWorldMatrix, mb);
                }
                else rb = r.bounds;
                if (first) { b = rb; first = false; } else b.Encapsulate(rb);
            }
            return b;
        }

        static Bounds TransformBounds(Matrix4x4 m, Bounds lb)
        {
            var c = lb.center; var e = lb.extents;
            var wb = new Bounds(m.MultiplyPoint3x4(c), Vector3.zero);
            for (int x = -1; x <= 1; x += 2) for (int y = -1; y <= 1; y += 2) for (int z = -1; z <= 1; z += 2)
                wb.Encapsulate(m.MultiplyPoint3x4(c + Vector3.Scale(e, new Vector3(x, y, z))));
            return wb;
        }

        // ------------------------------------------------------------------ UI

        static void BuildUI(TroopRow rowPrefab, Flare gold, Flare wrath, TMP_Text tapPopup, Transform sun)
        {
            var canvasGo = new GameObject("UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.layer = 5;
            var canvas = canvasGo.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            var root = canvasGo.transform;

            // Tap anywhere (behind everything else)
            var tap = Stretch("TapArea", root);
            Img(tap, new Color(0, 0, 0, 0), false, true);
            tap.gameObject.AddComponent<TapArea>();

            // Flares fly over the sky
            var flares = Stretch("Flares", root);
            var spawner = flares.gameObject.AddComponent<FlareSpawner>();
            Set(spawner, "goldFlarePrefab", gold); Set(spawner, "wrathFlarePrefab", wrath);
            Set(spawner, "minInterval", 25f); Set(spawner, "maxInterval", 50f);

            var popups = Stretch("TapPopups", root);

            // Top bar
            var top = UIRect("TopBar", root, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(0, 230));
            var topBg = top.gameObject.AddComponent<Image>(); topBg.color = new Color(0.02f, 0.01f, 0.04f, 0.55f); topBg.raycastTarget = false;
            var sunT = Txt(UIRect("SunText", top, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(28, -22), new Vector2(330, 60)), "Sun 1", 40, TextAlignmentOptions.TopLeft, Bone, true);
            var lightT = Txt(UIRect("LightText", top, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -16), new Vector2(560, 100)), "0", 84, TextAlignmentOptions.Top, Gold, true);
            Txt(UIRect("LightLabel", top, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -112), new Vector2(560, 40)), "LIGHT", 26, TextAlignmentOptions.Top, new Color(1f, 0.85f, 0.6f, 0.6f), true);
            var incomeT = Txt(UIRect("IncomeText", top, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -150), new Vector2(560, 50)), "0/s", 38, TextAlignmentOptions.Top, Bone);
            Txt(UIRect("EmbersLabel", top, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-28, -22), new Vector2(260, 34)), "EMBERS", 24, TextAlignmentOptions.TopRight, new Color(1f, 0.5f, 0.25f, 0.8f), true);
            var embersT = Txt(UIRect("EmbersText", top, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-28, -52), new Vector2(260, 56)), "0", 48, TextAlignmentOptions.TopRight, new Color(1f, 0.55f, 0.25f), true);
            Txt(UIRect("ElementLabel", top, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-28, -116), new Vector2(260, 34)), "ELEMENT PTS", 22, TextAlignmentOptions.TopRight, new Color(0.6f, 0.85f, 1f, 0.7f), true);
            var elemT = Txt(UIRect("ElementText", top, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-28, -144), new Vector2(260, 50)), "0", 40, TextAlignmentOptions.TopRight, new Color(0.6f, 0.85f, 1f), true);

            // Sun health bar
            var bar = UIRect("SunHealthBar", root, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -246), new Vector2(920, 54));
            Img(bar, new Color(0.05f, 0.03f, 0.06f, 0.9f));
            var fillRt = Stretch("Fill", bar, 6, 6, 6, 6);
            var fill = Img(fillRt, new Color(1f, 0.45f, 0.15f), false);
            fill.sprite = panelSprite; fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Horizontal; fill.fillOrigin = 0; fill.fillAmount = 1;
            var healthT = TxtChild("HealthText", bar, "0", 32, TextAlignmentOptions.Center, Color.white, true);

            // Kill toast
            var toast = UIRect("KillToast", root, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -320), new Vector2(760, 86));
            Img(toast, new Color(0.25f, 0.06f, 0.02f, 0.85f));
            var toastT = TxtChild("Text", toast, "Sun 1 devoured", 38, TextAlignmentOptions.Center, Gold, true);

            // Shop
            var shop = UIRect("ShopPanel", root, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(0, 700));
            Img(shop, new Color(0.05f, 0.04f, 0.07f, 1f), true, true);
            var header = UIRect("Header", shop, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -12), new Vector2(-40, 60));
            Txt(header, "THE ARMY", 38, TextAlignmentOptions.Left, Gold, true);
            Txt(UIRect("Hint", shop, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -16), new Vector2(-40, 60)), "Tap the sky to hunt", 28, TextAlignmentOptions.Right, new Color(0.7f, 0.66f, 0.75f));
            var scrollRt = Stretch("Scroll", shop, 12, 12, 80, 12);
            var scroll = scrollRt.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false; scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 30;
            var viewport = Stretch("Viewport", scrollRt);
            viewport.gameObject.AddComponent<RectMask2D>();
            var vpImg = viewport.gameObject.AddComponent<Image>(); vpImg.color = new Color(0, 0, 0, 0.01f);
            var content = UIRect("Content", viewport, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(0, 0));
            var vlg = content.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 12; vlg.padding = new RectOffset(4, 4, 4, 4);
            vlg.childControlWidth = true; vlg.childForceExpandWidth = true; vlg.childControlHeight = true; vlg.childForceExpandHeight = false;
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>(); fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport; scroll.content = content;
            var shopComp = content.gameObject.AddComponent<TroopShop>();
            Set(shopComp, "rowPrefab", rowPrefab);

            // Kill flash (on top, never blocks taps)
            var flashRt = Stretch("KillFlash", root);
            var flashImg = Img(flashRt, new Color(1f, 0.55f, 0.25f, 0.45f), false);
            var flash = flashRt.gameObject.AddComponent<CanvasGroup>(); flash.blocksRaycasts = false; flash.interactable = false; flash.alpha = 0;

            // HUD + popups
            var hud = canvasGo.AddComponent<HUD>();
            var offline = Popup(root, "OfflinePopup", hud, out var offlineT);
            var great = Popup(root, "GreatSunPopup", hud, out var greatT);
            var chapter = Popup(root, "ChapterPopup", hud, out var chapterT);
            chapterT.text = "Sun 70 devoured.\nChapter 1 complete.\nThe wolf rests... for now.";
            Set(hud, "lightText", lightT); Set(hud, "incomeText", incomeT); Set(hud, "embersText", embersT); Set(hud, "elementPointsText", elemT);
            Set(hud, "sunText", sunT); Set(hud, "healthFill", fill); Set(hud, "healthText", healthT);
            Set(hud, "killToast", toast.gameObject); Set(hud, "killToastText", toastT);
            Set(hud, "offlinePopup", offline); Set(hud, "offlineText", offlineT);
            Set(hud, "greatSunPopup", great); Set(hud, "greatSunText", greatT); Set(hud, "chapterPopup", chapter);
            offline.SetActive(false); great.SetActive(false); chapter.SetActive(false); toast.gameObject.SetActive(false);

            var fb = canvasGo.AddComponent<TapFeedback>();
            Set(fb, "popupPrefab", tapPopup); Set(fb, "popupParent", popups); Set(fb, "sun", sun); Set(fb, "killFlash", flash);
        }

        static GameObject Popup(Transform root, string name, HUD hud, out TextMeshProUGUI text)
        {
            var blocker = Stretch(name, root);
            Img(blocker, new Color(0, 0, 0, 0.6f), false, true);
            var panel = UIRect("Panel", blocker, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 150), new Vector2(880, 560));
            Img(panel, new Color(0.1f, 0.07f, 0.12f, 0.98f), true, true);
            text = Txt(UIRect("Text", panel, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(0, 50), new Vector2(-80, -200)), "", 44, TextAlignmentOptions.Center, Bone, true);
            var btnRt = UIRect("Close", panel, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(380, 110));
            var btn = Btn(btnRt, new Color(0.86f, 0.5f, 0.14f), "HUNT ON", 40, out _);
            UnityEventTools.AddObjectPersistentListener<GameObject>(btn.onClick, hud.ClosePopup, blocker.gameObject);
            return blocker.gameObject;
        }

        // ------------------------------------------------------------------ utils

        static T LoadPrefab<T>(string name) where T : Component
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(G + "/Prefabs/" + name + ".prefab");
            return go != null ? go.GetComponent<T>() : null;
        }

        static Sprite LoadSprite(string path)
        {
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (s == null) Debug.LogWarning("World Ender: no sprite at " + path);
            return s;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int i = path.LastIndexOf('/');
            EnsureFolder(path.Substring(0, i));
            AssetDatabase.CreateFolder(path.Substring(0, i), path.Substring(i + 1));
        }
    }
}
