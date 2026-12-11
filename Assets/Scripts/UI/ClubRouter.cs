using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using CabaretClub.Core;
using CabaretClub.Floor;

namespace CabaretClub.UI
{
    public partial class CabaretMenuController : MonoBehaviour
    {
        private readonly Stack<ScreenState> navHistory = new Stack<ScreenState>();

        public void NavigateTo(ScreenState next, bool pushHistory = true)
        {
            if (pushHistory && state != ScreenState.Hidden && state != next)
                navHistory.Push(state);
            state = next;
            Redraw();
        }

        public void NavigateBack(ScreenState fallback = ScreenState.Hub)
        {
            state = navHistory.Count > 0 ? navHistory.Pop() : fallback;
            Redraw();
        }

        private static RectTransform CreateMenuRow(RectTransform parent, string label, bool selected, float yMin, float yMax, Action onClick, bool centerLabel = false)
        {
            var hiSp = CabaretMenuChrome.LoadMakeoverSprite("Makeover_RowHighlight");
            var row = new GameObject($"Row_{label}", typeof(RectTransform));
            row.transform.SetParent(parent, false);
            var rrt = row.GetComponent<RectTransform>();
            rrt.anchorMin = new Vector2(0.05f, yMin); rrt.anchorMax = new Vector2(0.95f, yMax);
            rrt.offsetMin = Vector2.zero; rrt.offsetMax = Vector2.zero;
            var img = row.AddComponent<Image>();
            if (selected)
            {
                if (hiSp != null) { img.sprite = hiSp; img.color = Color.white; }
                else img.color = CabaretMenuChrome.MagentaSel;
            }
            else
            {
                // Borderless floating row over Ginza Art-Deco velvet backdrop
                img.color = new Color(1f, 1f, 1f, 0.01f);
            }

            var btn = row.AddComponent<Button>();
            btn.targetGraphic = img;
            CabaretIconCatalog.EnforceMinTouchTarget(rrt, 48f);
            var cb = btn.colors;
            cb.normalColor      = img.color;
            cb.highlightedColor = selected ? Color.white : new Color(0.72f, 0.14f, 0.40f, 0.48f);
            cb.pressedColor     = new Color(0.78f, 0.14f, 0.44f, 0.88f);
            cb.selectedColor    = img.color;
            btn.colors = cb;
            btn.onClick.AddListener(() => onClick?.Invoke());
            row.AddComponent<StudioButtonPolish>();

            var align = centerLabel ? TextAlignmentOptions.Center : TextAlignmentOptions.MidlineLeft;
            float leftX = centerLabel ? 0.02f : (selected ? 0.10f : 0.04f);
            var pad = centerLabel ? Vector4.zero : new Vector4(6f, 1f, 6f, 1f);
            var txt = CabaretMenuChrome.MakeTMP(row.transform, label, 19, selected ? Color.white : new Color(0.97f, 0.93f, 0.95f, 1f),
                new Vector2(leftX, 0.04f), new Vector2(0.96f, 0.96f), align, pad);
            txt.enableAutoSizing = true;
            txt.fontSizeMin = 12f;
            txt.fontSizeMax = 20f;
            txt.raycastTarget = false;
            return rrt;
        }

        private static void DrawPromptBar(RectTransform parent, (string label, Action act)[] prompts)
        {
            var boxSp = Resources.Load<Sprite>("UI/Studio_HairlineBox");
            var bar = new GameObject("PromptBar", typeof(RectTransform));
            bar.transform.SetParent(parent, false);
            var brt = bar.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0.055f, 0.028f); brt.anchorMax = new Vector2(0.945f, 0.090f);
            brt.offsetMin = Vector2.zero; brt.offsetMax = Vector2.zero;
            bar.AddComponent<Image>().color = new Color(0.08f, 0.02f, 0.06f, 0.55f);
            var hlg = bar.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 8f;
            hlg.padding = new RectOffset(4, 4, 3, 3);
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true; hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true; hlg.childForceExpandHeight = true;

            foreach (var (lbl, cb) in prompts)
            {
                var btnObj = new GameObject($"Btn_{lbl}", typeof(RectTransform));
                btnObj.transform.SetParent(bar.transform, false);
                var le = btnObj.AddComponent<LayoutElement>();
                le.minWidth = 0f;
                le.preferredWidth = 1f;
                le.flexibleWidth = 1f;
                var bImg = btnObj.AddComponent<Image>();
                if (boxSp != null) { bImg.sprite = boxSp; bImg.type = Image.Type.Sliced; bImg.pixelsPerUnitMultiplier = 1f; bImg.color = new Color(0.94f, 0.82f, 0.56f, 0.94f); }
                else bImg.color = new Color(0.14f, 0.04f, 0.10f, 0.92f);
                var txtColor = boxSp != null ? new Color(0.11f, 0.05f, 0.06f, 1f) : new Color(1.00f, 0.96f, 0.88f, 1f);
                var txt = CabaretMenuChrome.MakeTMP(btnObj.transform, lbl, 16, txtColor, Vector2.zero, Vector2.one, TextAlignmentOptions.Center);
                txt.margin = new Vector4(6f, 2f, 6f, 2f);
                txt.enableAutoSizing = true;
                txt.fontSizeMin = 13f;
                txt.fontSizeMax = 17f;
                txt.raycastTarget = false;
                var act = cb;
                var btn = btnObj.AddComponent<Button>();
                btn.targetGraphic = bImg;
                btn.onClick.AddListener(() => act?.Invoke());
                btnObj.AddComponent<StudioButtonPolish>();
            }
        }


        private void BuildNoticeBanner(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Sprite boxSp, string notice, float fontSize, bool singleLine = false)
        {
            bool isCurrencyShortage = !string.IsNullOrEmpty(notice) &&
                (notice.Contains("Not enough") || notice.Contains("Need ¥") || notice.Contains("Need "));
            var popGo = new GameObject(name, typeof(RectTransform));
            popGo.transform.SetParent(parent, false);
            var prt = popGo.GetComponent<RectTransform>();
            prt.anchorMin = anchorMin; prt.anchorMax = anchorMax;
            prt.offsetMin = Vector2.zero; prt.offsetMax = Vector2.zero;
            var pImg = popGo.AddComponent<Image>();
            if (boxSp != null) { pImg.sprite = boxSp; pImg.type = Image.Type.Sliced; pImg.pixelsPerUnitMultiplier = 1f; pImg.color = new Color(0.92f, 0.22f, 0.36f, 0.96f); }
            else pImg.color = new Color(0.45f, 0.08f, 0.16f, 0.95f);

            string display = isCurrencyShortage
                ? (singleLine
                    ? $"<b>{notice}</b>  <color=#FFE070><u>[Buy in Store >]</u></color>"
                    : $"<b>{notice}</b>\n<color=#FFE070><u>Tap to Buy in Store ></u></color>")
                : $"<b>{notice}</b>";

            var tmp = CabaretMenuChrome.MakeTMP(popGo.transform, display, fontSize, new Color(1f, 0.90f, 0.86f),
                new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f), TextAlignmentOptions.Center);
            tmp.enableAutoSizing = true; tmp.fontSizeMin = 11f; tmp.fontSizeMax = fontSize;

            if (isCurrencyShortage)
            {
                var btn = popGo.AddComponent<Button>();
                btn.targetGraphic = pImg;
                var captureState = state;
                btn.onClick.AddListener(() => OpenStore(captureState));
                popGo.AddComponent<StudioButtonPolish>();
            }
        }


        private void DrawMenuTourOverlay(string title, string body, int stepIdx, int totalSteps, Vector2 cardMin, Vector2 cardMax, Action onNext, Action onSkip)
        {
            var dim = new GameObject("MenuTourOverlay", typeof(RectTransform), typeof(Image));
            dim.transform.SetParent(rootCanvasPanel.transform, false);
            var drt = dim.GetComponent<RectTransform>();
            drt.anchorMin = Vector2.zero; drt.anchorMax = Vector2.one;
            drt.offsetMin = Vector2.zero; drt.offsetMax = Vector2.zero;
            dim.GetComponent<Image>().color = new Color(0.02f, 0.01f, 0.04f, 0.62f);

            var card = new GameObject("TourCard", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(dim.transform, false);
            var crt = card.GetComponent<RectTransform>();
            crt.anchorMin = cardMin; crt.anchorMax = cardMax;
            crt.offsetMin = Vector2.zero; crt.offsetMax = Vector2.zero;
            card.GetComponent<Image>().color = new Color(0.08f, 0.02f, 0.10f, 0.96f);
            var cOut = card.AddComponent<Outline>();
            cOut.effectColor = new Color(0.95f, 0.78f, 0.36f, 0.96f);
            cOut.effectDistance = new Vector2(2f, -2f);

            var tTmp = CabaretMenuChrome.MakeTMP(card.transform, $"<b>{title}</b>  <color=#CFC6D4>({stepIdx + 1}/{totalSteps})</color>", 23, new Color(1f, 0.86f, 0.42f),
                new Vector2(0.05f, 0.68f), new Vector2(0.95f, 0.92f), TextAlignmentOptions.Center);
            tTmp.enableAutoSizing = true; tTmp.fontSizeMin = 18f; tTmp.fontSizeMax = 25f;
            var bTmp = CabaretMenuChrome.MakeTMP(card.transform, body, 20, Color.white,
                new Vector2(0.06f, 0.28f), new Vector2(0.94f, 0.68f), TextAlignmentOptions.Center);
            bTmp.enableAutoSizing = true; bTmp.fontSizeMin = 16f; bTmp.fontSizeMax = 22f;

            var skipRt = CreateMenuRow(card.GetComponent<RectTransform>(), "Skip", false, 0.06f, 0.24f, onSkip, centerLabel: true);
            if (skipRt != null) { skipRt.anchorMin = new Vector2(0.06f, 0.06f); skipRt.anchorMax = new Vector2(0.42f, 0.24f); }
            var nextRt = CreateMenuRow(card.GetComponent<RectTransform>(), stepIdx + 1 >= totalSteps ? "Got It!" : "Next >", true, 0.06f, 0.24f, onNext, centerLabel: true);
            if (nextRt != null) { nextRt.anchorMin = new Vector2(0.46f, 0.06f); nextRt.anchorMax = new Vector2(0.94f, 0.24f); }
        }
    }
}
