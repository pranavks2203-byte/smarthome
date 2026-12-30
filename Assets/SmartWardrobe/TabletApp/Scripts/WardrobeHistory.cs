using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;

namespace SmartWardrobe
{
    /// <summary>
    /// The life of every garment: each change of status with its date and time.
    /// WardrobeState writes here by itself, so the app and (later) the VR basket and washer all end up in the same log.
    /// </summary>
    public static class WardrobeHistory
    {
        public const string Added = "Added";                    // besides the four statuses of WardrobeState

        [Serializable]
        public class Entry
        {
            public string id;
            public string what;
            public string when;                                 // world time (UTC), so it stays right when travelling
            public bool sample;                                 // made up for a demo, not real use

            DateTime? parsed;
            public DateTime Time => (parsed ?? (parsed = DateTime.Parse(when, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind).ToLocalTime())).Value;
        }

        /// <summary>The numbers for one garment.</summary>
        public class Summary
        {
            public DateTime? since;                             // when the present status began
            public DateTime? lastWorn;
            public int timesWorn;                               // days on which it was put on
            public int timesWashed;                             // finished washes
            public int wornSinceWash;
            public bool hasSamples;
        }

        [Serializable] class Saved { public List<Entry> entries = new List<Entry>(); }

        /// <summary>The whole log was replaced (sample data added or removed).</summary>
        public static event Action Reloaded;

        static List<Entry> entries;
        static string FilePath => Path.Combine(Application.persistentDataPath, "wardrobe_history.json");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void FreshStart() { Reloaded = null; entries = null; }

        static void Load()
        {
            if (entries != null) return;
            entries = new List<Entry>();
            if (!File.Exists(FilePath)) return;
            try
            {
                var saved = JsonUtility.FromJson<Saved>(File.ReadAllText(FilePath));
                foreach (var e in saved.entries) { var _ = e.Time; entries.Add(e); }
            }
            catch (Exception e)
            {
                // keep the unreadable file, so nothing is lost for good
                Debug.LogWarning("[Smart Wardrobe] Could not read the history: " + e.Message);
                try { File.Copy(FilePath, FilePath + ".unreadable", true); } catch (Exception) { }
            }
        }

        static void Save()
        {
            try
            {
                string half = FilePath + ".new";                // never leaves a half-written log behind
                File.WriteAllText(half, JsonUtility.ToJson(new Saved { entries = entries }, true));
                File.Copy(half, FilePath, true);
                File.Delete(half);
            }
            catch (Exception e) { Debug.LogWarning("[Smart Wardrobe] Could not save the history: " + e.Message); }
        }

        static Entry Make(string id, string what, DateTime localTime, bool sample) =>
            new Entry { id = id, what = what, when = localTime.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture), sample = sample };

        public static void Add(string id, string what)
        {
            Load();
            entries.Add(Make(id, what, DateTime.Now, false));
            Save();
        }

        /// <summary>Garments that were already worn or in the laundry when the log began get a first line now.</summary>
        public static void Begin(IEnumerable<string> ids)
        {
            Load();
            bool changed = false;
            foreach (var id in ids)
            {
                string status = WardrobeState.Get(id);
                if (status == WardrobeState.Closet || entries.Any(e => e.id == id && !e.sample)) continue;
                entries.Add(Make(id, status, DateTime.Now, false));
                changed = true;
            }
            if (changed) Save();
        }

        /// <summary>Everything about one garment, newest first.</summary>
        public static List<Entry> Of(string id)
        {
            Load();
            // reversed first, so of two lines with the same time the later one still comes first
            return Enumerable.Reverse(entries).Where(e => e.id == id).OrderByDescending(e => e.Time).ToList();
        }

        /// <summary>Works out the numbers. `newestFirst` comes from Of().</summary>
        public static Summary Sum(List<Entry> newestFirst, string statusNow)
        {
            var s = new Summary();
            var wornDays = new HashSet<DateTime>();             // putting it on twice in one day counts once
            var daysSinceWash = new HashSet<DateTime>();
            for (int i = newestFirst.Count - 1; i >= 0; i--)
            {
                var e = newestFirst[i];
                s.hasSamples |= e.sample;
                if (e.what == WardrobeState.Wearing)
                {
                    wornDays.Add(e.Time.Date);
                    daysSinceWash.Add(e.Time.Date);
                    s.lastWorn = e.Time;
                }
                else if (e.what == WardrobeState.Washer)
                {
                    bool stillInside = i == 0 && statusNow == WardrobeState.Washer;
                    if (stillInside) continue;
                    s.timesWashed++;
                    daysSinceWash.Clear();
                }
            }
            s.timesWorn = wornDays.Count;
            s.wornSinceWash = daysSinceWash.Count;
            if (newestFirst.Count > 0 && newestFirst[0].what == statusNow) s.since = newestFirst[0].Time;
            return s;
        }

        public const int Future = -1, Quiet = 0, Worn = 1, Washed = 2;

        /// <summary>One value per day, week by week (Monday first), ending with the present week.</summary>
        public static int[] Calendar(List<Entry> newestFirst, DateTime now, int weeks)
        {
            var first = FirstDay(now, weeks);
            var days = new int[weeks * 7];
            for (int i = (now.Date - first).Days + 1; i < days.Length; i++) days[i] = Future;
            foreach (var e in newestFirst)
            {
                int i = (e.Time.Date - first).Days;
                if (i < 0 || i >= days.Length || days[i] == Future) continue;
                if (e.what == WardrobeState.Washer) days[i] = Washed;
                else if (e.what == WardrobeState.Wearing && days[i] == Quiet) days[i] = Worn;
            }
            return days;
        }

        /// <summary>The Monday the calendar starts with.</summary>
        public static DateTime FirstDay(DateTime now, int weeks) =>
            now.Date.AddDays(-(((int)now.DayOfWeek + 6) % 7) - (weeks - 1) * 7);

        // ---------- dates in plain words ----------

        /// <summary>"Today", "Yesterday", "4 days ago", "12 Nov", "12 Nov 2025"</summary>
        public static string Day(DateTime t, DateTime now)
        {
            int days = (now.Date - t.Date).Days;
            if (days <= 0) return "Today";
            if (days == 1) return "Yesterday";
            if (days < 7) return days + " days ago";
            return t.ToString(t.Year == now.Year ? "d MMM" : "d MMM yyyy", CultureInfo.InvariantCulture);
        }

        /// <summary>"Today, 13:05", "28 Dec, 09:10"</summary>
        public static string DayAndTime(DateTime t, DateTime now)
        {
            int days = (now.Date - t.Date).Days;
            string day = days <= 1 ? Day(t, now) : t.ToString(t.Year == now.Year ? "d MMM" : "d MMM yyyy", CultureInfo.InvariantCulture);
            return day + ", " + t.ToString("HH:mm", CultureInfo.InvariantCulture);
        }

        // ---------- sample history, for a demo ----------

        public static void AddSamples(IEnumerable<string> ids, DateTime now)
        {
            Load();
            entries.RemoveAll(e => e.sample);
            foreach (var id in ids)
            {
                int seed = 17;
                foreach (char c in id) seed = seed * 31 + c;    // the same garment always gets the same story
                entries.AddRange(SampleStory(id, new System.Random(seed), now));
            }
            entries = entries.OrderBy(e => e.Time).ToList();
            Save();
            Reloaded?.Invoke();
        }

        public static List<Entry> SampleStory(string id, System.Random dice, DateTime now)
        {
            var story = new List<Entry>();
            var day = now.Date.AddDays(-75 + dice.Next(8));
            story.Add(Make(id, Added, day.AddHours(18).AddMinutes(dice.Next(60)), true));
            int wears = 0, washAfter = 2 + dice.Next(3), pace = 3 + dice.Next(8);
            day = day.AddDays(1 + dice.Next(4));
            while (day < now.Date.AddDays(-4))
            {
                story.Add(Make(id, WardrobeState.Wearing, day.AddHours(7).AddMinutes(30 + dice.Next(80)), true));
                var evening = day.AddHours(20).AddMinutes(dice.Next(150));
                if (++wears < washAfter) story.Add(Make(id, WardrobeState.Closet, evening, true));
                else
                {
                    story.Add(Make(id, WardrobeState.Basket, evening, true));
                    var wash = day.AddDays(1).AddHours(10).AddMinutes(dice.Next(300));
                    story.Add(Make(id, WardrobeState.Washer, wash, true));
                    story.Add(Make(id, WardrobeState.Closet, wash.AddHours(5), true));
                    wears = 0;
                }
                day = day.AddDays(Math.Max(2, pace - 2 + dice.Next(5)));
            }
            return story;
        }

        public static void RemoveSamples()
        {
            Load();
            entries.RemoveAll(e => e.sample);
            Save();
            Reloaded?.Invoke();
        }
    }
}
