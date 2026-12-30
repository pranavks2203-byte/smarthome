using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace SmartWardrobe.EditorTools
{
    /// <summary>
    /// Lays out the home screen (approved white design) on a 1280 x 800 grid.
    /// The left column has a fixed width; the right side and the list grow with the screen.
    /// </summary>
    public static partial class HomeScreenBuilder
    {
        const string Art = TabletAppBuilder.Root + "/Art/";
        const string FontFolder = TabletAppBuilder.Root + "/Fonts/";
        const float Side = 28f, LeftX = 24f, LeftWidth = 400f, Split = 448f, RightX = 472f, Top = 98f, Bottom = 26f;

        static Font regular, medium, semi, bold;
        static Material frosted, seeThrough;

        // ---------- files ----------

        /// <summary>Import settings for the artwork, read from the file names made by make_art.py.</summary>
        static void PrepareArt()
        {
            foreach (var file in Directory.GetFiles(Art, "*.png"))
            {
                string path = file.Replace('\\', '/');
                string name = Path.GetFileNameWithoutExtension(path);
                var imp = (TextureImporter)AssetImporter.GetAtPath(path);
                if (imp == null) throw new Exception("Unity has not loaded " + path + " yet. Try again in a moment.");
                bool picture = name.StartsWith("bg_");
                int cut = name.LastIndexOf("_b", StringComparison.Ordinal);
                int border = !picture && cut >= 0 && int.TryParse(name.Substring(cut + 2), out int b) ? b : 0;
                float ppu = name == "shadow_b46" ? 100f : 300f;

                if (imp.userData == "v1" ) continue;
                imp.textureType = picture ? TextureImporterType.Default : TextureImporterType.Sprite;
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.mipmapEnabled = !picture && border == 0;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.npotScale = TextureImporterNPOTScale.None;
                imp.maxTextureSize = 4096;
                if (!picture)
                {
                    imp.alphaIsTransparency = true;
                    imp.spriteImportMode = SpriteImportMode.Single;
                    imp.spritePixelsPerUnit = ppu;
                    imp.spriteBorder = new Vector4(border, border, border, border);
                    var s = new TextureImporterSettings();
                    imp.ReadTextureSettings(s);
                    s.spriteMeshType = SpriteMeshType.FullRect;
                    imp.SetTextureSettings(s);
                }
                imp.userData = "v1";
                imp.SaveAndReimport();
            }
        }

        static T Need<T>(string path) where T : UnityEngine.Object
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a == null) throw new Exception("Missing file: " + path);
            return a;
        }

        static Sprite Pic(string name) => Need<Sprite>(Art + name + ".png");

        // ---------- small building blocks ----------

        static RectTransform Node(string name, Transform parent, params Type[] parts)
        {
            var go = new GameObject(name, typeof(RectTransform));
            foreach (var p in parts) go.AddComponent(p);
            var r = go.GetComponent<RectTransform>();
            r.SetParent(parent, false);
            return r;
        }

        /// <summary>Fixed box, measured from the top left of its parent.</summary>
        static RectTransform At(RectTransform r, float x, float y, float w, float h)
        {
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
            r.anchoredPosition = new Vector2(x, -y);
            r.sizeDelta = new Vector2(w, h);
            return r;
        }

        /// <summary>Fixed box, measured from the top right of its parent.</summary>
        static RectTransform AtRight(RectTransform r, float fromRight, float y, float w, float h)
        {
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(1f, 1f);
            r.anchoredPosition = new Vector2(-fromRight, -y);
            r.sizeDelta = new Vector2(w, h);
            return r;
        }

        /// <summary>Fills its parent, minus these margins.</summary>
        static RectTransform Fill(RectTransform r, float left = 0f, float top = 0f, float right = 0f, float bottom = 0f)
        {
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(left, bottom); r.offsetMax = new Vector2(-right, -top);
            return r;
        }

        static Image Box(string name, Transform parent, string sprite, Color colour, bool touch = false)
        {
            var i = Node(name, parent, typeof(Image)).GetComponent<Image>();
            i.sprite = Pic(sprite);
            i.type = i.sprite.border.x > 0f ? Image.Type.Sliced : Image.Type.Simple;
            i.color = colour;
            i.raycastTarget = touch;
            return i;
        }

        static Text Label(string name, Transform parent, string text, Font font, int size, Color colour, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var t = Node(name, parent, typeof(Text)).GetComponent<Text>();
            t.text = text; t.font = font; t.fontSize = size; t.color = colour; t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        static Button Touch(Image box)
        {
            box.raycastTarget = true;
            var b = box.gameObject.AddComponent<Button>();
            b.targetGraphic = box;
            var c = b.colors;
            c.highlightedColor = new Color(0.94f, 0.94f, 0.94f, 1f);
            c.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1f);
            c.selectedColor = Color.white;
            c.disabledColor = Color.white;
            c.fadeDuration = 0.08f;
            b.colors = c;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            return b;
        }

        static void Shadow(Transform parent)
        {
            var s = Box("Shadow", parent, "shadow_b46", AppColours.Shade);
            Fill(s.rectTransform, -26f, -14f, -26f, -38f);
        }

        /// <summary>Frosted glass panel. Returns the area to put things in.</summary>
        static RectTransform Glass(string name, Transform parent)
        {
            var root = Node(name, parent);
            Shadow(root);
            var body = Box("Glass", root, "box16_b54", Color.white, true);
            body.material = frosted;
            Fill(body.rectTransform);
            Fill(Box("Edge", root, "line16_1_b54", AppColours.Edge).rectTransform);
            return root;
        }

        // ---------- the screen ----------

        public static void Build(TabletApp app, MannequinStage stage)
        {
            PrepareArt();
            regular = Need<Font>(FontFolder + "DMSans-Regular.ttf"); medium = Need<Font>(FontFolder + "DMSans-Medium.ttf");
            semi = Need<Font>(FontFolder + "DMSans-SemiBold.ttf"); bold = Need<Font>(FontFolder + "DMSans-Bold.ttf");
            seeThrough = TabletAppBuilder.Mat("Stage Image", "SmartWardrobe/Stage Image");
            frosted = TabletAppBuilder.Mat("Frosted Panel", "SmartWardrobe/Frosted Panel");
            frosted.SetTexture("_Blurred", Need<Texture2D>(Art + "bg_water_blurred.png"));

            var canvasGo = new GameObject("Screen", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(FrostedScreen));
            canvasGo.transform.SetParent(app.transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 800f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;      // always shows at least 1280 x 800
            scaler.dynamicPixelsPerUnit = 2f;
            canvasGo.GetComponent<FrostedScreen>().panelMaterial = frosted;
            var screen = canvasGo.transform;

            var back = Node("Background", screen, typeof(RawImage)).GetComponent<RawImage>();
            back.texture = Need<Texture2D>(Art + "bg_water.png");
            back.raycastTarget = false;
            Fill(back.rectTransform);

            var leftSide = Node("Mannequin side", screen, typeof(Image)).GetComponent<Image>();
            leftSide.color = AppColours.LeftSide;
            leftSide.raycastTarget = false;
            leftSide.rectTransform.anchorMin = Vector2.zero; leftSide.rectTransform.anchorMax = new Vector2(0f, 1f);
            leftSide.rectTransform.offsetMin = Vector2.zero; leftSide.rectTransform.offsetMax = new Vector2(Split, 0f);

            Header(app, screen);
            Mannequin(app, stage, screen);
            Banner(app, screen);
            Clothes(app, screen);
            app.homeParts = new[] { screen.Find("Add a garment").gameObject, screen.Find("My clothes").gameObject };
            AddFlow(app, screen);
            InfoPage(app, screen);
            Message(app, screen);
        }

        static void Header(TabletApp app, Transform screen)
        {
            At(Box("Logo", screen, "icon_hanger", AppColours.Ink).rectTransform, LeftX, 36f, 34f, 30f);
            At(Label("App name", screen, "Smart Wardrobe", bold, 20, AppColours.Ink).rectTransform, LeftX + 45f, 28f, 240f, 48f);

            var tabs = Box("Tabs", screen, "box10_b36", AppColours.Groove).rectTransform;
            At(tabs, RightX, 25f, 238f, 54f);
            var clothes = Box("My Clothes", tabs, "box8_b30", AppColours.Ink);
            At(clothes.rectTransform, 4f, 4f, 130f, 46f);
            Fill(Label("Text", clothes.transform, "My Clothes", semi, 15, AppColours.Paper, TextAnchor.MiddleCenter).rectTransform);
            var tryOn = Box("Try On", tabs, "box8_b30", new Color(1f, 1f, 1f, 0f));
            At(tryOn.rectTransform, 134f, 4f, 100f, 46f);
            Fill(Label("Text", tryOn.transform, "Try On", semi, 15, AppColours.InkSoft, TextAnchor.MiddleCenter).rectTransform);
            app.tryOnTab = Touch(tryOn);

            app.summary = Label("Summary", screen, "", medium, 14, AppColours.InkSoft, TextAnchor.MiddleRight);
            AtRight(app.summary.rectTransform, Side, 28f, 300f, 48f);
        }

        static void Mannequin(TabletApp app, MannequinStage stage, Transform screen)
        {
            var view = Node("Mannequin View", screen, typeof(RawImage), typeof(StageView));
            view.anchorMin = new Vector2(0f, 0f); view.anchorMax = new Vector2(0f, 1f); view.pivot = new Vector2(0f, 0.5f);
            view.offsetMin = new Vector2(LeftX, 122f); view.offsetMax = new Vector2(LeftX + LeftWidth, -84f);
            var image = view.GetComponent<RawImage>();
            image.material = seeThrough;
            image.color = new Color(1f, 1f, 1f, 0f);                            // shown once the app runs
            view.GetComponent<StageView>().stage = stage;

            var panel = Glass("Outfit", screen);
            panel.anchorMin = panel.anchorMax = panel.pivot = Vector2.zero;
            panel.anchoredPosition = new Vector2(LeftX, Bottom);
            panel.sizeDelta = new Vector2(LeftWidth, 108f);

            At(Label("Turn", panel, "Turn", medium, 13, AppColours.InkSoft).rectTransform, 20f, 10f, 40f, 28f);
            app.turnSlider = TurnSlider(panel);

            app.outfit = Label("Outfit names", panel, "", semi, 15, AppColours.Ink);
            At(app.outfit.rectTransform, 20f, 43f, 170f, 50f);
            app.outfit.horizontalOverflow = HorizontalWrapMode.Wrap;
            app.outfit.verticalOverflow = VerticalWrapMode.Truncate;
            app.outfit.resizeTextForBestFit = true; app.outfit.resizeTextMinSize = 11; app.outfit.resizeTextMaxSize = 15;
            app.infoBox = Box("Info", panel, "box10_b36", AppColours.White);
            AtRight(app.infoBox.rectTransform, 14f + 120f + 8f, 43f, 62f, 50f);
            app.infoLabel = Label("Text", app.infoBox.transform, "Info", bold, 15, AppColours.Ink, TextAnchor.MiddleCenter);
            Fill(app.infoLabel.rectTransform);
            app.infoButton = Touch(app.infoBox);
            app.wearBox = Box("Wear", panel, "box10_b36", AppColours.Ink);
            AtRight(app.wearBox.rectTransform, 14f, 43f, 120f, 50f);
            app.wearLabel = Label("Text", app.wearBox.transform, "Wear this", bold, 15, AppColours.Paper, TextAnchor.MiddleCenter);
            Fill(app.wearLabel.rectTransform);
            app.wearButton = Touch(app.wearBox);
        }

        static Slider TurnSlider(RectTransform panel)
        {
            var root = Node("Turn slider", panel, typeof(Slider));
            At(root, 66f, 10f, LeftWidth - 66f - 20f, 28f);
            var catcher = root.gameObject.AddComponent<Image>();                // whole strip reacts to touch
            catcher.color = new Color(1f, 1f, 1f, 0f);

            var line = Node("Line", root, typeof(Image));
            line.GetComponent<Image>().color = AppColours.Line;
            line.GetComponent<Image>().raycastTarget = false;
            line.anchorMin = new Vector2(0f, 0.5f); line.anchorMax = new Vector2(1f, 0.5f);
            line.offsetMin = new Vector2(12f, -1.5f); line.offsetMax = new Vector2(-12f, 1.5f);

            var area = Fill(Node("Handle area", root), 12f, 0f, 12f, 0f);
            var knob = Box("Knob", area, "circle", AppColours.Light, true);
            knob.rectTransform.sizeDelta = new Vector2(24f, 0f);
            knob.preserveAspect = true;
            var dot = Box("Dot", knob.transform, "circle", AppColours.Ink);
            dot.rectTransform.anchorMin = dot.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            dot.rectTransform.sizeDelta = new Vector2(17f, 17f);

            var s = root.GetComponent<Slider>();
            s.handleRect = knob.rectTransform;
            s.targetGraphic = knob;
            s.minValue = -180f; s.maxValue = 180f; s.value = 0f;
            s.navigation = new Navigation { mode = Navigation.Mode.None };
            return s;
        }

        static void Banner(TabletApp app, Transform screen)
        {
            var root = Node("Add a garment", screen);
            root.anchorMin = new Vector2(0f, 1f); root.anchorMax = new Vector2(1f, 1f); root.pivot = new Vector2(0.5f, 1f);
            root.offsetMin = new Vector2(RightX, -(Top + 148f)); root.offsetMax = new Vector2(-Side, -Top);
            Shadow(root);
            var body = Box("Box", root, "box16_b54", Color.white, true);
            Fill(body.rectTransform);
            body.gameObject.AddComponent<ColourBlend>().Set(AppColours.BannerLeft, AppColours.BannerRight, false);

            AtRight(Box("Lens", root, "lens", Color.white).rectTransform, 0f, 0f, 330f, 148f);
            var pic = Node("Example", root, typeof(RawImage)).GetComponent<RawImage>();
            AtRight(pic.rectTransform, 81f, 21f, 106f, 106f);
            pic.material = seeThrough; pic.raycastTarget = false; pic.color = new Color(1f, 1f, 1f, 0f);
            app.bannerPicture = pic;

            At(Label("Title", root, "Add a garment", bold, 25, AppColours.Paper).rectTransform, 26f, 17f, 400f, 30f);
            At(Label("How", root, "Lay it flat, photograph the front and the back.", regular, 14, AppColours.PaperSoft).rectTransform, 26f, 51f, 400f, 20f);

            var cam = Box("Open camera", root, "box10_b36", AppColours.Light);
            At(cam.rectTransform, 26f, 87f, 168f, 46f);
            At(Box("Icon", cam.transform, "icon_camera", AppColours.Ink).rectTransform, 15f, 11f, 24f, 24f);
            At(Label("Text", cam.transform, "Open camera", bold, 15, AppColours.Ink).rectTransform, 49f, 0f, 110f, 46f);
            app.cameraButton = Touch(cam);

            var photos = Box("Choose photos", root, "box10_b36", new Color(1f, 1f, 1f, 0.02f));
            At(photos.rectTransform, 204f, 87f, 148f, 46f);
            Fill(Box("Outline", photos.transform, "line10_1_b36", new Color(1f, 1f, 1f, 0.25f)).rectTransform);
            Fill(Label("Text", photos.transform, "Choose photos", semi, 15, AppColours.Paper, TextAnchor.MiddleCenter).rectTransform);
            app.photosButton = Touch(photos);
        }

        static void Clothes(TabletApp app, Transform screen)
        {
            var panel = Fill(Glass("My clothes", screen), RightX, Top + 164f, Side, Bottom);
            At(Label("Title", panel, "My Clothes", bold, 22, AppColours.Ink).rectTransform, 20f, 14f, 140f, 44f);

            // filters
            string[] names = { "All", "T-shirts", "Long-sleeve", "Shorts" };
            float[] widths = { 50f, 88f, 116f, 78f };
            app.filters = new TabletApp.Chip[names.Length];
            float x = 162f;
            for (int i = 0; i < names.Length; i++)
            {
                var box = Box("Filter " + names[i], panel, "pill_b57", AppColours.White);
                At(box.rectTransform, x, 17f, widths[i], 38f);
                var text = Label("Text", box.transform, names[i], semi, 14, AppColours.InkSoft, TextAnchor.MiddleCenter);
                Fill(text.rectTransform);
                app.filters[i] = new TabletApp.Chip { button = Touch(box), box = box, label = text };
                x += widths[i] + 8f;
            }

            // sort
            var sort = Box("Sort", panel, "pill_b57", new Color(1f, 1f, 1f, 0f));
            AtRight(sort.rectTransform, 14f, 14f, 100f, 44f);
            app.sortLabel = Label("Text", sort.transform, "Newest", semi, 14, AppColours.Ink, TextAnchor.MiddleRight);
            Fill(app.sortLabel.rectTransform, 0f, 0f, 26f, 0f);
            AtRight(Box("Arrow", sort.transform, "icon_down", AppColours.Ink).rectTransform, 6f, 15f, 14f, 14f);
            app.sortButton = Touch(sort);

            // list that scrolls when there are many garments
            var scroll = Fill(Node("List", panel, typeof(Image), typeof(ScrollRect), typeof(RectMask2D)), 18f, 70f, 18f, 8f);
            scroll.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0f);
            var content = Node("Garments", scroll, typeof(GridLayoutGroup), typeof(ContentSizeFitter));
            content.anchorMin = new Vector2(0f, 1f); content.anchorMax = Vector2.one; content.pivot = new Vector2(0.5f, 1f);
            content.offsetMin = Vector2.zero; content.offsetMax = Vector2.zero;
            var grid = content.GetComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(138f, 208f);
            grid.spacing = new Vector2(12f, 10f);
            grid.padding = new RectOffset(2, 2, 2, 6);
            content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var sr = scroll.GetComponent<ScrollRect>();
            sr.content = content; sr.viewport = scroll;
            sr.horizontal = false; sr.movementType = ScrollRect.MovementType.Elastic; sr.scrollSensitivity = 30f;
            app.list = content;
            app.cardTemplate = Card(panel);

            SortMenu(app, screen);
        }

        static GarmentCard Card(Transform parent)
        {
            var root = Node("Card template", parent, typeof(Image), typeof(GarmentCard));
            At(root, 20f, 72f, 138f, 208f);
            var hit = root.GetComponent<Image>();
            hit.color = new Color(1f, 1f, 1f, 0f);
            var c = root.GetComponent<GarmentCard>();
            c.button = Touch(hit);

            var tile = Box("Tile", root, "box10_b36", Color.white);
            At(tile.rectTransform, 0f, 0f, 138f, 160f);
            c.tile = tile.gameObject.AddComponent<ColourBlend>();
            c.tile.Set(AppColours.TileTop, AppColours.TileBottom);
            c.button.targetGraphic = tile;                                       // the tile reacts when touched
            Fill(Box("Rim", tile.transform, "line10_1_b36", AppColours.Edge).rectTransform);

            c.picture = Node("Picture", tile.transform, typeof(RawImage)).GetComponent<RawImage>();
            At(c.picture.rectTransform, 5f, 16f, 128f, 128f);
            c.picture.material = seeThrough;
            c.picture.raycastTarget = false;

            c.veil = Box("Dark layer", tile.transform, "box10_b36", AppColours.VeilBasket);
            Fill(c.veil.rectTransform);
            c.basketIcon = Pic("icon_basket"); c.washerIcon = Pic("icon_washer");
            c.veilIcon = Box("Icon", c.veil.transform, "icon_basket", AppColours.Paper);
            At(c.veilIcon.rectTransform, 52f, 63f, 34f, 34f);

            c.ring = Box("On the mannequin", tile.transform, "line10_2_b36", AppColours.Ink);
            Fill(c.ring.rectTransform);

            c.title = Label("Name", root, "Garment name", semi, 14, AppColours.Ink, TextAnchor.UpperLeft);
            At(c.title.rectTransform, 1f, 166f, 137f, 20f);
            c.dot = Box("Dot", root, "circle", AppColours.DotCloset);
            At(c.dot.rectTransform, 1f, 193f, 8f, 8f);
            c.status = Label("Status", root, "In closet", regular, 13, AppColours.InkSoft);
            At(c.status.rectTransform, 15f, 187f, 110f, 20f);
            root.gameObject.SetActive(false);
            return c;
        }

        static void SortMenu(TabletApp app, Transform screen)
        {
            var closer = Node("Close sort menu", screen, typeof(Image));        // touching anywhere else closes it
            Fill(closer);
            closer.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0f);
            app.sortCloser = Touch(closer.GetComponent<Image>());

            var menu = Node("Sort menu", screen);
            AtRight(menu, Side + 20f, Top + 164f + 16f + 44f, 206f, 218f);
            Shadow(menu);
            Fill(Box("Box", menu, "box10_b36", new Color32(255, 255, 255, 255), true).rectTransform);
            string[] names = { "Newest first", "Name", "Status", "Type" };
            app.sortOptions = new Button[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                var o = Box(names[i], menu, "box8_b30", new Color32(255, 255, 255, 255));
                At(o.rectTransform, 5f, 5f + i * 42f, 196f, 40f);
                Fill(Label("Text", o.transform, names[i], semi, 14, AppColours.Ink).rectTransform, 12f);
                app.sortOptions[i] = Touch(o);
            }
            At(Label("Later", menu, "Material (coming later)", regular, 13, new Color32(92, 104, 117, 255)).rectTransform, 17f, 173f, 180f, 40f);
            app.sortMenu = menu.gameObject;
            closer.gameObject.SetActive(false);
            menu.gameObject.SetActive(false);
        }

        static void Message(TabletApp app, Transform screen)
        {
            var root = Node("Message", screen, typeof(CanvasGroup), typeof(Toast));
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 0f);
            root.anchoredPosition = new Vector2(0f, 40f);
            root.sizeDelta = new Vector2(560f, 50f);
            var g = root.GetComponent<CanvasGroup>();
            g.alpha = 0f; g.blocksRaycasts = false; g.interactable = false;
            Fill(Box("Box", root, "box10_b36", new Color32(21, 26, 32, 245)).rectTransform);
            var t = root.GetComponent<Toast>();
            t.label = Label("Text", root, "", medium, 15, AppColours.Paper, TextAnchor.MiddleCenter);
            t.label.horizontalOverflow = HorizontalWrapMode.Wrap;
            Fill(t.label.rectTransform, 22f, 0f, 22f, 0f);
            app.toast = t;
        }

        // ---------- testing without the VR room ----------

        [MenuItem("Smart Wardrobe/Test: Put Two Garments In The Laundry", priority = 20)]
        static void TestLaundry()
        {
            WardrobeState.Set("TS_002", WardrobeState.Basket);
            WardrobeState.Set("LS_003", WardrobeState.Washer);
        }

        [MenuItem("Smart Wardrobe/Test: Everything Back In The Closet", priority = 21)]
        static void TestCloset()
        {
            foreach (var id in Directory.GetFiles(TabletAppBuilder.GarmentFolder, "*.json").Select(Path.GetFileNameWithoutExtension))
                WardrobeState.Set(id, WardrobeState.Closet);
        }

        // these press the app's own buttons while it runs

        [MenuItem("Smart Wardrobe/Test: Press Info", priority = 22)]
        static void PressInfo() => Press(app => app.infoButton);

        [MenuItem("Smart Wardrobe/Test: Press Bottom On The Info Page", priority = 23)]
        static void PressBottom() => Press(app => app.info.layerButtons[1]);

        [MenuItem("Smart Wardrobe/Test: Press Open Camera", priority = 24)]
        static void PressCamera() => Press(app => app.cameraButton);

        static void Press(Func<TabletApp, Button> which)
        {
            if (!EditorApplication.isPlaying) { Debug.Log("[Smart Wardrobe] Press Play first."); return; }
            foreach (var app in UnityEngine.Object.FindObjectsByType<TabletApp>(FindObjectsSortMode.None)) which(app).onClick.Invoke();
        }

        [MenuItem("Smart Wardrobe/Demo: Add Sample History", priority = 40)]
        static void AddSampleHistory()
        {
            WardrobeHistory.AddSamples(Directory.GetFiles(TabletAppBuilder.GarmentFolder, "*.json").Select(Path.GetFileNameWithoutExtension), DateTime.Now);
            Debug.Log("[Smart Wardrobe] Sample history added. The Info page marks it as sample data.");
        }

        [MenuItem("Smart Wardrobe/Demo: Remove Sample History", priority = 41)]
        static void RemoveSampleHistory()
        {
            WardrobeHistory.RemoveSamples();
            Debug.Log("[Smart Wardrobe] Sample history removed. Your real history is untouched.");
        }
    }
}
