using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CabaretClub.Core;

namespace CabaretClub.UI
{
    /// <summary>
    /// Clean mid-shift modal popup triggered when an expensive bar/cigar item drops to 0.
    /// Pauses Time.timeScale while open and offers an emergency +5 restock for 5 DIA.
    /// </summary>
    public class MidShiftRestockPopupUI : MonoBehaviour
    {
        private static MidShiftRestockPopupUI _instance;
        private GameObject _root;
        private float _previousTimeScale = 1f;
        private Action _onClosed;

        public static bool IsOpen => _instance != null && _instance._root != null && _instance._root.activeSelf;

        public static void Open(ClubProgressionManager progression, InventoryItem item, Action onClosed = null)
        {
            if (progression == null || item == null) return;
            if (_instance == null)
            {
                var go = new GameObject("MidShiftRestockPopupUI");
                DontDestroyOnLoad(go);
                _instance = go.AddComponent<MidShiftRestockPopupUI>();
            }
            _instance.Show(progression, item, onClosed);
        }

        private void Show(ClubProgressionManager progression, InventoryItem item, Action onClosed)
        {
            if (_root != null)
            {
                Destroy(_root);
                _root = null;
            }

            _onClosed = onClosed;
            _previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;

            var canvasGo = new GameObject("MidShiftRestockCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 520;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;

            _root = canvasGo;

            // Backdrop
            var backdrop = MakePanel(canvasGo.transform, "Backdrop", Vector2.zero, Vector2.one, new Color(0.04f, 0.02f, 0.05f, 0.74f));
            backdrop.raycastTarget = true;

            // Modal card (centered ~620x400 in 1280x720)
            var modal = MakePanel(canvasGo.transform, "ModalCard", new Vector2(0.255f, 0.21f), new Vector2(0.745f, 0.79f), new Color(0.11f, 0.06f, 0.09f, 0.98f));
            var hairline = Resources.Load<Sprite>("UI/Studio_HairlineBox");
            if (hairline != null)
            {
                var borderGo = new GameObject("HairlineBorder", typeof(RectTransform), typeof(Image));
                borderGo.transform.SetParent(modal.transform, false);
                var brt = borderGo.GetComponent<RectTransform>();
                brt.anchorMin = Vector2.zero;
                brt.anchorMax = Vector2.one;
                brt.offsetMin = Vector2.zero;
                brt.offsetMax = Vector2.zero;
                var bimg = borderGo.GetComponent<Image>();
                bimg.sprite = hairline;
                bimg.type = Image.Type.Sliced;
                bimg.color = new Color(0.95f, 0.85f, 0.55f, 0.92f);
                bimg.raycastTarget = false;
            }

            // Header
            CabaretMenuChrome.MakeTMP(modal.transform, "<b>OUT OF STOCK MID-SHIFT!</b>", 22, new Color(0.97f, 0.82f, 0.42f, 1f),
                new Vector2(0.05f, 0.85f), new Vector2(0.68f, 0.96f), TextAlignmentOptions.MidlineLeft);

            var diamondSprite = Resources.Load<Sprite>("UI/Icons/Icon_Diamond");
            if (diamondSprite != null)
            {
                var dIconGo = new GameObject("HeaderDiamondIcon", typeof(RectTransform), typeof(Image));
                dIconGo.transform.SetParent(modal.transform, false);
                var drt = dIconGo.GetComponent<RectTransform>();
                drt.anchorMin = new Vector2(0.75f, 0.875f);
                drt.anchorMax = new Vector2(0.81f, 0.935f);
                drt.offsetMin = Vector2.zero;
                drt.offsetMax = Vector2.zero;
                var dimg = dIconGo.GetComponent<Image>();
                dimg.sprite = diamondSprite;
                dimg.preserveAspect = true;
                dimg.raycastTarget = false;
            }

            CabaretMenuChrome.MakeTMP(modal.transform, $"<b>{progression.diamonds:N0}</b>", 20, new Color(0.32f, 0.82f, 1f, 1f),
                new Vector2(0.81f, 0.85f), new Vector2(0.95f, 0.96f), TextAlignmentOptions.MidlineRight);

            // Gold rule divider
            var ruleGo = new GameObject("GoldRule", typeof(RectTransform), typeof(Image));
            ruleGo.transform.SetParent(modal.transform, false);
            var rrt = ruleGo.GetComponent<RectTransform>();
            rrt.anchorMin = new Vector2(0.04f, 0.835f);
            rrt.anchorMax = new Vector2(0.96f, 0.842f);
            rrt.offsetMin = Vector2.zero;
            rrt.offsetMax = Vector2.zero;
            var rimg = ruleGo.GetComponent<Image>();
            var goldRule = Resources.Load<Sprite>("UI/Studio_GoldRule");
            if (goldRule != null) rimg.sprite = goldRule;
            rimg.color = new Color(0.95f, 0.85f, 0.55f, 0.78f);
            rimg.raycastTarget = false;

            // Item icon box
            var iconBox = MakePanel(modal.transform, "IconBox", new Vector2(0.06f, 0.46f), new Vector2(0.28f, 0.78f), new Color(0.08f, 0.05f, 0.12f, 1f));
            if (hairline != null)
            {
                var ibGo = new GameObject("IconBorder", typeof(RectTransform), typeof(Image));
                ibGo.transform.SetParent(iconBox.transform, false);
                var ibrt = ibGo.GetComponent<RectTransform>();
                ibrt.anchorMin = Vector2.zero;
                ibrt.anchorMax = Vector2.one;
                ibrt.offsetMin = Vector2.zero;
                ibrt.offsetMax = Vector2.zero;
                var ibimg = ibGo.GetComponent<Image>();
                ibimg.sprite = hairline;
                ibimg.type = Image.Type.Sliced;
                ibimg.color = new Color(0.95f, 0.85f, 0.55f, 0.75f);
                ibimg.raycastTarget = false;
            }

            var barSprite = Resources.Load<Sprite>($"UI/Bar/{item.id}");
            if (barSprite != null)
            {
                var iconGo = new GameObject("ItemIcon", typeof(RectTransform), typeof(Image));
                iconGo.transform.SetParent(iconBox.transform, false);
                var irt = iconGo.GetComponent<RectTransform>();
                irt.anchorMin = new Vector2(0.14f, 0.14f);
                irt.anchorMax = new Vector2(0.86f, 0.86f);
                irt.offsetMin = Vector2.zero;
                irt.offsetMax = Vector2.zero;
                var iimg = iconGo.GetComponent<Image>();
                iimg.sprite = barSprite;
                iimg.preserveAspect = true;
                iimg.raycastTarget = false;
            }

            // Item info
            CabaretMenuChrome.MakeTMP(modal.transform, $"<b>{item.itemName}</b>", 24, Color.white,
                new Vector2(0.32f, 0.69f), new Vector2(0.94f, 0.79f), TextAlignmentOptions.MidlineLeft);

            CabaretMenuChrome.MakeTMP(modal.transform, "Stock just hit 0/99!", 17, new Color(0.91f, 0.36f, 0.46f, 1f),
                new Vector2(0.32f, 0.60f), new Vector2(0.94f, 0.68f), TextAlignmentOptions.MidlineLeft);

            string affectedText = GetAffectedGuestsNote(item);
            CabaretMenuChrome.MakeTMP(modal.transform, affectedText, 16, new Color(0.84f, 0.82f, 0.86f, 1f),
                new Vector2(0.32f, 0.44f), new Vector2(0.94f, 0.59f), TextAlignmentOptions.TopLeft);

            // Buttons
            const int diamondCost = 5;
            const int restockQty = 5;
            bool canAfford = progression.diamonds >= diamondCost;

            Color restockBg = canAfford ? new Color(0.78f, 0.16f, 0.42f, 1f) : new Color(0.30f, 0.18f, 0.24f, 0.85f);
            var restockBtn = MakeButton(modal.transform, "RestockBtn",
                canAfford ? $"<b>Emergency Restock +{restockQty}  ({diamondCost} <color=#66DDFF>Diamonds</color>)</b>" : $"<b>Need {diamondCost - progression.diamonds} more <color=#66DDFF>Diamonds</color> to Restock</b>",
                19, Color.white, restockBg, new Vector2(0.06f, 0.22f), new Vector2(0.94f, 0.37f),
                new Color(0.95f, 0.85f, 0.55f, 0.90f), hairline);
            if (diamondSprite != null)
            {
                var bIconGo = new GameObject("BtnDiamondIcon", typeof(RectTransform), typeof(Image));
                bIconGo.transform.SetParent(restockBtn.transform, false);
                var brt = bIconGo.GetComponent<RectTransform>();
                brt.anchorMin = new Vector2(0.86f, 0.22f);
                brt.anchorMax = new Vector2(0.93f, 0.78f);
                brt.offsetMin = Vector2.zero;
                brt.offsetMax = Vector2.zero;
                var bimg = bIconGo.GetComponent<Image>();
                bimg.sprite = diamondSprite;
                bimg.preserveAspect = true;
                bimg.raycastTarget = false;
            }
            restockBtn.interactable = canAfford;
            restockBtn.onClick.AddListener(() =>
            {
                if (progression.RestockWithDiamonds(item.id, diamondCost, restockQty))
                    Close();
            });

            var continueBtn = MakeButton(modal.transform, "ContinueBtn",
                "<b>Continue Without</b>",
                18, new Color(0.94f, 0.92f, 0.95f, 1f), new Color(0.16f, 0.11f, 0.16f, 1f),
                new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.19f),
                new Color(0.65f, 0.62f, 0.68f, 0.65f), hairline);
            continueBtn.onClick.AddListener(Close);

            CabaretUITheme.ApplyToHierarchy(canvasGo.transform);
        }

        private void Close()
        {
            Time.timeScale = _previousTimeScale > 0f ? _previousTimeScale : 1f;
            if (_root != null)
            {
                Destroy(_root);
                _root = null;
            }
            var cb = _onClosed;
            _onClosed = null;
            cb?.Invoke();
        }

        private void OnDestroy()
        {
            if (IsOpen)
                Time.timeScale = _previousTimeScale > 0f ? _previousTimeScale : 1f;
        }

        private static string GetAffectedGuestsNote(InventoryItem item)
        {
            return item.id switch
            {
                "champagne" => "Corporate CEO, Jewelry Magnate & MegaRich guests won't spawn without it.",
                "tequila"   => "Mob Underboss, Jewelry Magnate & VIP guests won't spawn without it.",
                "cuban"     => "Corporate CEO, Cabinet Minister & VIP guests won't spawn without it.",
                "wine"      => "Cabinet Minister & Wealthy guests won't spawn without it.",
                "sake"      => "Cabinet Minister & Wealthy guests won't spawn without it.",
                "clove"     => "Wealthy guests won't spawn without it.",
                _           => "Matching guests won't spawn without it."
            };
        }

        private static Image MakePanel(Transform parent, string name, Vector2 min, Vector2 max, Color col)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.color = col;
            return img;
        }

        private static Button MakeButton(Transform parent, string name, string label, int fontSize, Color textCol,
            Color bgCol, Vector2 min, Vector2 max, Color borderCol, Sprite hairline)
        {
            var img = MakePanel(parent, name, min, max, bgCol);
            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            img.gameObject.AddComponent<StudioButtonPolish>();

            if (hairline != null)
            {
                var bGo = new GameObject("Border", typeof(RectTransform), typeof(Image));
                bGo.transform.SetParent(img.transform, false);
                var brt = bGo.GetComponent<RectTransform>();
                brt.anchorMin = Vector2.zero;
                brt.anchorMax = Vector2.one;
                brt.offsetMin = Vector2.zero;
                brt.offsetMax = Vector2.zero;
                var bimg = bGo.GetComponent<Image>();
                bimg.sprite = hairline;
                bimg.type = Image.Type.Sliced;
                bimg.color = borderCol;
                bimg.raycastTarget = false;
            }

            CabaretMenuChrome.MakeTMP(img.transform, label, fontSize, textCol, Vector2.zero, Vector2.one, TextAlignmentOptions.Center);
            return btn;
        }
    }
}
