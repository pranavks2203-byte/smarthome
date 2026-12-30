using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace SmartWardrobe
{
    /// <summary>
    /// The Info page of one garment, straight on the white: big numbers, a calendar with one dot per day,
    /// what it is, and the latest events on a line.
    /// </summary>
    public class GarmentInfo : MonoBehaviour
    {
        public const int Weeks = 26;

        [Header("Screen parts (filled in by the Smart Wardrobe menu)")]
        public Text title;
        public Text status;
        public Image statusDot;
        public Button backButton;
        public Button[] layerButtons;          // top, bottom
        public Image[] layerBoxes;
        public Text[] layerLabels;

        [Tooltip("Last worn, times worn, times washed, worn since the last wash")]
        public Text[] numbers;
        [Tooltip("One dot per day, week by week, Monday first")]
        public Image[] days;
        public Text[] months;
        public float weekWidth;
        [Tooltip("Type, material, size, laundry group, wash at")]
        public Text[] details;

        [Tooltip("Newest on the left")]
        public Text[] eventTexts;
        public Text[] eventDates;
        public Image[] eventDots;
        public GameObject eventLine;
        public Text historyEmpty;
        public GameObject sampleNote;

        static readonly string[] TypeNames = { "T-shirt", "Long-sleeve tee", "Shorts" };

        static string StatusName(string s) =>
            s == WardrobeState.Wearing ? "Wearing" : s == WardrobeState.Washer ? "In washer" : s == WardrobeState.Basket ? "In basket" : "In closet";

        static Color StatusColour(string s) =>
            s == WardrobeState.Wearing ? AppColours.DayWorn : s == WardrobeState.Washer ? AppColours.DayWashed
            : s == WardrobeState.Basket ? AppColours.DotBasket : AppColours.DotCloset;

        static string WhatHappened(string what)
        {
            switch (what)
            {
                case WardrobeState.Wearing: return "Worn";
                case WardrobeState.Basket: return "Into the basket";
                case WardrobeState.Washer: return "Washed";
                case WardrobeState.Closet: return "Back in the closet";
                default: return "Added";
            }
        }

        static string OrDash(string s) => string.IsNullOrEmpty(s) ? "-" : s;

        public void Show(GarmentItem item, bool hasTop, bool hasBottom)
        {
            if (item == null) return;
            var now = DateTime.Now;
            string where = WardrobeState.Get(item.id);
            var history = WardrobeHistory.Of(item.id);
            var sum = WardrobeHistory.Sum(history, where);

            title.text = item.displayName;
            status.text = StatusName(where) + (sum.since.HasValue ? " since " + Inside(WardrobeHistory.DayAndTime(sum.since.Value, now)) : "");
            statusDot.color = StatusColour(where);

            int chosen = item.Layer == 1 ? 1 : 0;
            for (int i = 0; i < 2; i++)
            {
                layerButtons[i].interactable = i == 0 ? hasTop : hasBottom;
                layerBoxes[i].color = i == chosen ? AppColours.ChipOn : AppColours.Card;
                layerLabels[i].color = i == chosen ? AppColours.Paper : AppColours.Ink;
            }

            numbers[0].text = where == WardrobeState.Wearing ? "Now" : sum.lastWorn.HasValue ? WardrobeHistory.Day(sum.lastWorn.Value, now) : "Not yet";
            numbers[1].text = sum.timesWorn.ToString();
            numbers[2].text = sum.timesWashed.ToString();
            numbers[3].text = sum.wornSinceWash.ToString();

            ShowCalendar(WardrobeHistory.Calendar(history, now, Weeks), WardrobeHistory.FirstDay(now, Weeks));

            details[0].text = TypeNames[(int)item.kind];
            details[1].text = OrDash(item.material);
            details[2].text = OrDash(item.size);
            details[3].text = OrDash(item.color);
            details[4].text = item.washTemp > 0 ? item.washTemp + " \u00b0C" : "-";

            for (int i = 0; i < eventTexts.Length; i++)
            {
                bool used = i < history.Count;
                eventTexts[i].gameObject.SetActive(used);
                eventDates[i].gameObject.SetActive(used);
                eventDots[i].gameObject.SetActive(used);
                if (!used) continue;
                bool inWasher = i == 0 && where == WardrobeState.Washer && history[i].what == WardrobeState.Washer;
                eventTexts[i].text = inWasher ? "Into the washer" : WhatHappened(history[i].what);
                eventDates[i].text = WardrobeHistory.DayAndTime(history[i].Time, now);
                eventDots[i].color = StatusColour(history[i].what);
            }
            eventLine.SetActive(history.Count > 0);
            historyEmpty.gameObject.SetActive(history.Count == 0);
            sampleNote.SetActive(sum.hasSamples);
        }

        void ShowCalendar(int[] values, DateTime first)
        {
            for (int i = 0; i < days.Length; i++)
            {
                days[i].enabled = values[i] != WardrobeHistory.Future;
                days[i].color = values[i] == WardrobeHistory.Worn ? AppColours.DayWorn
                              : values[i] == WardrobeHistory.Washed ? AppColours.DayWashed : AppColours.DayEmpty;
            }
            // a month's name stands under the first full week of that month
            int used = 0;
            for (int w = 0; w < Weeks && used < months.Length; w++)
            {
                var monday = first.AddDays(w * 7);
                if (monday.Day > 7 || w > Weeks - 2) continue;
                var m = months[used++];
                m.gameObject.SetActive(true);
                m.text = monday.ToString("MMM", CultureInfo.InvariantCulture);
                m.rectTransform.anchoredPosition = new Vector2(w * weekWidth, m.rectTransform.anchoredPosition.y);
            }
            for (; used < months.Length; used++) months[used].gameObject.SetActive(false);
        }

        /// <summary>For use inside a sentence: "Today, 13:05" becomes "today, 13:05".</summary>
        static string Inside(string s) => s.StartsWith("Today") || s.StartsWith("Yesterday") ? char.ToLowerInvariant(s[0]) + s.Substring(1) : s;
    }
}
