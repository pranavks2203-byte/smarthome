using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace SmartWardrobe.EditorTools
{
    /// <summary>The "add a garment" screens. They take the place of the banner and the clothes; the mannequin stays visible.</summary>
    public static partial class HomeScreenBuilder
    {
        static void AddFlow(TabletApp app, Transform screen)
        {
            var panel = Fill(Node("Add garment screens", screen), RightX, Top, Side, Bottom);      // straight on the white
            var f = panel.gameObject.AddComponent<AddGarmentFlow>();
            app.addFlow = f;

            f.title = Label("Title", panel, "What are you adding?", bold, 28, AppColours.Ink);
            At(f.title.rectTransform, 0f, 4f, 600f, 34f);
            f.subtitle = Label("Subtitle", panel, "Pick the kind of garment.", regular, 15, AppColours.InkSoft);
            At(f.subtitle.rectTransform, 0f, 40f, 600f, 22f);
            var close = Box("Close", panel, "box10_b36", AppColours.Card);
            AtRight(close.rectTransform, 0f, 6f, 48f, 48f);
            At(Box("Icon", close.transform, "icon_close", AppColours.Ink).rectTransform, 12f, 12f, 24f, 24f);
            f.closeButton = Touch(close);

            var pages = new[] { "Type", "Photos", "Working", "Details", "Not found" }
                .Select(n => Fill(Node(n, panel), 0f, 88f, 0f, 0f)).ToArray();
            f.pages = pages.Select(p => p.gameObject).ToArray();
            TypePage(f, pages[0]);
            PhotoPage(f, pages[1]);
            WorkPage(f, pages[2]);
            DetailsPage(f, pages[3]);
            OfflinePage(f, pages[4]);
            for (int i = 1; i < pages.Length; i++) pages[i].gameObject.SetActive(false);
            panel.gameObject.SetActive(false);
        }

        /// <summary>A block of fixed width in the middle of the page, so wide screens look fine too.</summary>
        static RectTransform Middle(RectTransform page, float width)
        {
            var r = Node("Middle", page);
            r.anchorMin = new Vector2(0.5f, 0f); r.anchorMax = new Vector2(0.5f, 1f); r.pivot = new Vector2(0.5f, 1f);
            r.offsetMin = new Vector2(-width / 2f, 0f); r.offsetMax = new Vector2(width / 2f, 0f);
            return r;
        }

        static RectTransform Centre(RectTransform r, float w, float h)
        {
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = Vector2.zero;
            r.sizeDelta = new Vector2(w, h);
            return r;
        }

        /// <summary>Dark button with text.</summary>
        static Image MainButton(string name, Transform parent, string text, out Text label)
        {
            var box = Box(name, parent, "box10_b36", AppColours.Ink);
            label = Label("Text", box.transform, text, bold, 15, AppColours.Paper, TextAnchor.MiddleCenter);
            Fill(label.rectTransform);
            return box;
        }

        /// <summary>Quiet button with an outline.</summary>
        static Image QuietButton(string name, Transform parent, string text)
        {
            var box = Box(name, parent, "box10_b36", AppColours.White);
            Fill(Box("Outline", box.transform, "line10_1_b36", AppColours.Line).rectTransform);
            Fill(Label("Text", box.transform, text, semi, 15, AppColours.Ink, TextAnchor.MiddleCenter).rectTransform);
            return box;
        }

        static RawImage Picture(string name, Transform parent)
        {
            var p = Node(name, parent, typeof(RawImage)).GetComponent<RawImage>();
            p.raycastTarget = false;
            p.color = new Color(1f, 1f, 1f, 0f);
            return p;
        }

        // ---------- 1. what is it ----------

        static void TypePage(AddGarmentFlow f, RectTransform page)
        {
            var mid = Middle(page, 780f);
            string[] names = { "T-shirt", "Long-sleeve", "Shorts" };                // same order as GarmentKind
            f.typeButtons = new Button[names.Length];
            f.typePictures = new RawImage[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                var tile = Box(names[i], mid, "box10_b36", Color.white);
                At(tile.rectTransform, i * 267f, 0f, 246f, 306f);
                tile.gameObject.AddComponent<ColourBlend>().Set(AppColours.Card, AppColours.Card);
                var pic = Picture("Picture", tile.transform);
                At(pic.rectTransform, 13f, 16f, 220f, 220f);
                pic.material = seeThrough;
                f.typePictures[i] = pic;
                At(Label("Name", tile.transform, names[i], bold, 19, AppColours.Ink, TextAnchor.MiddleCenter).rectTransform, 0f, 248f, 246f, 40f);
                f.typeButtons[i] = Touch(tile);
            }

            At(Label("How", mid, "For a good result", bold, 17, AppColours.Ink).rectTransform, 2f, 330f, 400f, 28f);
            string[] tips = { "Lay it flat and smooth out the folds", "Use a plain background in a different colour", "Keep the whole garment in the picture, from straight above" };
            for (int i = 0; i < tips.Length; i++)
            {
                At(Box("Tick", mid, "icon_check", AppColours.DotCloset).rectTransform, 2f, 371f + i * 34f, 20f, 20f);
                At(Label("Tip", mid, tips[i], regular, 15, AppColours.InkSoft).rectTransform, 32f, 367f + i * 34f, 600f, 28f);
            }
        }

        // ---------- 2. photos ----------

        static void PhotoPage(AddGarmentFlow f, RectTransform page)
        {
            const float slots = 156f, controls = 96f;
            var dark = Fill(Box("Camera", page, "box16_b54", new Color32(21, 26, 32, 255), true).rectTransform, 0f, 0f, slots + 16f, controls);
            var frame = Fill(Node("Frame", dark, typeof(RectMask2D), typeof(GarmentCamera)), 8f, 8f, 8f, 8f);
            f.cam = frame.GetComponent<GarmentCamera>();
            f.cam.frame = frame;
            f.cam.view = Picture("Live picture", frame);
            Centre(f.cam.view.rectTransform, 100f, 100f);
            f.guides = new[] { Pic("guide_tshirt"), Pic("guide_longsleeve"), Pic("guide_shorts") };
            f.guide = Box("Outline", frame, "guide_tshirt", Color.white);
            Centre(f.guide.rectTransform, 300f, 300f);
            f.noCamera = Label("No camera", frame, "Starting the camera...", medium, 16, AppColours.PaperSoft, TextAnchor.MiddleCenter);
            Fill(f.noCamera.rectTransform);

            var tip = Box("Tip", dark, "box10_b36", new Color32(21, 26, 32, 225));
            tip.rectTransform.anchorMin = tip.rectTransform.anchorMax = tip.rectTransform.pivot = new Vector2(0.5f, 1f);
            tip.rectTransform.anchoredPosition = new Vector2(0f, -16f);
            tip.rectTransform.sizeDelta = new Vector2(392f, 40f);
            f.tipBox = tip.gameObject;
            f.goodIcon = Pic("icon_check"); f.alertIcon = Pic("icon_alert");
            f.tipIcon = Box("Icon", tip.transform, "icon_check", AppColours.Paper);
            At(f.tipIcon.rectTransform, 12f, 10f, 20f, 20f);
            f.tip = Label("Text", tip.transform, "", medium, 15, AppColours.Paper);
            Fill(f.tip.rectTransform, 42f, 0f, 10f, 0f);

            // under the camera: choose a photo, take the photo, other camera
            var row = Node("Controls", page);
            row.anchorMin = Vector2.zero; row.anchorMax = new Vector2(1f, 0f); row.pivot = Vector2.zero;
            row.offsetMin = Vector2.zero; row.offsetMax = new Vector2(-(slots + 16f), controls - 14f);
            var choose = QuietButton("Choose photo", row, "");
            At(choose.rectTransform, 0f, 16f, 158f, 50f);
            At(Box("Icon", choose.transform, "icon_photos", AppColours.Ink).rectTransform, 12f, 11f, 28f, 28f);
            At(Label("Words", choose.transform, "Choose photo", semi, 15, AppColours.Ink).rectTransform, 48f, 0f, 106f, 50f);
            f.chooseButton = Touch(choose);
            var shutter = Box("Take photo", row, "shutter", AppColours.Ink);
            Centre(shutter.rectTransform, 76f, 76f);
            f.shutter = Touch(shutter);
            var fade = f.shutter.colors; fade.disabledColor = new Color(1f, 1f, 1f, 0.35f); f.shutter.colors = fade;
            var flip = Box("Other camera", row, "box10_b36", AppColours.Card);
            AtRight(flip.rectTransform, 0f, 16f, 50f, 50f);
            At(Box("Icon", flip.transform, "icon_flip", AppColours.Ink).rectTransform, 11f, 11f, 28f, 28f);
            f.switchCamera = Touch(flip);

            // right: the two photos and the make button
            f.slots = new AddGarmentFlow.PhotoSlot[2];
            for (int i = 0; i < 2; i++)
            {
                var box = Box(i == 0 ? "Front" : "Back", page, "box10_b36", AppColours.Card);
                AtRight(box.rectTransform, 0f, i * 172f, slots, slots);
                var pic = Picture("Photo", box.transform);
                Centre(pic.rectTransform, 100f, 100f);
                var label = Label("Text", box.transform, i == 0 ? "FRONT" : "BACK", bold, 14, AppColours.InkSoft, TextAnchor.MiddleCenter);
                Fill(label.rectTransform);
                var ring = Box("Ring", box.transform, "line10_2_b36", AppColours.Line);
                Fill(ring.rectTransform);
                var check = Box("Done", box.transform, "circle", AppColours.DotCloset);
                AtRight(check.rectTransform, 8f, 8f, 26f, 26f);
                At(Box("Tick", check.transform, "icon_check", AppColours.Paper).rectTransform, 4f, 4f, 18f, 18f);
                f.slots[i] = new AddGarmentFlow.PhotoSlot { button = Touch(box), picture = pic, ring = ring, label = label, check = check };
            }
            f.makeBox = MainButton("Make garment", page, "Make garment", out f.makeLabel);
            var m = f.makeBox.rectTransform;
            m.anchorMin = m.anchorMax = m.pivot = new Vector2(1f, 0f);
            m.anchoredPosition = new Vector2(0f, 16f);
            m.sizeDelta = new Vector2(slots, 50f);
            f.makeButton = Touch(f.makeBox);
        }

        // ---------- 3. the garment maker works ----------

        static void WorkPage(AddGarmentFlow f, RectTransform page)
        {
            var mid = Middle(page, 520f);
            f.workPictures = new RawImage[2];
            for (int i = 0; i < 2; i++)
            {
                var box = Box(i == 0 ? "Front" : "Back", mid, "box10_b36", AppColours.Card);
                At(box.rectTransform, i * 268f, 70f, 252f, 252f);
                f.workPictures[i] = Picture("Photo", box.transform);
                Centre(f.workPictures[i].rectTransform, 100f, 100f);
            }
            f.workStep = Label("Step", mid, "", semi, 17, AppColours.Ink, TextAnchor.MiddleCenter);
            At(f.workStep.rectTransform, 0f, 350f, 520f, 30f);
            var line = Node("Line", mid, typeof(Image));
            At(line, 0f, 394f, 520f, 6f);
            line.GetComponent<Image>().color = AppColours.Card;
            line.GetComponent<Image>().raycastTarget = false;
            f.workBar = Node("Progress", line, typeof(Image));
            Fill(f.workBar);
            f.workBar.anchorMax = new Vector2(0f, 1f);
            f.workBar.GetComponent<Image>().color = AppColours.Ink;
            f.workBar.GetComponent<Image>().raycastTarget = false;
        }

        // ---------- 4. check and save ----------

        static void DetailsPage(AddGarmentFlow f, RectTransform page)
        {
            var mid = Middle(page, 780f);
            FormLabel(mid, "Name", 8f);
            f.nameField = Field("Name field", mid, 130f, 8f, 602f, 40);
            FormLabel(mid, "Colour", 78f);
            f.colours = Choices("Colours", mid, 78f, new[] { "White", "Light", "Red", "Dark" }, "", 90f);
            FormLabel(mid, "Material", 148f);
            f.materials = Choices("Materials", mid, 148f, new[] { "Cotton", "Denim", "Corduroy", "Linen", "Polyester", "Wool" }, "", 94f);
            FormLabel(mid, "Wash at", 218f);
            f.washes = Choices("Washing", mid, 218f, new[] { "30", "40", "60" }, " \u00b0C", 90f);
            FormLabel(mid, "Size", 288f);
            f.sizes = Choices("Sizes", mid, 288f, new[] { "XS", "S", "M", "L", "XL" }, "", 64f);
            At(Label("Colour help", mid, "Colour is the laundry group, so white and dark things are not washed together.", regular, 13, AppColours.InkSoft).rectTransform, 130f, 344f, 602f, 22f);

            f.warning = Label("Warning", mid, "", medium, 14, new Color32(122, 60, 8, 255), TextAnchor.UpperLeft);
            f.warning.horizontalOverflow = HorizontalWrapMode.Wrap;
            At(f.warning.rectTransform, 130f, 376f, 602f, 90f);

            var save = MainButton("Save", mid, "Save to wardrobe", out f.saveLabel);
            FromBottom(save.rectTransform, 130f, 0f, 200f, 52f);
            f.saveButton = Touch(save);
            var again = QuietButton("Retake", mid, "Retake photos");
            FromBottom(again.rectTransform, 342f, 0f, 150f, 52f);
            f.retakeButton = Touch(again);
        }

        static void FromBottom(RectTransform r, float x, float y, float w, float h)
        {
            r.anchorMin = r.anchorMax = r.pivot = Vector2.zero;
            r.anchoredPosition = new Vector2(x, y);
            r.sizeDelta = new Vector2(w, h);
        }

        static void FormLabel(RectTransform parent, string text, float y) =>
            At(Label(text, parent, text, semi, 15, AppColours.InkSoft).rectTransform, 2f, y, 120f, 48f);

        static ChoiceRow Choices(string name, RectTransform parent, float y, string[] values, string unit, float width)
        {
            var row = Node(name, parent, typeof(ChoiceRow));
            At(row, 130f, y, 602f, 48f);
            var c = row.GetComponent<ChoiceRow>();
            c.values = values;
            c.buttons = new Button[values.Length]; c.boxes = new Image[values.Length]; c.labels = new Text[values.Length];
            for (int i = 0; i < values.Length; i++)
            {
                var box = Box(values[i], row, "pill_b57", AppColours.Card);
                At(box.rectTransform, i * (width + 8f), 3f, width, 42f);
                c.boxes[i] = box;
                c.labels[i] = Label("Text", box.transform, values[i] + unit, semi, 15, AppColours.InkSoft, TextAnchor.MiddleCenter);
                Fill(c.labels[i].rectTransform);
                c.buttons[i] = Touch(box);
            }
            return c;
        }

        static InputField Field(string name, RectTransform parent, float x, float y, float w, int longest)
        {
            var box = Box(name, parent, "box10_b36", AppColours.Card, true);
            At(box.rectTransform, x, y, w, 48f);
            var text = Label("Text", box.transform, "", medium, 16, AppColours.Ink);
            text.supportRichText = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            Fill(text.rectTransform, 14f, 6f, 14f, 6f);
            var field = box.gameObject.AddComponent<InputField>();
            field.targetGraphic = box;
            field.textComponent = text;
            field.characterLimit = longest;
            field.lineType = InputField.LineType.SingleLine;
            field.customCaretColor = true;
            field.caretColor = AppColours.Ink;
            field.selectionColor = new Color(0.35f, 0.45f, 0.56f, 0.45f);
            field.navigation = new Navigation { mode = Navigation.Mode.None };
            return field;
        }

        // ---------- when the laptop doesn't answer ----------

        static void OfflinePage(AddGarmentFlow f, RectTransform page)
        {
            var mid = Middle(page, 780f);
            f.offlineText = Label("What to do", mid, "", regular, 16, AppColours.Ink, TextAnchor.UpperLeft);
            f.offlineText.horizontalOverflow = HorizontalWrapMode.Wrap;
            f.offlineText.lineSpacing = 1.15f;
            At(f.offlineText.rectTransform, 0f, 60f, 600f, 170f);
            At(Label("Address label", mid, "Address", semi, 15, AppColours.InkSoft).rectTransform, 2f, 240f, 200f, 24f);
            f.addressField = Field("Address", mid, 0f, 268f, 380f, 60);
            var again = MainButton("Try again", mid, "Try again", out _);
            At(again.rectTransform, 392f, 268f, 150f, 48f);
            f.tryAgainButton = Touch(again);
        }
    }
}
