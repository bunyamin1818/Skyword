using static Skyword.Core.GameData;
using System.Collections;
using Skyword.Screens;
using Skyword.UI;
using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
#endif
using UnityEngine.UI;

namespace Skyword.Core
{
    public partial class SkywordApp : MonoBehaviour
    {
#if UNITY_EDITOR
        public const string ReviewKey="Skyword.NextReview";
#endif
        public static SkywordApp I;
        public Canvas Canvas
        {
            get; private set;
        }
        public RectTransform Root
        {
            get; private set;
        }
        public SaveManager Save
        {
            get; private set;
        }
        public AudioManager Audio
        {
            get; private set;
        }

        private GameObject activeScreen;
        private GameObject toastObject;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (FindAnyObjectByType<SkywordApp>() != null)
                return;
            var go = new GameObject("Skyword");
            go.AddComponent<SkywordApp>();
        }

        private void Awake()
        {
            if (I != null && I != this)
            {
                Destroy(gameObject);
                return;
            }
            I = this;
            DontDestroyOnLoad(gameObject);

            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;

            SetupCamera();
            SetupCanvas();
            SetupEventSystem();

            GameData.Load();
            UiKit.Font = Resources.Load<Font>("Fonts/VarelaRound-Regular");
            if (UiKit.Font == null)
                UiKit.Font = Font.CreateDynamicFontFromOSFont("Segoe UI", 20);

#if UNITY_EDITOR
            var review=UnityEditor.SessionState.GetString(ReviewKey,"");
            UnityEditor.SessionState.EraseString(ReviewKey);
            if(!string.IsNullOrEmpty(review)){
                Save=SaveManager.PreviewSave(review);
                GameData.English=Save.Data.english;
            }else
#endif
            Save = new SaveManager();
            Audio = gameObject.AddComponent<AudioManager>();
            Audio.Init(Save.Data);

            ShowTitle();
            StartCoroutine(WarmUp());
#if UNITY_EDITOR && ENABLE_INPUT_SYSTEM
            if(InputSystem.devices.Count==0)
                Toast(Say("Giriş aygıtı bulunamadı. Unity’yi yeniden aç.","No input devices found. Restart Unity."));
#endif
        }

        IEnumerator WarmUp()
        {
            yield return null;
            foreach (string name in new[] { "tile", "chip", "orb", "blue", "red", "locked", "well", "gold" })
            {
                UiKit.Shape(name);
                yield return null;
            }
            for (int i = 0; i < 5; i++)
            {
                var biome = GetBiome(1 + ((i + (Save.Data.currentLevel - 1) / 10) % 5) * 10);
                string key = "Art/Backgrounds/" + biome.bgKey;
                var load = Resources.LoadAsync<Texture2D>(key);
                yield return load;
                if (load.asset != null)
                    UiKit.LoadArt(key);
            }
        }

        private void SetupCamera()
        {
            var cam = Camera.main ?? FindAnyObjectByType<Camera>();
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                camGo.transform.SetParent(transform, false);
                cam = camGo.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.07f, 0.03f, 0.02f, 1f);
                cam.orthographic = true;
                cam.cullingMask = 0;
                cam.depth = -10;
            }
            if (FindAnyObjectByType<AudioListener>() == null)
                cam.gameObject.AddComponent<AudioListener>();
        }

        Image panorama;
        public void SetPanorama(Sprite art)
        {
            panorama.sprite = art;
            panorama.GetComponent<AspectRatioFitter>().aspectRatio = art.rect.width / art.rect.height;
        }

        private void SetupCanvas()
        {
            var go = new GameObject("Canvas", typeof(UnityEngine.Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);
            Canvas = go.GetComponent<UnityEngine.Canvas>();
            Canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            scaler.scaleFactor = 1f;

            var letterbox = UiKit.Full(Canvas.transform, "Letterbox");
            var letterboxImage = letterbox.gameObject.AddComponent<Image>();
            letterboxImage.color = UiKit.Hex("#152342");
            letterboxImage.raycastTarget = false;

            panorama = UiKit.Full(letterbox, "Horizon").gameObject.AddComponent<Image>();
            panorama.color = new Color(.42f, .55f, .78f, .83f);
            panorama.raycastTarget = false;
            panorama.gameObject.AddComponent<AspectRatioFitter>().aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            var veil = UiKit.Full(letterbox, "Dusk").gameObject.AddComponent<Image>();
            veil.color = new Color(.035f, .09f, .24f, .65f);
            veil.sprite = UiKit.Fade();
            veil.raycastTarget = false;

            var stageGo = new GameObject("Stage", typeof(RectTransform));
            stageGo.transform.SetParent(Canvas.transform, false);
            var stage = (RectTransform)stageGo.transform;
            stage.anchorMin = new Vector2(0.5f, 0.5f);
            stage.anchorMax = new Vector2(0.5f, 0.5f);
            stage.pivot = new Vector2(0.5f, 0.5f);
            stage.sizeDelta = new Vector2(460f, 920f);
            stage.anchoredPosition = Vector2.zero;
            foreach (int side in new[] { -1, 1 })
            {
                var shadow = UiKit.CenteredImage(stage, "Edge", UiKit.Fade(), new Color(.02f, .055f, .18f, .6f), side * 268, 0, 920, 76);
                shadow.preserveAspect = false;
                shadow.rectTransform.localRotation = Quaternion.Euler(0, 0, side * 90);
            }
            var stageFit = stageGo.AddComponent<StageFit>();
            stageFit.stage = stage;
            Root = stage;
        }

        private void SetupEventSystem()
        {
            var events = FindAnyObjectByType<EventSystem>();
            if (events == null)
            {
                var go = new GameObject("EventSystem");
                go.transform.SetParent(transform, false);
                events = go.AddComponent<EventSystem>();
            }
            events.enabled = true;
#if ENABLE_INPUT_SYSTEM
            foreach (var legacy in events.GetComponents<StandaloneInputModule>())
                legacy.enabled = false;
            if (!events.TryGetComponent<InputSystemUIInputModule>(out var module))
                module = events.gameObject.AddComponent<InputSystemUIInputModule>();
            module.enabled = true;
            if (module.point == null || module.leftClick == null)
                module.AssignDefaultActions();
#else
            if (!events.TryGetComponent<StandaloneInputModule>(out var module))
                module = events.gameObject.AddComponent<StandaloneInputModule>();
            module.enabled = true;
#endif
        }

        static bool BackPressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current?.escapeKey.wasPressedThisFrame == true;
#else
            return Input.GetKeyDown(KeyCode.Escape);
#endif
        }

        RectTransform overlay;
        Text gold, gems, balance;
        Image portrait, ship;
        float nextRefresh;
        int mapPage;
        public bool ModalOpen => overlay != null;
        public PuzzleScreen Puzzle => activeScreen == null ? null : activeScreen.GetComponent<PuzzleScreen>();

        void OnApplicationPause(bool value)
        {
            if (value)
                Save?.Flush();
        }
        void OnApplicationQuit() => Save?.Flush();
        void OnDestroy() => Save?.Flush();
        void Update()
        {
            if (Save == null)
                return;
            if (Time.unscaledTime >= nextRefresh)
            {
                nextRefresh = Time.unscaledTime + 1;
                if (Save.Refresh())
                    RefreshStats();
                Save.Flush();
            }
            if (!travelling && !ModalOpen && toastObject == null && Save.PendingBonus > 0)
            {
                int bonus = Save.TakeBonusNotice();
                RefreshStats();
                Audio.Cue("coin");
                Toast(Say("Görevler tamamlandı!  +" + bonus + " elmas", "Quests complete!  +" + bonus + " diamonds"));
            }
            if (travelling || !BackPressed())
                return;
            if (ModalOpen)
            {
                CloseModal(overlay);
                return;
            }
            if (Puzzle != null)
            {
                if (!Puzzle.Cancel())
                    AskLeave();
            }
            else if (activeScreen.name == "Map" || activeScreen.name == "Island")
                ShowTitle();
            else
                OpenSettings();
        }

        RectTransform CreateScreen(string name)
        {
            if (ModalOpen)
                CloseModal(overlay);
            if (activeScreen != null)
            {
                activeScreen.SetActive(false);
                Destroy(activeScreen);
            }
            var screen = UiKit.Full(Root, name);
            activeScreen = screen.gameObject;
            return screen;
        }

        public void ShowTitle()
        {
            Travel("SKYWORD", () =>
            {
                var screen = CreateScreen("Title");
                Audio.PlayMusic("bgm_sky");
                TitleScreen.Build(this, screen);
            });
        }

        public void SetTitleArt(Image balloon)
        {
            ship = balloon;

        }

        public void ShowLap(int id)
        {
            if (!Save.IsUnlocked(id) || travelling)
                return;
            mapPage = (id - 1) / 10;
            MapScreen.Build(this, CreateScreen("Map"), id);
        }

        public void ShowMap() => ShowPage((Save.Data.currentLevel - 1) / 10);

        public void ShowPage(int page)
        {
            int next = Mathf.Max(page, 0);
            void Open()
            {
                mapPage = next;
                MapScreen.Build(this, CreateScreen("Map"), Save.Data.currentLevel);
            }
            if (activeScreen.name == "Map" && next == mapPage)
                Open();
            else
                Travel(GameData.GetBiome(next * 10 + 1).GetName(GameData.Lang), Open);
        }

        public void ShowPuzzle(int id)
        {
            Travel(Say("Bölüm ", "Level ") + id, () =>
            {
                mapPage = (id - 1) / 10;
                PuzzleScreen.Build(this, CreateScreen("Puzzle"), id);
            });
        }

        public void StartLevel(int id)
        {
            if (!Save.IsUnlocked(id))
            {
                Toast(Say("Önce bir önceki bölümü tamamla.", "Finish the previous level first."));
                return;
            }
            Save.Refresh();
            ShowPuzzle(id);
        }

        public RectTransform TopBar(Transform parent, bool back = false, bool showStars = false)
        {
            var bar = UiKit.Full(parent, "TopBar");

            if (back)
            {
                var button = UiKit.Button(bar, "Back", "", UiKit.Shape("btn_dark"), Color.white, UiKit.Cream, 14, 12, 44, 44, 20, AskLeave);
                Emblem.Draw(button.transform, "back", 10, 8, 24);
            }
            else
            {
                portrait = UiKit.AvatarCircle(bar, Save.Data.avatar, 14, 10, 48);
                portrait.raycastTarget = true;
                var btn = portrait.gameObject.AddComponent<Button>();
                btn.targetGraphic = portrait;
                btn.onClick.AddListener(OpenProfile);
            }
            float x = back ? 186 : showStars ? 87 : 112;
            gold = MiniStat(bar, "coin", x, 93);
            gems = MiniStat(bar, "gem", x + 110, 87);
            if (showStars)
                balance = MiniStat(bar, "star", x + 207, 91);
            var settings = UiKit.IconButton(bar, "Settings", "", 402, 12, 44, OpenSettings);
            Emblem.Draw(settings.transform, "settings", 9, 7, 26);
            RefreshStats();
            return bar;
        }

        Text MiniStat(Transform parent, string icon, float x, float w)
        {
            var bg = UiKit.Image(parent, icon, UiKit.Shape("dark"), Color.white, x, 17, w, 33, true);
            Emblem.Draw(bg.transform, icon, -5, 1, 30);
            var value = UiKit.Label(bg.transform, "", 14, UiKit.Cream, TextAnchor.MiddleCenter, 25, 0, w - 28, 33, true);
            value.resizeTextForBestFit = true;
            value.resizeTextMinSize = 10;
            value.resizeTextMaxSize = 15;
            return value;
        }

        public void RefreshStats()
        {
            if (activeScreen != null && activeScreen.TryGetComponent<MapScreen>(out var map))
                map.Refresh();
            if (gold != null)
                gold.text = Save.Data.gold.ToString();
            if (gems != null)
                gems.text = Save.Data.crystals.ToString();
            if (balance != null)
                balance.text = Save.Data.starBalance + "/15";
        }

        void AskLeave()
        {
            if (Puzzle == null || Puzzle.Ended)
            {
                ShowMap();
                return;
            }
            if (Puzzle.Race)
            {
                if (Puzzle.Locked)
                    return;
                Confirm(Say("Yarıştan ayrıl", "Leave race"), Say("Şimdi ayrılırsan bir kalp kaybedersin.", "Leaving now costs one heart."), Say("Ayrıl", "Leave"), () =>
                {
                    if (Puzzle != null && !Puzzle.Ended)
                        Save.EndRace(false);
                    ShowMap();
                });
                return;
            }
            if (Puzzle.Locked)
                return;
            Confirm(Say("Haritaya dön", "Back to map"), Say("Bu bölümdeki hamlelerin kaybolacak.\nHaritaya dönmek istiyor musun?", "This level will restart next time.\nReturn to the map?"), Say("Dön", "Return"), () => ShowPage(mapPage));
        }

        public void Confirm(string title, string message, string yes, System.Action action)
        {
            var modal = ModalRoot(title, 256);
            UiKit.Label(modal.Item2, message, 17, UiKit.Cream, TextAnchor.MiddleCenter, 18, 65, 384, 90);
            ActionButton(modal.Item2, Say("Vazgeç", "Cancel"), 24, 175, 174, "nav", () => CloseModal(modal.Item1));
            ActionButton(modal.Item2, yes, 222, 175, 174, "red", () => { CloseModal(modal.Item1); action(); });
        }

        static void ActionButton(Transform parent, string label, float x, float y, float width, string style, System.Action action)
        {
            UiKit.Button(parent, label, label, UiKit.Shape(style), Color.white, style == "gold" ? UiKit.BrownDark : Color.white, x, y, width, 50, 16, action);
        }

        public void OpenSettings()
        {
            if (Puzzle != null && Puzzle.Race && Puzzle.Locked)
                return;
            var modal = ModalRoot(Say("Ayarlar", "Settings"), 587);
            var body = modal.Item2;
            void Volume(bool music, float y)
            {
                UiKit.Image(body, "Channel", UiKit.Shape("dark"), Color.white, 23, y - 4, 374, 58, true);
                var value = UiKit.Label(body, "", 16, UiKit.Cream, TextAnchor.MiddleLeft, 37, y, 192, 32, true);
                UiKit.Image(body, "Track", UiKit.Shape("pill"), UiKit.Hex("#381205"), 38, y + 34, 177, 6, true);
                var fill = UiKit.Image(body, "Volume", UiKit.Shape("pill"), UiKit.Hex("#91EF56"), 38, y + 34, 0, 6, true);
                void Adjust(int amount)
                {
                    if (music)
                        Save.Data.music = Mathf.Clamp(Save.Data.music + amount, 0, 100);
                    else
                        Save.Data.effects = Mathf.Clamp(Save.Data.effects + amount, 0, 100);
                    value.text = (music ? Say("Müzik  %", "Music  %") : Say("Efektler  %", "Effects  %")) + (music ? Save.Data.music : Save.Data.effects);
                    fill.rectTransform.sizeDelta = new Vector2(1.77f * (music ? Save.Data.music : Save.Data.effects), 6);
                    if (amount == 0)
                        return;
                    Audio.Apply(Save.Data);
                    Save.Save();
                    if (!music)
                        Audio.PlayConnect(3);
                }
                Adjust(0);
                ActionButton(body, "−", 244, y, 61, "nav", () => Adjust(-5));
                ActionButton(body, "+", 320, y, 61, "nav", () => Adjust(5));
            }
            Volume(true, 78);
            Volume(false, 143);
            ActionButton(body, Save.Data.muted ? Say("Sesleri aç", "Unmute") : Say("Tüm sesleri kapat", "Mute all"), 34, 211, 352, "gold", () =>
            {
                Save.Data.muted = !Save.Data.muted;
                Audio.Apply(Save.Data);
                Save.Save();
                OpenSettings();
            });
            ActionButton(body, GameData.English ? "Language  •  English" : "Dil  •  Türkçe", 34, 282, 352, "blue", () =>
            {
                if (Puzzle != null && Puzzle.Race)
                {
                    Toast(Say("Dili yarıştan sonra değiştirebilirsin.", "Change language after the race."));
                    return;
                }
                void Change()
                {
                    bool map = activeScreen.name == "Map";
                    int id = Puzzle != null ? Puzzle.LevelId : 0;
                    Save.SetLanguage(!Save.Data.english);
                    CloseModal(overlay);
                    if (id > 0)
                        ShowPuzzle(id);
                    else if (map)
                        ShowMap();
                    else
                        ShowTitle();
                }
                if (Puzzle != null && !Puzzle.Ended)
                    Confirm(GameData.English ? "Türkçe" : "English", GameData.English ? "Changing language restarts this level. Your albums are saved." : "Dil değişince bu bölüm yeniden başlar. Albümlerin korunur.", GameData.English ? "Switch" : "Değiştir", Change);
                else
                    Change();
            });
            ActionButton(body, Say("İlerlemeyi sıfırla", "Reset progress"), 34, 426, 352, "nav", () =>
                Confirm(Say("İlerlemeyi sıfırla", "Reset progress"), Say("Tüm bölümler, ödüller ve profil sıfırlanacak.\nBu işlem geri alınamaz.", "All levels, rewards and profile data will reset.\nThis cannot be undone."), Say("Sıfırla", "Reset"), () =>
                {
                    Save.Reset();
                    Audio.Apply(Save.Data);
                    ShowTitle();
                }));
            ActionButton(body, Say("Oyundan çık", "Quit game"), 34, 359, 352, "nav", () =>
                Confirm(Say("Oyundan çık", "Quit game"), Say("Tamamlanan bölümler kaydedildi.\nOyunu kapatmak istiyor musun?", "Completed levels are saved.\nQuit the game?"), Say("Çık", "Quit"), () => Application.Quit()));
            ActionButton(body, Say("Kapat", "Close"), 104, 501, 212, "green", () => CloseModal(modal.Item1));
        }

        private static readonly string[] ProfileAvatars =
        {
            "captain", "explorer", "owl", "fox", "cat", "cloud",
            "star", "navigator", "mechanic", "postman", "alchemist",
            "cartographer", "falconer", "astronomer", "polar_pilot", "desert_scout",
            "admiral", "storm_pilot", "clockmaker", "crystal_mage",
            "sky_commander", "cloud_architect", "sun_captain", "grand_voyager",
            "dragon", "griffin", "phoenix", "celestial", "emperor_dragon"
        };

        private static string[] ProfileAvatarNames => new string[]
        {
            Say("Kaptan","Captain"), Say("Kâşif","Explorer"), Say("Baykuş","Owl"), Say("Tilki","Fox"), Say("Pilot Kedi","Pilot Cat"), Say("Bulut","Cloud"),
            Say("Yıldız Gözcü","Stargazer"), Say("Rotacı","Navigator"), Say("Makinist","Mechanic"), Say("Gök Postacı","Sky Courier"), Say("Simyacı","Alchemist"),
            Say("Haritacı","Mapmaker"), Say("Şahin Pilot","Falconer"), Say("Gökbilimci","Astronomer"), Say("Kutup Pilotu","Polar Pilot"), Say("Çöl Gözcüsü","Dune Scout"),
            Say("Gök Amirali","Admiral"), Say("Fırtına Pilotu","Storm Pilot"), Say("Saat Ustası","Clockmaker"), Say("Kristal Ustası","Gem Mage"),
            Say("Filo Komutanı","Commander"), Say("Bulut Mimarı","Sky Builder"), Say("Güneş Kaptanı","Sun Captain"), Say("Baş Kaptan","Voyager"),
            Say("Ejderha","Dragon"), Say("Grifon","Griffin"), Say("Anka","Phoenix"), Say("Gök Ruhu","Spirit"), Say("Ejder Kral","Dragon King")
        };

        private static readonly int[] ProfileAvatarPrices =
        {
            0, -1, -1, -1, -1, -1,
            10, 15, 15, 20, 25,
            35, 40, 45, 50, 55,
            70, 80, 90, 100,
            125, 150, 175, 200, 35, 45, 55, 75, 100
        };

        public void OpenProfile() => Profile(0);
        public void OpenChest()
        {
            var modal = ModalRoot(Say("Yıldız Sandığı", "Star Chest"), 512);
            var body = modal.Item2;
            int value = Save.Data.starBalance;
            bool ready = value >= 15;
            string icon = ready ? "gold" : value >= 8 ? "silver" : "bronze";
            for (int i = 0; i < 6; i++)
            {
                var spark = Emblem.Draw(body, "star", 202 + (i % 2 == 0 ? 1 : -1) * (95 + 14 * (i / 2)), 72 + 43 * (i / 2), 12 + 3 * (i / 2));
                UiMotion.Float(spark.rectTransform, 4, 2 + i * .33f);
            }
            var chest = UiKit.CenteredImage(body, "Chest", UiKit.LoadArt("Art/Sprites/chest_" + icon), Color.white, 0, 110, 148, 108);
            UiMotion.Float(chest.rectTransform, 3, 2);
            UiKit.Label(body, value + Say(" / 15 yıldız", " / 15 stars"), 24, UiKit.Gold, TextAnchor.MiddleCenter, 0, 191, 420, 38, true);
            UiKit.Progress(body, "ChestMeter", 83, 230, 254, value / 15f);
            UiKit.Label(body, Say("5–15 elmas ve 1–3 rastgele güçlendirici", "5–15 diamonds and 1–3 random boosters"), 15, UiKit.Cream, TextAnchor.MiddleCenter, 18, 237, 384, 54);
            UiKit.Label(body, Say("Bölümlerde yıldız kazan. Fazla yıldızlar birikir.", "Earn level stars. Extra stars carry over."), 13, UiKit.CreamDark, TextAnchor.MiddleCenter, 20, 284, 380, 37);
            EggMeter(body, -1, 319);
            ActionButton(body, ready ? Say("Sandığı aç", "Open chest") : Say("Kapat", "Close"), 96, 399, 228, ready ? "green" : "gold", () =>
            {
                var loot = ready ? Save.OpenStarChest() : null;
                CloseModal(modal.Item1);
                if (loot != null)
                    RevealLoot(loot, -1);
            });
        }

        private (RectTransform, RectTransform) ModalRoot(string title, float height)
        {
            if (ModalOpen)
                CloseModal(overlay);
            if (Puzzle != null && !Puzzle.Locked)
                Puzzle.Cancel();
            overlay = UiKit.Full(Root, "ModalOverlay");
            var dim = overlay.gameObject.AddComponent<Image>();
            dim.color = new Color(.035f, .035f, .09f, .74f);
            var panel = UiKit.Center(overlay, "Modal", 0, 0, 420, height);
            var bg = panel.gameObject.AddComponent<Image>();
            bg.sprite = UiKit.Shape("panel");
            bg.type = Image.Type.Sliced;
            Craft.Banner(panel, 65, -10, 290, 57);
            var header = UiKit.Label(panel, title, 25, UiKit.Cream, TextAnchor.MiddleCenter, 0, 15, 420, 42, true);
            UiKit.Headline(header);
            header.fontSize = 29;
            UiKit.Shadow(header, UiKit.BrownDark, new Vector2(0, -2));

            bg.pixelsPerUnitMultiplier = 1.45f;
            bg.StartCoroutine(UiMotion.Open(panel));
            var body = UiKit.Full(panel, "Body");
            var close = UiKit.Button(panel, "CloseX", "", UiKit.Shape("red"), Color.white, Color.white, 364, 11, 42, 42, 18, () => CloseModal(overlay));
            Emblem.Draw(close.transform, "cross", 10, 10, 22);
            header.rectTransform.sizeDelta = new Vector2(260, 42);
            header.rectTransform.anchoredPosition = new Vector2(80, 6);
            header.resizeTextForBestFit = true;
            header.resizeTextMinSize = 15;
            header.resizeTextMaxSize = 25;
            return (overlay, body);
        }

        void CloseModal(RectTransform target)
        {
            if (target == null)
                return;
            target.gameObject.SetActive(false);
            Destroy(target.gameObject);
            overlay = null;
            RefreshStats();
            if (Puzzle != null)
                Puzzle.UpdateStock();
            if (ship != null)
                ship.sprite = UiKit.Airship(Save.Data.ship);

            if (portrait != null)
                portrait.transform.Find("AvatarMask/AvatarPic").GetComponent<Image>().sprite = UiKit.Avatar(Save.Data.avatar);
            if (activeScreen != null && activeScreen.name == "Title")
            {
                var icon = activeScreen.transform.Find("Nav/Profile/AvatarRing/AvatarMask/AvatarPic");
                if (icon != null)
                    icon.GetComponent<Image>().sprite = UiKit.Avatar(Save.Data.avatar);
            }
        }

        public void ClearNotice()
        {
            if (!toastObject || toastObject.name != "ShortWord")
                return;
            Destroy(toastObject);
            toastObject = null;
        }
        public void Toast(string message, bool shortWord = false)
        {
            if (toastObject != null)
                Destroy(toastObject);
            var bg = UiKit.Center(Root, shortWord ? "ShortWord" : "Toast", 0, Puzzle != null && !ModalOpen ? 333 : !ModalOpen && activeScreen && activeScreen.GetComponent<HavenScreen>() ? 240 : -222, 390, 58);
            var img = bg.gameObject.AddComponent<Image>();
            img.sprite = UiKit.Shape("dark");
            img.type = Image.Type.Sliced;
            img.raycastTarget = false;
            UiKit.CenteredLabel(bg, message, 15, UiKit.Cream, TextAnchor.MiddleCenter, 0, 0, 368, 58, true);
            toastObject = bg.gameObject;
            img.StartCoroutine(UiMotion.Open(bg));
            Destroy(toastObject, 1.8f);
        }
    }

    public sealed class StageFit : MonoBehaviour
    {
        public RectTransform stage;
        void LateUpdate()
        {
            if (stage == null)
                return;
            var area = Screen.safeArea;
            if (area.width <= 0 || area.height <= 0)
                return;
            float scale = Mathf.Min(area.width / 460, area.height / 920);
            stage.anchoredPosition = area.center - new Vector2(Screen.width, Screen.height) * .5f;
            stage.localScale = new Vector3(scale, scale, 1);
        }
    }
}

