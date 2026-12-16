using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Skyword.UI;
using Skyword.Core;
using static Skyword.UI.UiKit;
using static Skyword.Core.GameData;

namespace Skyword.Screens
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ValleyStrip : MaskableGraphic
    {
        public Texture art;
        public bool fade;
        public override Texture mainTexture => art;
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            for (int i = 0; i <= 14; i++)
            {
                float v = i / 14f;
                Color32 c = new Color(1, 1, 1, fade ? Mathf.SmoothStep(0, 1, v * 6) : 1);
                vh.AddVert(new Vector2(r.xMin, r.yMin + v * r.height), c, new Vector2(0, v));
                vh.AddVert(new Vector2(r.xMax, r.yMin + v * r.height), c, new Vector2(1, v));
                if (i == 0)
                    continue;
                int k = i * 2;
                vh.AddTriangle(k - 2, k, k + 1);
                vh.AddTriangle(k - 2, k + 1, k - 1);
            }
        }
    }

    public sealed class MapScreen : MonoBehaviour
    {
        const float Step = 148, Height = Step * 50 + 390;
        SkywordApp app;
        RectTransform land, ship;
        float facing = 1;
        ScrollRect scroll;
        Text heading, stars;
        Button open;
        int location, region = -1, firstId;
        bool moving;
        int swipeFrame = -1;
#if ENABLE_INPUT_SYSTEM
        UnityEngine.InputSystem.InputAction press;
        Vector2 pressAt;
        float before;
        bool tracking;
        void OnEnable()
        {
            press=new UnityEngine.InputSystem.InputAction(type:UnityEngine.InputSystem.InputActionType.Button,binding:"<Mouse>/leftButton");
            press.performed+=e=>
            {
                tracking=false;
                if(!scroll || moving || app.ModalOpen || app.InTransit)return;
                pressAt=((UnityEngine.InputSystem.Mouse)e.control.device).position.ReadValue();
                if(!RectTransformUtility.RectangleContainsScreenPoint(scroll.viewport,pressAt))return;
                before=land.anchoredPosition.y;
                tracking=true;
            };
            press.canceled+=e=>
            {
                if(!tracking)return;
                tracking=false;
                if(!scroll || moving || app.ModalOpen || app.InTransit || Mathf.Abs(land.anchoredPosition.y-before)>1)return;
                var end=((UnityEngine.InputSystem.Mouse)e.control.device).position.ReadValue();
                if(!RectTransformUtility.RectangleContainsScreenPoint(scroll.viewport,end))return;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(scroll.viewport,pressAt,null,out var a);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(scroll.viewport,end,null,out var b);
                if(Mathf.Abs(b.y-a.y)<11)return;
                swipeFrame=Time.frameCount;
                scroll.StopMovement();
                land.anchoredPosition=Vector2.up*Mathf.Clamp(before+b.y-a.y,0,Height-676);
                Region();
            };
            press.Enable();
        }
        void OnDisable()
        {
            tracking=false;
            press?.Dispose();
            press=null;
        }
#endif
        static Vector2 Node(float level)
        {
            float z = (level - 1) * 1.18f;
            return new Vector2(110 * Mathf.Sin(z) + 17 * Mathf.Sin(2 * z), -Height * .5f + 253 + (level - 1) * Step);
        }
        float Offset(float level) => Mathf.Clamp(Height * .5f - Node(level).y - 435, 0, Height - 676);
        public static void Build(SkywordApp app, RectTransform screen, int start)
        {
            screen.gameObject.AddComponent<MapScreen>().Draw(app, screen, start);
        }
        void Draw(SkywordApp owner, RectTransform screen, int start)
        {
            app = owner;
            firstId = LapStart(start);
            location = Local(start);
            int current = Mathf.Min(50, app.Save.Data.currentLevel - firstId);
            Background(screen, "Art/Backgrounds/" + GetBiome(start).bgKey);
            var view = TopLeft(screen, "Valleys", 0, 124, 460, 676);
            view.gameObject.AddComponent<Image>().color = Color.clear;
            view.gameObject.AddComponent<RectMask2D>();
            scroll = view.gameObject.AddComponent<ScrollRect>();
            land = TopLeft(view, "Journey", 0, 0, 460, Height);
            scroll.viewport = view;
            scroll.content = land;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.scrollSensitivity = 34;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.decelerationRate = .09f;
            for (int i = 0; i < 10; i++)
            {
                float y = Height - ((i + 1) * Step * 5 + 179);
                if (i == 9)
                    y = 0;
                var band = TopLeft(land, "Region", 0, y, 460, Step * 5 + 149 + (i == 9 ? 211 : 0) + (i == 0 ? 30 : 0));
                var g = band.gameObject.AddComponent<ValleyStrip>();
                g.art = LoadArt("Art/Backgrounds/" + GetBiome(i * 5 + 1).bgKey).texture;
                g.fade = i != 0;
                g.raycastTarget = false;
                g.SetAllDirty();
            }
            var path = new List<Vector2>();
            for (int i = 0; i <= 49 * 9; i++)
                path.Add(Node(1 + i / 9f));
            void Trail(float width, Color color, List<Vector2> route)
            {
                var line = Full(land, "Road").gameObject.AddComponent<LineGraphic>();
                line.raycastTarget = false;
                line.width = width;
                line.color = color;
                line.SetPoints(route);
            }
            Trail(19, new Color(.24f, .09f, .01f, .55f), path);
            Trail(13, Hex("#FFE7AA"), path);
            if (current > 1)
                Trail(8, Hex("#25BFA8"), path.GetRange(0, (current - 1) * 9 + 1));
            for (int lv = 1; lv <= 50; lv++)
            {
                int id = firstId + lv;
                var v = Node(lv);
                bool unlocked = lv <= current;
                float size = lv == current ? 78 : 65;
                var button = Button(land, "Node" + lv, "", Shape(lv == current ? "medal" : unlocked ? "orb" : "locked"), Color.white, Cream, 230 + v.x - size / 2, Height / 2 - v.y - size / 2, size, size, 22, () => Choose(id));
                var label = CenteredLabel(button.transform, id.ToString(), lv == current ? 31 : 25, unlocked && lv != current ? Color.white : BrownDark, TextAnchor.MiddleCenter, 0, 2, 60, 48, true);
                Headline(label);
                label.resizeTextMinSize = 10;
                label.resizeTextMaxSize = lv == current ? 31 : 25;
                label.resizeTextForBestFit = true;
                if (!unlocked)
                    Emblem.Draw(button.transform, "lock", 38, 39, 25);
                else
                for (int j = 0; j < app.Save.GetStars(id); j++)
                    Emblem.Draw(button.transform, "star", size / 2 - 32 + j * 21, size - 16 + (j == 1 ? 3 : 0), 22);
            }
            ship = CenteredImage(land, "MapShip", Airship(app.Save.Data.ship), Color.white, 0, 0, 105, 105).rectTransform;
            if (app.Save.Data.buddy >= 0)
                BuddyFlight.Spawn(ship, app.Save, 8, 74, 42, 8);
            Place(location);
            app.TopBar(screen, false, true);
            var ribbon = Image(screen, "ChestDock", Shape("panel_dark"), Color.white, 14, 64, 315, 54, true);
            Image(ribbon.transform, "Chest", LoadArt("Art/Sprites/chest_gold"), Color.white, 7, 3, 53, 44);
            Label(ribbon.transform, Say("Yıldız Sandığı", "Star Chest"), 16, Cream, TextAnchor.MiddleLeft, 65, 0, 159, 35, true);
            stars = Label(ribbon.transform, "", 11, Gold, TextAnchor.MiddleLeft, 65, 24, 159, 25);
            open = Button(ribbon.transform, "Open", "", Shape("gold"), Color.white, BrownDark, 226, 7, 81, 39, 14, app.OpenChest);
            Button(screen, "Quests", Say("Görevler", "Quests"), Shape("blue"), Color.white, Color.white, 333, 65, 115, 53, 16, app.OpenQuests);
            var nav = Image(screen, "Dock", Shape("panel"), Color.white, 6, 799, 448, 115, true);
            heading = Label(nav.transform, "", 15, Gold, TextAnchor.MiddleCenter, 85, 5, 278, 26, true);
            Button(nav.transform, "Go", Say("Bölüm ", "Level ") + (firstId + current), Shape("green"), Color.white, Color.white, 112, 34, 224, 65, 22, () => Choose(firstId + current));
            void Nav(string kind, string title, int x, UnityEngine.Events.UnityAction act)
            {
                var b = Button(nav.transform, kind, "", Shape("nav"), Color.white, Cream, x, 10, 88, 90, 14, () => act());
                Craft.Icon(b.transform, kind, 16, 0, 56);
                Label(b.transform, title, 14, Cream, TextAnchor.MiddleCenter, 0, 52, 88, 29, true);
            }
            Nav("home", Say("Ana menü", "Home"), 12, app.ShowTitle);
            Nav("shop", Say("Market", "Shop"), 348, app.OpenMarket);
            if (firstId > 0)
                Button(screen, "PreviousLap", "‹ " + firstId, Shape("nav"), Color.white, Cream, 9, 747, 81, 44, 15, () => app.ShowLap(firstId));
            if (firstId + 50 < app.Save.Data.currentLevel)
                Button(screen, "NextLap", (firstId + 51) + " ›", Shape("nav"), Color.white, Cream, 370, 747, 81, 44, 15, () => app.ShowLap(firstId + 51));
            app.EventBadge(screen, 8, 142);
            scroll.onValueChanged.AddListener(_ => Region());
            Region();
            Refresh();
        }

        void Region()
        {
            int lv = Mathf.Clamp(1 + Mathf.RoundToInt((Height - 435 - land.anchoredPosition.y - 253) / Step), 1, 50);
            int next = (lv - 1) / 10;
            if (next == region)
                return;
            region = next;
            var b = GetBiome(lv);
            app.SetPanorama(LoadArt("Art/Backgrounds/" + b.bgKey));
            heading.text = b.GetName(Lang) + "   •   " + (firstId + b.levelStart) + "–" + (firstId + b.levelEnd);
            app.Audio.PlayMusic(b.musicKey);
        }
        public void Refresh()
        {
            if (!ship || !open)
                return;
            ship.GetComponent<Image>().sprite = Airship(app.Save.Data.ship);
            var value = app.Save.Data.starBalance;
            stars.text = value + " / 15";
            open.GetComponentInChildren<Text>().text = value >= 15 ? Say("Aç", "Open") : Say("İncele", "View");
        }
        void Place(int id)
        {
            land.anchoredPosition = Vector2.up * Offset(id);
            ship.anchoredPosition = Node(id) + Vector2.up * 83;
        }
        void Update()
        {
            if (!moving)
                ship.anchoredPosition = Node(location) + Vector2.up * (83 + 3 * Mathf.Sin(Time.unscaledTime * 2));
        }
        public void Choose(int id)
        {
            if (moving || app.ModalOpen || app.InTransit || swipeFrame == Time.frameCount)
                return;
            if (!app.Save.IsUnlocked(id))
            {
                app.Toast(Say("Önce ", "Complete level ") + (id - 1) + Say(". bölümü tamamla.", " first."));
                return;
            }
            StartCoroutine(FlyTo(Local(id), false));
        }
        public void Depart(int id)
        {
            if (!moving)
                StartCoroutine(FlyTo(Local(id), true));
        }
        IEnumerator FlyTo(int id, bool depart)
        {
            moving = true;
            scroll.StopMovement();
            scroll.enabled = false;
            var cover = Full(transform, "TravelLock").gameObject.AddComponent<Image>();
            cover.color = Color.clear;
            var origin = land.anchoredPosition.y;
            if (Mathf.Abs(origin - Offset(location)) > 580 && id != location)
            {
                location = Mathf.Clamp(id + (location > id ? 3 : -3), 1, 50);
            }
            bool same = location == id;
            var from = Node(location);
            var to = Node(id);
            float dx = to.x - from.x;
            float heading = Mathf.Abs(dx) < 3 ? facing : Mathf.Sign(dx);
            bool turn = heading != facing;
            float duration = depart ? .62f : same ? .28f : Mathf.Clamp(.84f + .10f * Mathf.Abs(location - id), .94f, 1.76f);
            if (depart || !same)
                app.Audio.Cue(depart ? "flight" : "jet");
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / duration)
            {
                float u = turn ? Mathf.Clamp01((t - .16f) / .84f) : t;
                float k = Mathf.SmoothStep(0, 1, u), lift = Mathf.Sin(Mathf.PI * k);
                land.anchoredPosition = new Vector2(0, Mathf.Lerp(origin, Offset(id), k));
                // A single arc keeps horizontal travel monotonic even around a bend.
                var point = Vector2.Lerp(from, to, k);
                float climb = depart ? 480 * k * k : same ? 0 : lift * 35;
                if (depart)
                    point.x += facing * 92 * k;
                ship.anchoredPosition = point + Vector2.up * (83 + climb);
                float yaw = turn ? Mathf.Cos(Mathf.PI * Mathf.SmoothStep(0, 1, t / .20f)) : 1;
                float pitch = depart ? 24 * k : Mathf.Sign(to.y - from.y) * lift * 12;
                ship.localRotation = Quaternion.Euler(0, 0, heading * pitch);
                float size = 1 + lift * .09f - (depart ? .32f * k : 0);
                ship.localScale = new Vector3(size * facing * yaw, size, 1);
                Region();
                yield return null;
            }
            location = id;
            facing = heading;
            ship.localRotation = Quaternion.identity;
            ship.localScale = new Vector3(facing, 1, 1);
            Destroy(cover.gameObject);
            if (depart)
            {
                app.ShowPuzzle(firstId + id);
                yield break;
            }
            Place(id);
            scroll.enabled = true;
            moving = false;
            if (!same)
                app.Audio.Cue("landing");
            app.PreviewLevel(firstId + id);
        }
    }
}
