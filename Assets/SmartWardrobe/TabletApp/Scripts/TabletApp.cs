using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace SmartWardrobe
{
    /// <summary>
    /// The app: home screen with the mannequin and "My Clothes".
    /// The same prefab runs full screen on a tablet and, later, on the virtual tablet in the VR room.
    /// How it looks is made by the Smart Wardrobe menu; what it does is here.
    /// </summary>
    public class TabletApp : MonoBehaviour
    {
        public enum SortBy { Newest, Name, Status, Type }

        [Serializable]
        public class Chip { public Button button; public Image box; public Text label; }

        [Header("Data and 3D")]
        public GarmentCatalogue catalogue;
        public MannequinStage stage;
        public GarmentPhotographer photographer;
        [Tooltip("Tick this on the virtual tablet: the camera button then only shows a message")]
        public bool insideVR;

        [Header("What he wears the first time the app opens")]
        public string firstTop = "LS_001";
        public string firstBottom = "SH_002";

        [Header("Screen parts (filled in by the Smart Wardrobe menu)")]
        public Text summary;
        public Chip[] filters;                 // All, T-shirts, Long-sleeve, Shorts
        public Button sortButton;
        public Text sortLabel;
        public GameObject sortMenu;
        public Button[] sortOptions;           // same order as SortBy
        public Button sortCloser;
        public RectTransform list;
        public GarmentCard cardTemplate;
        public RawImage bannerPicture;
        public Button cameraButton;
        public Button photosButton;
        public Button tryOnTab;
        public Slider turnSlider;
        public Text outfit;
        public Button wearButton;
        public Image wearBox;
        public Text wearLabel;
        public Toast toast;
        [Tooltip("Hidden while a garment is being added")]
        public GameObject[] homeParts;
        public AddGarmentFlow addFlow;
        public Button infoButton;
        public Image infoBox;
        public Text infoLabel;
        public GarmentInfo info;

        static readonly string[] SortNames = { "Newest", "Name", "Status", "Type" };
        static readonly string[] StatusOrder = { WardrobeState.Wearing, WardrobeState.Closet, WardrobeState.Basket, WardrobeState.Washer };

        /// <summary>Everything in the wardrobe: the project's garments plus the ones made with the app.</summary>
        public List<GarmentItem> Garments { get; private set; }

        readonly Dictionary<string, GarmentCard> cards = new Dictionary<string, GarmentCard>();
        int filter;
        SortBy sort = SortBy.Newest;
        bool movingSlider;
        int lastLayer = 2;                     // of the garment tapped last; Info opens with that one

        void Start()
        {
            Garments = new List<GarmentItem>(catalogue.items);
            Garments.AddRange(AppGarments.Load(new HashSet<string>(Garments.Select(g => g.id))));
            cardTemplate.gameObject.SetActive(false);
            addFlow.gameObject.SetActive(false);
            info.gameObject.SetActive(false);
            sortMenu.SetActive(false);
            sortCloser.gameObject.SetActive(false);

            for (int i = 0; i < filters.Length; i++)
            {
                int which = i;
                filters[i].button.onClick.AddListener(() => { filter = which; Refresh(); });
            }
            sortButton.onClick.AddListener(() => ShowSortMenu(!sortMenu.activeSelf));
            sortCloser.onClick.AddListener(() => ShowSortMenu(false));
            for (int i = 0; i < sortOptions.Length; i++)
            {
                var which = (SortBy)i;
                sortOptions[i].onClick.AddListener(() => { sort = which; ShowSortMenu(false); Refresh(); });
            }
            wearButton.onClick.AddListener(WearOutfit);
            infoButton.onClick.AddListener(() => ShowInfo(!InfoOpen));
            info.backButton.onClick.AddListener(() => ShowInfo(false));
            info.layerButtons[0].onClick.AddListener(() => { lastLayer = 2; ShowInfo(true); });
            info.layerButtons[1].onClick.AddListener(() => { lastLayer = 1; ShowInfo(true); });
            cameraButton.onClick.AddListener(AddGarment);
            photosButton.onClick.AddListener(AddGarment);
            tryOnTab.onClick.AddListener(() => toast.Show("Try On is coming soon. Tap a garment to dress the mannequin."));
            turnSlider.onValueChanged.AddListener(v => { if (!movingSlider) stage.TurnTo(-v); });

            foreach (var item in Garments) AddCard(item);
            WardrobeHistory.Begin(Garments.Select(g => g.id));
            DressAsSaved();
            var first = Garments.Find(g => g.kind == GarmentKind.TShirt) ?? Garments[0];
            bannerPicture.texture = photographer.GetPicture(first);
            bannerPicture.color = Color.white;
            WardrobeState.Changed += OnStatusChanged;
            WardrobeHistory.Reloaded += Refresh;
            Refresh();
        }

        void OnDestroy()
        {
            WardrobeState.Changed -= OnStatusChanged;
            WardrobeHistory.Reloaded -= Refresh;
        }

        void OnStatusChanged(string id, string status) => Refresh();

        // ---------- clothes ----------

        void AddCard(GarmentItem item)
        {
            var card = Instantiate(cardTemplate, list);
            card.name = item.id;
            card.gameObject.SetActive(true);
            card.picture.texture = photographer.GetPicture(item);
            card.button.onClick.AddListener(() => { lastLayer = item.Layer; stage.Wear(item); Refresh(); });
            cards[item.id] = card;
        }

        /// <summary>Dress him in what is marked as "Wearing"; the first time, in the starting outfit.</summary>
        void DressAsSaved()
        {
            foreach (int layer in new[] { 1, 2 })
            {
                var item = Garments.Find(g => g.Layer == layer && WardrobeState.Get(g.id) == WardrobeState.Wearing);
                if (item == null)
                {
                    item = Garments.Find(g => g.id == (layer == 1 ? firstBottom : firstTop));
                    if (item == null || WardrobeState.Away(item.id))
                        item = Garments.Find(g => g.Layer == layer && !WardrobeState.Away(g.id)) ?? Garments.Find(g => g.Layer == layer);
                    if (item != null && !WardrobeState.Away(item.id)) WardrobeState.Set(item.id, WardrobeState.Wearing);
                }
                stage.Wear(item);
            }
        }

        void WearOutfit()
        {
            foreach (var g in Garments)
                if (WardrobeState.Get(g.id) == WardrobeState.Wearing && !stage.IsWearing(g)) WardrobeState.Set(g.id, WardrobeState.Closet);
            foreach (var g in new[] { stage.Top, stage.Bottom })
                if (g != null) WardrobeState.Set(g.id, WardrobeState.Wearing);
            Refresh();
        }

        // ---------- info about one garment ----------

        bool InfoOpen => info.gameObject.activeSelf;

        /// <summary>The right side shows one garment instead of the list, and the mannequin fades away.</summary>
        void ShowInfo(bool open)
        {
            if (open && stage.Top == null && stage.Bottom == null) return;
            if (lastLayer == 2 && stage.Top == null) lastLayer = 1;
            if (lastLayer == 1 && stage.Bottom == null) lastLayer = 2;
            ShowSortMenu(false);
            foreach (var part in homeParts) part.SetActive(!open);
            info.gameObject.SetActive(open);
            stage.ShowAlone(open ? lastLayer : 0);
            Refresh();
        }

        // ---------- adding a garment ----------

        void AddGarment()
        {
            if (insideVR) { toast.Show("Use the tablet app to add a garment."); return; }
            ShowSortMenu(false);
            foreach (var part in homeParts) part.SetActive(false);
            infoButton.interactable = false;
            addFlow.Open(this);
        }

        /// <summary>The adding screens are closed; back to the clothes.</summary>
        public void AddingFinished()
        {
            foreach (var part in homeParts) part.SetActive(true);
            infoButton.interactable = true;
            Refresh();
        }

        GarmentItem topBefore, bottomBefore;
        bool previewing;

        /// <summary>Show a garment on the mannequin that isn't in the wardrobe yet.</summary>
        public void Preview(GarmentItem item)
        {
            previewing = true;
            topBefore = stage.Top; bottomBefore = stage.Bottom;
            stage.TurnTo(0f);
            stage.Wear(item);
            wearButton.interactable = false;
            wearBox.color = AppColours.Groove;
            wearLabel.color = AppColours.InkSoft;
            wearLabel.text = "Not saved yet";
            outfit.text = item.displayName;
        }

        public void EndPreview()
        {
            previewing = false;
            stage.Wear(topBefore);
            stage.Wear(bottomBefore);
            Refresh();
        }

        public void AddToWardrobe(GarmentItem item)
        {
            previewing = false;
            Garments.Add(item);
            WardrobeHistory.Add(item.id, WardrobeHistory.Added);
            lastLayer = item.Layer;
            AddCard(item);
            stage.Wear(item);
            filter = 0;
            sort = SortBy.Newest;
            Refresh();
            toast.Show(item.displayName + " is in your wardrobe.");
        }

        // ---------- screen ----------

        void ShowSortMenu(bool show)
        {
            sortMenu.SetActive(show);
            sortCloser.gameObject.SetActive(show);
        }

        bool Matches(GarmentItem g) => filter == 0 || (int)g.kind == filter - 1;

        IEnumerable<GarmentItem> Sorted()
        {
            var items = Garments;
            switch (sort)
            {
                case SortBy.Name: return items.OrderBy(g => g.displayName);
                case SortBy.Status: return items.OrderBy(g => Array.IndexOf(StatusOrder, WardrobeState.Get(g.id))).ThenBy(g => g.displayName);
                case SortBy.Type: return items.OrderBy(g => g.kind).ThenBy(g => g.displayName);
                default: return Enumerable.Reverse(items);
            }
        }

        void Refresh()
        {
            if (previewing) return;
            int place = 0;
            foreach (var g in Sorted())
            {
                var card = cards[g.id];
                card.transform.SetSiblingIndex(place++);
                card.gameObject.SetActive(Matches(g));
                card.Show(g, WardrobeState.Get(g.id), stage.IsWearing(g));
            }
            for (int i = 0; i < filters.Length; i++)
            {
                filters[i].box.color = i == filter ? AppColours.ChipOn : AppColours.White;
                filters[i].label.color = i == filter ? AppColours.Paper : AppColours.Ink;
            }
            sortLabel.text = SortNames[(int)sort];
            infoBox.color = InfoOpen ? AppColours.ChipOn : AppColours.White;
            infoLabel.color = InfoOpen ? AppColours.Paper : AppColours.Ink;
            if (InfoOpen) info.Show(lastLayer == 1 ? stage.Bottom : stage.Top, stage.Top != null, stage.Bottom != null);

            int away = Garments.Count(g => WardrobeState.Away(g.id));
            summary.text = $"{Garments.Count - away} ready to wear, {away} in laundry";

            var pieces = new[] { stage.Top, stage.Bottom }.Where(g => g != null).ToArray();
            outfit.text = string.Join("\n", pieces.Select(g => g.displayName));
            var blocked = pieces.FirstOrDefault(g => WardrobeState.Away(g.id));
            bool worn = pieces.All(g => WardrobeState.Get(g.id) == WardrobeState.Wearing);
            bool canWear = blocked == null && !worn;
            wearButton.interactable = canWear;
            wearBox.color = blocked == null ? AppColours.Ink : AppColours.Groove;
            wearLabel.color = blocked == null ? AppColours.Paper : AppColours.InkSoft;
            wearLabel.text = blocked != null ? (WardrobeState.Get(blocked.id) == WardrobeState.Washer ? "In washer" : "In basket")
                           : worn ? "Wearing now" : "Wear this";
        }

        void LateUpdate()
        {
            // the slider follows when he is turned by hand
            movingSlider = true;
            turnSlider.value = Mathf.DeltaAngle(0f, -stage.Yaw);
            movingSlider = false;
        }
    }
}
