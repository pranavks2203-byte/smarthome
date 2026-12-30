using UnityEngine;
using UnityEngine.UI;

namespace SmartWardrobe.EditorTools
{
    /// <summary>The Info page of a garment. No boxes: everything stands directly on the white, held together by its spacing.</summary>
    public static partial class HomeScreenBuilder
    {
        static void InfoPage(TabletApp app, Transform screen)
        {
            var page = Fill(Node("Garment info", screen), RightX, Top, Side, Bottom);
            var f = page.gameObject.AddComponent<GarmentInfo>();
            app.info = f;

            // name and status
            var back = Box("Back", page, "box10_b36", AppColours.Card);
            At(back.rectTransform, 0f, 6f, 48f, 48f);
            var arrow = Box("Icon", back.transform, "icon_down", AppColours.Ink).rectTransform;
            Centre(arrow, 18f, 18f);
            arrow.localEulerAngles = new Vector3(0f, 0f, -90f);                  // the same arrow, pointing left
            f.backButton = Touch(back);
            f.title = Label("Title", page, "Garment name", bold, 28, AppColours.Ink);
            f.title.horizontalOverflow = HorizontalWrapMode.Wrap;
            f.title.verticalOverflow = VerticalWrapMode.Truncate;
            f.title.resizeTextForBestFit = true; f.title.resizeTextMinSize = 16; f.title.resizeTextMaxSize = 28;
            TopStrip(f.title.rectTransform, 64f, 200f, 0f, 38f);
            f.statusDot = Box("Dot", page, "circle", AppColours.DotCloset);
            At(f.statusDot.rectTransform, 65f, 46f, 9f, 9f);
            f.status = Label("Status", page, "In closet", regular, 15, AppColours.InkSoft);
            TopStrip(f.status.rectTransform, 82f, 200f, 40f, 22f);

            string[] names = { "Top", "Bottom" };
            f.layerButtons = new Button[2]; f.layerBoxes = new Image[2]; f.layerLabels = new Text[2];
            for (int i = 0; i < 2; i++)
            {
                var box = Box(names[i], page, "pill_b57", AppColours.Card);
                AtRight(box.rectTransform, (1 - i) * 92f, 9f, 84f, 42f);
                f.layerBoxes[i] = box;
                f.layerLabels[i] = Label("Text", box.transform, names[i], semi, 14, AppColours.Ink, TextAnchor.MiddleCenter);
                Fill(f.layerLabels[i].rectTransform);
                f.layerButtons[i] = Touch(box);
            }

            // big numbers
            string[] titles = { "last worn", "times worn", "times washed", "worn since last wash" };
            float[] at = { 0f, 236f, 408f, 594f }, wide = { 220f, 156f, 170f, 186f };
            f.numbers = new Text[titles.Length];
            for (int i = 0; i < titles.Length; i++)
            {
                var n = Label("Number " + titles[i], page, "0", bold, 46, AppColours.Ink, TextAnchor.LowerLeft);
                n.horizontalOverflow = HorizontalWrapMode.Wrap;
                n.verticalOverflow = VerticalWrapMode.Truncate;
                n.resizeTextForBestFit = true; n.resizeTextMinSize = 24; n.resizeTextMaxSize = 46;
                At(n.rectTransform, at[i], 78f, wide[i], 62f);
                f.numbers[i] = n;
                At(Label(titles[i], page, titles[i], regular, 15, AppColours.InkSoft).rectTransform, at[i] + 1f, 138f, wide[i], 22f);
            }

            Calendar(f, page);

            // what it is
            string[] rows = { "Type", "Material", "Size", "Laundry group", "Wash at" };
            f.details = new Text[rows.Length];
            for (int i = 0; i < rows.Length; i++)
            {
                At(Label(rows[i], page, rows[i], regular, 14, AppColours.InkSoft).rectTransform, i * 156f, 440f, 150f, 20f);
                f.details[i] = Label("Value " + rows[i], page, "-", semi, 17, AppColours.Ink);
                At(f.details[i].rectTransform, i * 156f, 461f, 150f, 26f);
            }

            // the latest events on a line
            const int events = 5;
            At(Label("History", page, "History", bold, 18, AppColours.Ink).rectTransform, 0f, 526f, 120f, 26f);
            var line = Node("Line", page, typeof(Image));
            At(line, 6f, 577f, 768f, 2f);
            line.GetComponent<Image>().color = AppColours.DayEmpty;
            line.GetComponent<Image>().raycastTarget = false;
            f.eventLine = line.gameObject;
            f.eventTexts = new Text[events]; f.eventDates = new Text[events]; f.eventDots = new Image[events];
            for (int i = 0; i < events; i++)
            {
                f.eventDots[i] = Box("Event dot", page, "circle", AppColours.DotCloset);
                At(f.eventDots[i].rectTransform, i * 156f, 571f, 14f, 14f);
                f.eventTexts[i] = Label("Event", page, "", semi, 15, AppColours.Ink);
                At(f.eventTexts[i].rectTransform, i * 156f, 594f, 150f, 22f);
                f.eventDates[i] = Label("Event date", page, "", regular, 13, AppColours.InkSoft);
                At(f.eventDates[i].rectTransform, i * 156f, 616f, 150f, 20f);
            }
            f.historyEmpty = Label("Empty", page, "Nothing recorded yet. When you wear or wash it, it shows up here.", regular, 15, AppColours.InkSoft);
            At(f.historyEmpty.rectTransform, 0f, 560f, 600f, 24f);

            page.gameObject.SetActive(false);
        }

        /// <summary>Half a year, one dot per day. Each column is a week, Monday at the top.</summary>
        static void Calendar(GarmentInfo f, RectTransform page)
        {
            const float step = 22f, dot = 14f, top = 230f, legend = 612f;
            At(Label("Calendar title", page, "Last six months", bold, 18, AppColours.Ink).rectTransform, 0f, 192f, 300f, 26f);
            var grid = At(Node("Calendar", page), 0f, top, GarmentInfo.Weeks * step, 7f * step);
            f.weekWidth = step;
            f.days = new Image[GarmentInfo.Weeks * 7];
            for (int i = 0; i < f.days.Length; i++)
            {
                f.days[i] = Box("Day", grid, "circle", AppColours.DayEmpty);
                At(f.days[i].rectTransform, i / 7 * step, i % 7 * step, dot, dot);
            }
            f.months = new Text[7];
            for (int i = 0; i < f.months.Length; i++)
            {
                f.months[i] = Label("Month", grid, "", regular, 13, AppColours.InkSoft);
                At(f.months[i].rectTransform, 0f, 7f * step, 50f, 20f);
            }

            string[] names = { "Worn", "Washed", "Not used" };
            Color[] colours = { AppColours.DayWorn, AppColours.DayWashed, AppColours.DayEmpty };
            for (int i = 0; i < names.Length; i++)
            {
                At(Box("Key", page, "circle", colours[i]).rectTransform, legend, top + i * 28f, dot, dot);
                At(Label("Key " + names[i], page, names[i], regular, 14, AppColours.InkSoft).rectTransform, legend + 24f, top - 4f + i * 28f, 120f, 22f);
            }
            var note = Label("Sample note", page, "Includes sample data", semi, 13, new Color32(122, 60, 8, 255));
            At(note.rectTransform, legend, top + 6f * step - 4f, 168f, 22f);
            f.sampleNote = note.gameObject;
        }

        /// <summary>As wide as the page minus these margins, at a fixed height from the top.</summary>
        static void TopStrip(RectTransform r, float left, float right, float y, float h)
        {
            r.anchorMin = new Vector2(0f, 1f); r.anchorMax = Vector2.one; r.pivot = new Vector2(0f, 1f);
            r.offsetMin = new Vector2(left, -(y + h)); r.offsetMax = new Vector2(-right, -y);
        }
    }
}
