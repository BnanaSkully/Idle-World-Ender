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
                if (path.Contains("/Models/"))
                {
                    // Model textures (cartoon 3D troops): plain textures, not sprites.
                    if (ti.textureType != TextureImporterType.Default || ti.maxTextureSize != 2048 || ti.textureCompression != TextureImporterCompression.CompressedHQ || ti.anisoLevel < 4)
                    { ti.textureType = TextureImporterType.Default; ti.maxTextureSize = 2048; ti.mipmapEnabled = true; ti.filterMode = FilterMode.Trilinear; ti.anisoLevel = 4; ti.textureCompression = TextureImporterCompression.CompressedHQ; ti.SaveAndReimport(); }
                    continue;
                }
                // Quality: art is drawn much bigger than it shows on screen, so keep it uncompressed and
                // mip-mapped (trilinear) so it scales down clean instead of shimmering or going blotchy.
                bool changed = ti.textureType != TextureImporterType.Sprite || ti.spriteImportMode != SpriteImportMode.Single || !ti.mipmapEnabled
                               || ti.textureCompression != TextureImporterCompression.Uncompressed || ti.filterMode != FilterMode.Trilinear;
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.spritePixelsPerUnit = 100;
                ti.mipmapEnabled = true;
                ti.filterMode = FilterMode.Trilinear;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.alphaIsTransparency = true;
                var fname = System.IO.Path.GetFileName(path);
                if (fname.StartsWith("ui_") && fname != "ui_tabbar.png") { ti.spriteBorder = new Vector4(30, 30, 30, 30); changed = true; }
                if (fname.StartsWith("bar_")) { ti.spriteBorder = new Vector4(12, 12, 12, 12); changed = true; }
                if (fname == "ui_tabbar.png") { ti.spriteBorder = new Vector4(0, 0, 0, 10); changed = true; }
                var b2 = UI2Border(fname);
                if (b2 != Vector4.zero && ti.spriteBorder != b2) { ti.spriteBorder = b2; changed = true; }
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

        // Sprite borders (left, bottom, right, top) for the cartoon UI kit in Art/UI2.
        static Vector4 UI2Border(string f)
        {
            switch (f)
            {
                case "ui2_panel.png": return new Vector4(260, 70, 260, 115);
                case "ui2_row.png": return new Vector4(40, 40, 40, 40);
                case "ui2_btn.png": case "ui2_btn_off.png": return new Vector4(50, 50, 50, 50);
                case "ui2_topbar.png": return new Vector4(55, 55, 55, 55);
                case "ui2_tab_on.png": case "ui2_tab_off.png": return new Vector4(45, 45, 45, 45);
                case "ui2_bar_frame.png": return new Vector4(30, 30, 30, 30);
                case "ui2_bar_fill.png": return new Vector4(25, 25, 25, 25);
                case "ui2_badge.png": return new Vector4(30, 30, 30, 30);
                case "ui2_round.png": return new Vector4(34, 34, 34, 34);
                case "ui2_pill.png": return new Vector4(23, 23, 23, 23);
                case "ui2_card.png": return new Vector4(46, 46, 46, 46);
                case "ui2_card_row.png": return new Vector4(34, 34, 34, 34);
                case "ui2_btn_gold.png": return new Vector4(42, 44, 42, 42);
            }
            return Vector4.zero;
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
            new TroopDef { file="00_Wolves", name="The Pack", flavour="Born in the Ironwood, raised on ash.", icon="portrait_wolf", el=Element.Bifrost, role=TroopRole.Damage, unlock=0, cost=15, growth=1.12f, prod=1 },
            new TroopDef { file="01_Trolls", name="Trolls", flavour="Slow, stupid, and they hit the sky with rocks.", icon="portrait_troll", el=Element.Frost, role=TroopRole.Damage, unlock=3, cost=120, growth=1.12f, prod=6 },
            new TroopDef { file="02_FireGiants", name="Fire Giants", flavour="Muspelheim sends its sons.", icon="portrait_giant", el=Element.Fire, role=TroopRole.Damage, unlock=7, cost=1500, growth=1.13f, prod=45 },
            new TroopDef { file="03_FrostGiants", name="Frost Giants", flavour="Ice hurled at the burning eye.", icon="portrait_frost_giant", el=Element.Frost, role=TroopRole.Damage, unlock=14, cost=20000, growth=1.13f, prod=380 },
            new TroopDef { file="04_RootDrakes", name="Nidhogg's Brood", flavour="They gnaw the roots and hoard the Light while you sleep. x2 idle Light.", icon="portrait_nidhogg_brood", el=Element.None, role=TroopRole.Economy, unlock=21, cost=120000, growth=1.14f, prod=1400 },
            new TroopDef { file="05_Hellhounds", name="Hellhounds", flavour="Garm's litter, loosed from Gnipahellir.", icon="portrait_hellhound", el=Element.Fire, role=TroopRole.Damage, unlock=28, cost=600000, growth=1.14f, prod=9000 },
            new TroopDef { file="06_ForgeElves", name="Svartalfar Smiths", flavour="Every hammer-blow sharpens the hunt. +3% to all.", icon="portrait_svartalfar", el=Element.Fire, role=TroopRole.Support, unlock=35, cost=2e6, growth=1.15f, prod=0 },
            new TroopDef { file="07_GraveWalkers", name="Grave Walkers", flavour="Naglfar's crew, still hungry.", icon="portrait_grave_walker", el=Element.Rot, role=TroopRole.Damage, unlock=42, cost=1e7, growth=1.14f, prod=1e5 },
            new TroopDef { file="08_FireRiders", name="Fire Riders", flavour="Surtr's host crosses the bridge.", icon="portrait_fire_rider", el=Element.Fire, role=TroopRole.Damage, unlock=49, cost=1.5e8, growth=1.15f, prod=1e6 },
            new TroopDef { file="09_DarkValkyries", name="Dark Valkyries", flavour="They choose the sun.", icon="portrait_dark_valkyrie", el=Element.None, role=TroopRole.Damage, unlock=56, cost=3e9, growth=1.15f, prod=1.2e7 },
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
                t.icon = LoadSprite(d.icon.StartsWith("portrait_") ? Art + "/UI2/" + d.icon + ".png" : Art + "/Icons/" + d.icon + ".png");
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

        static Sprite panelSprite, buttonSprite, buttonDimSprite, chipSprite, barFrameSprite, barFillSprite, tabBarSprite;
        static Sprite roundSprite, pillSprite, bubbleSprite, bubbleOnSprite, cardSprite, cardRowSprite, goldBtnSprite;
        static Sprite bigPanelSprite, tabOnSprite, tabOffSprite, coinSprite, sunIconSprite, badgeSprite;
        static readonly Color Ink = new Color32(38, 20, 8, 255);
        static readonly Color Money = new Color(0.55f, 1f, 0.35f);
        static readonly Color Gold = new Color(1f, 0.82f, 0.42f);
        static readonly Color Bone = new Color(0.93f, 0.89f, 0.82f);
        static readonly Color Dim = new Color(0.62f, 0.58f, 0.66f);
        static readonly Color Bronze = new Color(0.59f, 0.44f, 0.23f);

        // ---- Minimal flat style helpers (direction A)
        static readonly Color HudDark = new Color(0.07f, 0.04f, 0.13f, 0.7f);
        static readonly Color PanelDark = new Color(0.06f, 0.04f, 0.11f, 0.94f);
        static readonly Color FlatGold = new Color(1f, 0.78f, 0.25f);
        static readonly Color Brown = new Color32(58, 34, 16, 255);
        static readonly Color BrownSoft = new Color32(128, 98, 70, 255);
        static readonly Color LeafGreen = new Color32(52, 150, 40, 255);

        static Image Round(RectTransform rt, Color c, bool raycast = false)
        {
            var img = SpriteImg(rt, roundSprite, c, true, raycast);
            return img;
        }

        static TextMeshProUGUI Soft(TextMeshProUGUI t)
        {
            // Thin dark edge so plain white text reads on a bright sky, without the chunky cartoon outline
            t.outlineWidth = 0.12f; t.outlineColor = new Color32(30, 14, 40, 200);
            return t;
        }

        static TextMeshProUGUI ResLine(RectTransform box, string name, int line, string iconPath, Color tint)
        {
            float y = line == 0 ? -16 : -72;
            var ic = UIRect(name + "Icon", box, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(22, y), new Vector2(48, 48));
            SpriteImg(ic, LoadSprite(iconPath), tint, false);
            var t = Txt(UIRect(name + "Value", box, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(84, y), new Vector2(-104, 48)), "0", 38, TextAlignmentOptions.Left, Color.white, true);
            return t;
        }

        static Button FlatBtn(RectTransform rt, string label, float size, Color c, out TextMeshProUGUI labelText)
        {
            var img = SpriteImg(rt, goldBtnSprite, c, true, true);
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var cb = b.colors; cb.normalColor = Color.white; cb.highlightedColor = Color.white; cb.pressedColor = new Color(0.85f, 0.85f, 0.85f);
            cb.disabledColor = new Color(0.72f, 0.7f, 0.68f, 1f); cb.fadeDuration = 0.08f; b.colors = cb;
            labelText = TxtChild("Label", rt, label, size, TextAlignmentOptions.Center, new Color32(46, 24, 6, 255), true);
            return b;
        }

        static void LoadUISprites()
        {
            string ui = Art + "/UI2/";
            panelSprite = LoadSprite(ui + "ui2_row.png");
            bigPanelSprite = LoadSprite(ui + "ui2_panel.png");
            buttonSprite = LoadSprite(ui + "ui2_btn.png");
            buttonDimSprite = LoadSprite(ui + "ui2_btn_off.png");
            chipSprite = LoadSprite(ui + "ui2_topbar.png");
            barFrameSprite = LoadSprite(ui + "ui2_bar_frame.png");
            barFillSprite = LoadSprite(ui + "ui2_bar_fill.png");
            tabBarSprite = LoadSprite(Art + "/Generated/ui_tabbar.png");
            tabOnSprite = LoadSprite(ui + "ui2_tab_on.png");
            tabOffSprite = LoadSprite(ui + "ui2_tab_off.png");
            coinSprite = LoadSprite(ui + "ui2_icon_coin.png");
            sunIconSprite = LoadSprite(ui + "ui2_icon_sun.png");
            badgeSprite = LoadSprite(ui + "ui2_badge.png");
            roundSprite = LoadSprite(ui + "ui2_round.png");
            pillSprite = LoadSprite(ui + "ui2_pill.png");
            bubbleSprite = LoadSprite(ui + "ui2_bubble.png");
            bubbleOnSprite = LoadSprite(ui + "ui2_bubble_on.png");
            cardSprite = LoadSprite(ui + "ui2_card.png");
            cardRowSprite = LoadSprite(ui + "ui2_card_row.png");
            goldBtnSprite = LoadSprite(ui + "ui2_btn_gold.png");
        }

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

        static Image SpriteImg(RectTransform rt, Sprite s, Color c, bool sliced = true, bool raycast = false)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = s; img.type = sliced ? Image.Type.Sliced : Image.Type.Simple; img.preserveAspect = !sliced;
            img.color = c; img.raycastTarget = raycast;
            return img;
        }

        static TextMeshProUGUI Txt(RectTransform rt, string text, float size, TextAlignmentOptions align, Color c, bool bold = false)
        {
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.text = text; t.fontSize = size; t.alignment = align; t.color = c; t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.NoWrap; t.overflowMode = TextOverflowModes.Ellipsis;
            if (bold) t.fontStyle = FontStyles.Bold;
            return t;
        }

        static TextMeshProUGUI Outline(TextMeshProUGUI t, float w = 0.25f)
        {
            t.outlineWidth = w; t.outlineColor = Ink; t.fontStyle |= FontStyles.Bold;
            return t;
        }

        static TextMeshProUGUI TxtChild(string name, Transform parent, string text, float size, TextAlignmentOptions align, Color c, bool bold = false)
            => Txt(Stretch(name, parent), text, size, align, c, bold);

        static Button Btn(RectTransform rt, string label, float size, out TextMeshProUGUI labelText)
        {
            var img = SpriteImg(rt, buttonSprite, Color.white, true, true);
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            b.transition = Selectable.Transition.SpriteSwap;
            b.spriteState = new SpriteState { disabledSprite = buttonDimSprite, pressedSprite = buttonSprite, highlightedSprite = buttonSprite };
            labelText = TxtChild("Label", rt, label, size, TextAlignmentOptions.Center, Color.white, true);
            Outline(labelText, 0.28f);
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

        const float RowH = 150;

        static TroopRow MakeTroopRowPrefab()
        {
            var root = UIRect("TroopRow", null, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(0, RowH));
            SpriteImg(root, cardRowSprite, Color.white);
            var group = root.gameObject.AddComponent<CanvasGroup>();
            var le = root.gameObject.AddComponent<LayoutElement>(); le.preferredHeight = RowH; le.minHeight = RowH;

            // Portrait on a soft round
            var ring = UIRect("Ring", root, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(122, 122));
            SpriteImg(ring, bubbleSprite, Color.white, false);
            var icon = UIRect("Icon", ring, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(110, 110));
            var iconImg = icon.gameObject.AddComponent<Image>(); iconImg.preserveAspect = true; iconImg.raycastTarget = false;
            var starsT = Txt(UIRect("Stars", root, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(14, 2), new Vector2(122, 34)), "★2", 26, TextAlignmentOptions.Center, new Color32(230, 150, 10, 255), true);

            var nameT = Txt(UIRect("Name", root, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(156, -24), new Vector2(-470, 48)), "Troop", 38, TextAlignmentOptions.TopLeft, Brown, true);
            var incomeT = Txt(UIRect("Income", root, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(156, 24), new Vector2(-470, 42)), "0/s", 30, TextAlignmentOptions.BottomLeft, LeafGreen, true);

            // Count, plain text
            var cnt = UIRect("CountPill", root, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-292, 0), new Vector2(140, 56));
            SpriteImg(cnt, pillSprite, new Color32(238, 226, 204, 255));
            var countT = TxtChild("Count", cnt, "0/250", 26, TextAlignmentOptions.Center, BrownSoft, true);

            // Flat gold buy pill with the cost
            var buy = UIRect("BuyButton", root, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-14, 0), new Vector2(264, 96));
            var buyB = FlatBtn(buy, "", 36, FlatGold, out var costT);
            var coin = UIRect("Coin", buy, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(16, 0), new Vector2(58, 58));
            SpriteImg(coin, sunIconSprite, Color.white, false);
            costT.rectTransform.offsetMin = new Vector2(78, 6); costT.rectTransform.offsetMax = new Vector2(-16, -6);
            costT.enableAutoSizing = true; costT.fontSizeMin = 22; costT.fontSizeMax = 36;

            // Awaken sits over the count (the count is 250/250 when it shows)
            var awaken = UIRect("AwakenButton", root, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-290, 0), new Vector2(170, 90));
            var awakenB = FlatBtn(awaken, "AWAKEN", 26, new Color(0.75f, 0.58f, 1f), out _);

            var cover = Stretch("LockedCover", root);
            SpriteImg(cover, cardRowSprite, new Color(0.86f, 0.83f, 0.8f), true, true);
            var lockedT = TxtChild("LockedText", cover, "Locked", 30, TextAlignmentOptions.Center, BrownSoft, true);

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
            root.gameObject.AddComponent<Flare>();
            return SavePrefab(root.gameObject, name).GetComponent<Flare>();
        }

        static TMP_Text MakeTapPopupPrefab()
        {
            var root = UIRect("TapPopup", null, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(360, 90));
            var t = Outline(Txt(root, "+1", 58, TextAlignmentOptions.Center, new Color(1f, 0.88f, 0.3f), true), 0.3f);
            return SavePrefab(root.gameObject, "TapPopup").GetComponent<TMP_Text>();
        }
        // ------------------------------------------------------------------ scene

        [MenuItem("World Ender/Steps/4 Build scene")]
        public static void BuildScene()
        {
            // New scene first: opening a scene unloads loose assets, which would empty the references below.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            LoadUISprites();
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
            camGo.AddComponent<CameraZoom>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.04f, 0.03f, 0.09f);
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 100f; cam.allowHDR = true;
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;

            var volGo = new GameObject("Global Volume");
            var vol = volGo.AddComponent<Volume>(); vol.isGlobal = true;
            vol.sharedProfile = MakeVolumeProfile();

            // World: one painted backdrop (sky, mountains, ridge), the sun in front of it, the army on the ridge.
            var world = new GameObject("World").transform;
            // Tall painted backdrop: fills the whole screen (no shop panel covers the bottom any more).
            // Its bottom edge sits at the bottom of the fully zoomed-out view.
            var bg = SpriteObj("Backdrop", world, Art + "/UI2/bg_tall.png", Vector3.zero, -100);
            if (bg.sprite != null)
            {
                float sc = 11.2f / bg.sprite.bounds.size.x;
                bg.transform.localScale = Vector3.one * sc;
                bg.transform.localPosition = new Vector3(0, -9.7f - bg.sprite.bounds.min.y * sc, 60);
                var bf = bg.gameObject.AddComponent<BackdropFollow>();
                Set(bf, "cam", cam);
            }

            var sunCtl = BuildSun(world);

            // Game manager
            var gmGo = new GameObject("GameManager");
            var gm = gmGo.AddComponent<GameManager>();
            Set(gm, "troops", troops.Cast<Object>().ToArray());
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

            // Background music: loops forever, streamed so it doesn't sit in memory.
            string musicPath = G + "/Audio/skoll_endless_hunt.ogg";
            if (AssetImporter.GetAtPath(musicPath) is AudioImporter ai)
            {
                var st = ai.defaultSampleSettings;
                if (st.loadType != AudioClipLoadType.Streaming) { st.loadType = AudioClipLoadType.Streaming; ai.defaultSampleSettings = st; ai.SaveAndReimport(); }
            }
            var music = AssetDatabase.LoadAssetAtPath<AudioClip>(musicPath);
            if (music != null)
            {
                var src = new GameObject("Music").AddComponent<AudioSource>();
                src.clip = music; src.loop = true; src.playOnAwake = true; src.volume = 0.6f; src.spatialBlend = 0f;
            }
            else Debug.LogWarning("World Ender: no music at " + musicPath);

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
            bloom.threshold.Override(1.05f); bloom.intensity.Override(0.6f); bloom.scatter.Override(0.6f);
            var vig = p.Add<Vignette>(true);
            vig.intensity.Override(0.16f); vig.smoothness.Override(0.5f);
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
            sun.transform.localPosition = new Vector3(0, SunY, 45);
            var glowHolder = new GameObject("GlowHolder").transform; glowHolder.SetParent(sun.transform, false); glowHolder.localScale = Vector3.one * 16f;
            var glow = SpriteObj("Glow", glowHolder, Art + "/Generated/glow_dot.png", Vector3.zero, -85, glowMat);
            var ballA = SpriteObj("Ball A", sun.transform, Art + "/UI2/sun_plain.png", Vector3.zero, -82);
            var ballB = SpriteObj("Ball B", sun.transform, Art + "/UI2/sun_plain.png", Vector3.zero, -81);
            var cartoon = (Object)LoadSprite(Art + "/UI2/sun_plain.png");
            var balls = new[] { cartoon, cartoon };
            var sc = sun.AddComponent<SunController>();
            Set(sc, "ballA", ballA); Set(sc, "ballB", ballB); Set(sc, "balls", balls);
            Set(sc, "coronas", new Object[0]);
            Set(sc, "startScale", 0.5f); Set(sc, "maxScale", 0.2f); Set(sc, "glowExtraScale", -0.6f);
            Set(sc, "sunGlow", glow);
            return sc;
        }

        // ------------------------------------------------------------------ army

        // The backdrop's ridge (grass line) sits at GroundY. Backdrop centre is placed so that holds at 11 units wide.
        const float GroundY = 1.3f;
        const float BackdropY = 0.43f;
        const float ToonYaw = 115f;

        const bool Use2D = true;
        const float SunY = 3.7f; // the sun owns the top of the screen; troops stand in rows below it (Nathan)
        const float ColumnX = 3.25f; // three columns (Nathan): -ColumnX, 0, +ColumnX
        const int Columns = 3;
        // Feet heights of the four rows, top to bottom. Row 1 sits low enough that the centre unit clears the sun.
        static readonly float[] RowY = { -1.8f, -4.4f, -7.0f, -9.6f };
        // Troop i: column i % 3, row i / 3. A lone troop on the last row stands in the centre.
        static int ColOf(int i) => (i / Columns == (Defs.Length - 1) / Columns && Defs.Length % Columns == 1) ? 1 : i % Columns;
        static float ColX(int i) => (ColOf(i) - 1) * ColumnX;

        static List<KeyValuePair<int, List<GameObject>>> BuildArmy(Transform world)
        {
            var result = new List<KeyValuePair<int, List<GameObject>>>();
            var armyRoot = new GameObject("Army").transform; armyRoot.SetParent(world, false);

            // One unit per troop, three columns: troops 0-2 on row 1, 3-5 on row 2, and so on.
            // Left column faces right, right column faces left, both towards the sun.
            // 2D (drawn) troops match the painted world; set false to go back to the 3D Meshy models.
            var sprites = new Dictionary<int, (string file, float height)>
            {
                { 0, ("char_wolf", 1.3f) },
                { 1, ("char_troll", 1.8f) },
                { 2, ("char_fire_giant", 1.85f) },
                { 3, ("char_frost_giant", 1.95f) },
                { 4, ("char_nidhogg_brood", 1.45f) },
                { 5, ("char_hellhound", 1.5f) },
                { 6, ("char_svartalfar", 1.6f) },
                { 7, ("char_grave_walker", 1.85f) },
                { 8, ("char_fire_rider", 2.0f) },
                { 9, ("char_dark_valkyrie", 2.0f) },
            };
            var models = new Dictionary<int, (string folder, string clip, float height)>
            {
                { 0, ("WolfToon", "wolf_toon_idle", 1.5f) },
                { 1, ("TrollToon", "troll_toon_idle", 1.7f) },
                { 2, ("GiantToon", "giant_toon_idle", 1.8f) },
            };
            for (int i = 0; i < Defs.Length && i < RowY.Length * Columns; i++)
            {
                // No art for this troop yet: no island either. Nothing shows until it has a model.
                if (Use2D && i == 0) continue; // The Pack lives on Sköll's island, built below.
                if (Use2D ? !sprites.ContainsKey(i) : !models.ContainsKey(i)) continue;
                bool left = ColOf(i) < 2; // left and centre face right, right column faces left (towards the sun)
                var feet = new Vector3(ColX(i), RowY[i / Columns], -(i / Columns) * 1.5f); // lower rows stand in front
                var slot = new GameObject(Defs[i].name).transform; slot.SetParent(armyRoot, false);
                int row = i / Columns;
                var plat = SpriteObj("Platform", slot, Art + "/UI2/platform.png", Vector3.zero, 9 + row * 2);
                if (plat.sprite != null)
                {
                    float w = plat.sprite.bounds.size.x;
                    float sc = PlatformW / w;
                    float scY = sc * PlatformSquash; // flatter island so stacked rows don't collide
                    plat.transform.localScale = new Vector3(sc, scY, 1f);
                    // Put the grass surface at the feet.
                    plat.transform.localPosition = new Vector3(feet.x, feet.y - (plat.sprite.bounds.max.y - PlatformTopInset * plat.sprite.bounds.size.y) * scY, feet.z + 2f);
                }
                if (Use2D && sprites.TryGetValue(i, out var sp2))
                {
                    var holder = new GameObject("Body").transform; holder.SetParent(slot, false);
                    holder.localPosition = feet;
                    var sr = SpriteObj(sp2.file, holder, Art + "/UI2/" + sp2.file + ".png", Vector3.zero, 10 + row * 2);
                    if (sr.sprite != null)
                    {
                        float k = sp2.height / sr.sprite.bounds.size.y;
                        sr.transform.localScale = Vector3.one * k;
                        sr.transform.localPosition = new Vector3(0, -sr.sprite.bounds.min.y * k, 0);
                        sr.flipX = !left; // art faces right; the right column faces left, towards the sun
                        float w = sr.sprite.bounds.size.x * k;
                        var box = slot.gameObject.AddComponent<BoxCollider>();
                        box.center = feet + Vector3.up * (sp2.height * 0.4f); box.size = new Vector3(Mathf.Max(w, PlatformW), sp2.height + 0.7f, 1f);
                        var unit = slot.gameObject.AddComponent<TroopUnit>();
                        unit.troopIndex = i; unit.focusPoint = feet + Vector3.up * (sp2.height * 0.5f);
                    }
                    holder.gameObject.AddComponent<IdleBob>();
                    // Ghost look for "next troop to buy": silhouette + a bobbing "+" bubble over its head.
                    var plus = SpriteObj("Plus", slot, Art + "/UI2/ui2_plus.png", feet + Vector3.up * (sp2.height * 0.5f) + Vector3.back * 0.5f, 60);
                    if (plus.sprite != null) plus.transform.localScale = Vector3.one * (0.85f / plus.sprite.bounds.size.x);
                    plus.gameObject.SetActive(false);
                    // Price tag under the bubble: sun coin + Light cost of the first one.
                    var price = new GameObject("Price").transform; price.SetParent(slot, false);
                    price.localPosition = feet + Vector3.up * (sp2.height * 0.5f - 0.75f) + Vector3.back * 0.5f;
                    var coinSr = SpriteObj("Coin", price, Art + "/UI2/ui2_icon_sun.png", Vector3.zero, 61);
                    if (coinSr.sprite != null) { coinSr.transform.localScale = Vector3.one * (0.42f / coinSr.sprite.bounds.size.x); coinSr.transform.localPosition = new Vector3(-0.55f, 0, 0); }
                    var ptGo = new GameObject("Text", typeof(RectTransform)); ptGo.transform.SetParent(price, false);
                    var pt = ptGo.AddComponent<TextMeshPro>();
                    pt.text = "0"; pt.fontSize = 4.2f; pt.fontStyle = FontStyles.Bold; pt.alignment = TextAlignmentOptions.Left;
                    pt.rectTransform.sizeDelta = new Vector2(2.4f, 0.6f); pt.rectTransform.pivot = new Vector2(0, 0.5f);
                    pt.rectTransform.localPosition = new Vector3(-0.3f, 0, 0);
                    pt.textWrappingMode = TextWrappingModes.NoWrap;
                    pt.sortingOrder = 62;
                    price.gameObject.SetActive(false);
                    var ghost = slot.gameObject.AddComponent<TroopGhost>();
                    Set(ghost, "bodies", new[] { sr }); Set(ghost, "platforms", new[] { plat }); Set(ghost, "plus", plus.gameObject);
                    Set(ghost, "price", price.gameObject); Set(ghost, "priceText", pt); Set(ghost, "troopIndex", i);
                }
                else if (!Use2D && models.TryGetValue(i, out var m))
                {
                    var go = SpawnToon(m.folder, m.clip, slot, m.height, feet);
                    // Right column: mirror the same pose so it faces left (rotating showed the model's back).
                    if (go != null && !left) { var ls = go.transform.localScale; ls.x = -ls.x; go.transform.localScale = ls; }
                    if (go != null)
                    {
                        // Tap target: a box around the troop and its island.
                        var rs = go.GetComponentsInChildren<Renderer>(true);
                        var bb = new Bounds(feet + Vector3.up * m.height * 0.5f, new Vector3(1.6f, m.height + 0.6f, 1.5f));
                        foreach (var r in rs) bb.Encapsulate(r.bounds);
                        var box = slot.gameObject.AddComponent<BoxCollider>();
                        box.center = bb.center - slot.position; box.size = bb.size + new Vector3(0.3f, 0.3f, 0f);
                        var unit = slot.gameObject.AddComponent<TroopUnit>();
                        unit.troopIndex = i; unit.focusPoint = feet + Vector3.up * (m.height * 0.5f);
                    }
                }
                slot.gameObject.SetActive(false);
                result.Add(new KeyValuePair<int, List<GameObject>>(i, new List<GameObject> { slot.gameObject }));
            }

            if (Use2D)
            {
                // Sköll's island: top-left, always there. The Pack (troop 0) gathers around him as you buy it:
                // one wolf behind him, then one in front.
                var feet = new Vector3(ColX(0), RowY[0], 0);
                var isle = new GameObject("Skoll Island").transform; isle.SetParent(armyRoot, false);
                var plat = SpriteObj("Platform", isle, Art + "/UI2/platform.png", Vector3.zero, 9);
                if (plat.sprite != null)
                {
                    float sc = PlatformW * 1.1f / plat.sprite.bounds.size.x, scY = sc * PlatformSquash;
                    plat.transform.localScale = new Vector3(sc, scY, 1f);
                    plat.transform.localPosition = new Vector3(feet.x, feet.y - (plat.sprite.bounds.max.y - PlatformTopInset * plat.sprite.bounds.size.y) * scY, feet.z + 2f);
                }
                // Sköll leads (front, facing the sun); the wolves trail behind him so his face stays clear.
                // Just one Pack wolf, in front of Sköll (Nathan: no crowd).
                Body2D(isle, "char_skoll", 1.9f, feet + new Vector3(0.25f, 0, 0), 12, false);
                var wolfFront = Body2D(isle, "char_wolf", 0.9f, feet + new Vector3(-0.55f, -0.16f, -0.5f), 14, false);
                wolfFront.SetActive(false);
                result.Add(new KeyValuePair<int, List<GameObject>>(0, new List<GameObject> { wolfFront }));
                var box = isle.gameObject.AddComponent<BoxCollider>();
                box.center = feet + Vector3.up * 0.7f; box.size = new Vector3(PlatformW * 1.3f, 2.2f, 1f);
                var unit = isle.gameObject.AddComponent<TroopUnit>();
                unit.troopIndex = 0; unit.focusPoint = feet + Vector3.up * 0.8f;
            }
            else
            {
                var skollHolder = new GameObject("Skoll").transform; skollHolder.SetParent(armyRoot, false);
                var skoll = SpawnToon("SkollToon", "skoll_toon_idle", skollHolder, 2.6f, Vector3.zero);
                if (skoll != null) skoll.transform.localRotation = Quaternion.Euler(0, 150f, 0);
                var cz = Object.FindAnyObjectByType<CameraZoom>();
                if (cz != null) Set(cz, "bottomAnchor", skollHolder);
            }
            return result;
        }

        /// <summary>A drawn character standing with its feet at feetPos, breathing gently.</summary>
        static GameObject Body2D(Transform parent, string file, float height, Vector3 feetPos, int order, bool flip)
        {
            var holder = new GameObject(file).transform; holder.SetParent(parent, false);
            holder.localPosition = feetPos;
            var sr = SpriteObj("Sprite", holder, Art + "/UI2/" + file + ".png", Vector3.zero, order);
            if (sr.sprite != null)
            {
                float k = height / sr.sprite.bounds.size.y;
                sr.transform.localScale = Vector3.one * k;
                sr.transform.localPosition = new Vector3(0, -sr.sprite.bounds.min.y * k, 0);
                sr.flipX = flip;
            }
            holder.gameObject.AddComponent<IdleBob>();
            return holder.gameObject;
        }

        const float PlatformW = 2.1f;
        const float PlatformSquash = 0.75f;
        // Fraction of the platform image, from the top, where the grass surface is.
        const float PlatformTopInset = 0.2f;

        static GameObject SpawnToon(string folder, string clipFile, Transform parent, float height, Vector3 pos)
        {
            string dir = Art + "/Models/" + folder + "/";
            string path = dir + clipFile + ".fbx";
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null) { Debug.LogWarning("Missing model " + path); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            go.transform.localRotation = Quaternion.Euler(0, ToonYaw, 0);

            // Flat cartoon look: the painted texture on an unlit material.
            string matPath = dir + folder + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                var texGuid = AssetDatabase.FindAssets("t:Texture2D", new[] { dir.TrimEnd('/') }).FirstOrDefault();
                var tex = texGuid != null ? AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(texGuid)) : null;
                mat = new Material(Shader.Find("WorldEnder/ToonOutline"));
                if (tex != null) { mat.SetTexture("_BaseMap", tex); mat.mainTexture = tex; }
                AssetDatabase.CreateAsset(mat, matPath);
            }
            var toon = Shader.Find("WorldEnder/ToonOutline");
            if (toon != null && mat.shader != toon)
            {
                var t = mat.GetTexture("_BaseMap");
                mat.shader = toon; mat.SetTexture("_BaseMap", t);
            }
            if (mat.HasProperty("_OutlineWidth")) { mat.SetFloat("_OutlineWidth", 0.03f); mat.SetColor("_OutlineColor", new Color32(38, 20, 8, 255)); EditorUtility.SetDirty(mat); }
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var mats = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < mats.Length; i++) mats[i] = mat;
                r.sharedMaterials = mats;
                r.shadowCastingMode = ShadowCastingMode.Off;
                if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = true;
            }

            go.transform.localScale = Vector3.one;
            var b = CalcBounds(go);
            float s = b.size.y > 0.0001f ? height / b.size.y : 1f;
            go.transform.localScale = Vector3.one * s;
            b = CalcBounds(go);
            go.transform.position += new Vector3(pos.x - b.center.x, pos.y - b.min.y, pos.z - b.center.z);

            var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview"));
            var animator = go.GetComponent<Animator>();
            if (animator == null) animator = go.AddComponent<Animator>();
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            if (clip != null)
            {
                EnsureFolder(Art + "/Animators");
                string ctlPath = Art + "/Animators/" + clipFile + ".controller";
                var ctl = AssetDatabase.LoadAssetAtPath<AnimatorController>(ctlPath) ?? AnimatorController.CreateAnimatorControllerAtPathWithClip(ctlPath, clip);
                animator.runtimeAnimatorController = ctl;
            }
            // Desync identical clips so a squad doesn't move in lockstep.
            go.AddComponent<AnimOffset>();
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

        const float TabBarH = 200, ShopH = 820, DetailH = 700, UpRowH = 96, UpRowStep = 104;

        static void BuildUI(TroopRow rowPrefab, Flare gold, Flare wrath, TMP_Text tapPopup, Transform sun)
        {
            var canvasGo = new GameObject("UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.layer = 5;
            var canvas = canvasGo.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000; // UI always draws over the world, whatever mode the canvas is in
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand; // never smaller than 1080x1920: tall phones get extra height, tablets extra width
            var root = canvasGo.transform;
            string icons = Art + "/Icons/";

            // Tap anywhere (behind everything else)
            var tap = Stretch("TapArea", root);
            Img(tap, new Color(0, 0, 0, 0), false, true);
            tap.gameObject.AddComponent<TapArea>();

            var flares = Stretch("Flares", root);
            var spawner = flares.gameObject.AddComponent<FlareSpawner>();
            Set(spawner, "goldFlarePrefab", gold); Set(spawner, "wrathFlarePrefab", wrath);
            Set(spawner, "minInterval", 25f); Set(spawner, "maxInterval", 50f);

            var popups = Stretch("TapPopups", root);

            // ---- Minimal flat HUD (Nathan picked direction A, 9 Dec): translucent dark rounded boxes, plain white text.
            // Top-left: RAGNARÖK box with a slim health bar (like Space Clicker's Singularity panel)
            var sunBox = UIRect("SunBox", root, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -30), new Vector2(300, 112));
            Round(sunBox, HudDark);
            var sunT = Txt(UIRect("SunText", sunBox, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(24, -16), new Vector2(-48, 44)), "RAGNARÖK", 34, TextAlignmentOptions.TopLeft, Color.white, true);
            sunT.characterSpacing = 2;
            var sbar = UIRect("Bar", sunBox, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 24), new Vector2(-48, 18));
            SpriteImg(sbar, pillSprite, new Color(1, 1, 1, 0.16f));
            var sbFill = SpriteImg(Stretch("Fill", sbar), pillSprite, new Color(0.95f, 0.18f, 0.3f));
            sbFill.type = Image.Type.Filled; sbFill.fillMethod = Image.FillMethod.Horizontal; sbFill.fillOrigin = 0; sbFill.fillAmount = 1;

            // Top-centre: sun icon + Light, income underneath. No box.
            var lightRow = UIRect("LightRow", root, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -26), new Vector2(0, 104));
            var lrh = lightRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            lrh.childControlWidth = true; lrh.childControlHeight = true; lrh.childForceExpandWidth = false; lrh.childForceExpandHeight = false;
            lrh.childAlignment = TextAnchor.MiddleCenter; lrh.spacing = 14;
            lightRow.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            var sunIc = UIRect("SunIcon", lightRow, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(92, 92));
            SpriteImg(sunIc, sunIconSprite, Color.white, false);
            var sle = sunIc.gameObject.AddComponent<LayoutElement>(); sle.preferredWidth = 92; sle.preferredHeight = 92;
            var lightT = Txt(UIRect("LightText", lightRow, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(200, 104)), "0", 80, TextAlignmentOptions.Left, Color.white, true);
            Soft(lightT);
            var incomeT = Txt(UIRect("IncomeText", root, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -128), new Vector2(400, 50)), "0/s", 40, TextAlignmentOptions.Center, new Color(0.86f, 0.82f, 0.96f), true);
            Soft(incomeT);

            // Top-right: Embers and element points stacked in one dark box
            var res = UIRect("Resources", root, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -30), new Vector2(230, 136));
            Round(res, HudDark);
            var embersT = ResLine(res, "Embers", 0, icons + "tab_elements.png", new Color(1f, 0.5f, 0.2f));
            var elemT = ResLine(res, "ElementPts", 1, icons + "tab_shop.png", new Color(0.5f, 0.85f, 1f));

            // ---- Bottom bar: slim dark strip, white icons, gold underline on the open tab. No labels, no SOON tags.
            var tabs = UIRect("TabBar", root, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(0, TabBarH));
            var tabBg = tabs.gameObject.AddComponent<Image>(); tabBg.color = new Color(0, 0, 0, 0); tabBg.raycastTarget = true; // no strip: bubbles float on the world
            var hl = tabs.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.childControlWidth = true; hl.childControlHeight = true; hl.childForceExpandWidth = true; hl.childForceExpandHeight = true;
            hl.padding = new RectOffset(16, 16, 6, 22); hl.spacing = 0;
            var armyTab = Tab(tabs, "ARMY", icons + "tab_troops.png", true, new Color(0.5f, 0.46f, 0.82f));
            Tab(tabs, "TALENTS", icons + "tab_talents.png", false, new Color(0.88f, 0.5f, 0.16f));
            Tab(tabs, "ELEMENTS", icons + "tab_elements.png", false, new Color(1f, 0.42f, 0.12f));
            Tab(tabs, "SKÖLL", icons + "tab_skoll.png", false, new Color(0.46f, 0.42f, 0.72f));
            Tab(tabs, "RAGNARÖK", icons + "tab_ragnarok.png", false, new Color(0.96f, 0.68f, 0.08f));

            // ---- Army list above the tab bar: the same dark glass
            var shop = UIRect("ShopPanel", root, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, TabBarH + 12), new Vector2(-32, ShopH));
            SpriteImg(shop, cardSprite, Color.white, true, true);
            var title = Txt(UIRect("Title", shop, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -20), new Vector2(420, 60)), "ARMY", 42, TextAlignmentOptions.Center, Brown, true);
            title.characterSpacing = 6;
            var scrollRt = Stretch("Scroll", shop, 22, 22, 92, 30);
            var scroll = scrollRt.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false; scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 30;
            var viewport = Stretch("Viewport", scrollRt);
            viewport.gameObject.AddComponent<RectMask2D>();
            var vpImg = viewport.gameObject.AddComponent<Image>(); vpImg.color = new Color(0, 0, 0, 0.01f);
            var content = UIRect("Content", viewport, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(0, 0));
            var vlg = content.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 12; vlg.padding = new RectOffset(0, 0, 0, 8);
            vlg.childControlWidth = true; vlg.childForceExpandWidth = true; vlg.childControlHeight = true; vlg.childForceExpandHeight = false;
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>(); fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport; scroll.content = content;
            var shopComp = content.gameObject.AddComponent<TroopShop>();
            Set(shopComp, "rowPrefab", rowPrefab);

            // ---- Troop panel: opens when you tap a troop, hides when you tap away. Header + five upgrades (Nathan, like Space Clicker).
            var detail = UIRect("TroopPanel", root, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, TabBarH + 12), new Vector2(-32, DetailH));
            SpriteImg(detail, cardSprite, Color.white, true, true);
            var pRing = UIRect("Portrait", detail, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(26, -22), new Vector2(120, 120));
            SpriteImg(pRing, bubbleSprite, Color.white, false);
            var pIcon = UIRect("Icon", pRing, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(104, 104));
            var pIconImg = pIcon.gameObject.AddComponent<Image>(); pIconImg.preserveAspect = true; pIconImg.raycastTarget = false;
            var pName = Txt(UIRect("Name", detail, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(166, -30), new Vector2(-200, 54)), "Troop", 44, TextAlignmentOptions.TopLeft, Brown, true);
            var pIncome = Txt(UIRect("Income", detail, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(166, -88), new Vector2(-200, 44)), "0/s", 34, TextAlignmentOptions.TopLeft, LeafGreen, true);
            var kinds = new[] { UpgradeRow.Kind.Recruit, UpgradeRow.Kind.Strength, UpgradeRow.Kind.Fury, UpgradeRow.Kind.Sunbite, UpgradeRow.Kind.Awaken };
            var kIcons = new[] { Art + "/UI2/ui2_plus.png", icons + "tab_skoll.png", icons + "tab_elements.png", icons + "tab_ragnarok.png", icons + "tab_shop.png" };
            var kTints = new[] { Color.white, new Color(0.85f, 0.25f, 0.2f), new Color(1f, 0.45f, 0.12f), new Color(0.95f, 0.66f, 0.05f), new Color(0.6f, 0.4f, 0.95f) };
            var upRows = new UpgradeRow[kinds.Length];
            for (int k = 0; k < kinds.Length; k++)
            {
                var ur = UIRect(kinds[k].ToString(), detail, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -160 - k * UpRowStep), new Vector2(-44, UpRowH));
                SpriteImg(ur, cardRowSprite, Color.white);
                var ub = UIRect("IconBubble", ur, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(10, 0), new Vector2(80, 80));
                SpriteImg(ub, bubbleSprite, Color.white, false);
                var ui = UIRect("Icon", ub, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, k == 0 ? new Vector2(80, 80) : new Vector2(84, 84));
                SpriteImg(ui, LoadSprite(kIcons[k]), kTints[k], false);
                var un = Txt(UIRect("Name", ur, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(104, -10), new Vector2(-480, 42)), kinds[k].ToString(), 34, TextAlignmentOptions.TopLeft, Brown, true);
                var uinfo = Txt(UIRect("Info", ur, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(104, 12), new Vector2(-380, 34)), "", 24, TextAlignmentOptions.BottomLeft, BrownSoft, false);
                var ulv = Txt(UIRect("Level", ur, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-262, -12), new Vector2(130, 36)), "Lv 0", 26, TextAlignmentOptions.TopRight, BrownSoft, true);
                var ubtn = UIRect("Button", ur, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-10, 0), new Vector2(230, 80));
                var btn = FlatBtn(ubtn, "", 32, FlatGold, out var ucost);
                var ucoin = UIRect("Coin", ubtn, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(48, 48));
                SpriteImg(ucoin, sunIconSprite, Color.white, false);
                ucost.rectTransform.offsetMin = new Vector2(66, 6); ucost.rectTransform.offsetMax = new Vector2(-12, -6);
                ucost.enableAutoSizing = true; ucost.fontSizeMin = 18; ucost.fontSizeMax = 32;
                var row = ur.gameObject.AddComponent<UpgradeRow>();
                Set(row, "kind", (int)kinds[k]); Set(row, "nameText", un); Set(row, "infoText", uinfo); Set(row, "levelText", ulv);
                Set(row, "costText", ucost); Set(row, "costIcon", ucoin.gameObject); Set(row, "button", btn);
                upRows[k] = row;
            }
            var view = detail.gameObject.AddComponent<TroopPanelView>();
            Set(view, "icon", pIconImg); Set(view, "nameText", pName); Set(view, "incomeText", pIncome); Set(view, "rows", upRows);

            var panels = canvasGo.AddComponent<ArmyPanels>();
            Set(panels, "detailPanel", detail.gameObject);
            Set(panels, "detailView", view);
            Set(panels, "zoom", Object.FindAnyObjectByType<CameraZoom>());
            var armyBtn = armyTab.gameObject.AddComponent<Button>(); armyBtn.transition = Selectable.Transition.None;
            UnityEventTools.AddVoidPersistentListener(armyBtn.onClick, panels.HideAll);
            Object.DestroyImmediate(shop.gameObject); detail.gameObject.SetActive(false); // no list: tap each unit (Nathan, like Space Clicker)


            // ---- Keep the HUD inside the phone's safe area (notch / punch-hole camera / rounded corners)
            var safe = Stretch("SafeArea", root);
            safe.gameObject.AddComponent<SafeArea>();
            safe.SetSiblingIndex(tap.GetSiblingIndex() + 3); // above taps/flares/popups, below the rest
            foreach (var n in new[] { "SunBox", "LightRow", "IncomeText", "Resources", "TabBar", "TroopPanel" })
            {
                var c = root.Find(n);
                if (c != null) c.SetParent(safe, false);
            }

            // ---- Kill flash (on top, never blocks taps)
            var flashRt = Stretch("KillFlash", root);
            Img(flashRt, new Color(1f, 0.75f, 0.3f, 0.45f), false);
            var flash = flashRt.gameObject.AddComponent<CanvasGroup>(); flash.blocksRaycasts = false; flash.interactable = false; flash.alpha = 0;

            // ---- HUD + popups
            var hud = canvasGo.AddComponent<HUD>();
            // No popups or toasts: Nathan wants the screen clean. HUD skips them when unset.
            Set(hud, "healthFill", sbFill); // label stays "RAGNARÖK" (Nathan), bar = this sun's health
            Set(hud, "lightText", lightT); Set(hud, "incomeText", incomeT); Set(hud, "embersText", embersT); Set(hud, "elementPointsText", elemT);

            var fb = canvasGo.AddComponent<TapFeedback>();
            Set(fb, "popupPrefab", tapPopup); Set(fb, "popupParent", popups); Set(fb, "sun", sun); Set(fb, "killFlash", flash);
        }

        static TextMeshProUGUI Chip(Transform parent, string name, Vector2 anchor, Vector2 pos, string iconPath, Color tint)
        {
            var chip = UIRect(name + "Chip", parent, anchor, anchor, anchor, pos, new Vector2(240, 80));
            var bg = SpriteImg(chip, badgeSprite, Color.white); bg.pixelsPerUnitMultiplier = 1.2f;
            var ic = UIRect("Icon", chip, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(52, 52));
            SpriteImg(ic, LoadSprite(iconPath), tint, false);
            var t = Outline(Txt(UIRect("Value", chip, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero), "0", 36, TextAlignmentOptions.Right, Color.white, true), 0.25f);
            t.rectTransform.offsetMin = new Vector2(72, 0); t.rectTransform.offsetMax = new Vector2(-22, 0);
            return t;
        }

        static RectTransform Tab(Transform bar, string label, string iconPath, bool active, Color tint)
        {
            // Bubble button from direction B (Nathan liked A + B): cream circle, dark outline, coloured icon; the open tab has a gold ring.
            var cell = UIRect(label, bar, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var hit = cell.gameObject.AddComponent<Image>(); hit.color = new Color(0, 0, 0, 0); hit.raycastTarget = true;
            float d = active ? 172 : 150;
            var b = UIRect("Bubble", cell, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(d, d));
            SpriteImg(b, active ? bubbleOnSprite : bubbleSprite, Color.white, false);
            var sh = b.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0.15f, 0.05f, 0.1f, 0.35f); sh.effectDistance = new Vector2(0, -6);
            var ic = UIRect("Icon", b, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 2), new Vector2(d * 0.95f, d * 0.95f));
            SpriteImg(ic, LoadSprite(iconPath), tint, false);
            return cell;
        }

        static GameObject Popup(Transform root, string name, HUD hud, string title, out TextMeshProUGUI text)
        {
            var blocker = Stretch(name, root);
            Img(blocker, new Color(0, 0, 0, 0.6f), false, true);
            var panel = UIRect("Panel", blocker, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 120), new Vector2(900, 620));
            SpriteImg(panel, bigPanelSprite, Color.white, true, true);
            var titleT = Outline(Txt(UIRect("Title", panel, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -18), new Vector2(420, 70)), title, 32, TextAlignmentOptions.Center, Gold, true), 0.3f);
            titleT.enableAutoSizing = true; titleT.fontSizeMin = 20; titleT.fontSizeMax = 34;
            text = Outline(Txt(UIRect("Text", panel, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(0, 30), new Vector2(-120, -300)), "", 42, TextAlignmentOptions.Center, Color.white, true));
            text.textWrappingMode = TextWrappingModes.Normal;
            var btnRt = UIRect("Close", panel, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 54), new Vector2(380, 120));
            var btn = Btn(btnRt, "HUNT ON", 40, out _);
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
