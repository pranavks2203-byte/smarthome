using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

namespace SmartWardrobe
{
    /// <summary>
    /// Adding a garment, step by step on the right side of the screen:
    /// what is it -> photo of the front and back -> the garment maker works -> see it on the mannequin, check the details -> save.
    /// </summary>
    public class AddGarmentFlow : MonoBehaviour
    {
        enum Page { Type, Photos, Work, Details, Offline }

        [Serializable]
        public class PhotoSlot { public Button button; public RawImage picture; public Image ring; public Text label; public Image check; }

        [Header("Screen parts (filled in by the Smart Wardrobe menu)")]
        public Text title;
        public Text subtitle;
        public Button closeButton;
        public GameObject[] pages;                 // same order as Page

        public Button[] typeButtons;               // same order as GarmentKind
        public RawImage[] typePictures;

        public GarmentCamera cam;
        public Image guide;
        public Sprite[] guides;                    // same order as GarmentKind
        public Text noCamera;
        public GameObject tipBox;
        public Text tip;
        public Image tipIcon;
        public Sprite goodIcon;
        public Sprite alertIcon;
        public PhotoSlot[] slots;                  // front, back
        public Button shutter;
        public Button switchCamera;
        public Button chooseButton;
        public Button makeButton;
        public Image makeBox;
        public Text makeLabel;

        public RawImage[] workPictures;
        public Text workStep;
        public RectTransform workBar;

        public InputField nameField;
        public ChoiceRow colours;
        public ChoiceRow materials;
        public ChoiceRow washes;
        public ChoiceRow sizes;
        public Text warning;
        public Button saveButton;
        public Text saveLabel;
        public Button retakeButton;

        public Text offlineText;
        public InputField addressField;
        public Button tryAgainButton;

        TabletApp app;
        GarmentMaker maker;
        CancellationTokenSource stop;
        GarmentKind kind;
        readonly byte[][] files = new byte[2][];
        readonly Texture2D[] photos = new Texture2D[2];
        int side;                                  // 0 front, 1 back
        string draft;
        byte[] textureFile;
        GarmentItem preview;
        float barTarget, bar;
        bool started;
        Page page;

        static readonly string[] SideNames = { "FRONT", "BACK" };

        // ---------- opening and closing ----------

        public void Open(TabletApp owner)
        {
            app = owner;
            gameObject.SetActive(true);
            if (!started) Connect();
            if (stop != null) stop.Dispose();
            stop = new CancellationTokenSource();
            ForgetPhotos();
            for (int i = 0; i < typePictures.Length; i++)
            {
                var example = app.Garments.Find(g => (int)g.kind == i);
                typePictures[i].texture = example != null ? app.photographer.GetPicture(example) : null;
                typePictures[i].color = example != null ? Color.white : Color.clear;
            }
            Show(Page.Type);
            WakeMaker();                                                    // so it is ready by the time the photos are taken
        }

        void Connect()
        {
            started = true;
            maker = new GarmentMaker();
            closeButton.onClick.AddListener(() => Close());
            for (int i = 0; i < typeButtons.Length; i++)
            {
                var k = (GarmentKind)i;
                typeButtons[i].onClick.AddListener(() => { kind = k; ForgetPhotos(); SelectSide(0); Show(Page.Photos); });
            }
            for (int i = 0; i < slots.Length; i++)
            {
                int s = i;
                slots[i].button.onClick.AddListener(() => SelectSide(s));
            }
            shutter.onClick.AddListener(Shoot);
            switchCamera.onClick.AddListener(cam.SwitchCamera);
            chooseButton.onClick.AddListener(ChoosePhoto);
            makeButton.onClick.AddListener(MakeIt);
            retakeButton.onClick.AddListener(Retake);
            saveButton.onClick.AddListener(SaveIt);
            tryAgainButton.onClick.AddListener(() => { GarmentMaker.Address = addressField.text; WakeMaker(); MakeIt(); });
        }

        public void Close()
        {
            if (stop != null) stop.Cancel();
            DropDraft();
            ForgetPhotos();
            cam.Close();
            gameObject.SetActive(false);
            app.AddingFinished();
        }

        void OnDestroy()
        {
            if (stop != null) stop.Cancel();
            ForgetPhotos();
            if (maker != null) maker.Dispose();
        }

        void Show(Page p)
        {
            page = p;
            for (int i = 0; i < pages.Length; i++) pages[i].SetActive(i == (int)p);
            switch (p)
            {
                case Page.Type: title.text = "What are you adding?"; subtitle.text = "Pick the kind of garment."; break;
                case Page.Photos: subtitle.text = "Lay it flat on a plain background, inside the outline."; break;
                case Page.Work: title.text = "Making your garment"; subtitle.text = "This takes about ten seconds."; break;
                case Page.Details: title.text = "Here it is"; subtitle.text = "See it on the mannequin and check the details."; break;
                case Page.Offline: title.text = "Garment maker not found"; subtitle.text = "Your photos are safe, nothing is lost."; break;
            }
            if (p == Page.Photos) { guide.sprite = guides[(int)kind]; cam.Open(); }
            else cam.Close();
        }

        // ---------- photos ----------

        void SelectSide(int s)
        {
            side = s;
            title.text = s == 0 ? "Photo of the front" : "Now the back";
            RefreshPhotos();
        }

        void RefreshPhotos()
        {
            for (int i = 0; i < 2; i++)
            {
                bool have = files[i] != null;
                slots[i].picture.texture = photos[i];
                slots[i].picture.color = photos[i] != null ? Color.white : Color.clear;
                Contain(slots[i].picture, photos[i]);
                slots[i].check.gameObject.SetActive(have);
                slots[i].ring.color = i == side ? AppColours.Ink : AppColours.Line;
                slots[i].label.text = have && photos[i] == null ? SideNames[i] + "\nchosen" : SideNames[i];
                slots[i].label.gameObject.SetActive(photos[i] == null);
            }
            bool ready = files[0] != null && files[1] != null;
            makeButton.interactable = ready;
            makeBox.color = ready ? AppColours.Ink : AppColours.Card;
            makeLabel.color = ready ? AppColours.Paper : AppColours.InkSoft;
        }

        /// <summary>Whole photo visible inside its box.</summary>
        static void Contain(RawImage image, Texture2D photo)
        {
            if (photo == null) return;
            var room = ((RectTransform)image.transform.parent).rect.size - new Vector2(8f, 8f);
            float aspect = (float)photo.width / photo.height;
            float w = Mathf.Min(room.x, room.y * aspect);
            image.rectTransform.sizeDelta = new Vector2(w, w / aspect);
        }

        void Accept(byte[] file, Texture2D picture)
        {
            if (photos[side] != null) Destroy(photos[side]);
            files[side] = file;
            photos[side] = picture;
            int other = 1 - side;
            SelectSide(files[other] == null ? other : side);
        }

        void Shoot()
        {
            var photo = cam.TakePhoto();
            if (photo == null) { app.toast.Show("The camera isn't ready yet."); return; }
            Accept(photo.EncodeToJPG(93), photo);
        }

        void ChoosePhoto()
        {
#if UNITY_EDITOR
            string path = UnityEditor.EditorUtility.OpenFilePanel($"Choose the photo of the {SideNames[side].ToLower()}", "", "png,jpg,jpeg,webp,bmp");
            if (string.IsNullOrEmpty(path)) return;
            var file = File.ReadAllBytes(path);
            Accept(file, AppGarments.ReadPicture(file, Path.GetFileName(path)));
#else
            app.toast.Show("Choosing photos works on the laptop for now. Use the camera here.");
#endif
        }

        void ForgetPhotos()
        {
            for (int i = 0; i < 2; i++)
            {
                files[i] = null;
                if (photos[i] != null) Destroy(photos[i]);
                photos[i] = null;
            }
        }

        // ---------- making ----------

        async void WakeMaker()
        {
            var token = stop.Token;
            if (await maker.IsRunning(token) || token.IsCancellationRequested) return;
            GarmentMaker.TryStart();
        }

        async Task<bool> WaitForMaker(CancellationToken token)
        {
            if (await maker.IsRunning(token)) return true;
            if (!GarmentMaker.IsThisComputer) return false;
            workStep.text = "Starting the garment maker";
            for (int i = 0; i < 40 && !token.IsCancellationRequested; i++)
            {
                barTarget = Mathf.Min(0.08f, i * 0.004f);
                if (await maker.IsRunning(token)) return true;
                await Task.Delay(700, token);
            }
            return false;
        }

        async void MakeIt()
        {
            var token = stop.Token;
            bar = 0f; barTarget = 0.02f;
            for (int i = 0; i < 2; i++)
            {
                workPictures[i].texture = photos[i];
                workPictures[i].color = photos[i] != null ? Color.white : Color.clear;
            }
            workStep.text = "Sending the photos";
            Show(Page.Work);
            for (int i = 0; i < 2; i++) Contain(workPictures[i], photos[i]);
            try
            {
                if (!await WaitForMaker(token))
                {
                    if (token.IsCancellationRequested) return;
                    ShowOffline();
                    return;
                }
                draft = await maker.Make(kind, files[0], files[1], token);
                GarmentMaker.Draft d;
                do
                {
                    await Task.Delay(250, token);
                    d = await maker.Look(draft, token);
                    if (!string.IsNullOrEmpty(d.step)) workStep.text = d.step;
                    barTarget = d.progress;
                } while (d.state == "working");

                if (d.state != "done") throw new GarmentMaker.Problem(string.IsNullOrEmpty(d.message) ? "That didn't work. Please take the photos again." : d.message);

                textureFile = await maker.Texture(draft, token);
                if (token.IsCancellationRequested) return;
                var texture = AppGarments.ReadPicture(textureFile, "New garment");
                if (texture == null) throw new GarmentMaker.Problem("The finished garment could not be read. Please try again.");
                preview = new GarmentItem { id = "NEW", displayName = d.name, kind = kind, albedo = texture };
                app.Preview(preview);

                nameField.text = d.name;
                colours.Choose(string.IsNullOrEmpty(d.color) ? "Dark" : d.color);
                materials.Choose("Cotton");
                washes.Choose("40");
                sizes.Choose("M");
                warning.text = d.warnings != null && d.warnings.Length > 0 ? string.Join("\n", d.warnings) : "";
                saveButton.interactable = true;
                saveLabel.text = "Save to wardrobe";
                Show(Page.Details);
            }
            catch (OperationCanceledException) { if (!token.IsCancellationRequested) ShowOffline(); }   // it took too long to answer
            catch (GarmentMaker.Problem e) { BackToPhotos(e.Message); }
            catch (System.Net.Http.HttpRequestException) { if (!token.IsCancellationRequested) ShowOffline(); }
            catch (Exception e)
            {
                if (token.IsCancellationRequested) return;
                Debug.LogException(e);
                BackToPhotos("Something went wrong. Please try again.");
            }
        }

        void BackToPhotos(string message)
        {
            DropDraft();
            Show(Page.Photos);
            SelectSide(message.Contains(" back ") ? 1 : 0);
            app.toast.Show(message, 7f);
        }

        void ShowOffline()
        {
            offlineText.text = GarmentMaker.IsThisComputer
                ? "The program that turns photos into garments isn't running.\n\nOpen the folder Tools\\GarmentPipeline and double-click start_app_server.bat. When its window says it is running, tap Try again."
                : "I can't reach the garment maker on your laptop.\n\nStart start_app_server.bat --lan there, and check that both are on the same Wi-Fi. Type the address it shows below.";
            addressField.text = GarmentMaker.Address;
            Show(Page.Offline);
        }

        // ---------- the result ----------

        void DropDraft()
        {
            if (draft != null) { _ = maker.Discard(draft); draft = null; }
            if (preview != null)
            {
                app.EndPreview();
                app.photographer.Forget(preview.id);
                if (preview.albedo != null) Destroy(preview.albedo);
                preview = null;
            }
        }

        void Retake()
        {
            DropDraft();
            Show(Page.Photos);
            SelectSide(0);
        }

        async void SaveIt()
        {
            if (draft == null || preview == null) return;
            var token = stop.Token;
            saveButton.interactable = false;
            saveLabel.text = "Saving...";
            try
            {
                int.TryParse(washes.Value, out int wash);
                var details = await maker.Save(draft, new GarmentMaker.Details
                {
                    name = nameField.text.Trim(), color = colours.Value, material = materials.Value, washTemp = wash == 0 ? 40 : wash, size = sizes.Value
                }, token);
                draft = null;                                               // it is a real garment now
                AppGarments.Keep(details, textureFile);
                var item = AppGarments.ToItem(details, preview.albedo);
                app.photographer.Forget(preview.id);
                preview = null;
                Close();
                app.AddToWardrobe(item);
            }
            catch (Exception e)
            {
                if (token.IsCancellationRequested) return;
                if (!(e is GarmentMaker.Problem)) Debug.LogException(e);
                saveButton.interactable = true;
                saveLabel.text = "Save to wardrobe";
                app.toast.Show(e is GarmentMaker.Problem ? e.Message : "Saving didn't work. Is the garment maker still running?", 5f);
            }
        }

        // ---------- every frame ----------

        void Update()
        {
            if (page == Page.Work)
            {
                bar = Mathf.MoveTowards(bar, barTarget, Time.unscaledDeltaTime * 0.6f);
                workBar.anchorMax = new Vector2(Mathf.Clamp01(bar), 1f);
            }
            if (page != Page.Photos) return;

            bool live = cam.Running;
            noCamera.gameObject.SetActive(!live);
            if (!live) noCamera.text = cam.Stuck ? "The camera gives no picture.\nClose other programs that use it, or use \"Choose photo\"."
                          : cam.HasCamera ? "Starting the camera..." : "No camera found.\nUse \"Choose photo\" instead.";
            shutter.interactable = live;
            switchCamera.gameObject.SetActive(cam.CanSwitch);
            guide.enabled = live;
            tipBox.SetActive(live && cam.Advice != GarmentCamera.Hint.None);
            if (!live) return;

            // outline: as big as fits in the picture
            var s = cam.Shown;
            float aspect = guide.sprite.rect.width / guide.sprite.rect.height;
            float h = Mathf.Min(s.y * 0.88f, s.x * 0.9f / aspect);
            guide.rectTransform.sizeDelta = new Vector2(h * aspect, h);

            bool good = cam.Advice == GarmentCamera.Hint.Good;
            tipIcon.sprite = good ? goodIcon : alertIcon;
            guide.color = good ? new Color(0.62f, 0.93f, 0.74f, 0.95f) : new Color(1f, 1f, 1f, 0.75f);
            switch (cam.Advice)
            {
                case GarmentCamera.Hint.TooDark: tip.text = "It's too dark. Turn on a light."; break;
                case GarmentCamera.Hint.BusyBackground: tip.text = "Use a plain background, like a bed sheet"; break;
                case GarmentCamera.Hint.MoveBack: tip.text = "Move back, the whole garment must be visible"; break;
                case GarmentCamera.Hint.MoveCloser: tip.text = "Move closer to the garment"; break;
                default: tip.text = "Looks good, take the photo"; break;
            }
        }
    }
}
