using System;
using ChillMusicInformationSync.SMTC;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace ChillMusicInformationSync.UISync
{
    // Children of the game's seek bar: follow MusicUI's canvas, fade, scale and scene lifetime.
    // Neither the empty strip nor the caption intercepts pointer events on the game UI.
    internal sealed class SessionPicker : MonoBehaviour
    {
        private RectTransform strip, left, right;
        private CanvasGroup group;
        private GameObject playlistPanel;
        private bool shown;
        private Text caption;
        private Font font;
        private string[] sources;
        private int active, revision;
        private float appear, leftAppear, rightAppear;
        private static readonly Color Ink = new Color32(225, 219, 242, 255);

        internal static void Attach(MusicUI ui)
        {
            var slider = AccessTools.Field(typeof(MusicUI), "musicProgressSlider")?.GetValue(ui) as Slider;
            if (!slider || slider.GetComponentInChildren<SessionPicker>(true)) return;
            var r = Rect("SMTC Session navigation", slider.transform);
            r.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            // Use slider width as a reference, not screen pixels. This stays aligned even
            // when the game moves the entire player or changes its canvas scale.
            r.anchorMin = new Vector2(0, .5f); r.anchorMax = new Vector2(1, .5f);
            r.sizeDelta = Vector2.zero;
            var picker = r.gameObject.AddComponent<SessionPicker>();
            picker.playlistPanel = AccessTools.Field(typeof(MusicUI), "_playlistParentObject")?.GetValue(ui) as GameObject;
        }
        private static RectTransform Rect(string name, Transform parent)
        {
            var r = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            r.SetParent(parent, false); r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f, .5f);
            return r;
        }
        private static void Shadow(Graphic g)
        {
            var shadow = g.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0, 0, 0, .75f); shadow.effectDistance = new Vector2(0, -1.5f);
        }
        private RectTransform Arrow(int dir)
        {
            var r = Rect(dir < 0 ? "Previous audio source" : "Next audio source", strip);
            r.anchorMin = r.anchorMax = new Vector2(dir < 0 ? 0 : 1, .5f);
            var hit = r.gameObject.AddComponent<Image>(); hit.color = Color.clear;
            var b = r.gameObject.AddComponent<Button>(); b.targetGraphic = hit;
            var nav = b.navigation; nav.mode = Navigation.Mode.None; b.navigation = nav;
            b.onClick.AddListener(() => Select(dir));
            // A single unfilled chevron, deliberately unlike the game's solid track-skip icons.
            foreach (int sign in new[] {-1, 1}) {
                var stroke = Rect("Chevron", r); stroke.sizeDelta = new Vector2(9, 2.4f);
                stroke.anchoredPosition = new Vector2(0, sign * 2.7f);
                stroke.localRotation = Quaternion.Euler(0, 0, -dir * sign * 40);
                var ink = stroke.gameObject.AddComponent<Image>(); ink.color = Ink; ink.raycastTarget = false; Shadow(ink);
            }
            return r;
        }
        private void Awake()
        {
            strip = (RectTransform)transform; group = gameObject.AddComponent<CanvasGroup>();
            left = Arrow(-1); right = Arrow(1);
            var text = Rect("Active source and count", strip);
            text.anchorMin = new Vector2(.08f, 0); text.anchorMax = new Vector2(.92f, 1); text.sizeDelta = Vector2.zero;
            caption = text.gameObject.AddComponent<Text>();
            font = Font.CreateDynamicFontFromOSFont(new[] {"Segoe UI", "Microsoft YaHei UI", "Yu Gothic UI", "Arial"}, 18);
            caption.font = font; caption.alignment = TextAnchor.MiddleCenter; caption.color = Ink;
            caption.supportRichText = false; caption.raycastTarget = false; Shadow(caption);
        }
        private void OnEnable()
        {
            SMTCImport.Instance.SMTCDataChanged += Changed; appear = 0; Refresh();
        }
        private void OnDisable() { SMTCImport.Instance.SMTCDataChanged -= Changed; }
        private void OnDestroy() { if (font) Destroy(font); }
        private void Changed(SMTCImport.SMTC_EventType kind)
        {
            if (kind == SMTCImport.SMTC_EventType.SessionChanged || kind == SMTCImport.SMTC_EventType.SessionListChanged) Refresh();
        }
        private static string Friendly(string id)
        {
            int bang = id.IndexOf('!');
            if (bang > 0) { id = id.Substring(0, bang); int suffix = id.LastIndexOf('_'); if (suffix > 0) id = id.Substring(0, suffix); }
            int slash = Math.Max(id.LastIndexOf('/'), id.LastIndexOf('\\')); if (slash >= 0) id = id.Substring(slash + 1);
            if (id.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) id = id.Substring(0, id.Length - 4);
            if (id.StartsWith("Microsoft.", StringComparison.OrdinalIgnoreCase)) id = id.Substring(10);
            return id.Length > 26 ? id.Substring(0, 25) + "…" : id;
        }
        private void Refresh()
        {
            sources = SMTCImport.Instance.GetSessions(out active, out revision);
            ApplyVisibility(ShouldShow());
        }
        private bool ShouldShow() => sources != null && sources.Length > 1 && active >= 0 && active < sources.Length
            && SMTCStatus.IsControlledByMod && (SMTCStatus.IsPlaying || SMTCStatus.IsPausedInGame) && !SMTCStatus.IsSwitchingToBuiltIn
            && !(playlistPanel && playlistPanel.activeInHierarchy);

        private void ApplyVisibility(bool visible)
        {
            if (!visible || !shown) appear = 0;
            shown = visible;
            caption.text = visible ? $"{Friendly(sources[active])}   ·   {active + 1} / {sources.Length}" : "";
            caption.enabled = visible;
            SetArrowVisible(left, visible && active > 0, ref leftAppear);
            SetArrowVisible(right, visible && active < sources.Length - 1, ref rightAppear);
            group.blocksRaycasts = visible && appear >= Duration; group.alpha = visible ? group.alpha : 0;
        }
        private static void SetArrowVisible(RectTransform arrow, bool visible, ref float elapsed)
        {
            if (!visible || !arrow.gameObject.activeSelf) elapsed = 0;
            arrow.gameObject.SetActive(visible);
        }
        private void Select(int direction)
        {
            if (!ShouldShow() || active + direction < 0 || active + direction >= sources.Length) return;
            if (!SMTCStatus.IsControlledByMod) MusicUISync.PauseGameMusic();
            SMTCStatus.IsControlledByMod = true; SMTCStatus.IsSwitchingToBuiltIn = false;
            SMTCImport.SMTC_SelectSession(direction, revision, 1);
        }
        private const float Duration = .36f;
        private static float Ease(float elapsed) => 1 - Mathf.Pow(1 - elapsed / Duration, 3);
        private static void PlaceArrow(RectTransform arrow, float sign, float unit, ref float elapsed)
        {
            if (!arrow.gameObject.activeSelf) return;
            elapsed = Mathf.Min(Duration, elapsed + Time.unscaledDeltaTime);
            float ease = Ease(elapsed);
            arrow.localScale = Vector3.one * (unit * (.65f + .35f * ease));
            arrow.anchoredPosition = new Vector2(sign * (13 + 7 * (1 - ease)) * unit, 0);
        }
        private float lastWidth = -1;
        private void LateUpdate()
        {
            // Keep hidden through the native playlist's closing fade. Opening and closing
            // it does not necessarily generate a Windows media event.
            bool visible = ShouldShow();
            if (visible != shown) ApplyVisibility(visible);
            if (!visible) return;
            float width = strip.rect.width;
            if (width < 1 || (appear >= Duration && Mathf.Approximately(width, lastWidth)
                && (!left.gameObject.activeSelf || leftAppear >= Duration)
                && (!right.gameObject.activeSelf || rightAppear >= Duration))) return;
            lastWidth = width;
            appear = Mathf.Min(Duration, appear + Time.unscaledDeltaTime);
            float ease = Ease(appear);
            float unit = width / 388f;
            strip.anchoredPosition = new Vector2(0, -19 * unit); strip.sizeDelta = new Vector2(0, 26 * unit);
            left.sizeDelta = right.sizeDelta = new Vector2(26, 24);
            PlaceArrow(left, 1, unit, ref leftAppear);
            PlaceArrow(right, -1, unit, ref rightAppear);
            caption.fontSize = Mathf.Max(10, Mathf.RoundToInt(12 * unit));
            group.alpha = ease; group.blocksRaycasts = ease > .9f;
        }
    }
}
