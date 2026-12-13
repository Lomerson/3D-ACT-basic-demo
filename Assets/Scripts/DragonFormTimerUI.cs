using UnityEngine;

namespace ActionDemo
{
    /// <summary>
    /// Immersive high-transparency large bold background countdown UI for:
    /// 1) Q1 3.00s Ultimate Animation Simulation ("大招动画模拟 3.00s")
    /// 2) Full Dragon Form ("升腾之赤" / Enhanced 2) 13.00s countdown accurate to 0.01s,
    ///    with a floating "+0.50s" extension callout when E2 extends the timer.
    /// </summary>
    public class DragonFormTimerUI : MonoBehaviour
    {
        public ActionCharacterController player;

        public RectTransform timerRoot;
        public UnityEngine.UI.Text subtitleText;
        public UnityEngine.UI.Text bigTimerText;
        public UnityEngine.UI.Text extendPopupText;

        private float _extendPopupTimer;

        public static DragonFormTimerUI EnsureExistsOnCanvas(Transform canvasTransform, ActionCharacterController targetPlayer)
        {
            DragonFormTimerUI ui = canvasTransform.GetComponent<DragonFormTimerUI>();
            if (ui == null) ui = Object.FindObjectOfType<DragonFormTimerUI>();
            if (ui == null) ui = canvasTransform.gameObject.AddComponent<DragonFormTimerUI>();

            ui.player = targetPlayer;
            ui.EnsureBuilt();
            return ui;
        }

        public void EnsureBuilt()
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            if (timerRoot == null)
            {
                Transform found = transform.Find("DragonFormBackgroundTimer");
                if (found != null) timerRoot = found as RectTransform;
            }

            if (timerRoot == null)
            {
                GameObject rootGo = new GameObject("DragonFormBackgroundTimer", typeof(RectTransform));
                rootGo.transform.SetParent(transform, false);
                // Place at first sibling so it sits cleanly behind foreground HUD widgets
                rootGo.transform.SetAsFirstSibling();
                timerRoot = rootGo.GetComponent<RectTransform>();
            }

            timerRoot.anchorMin = new Vector2(0.5f, 0.72f);
            timerRoot.anchorMax = new Vector2(0.5f, 0.72f);
            timerRoot.pivot = new Vector2(0.5f, 0.5f);
            timerRoot.anchoredPosition = Vector2.zero;
            timerRoot.sizeDelta = new Vector2(460f, 140f);

            subtitleText = GetOrCreateText(timerRoot, "TimerSubtitle", new Vector2(0f, 52f), new Vector2(440f, 34f), font, 22, FontStyle.Bold);
            bigTimerText = GetOrCreateText(timerRoot, "BigCountdownDigits", new Vector2(0f, -6f), new Vector2(440f, 108f), font, 84, FontStyle.BoldAndItalic);
            extendPopupText = GetOrCreateText(timerRoot, "ExtendPopup", new Vector2(185f, 6f), new Vector2(140f, 40f), font, 28, FontStyle.Bold);
            extendPopupText.text = "";

            timerRoot.gameObject.SetActive(false);
        }

        public void ShowTimeExtendPopup(float addedSeconds)
        {
            _extendPopupTimer = 0.75f;
            if (extendPopupText != null)
            {
                extendPopupText.text = $"+{addedSeconds:F1}s";
            }
        }

        private void Awake()
        {
            EnsureBuilt();
        }

        private void OnEnable()
        {
            BindEvents(true);
        }

        private void OnDisable()
        {
            BindEvents(false);
        }

        private void Start()
        {
            if (player == null) player = Object.FindObjectOfType<ActionCharacterController>();
            EnsureBuilt();
            BindEvents(true);
        }

        private void BindEvents(bool subscribe)
        {
            if (player == null) return;
            player.OnDragonFormExtended -= ShowTimeExtendPopup;
            if (subscribe)
            {
                player.OnDragonFormExtended += ShowTimeExtendPopup;
            }
        }

        private void LateUpdate()
        {
            if (player == null)
            {
                player = Object.FindObjectOfType<ActionCharacterController>();
                if (player == null) return;
                BindEvents(true);
            }

            if (timerRoot == null) return;

            bool showIntro = player.IsInDragonIntro3s;
            bool showQ22 = player.IsInQ22BreathCutscene;
            bool showActive = player.IsInDragonForm;
            bool visible = showIntro || showQ22 || showActive;

            if (timerRoot.gameObject.activeSelf != visible)
            {
                timerRoot.gameObject.SetActive(visible);
            }
            if (!visible) return;

            if (showIntro)
            {
                subtitleText.text = "【极轨终结 Q1 · 大招动画模拟（无敌）】";
                subtitleText.color = new Color(1.00f, 0.78f, 0.36f, 0.78f);
                bigTimerText.text = $"{player.DragonIntroRemaining:F2}";
                bigTimerText.color = new Color(1.00f, 0.42f, 0.52f, 0.62f);
            }
            else if (showQ22)
            {
                subtitleText.text = "【处决的龙炎 Q2.2 · 终结演出（无敌）】";
                subtitleText.color = new Color(1.00f, 0.38f, 0.68f, 0.85f);
                bigTimerText.text = "龙炎";
                bigTimerText.color = new Color(1.00f, 0.64f, 0.26f, 0.72f);
            }
            else
            {
                float rem = player.DragonFormTimeRemaining;
                bool final2s = rem <= 2.00f;
                subtitleText.text = final2s ? "升腾之赤 · 终结窗口 (按 Q 处决)" : "升腾之赤 · 完全龙化 (强化2)";
                subtitleText.color = final2s
                    ? new Color(1.00f, 0.32f, 0.36f, 0.75f)
                    : new Color(0.98f, 0.56f, 1.00f, 0.55f);

                bigTimerText.text = $"{rem:F2}";
                if (final2s)
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 12f);
                    bigTimerText.color = new Color(1.00f, 0.24f, 0.32f, Mathf.Lerp(0.45f, 0.72f, pulse));
                }
                else
                {
                    bigTimerText.color = new Color(1.00f, 0.36f, 0.56f, 0.44f);
                }
            }

            if (extendPopupText != null)
            {
                if (_extendPopupTimer > 0f)
                {
                    _extendPopupTimer = Mathf.Max(0f, _extendPopupTimer - Time.deltaTime);
                    float p = _extendPopupTimer / 0.75f;
                    extendPopupText.color = new Color(0.42f, 1.00f, 0.68f, p * 0.95f);
                    extendPopupText.rectTransform.anchoredPosition = new Vector2(185f, 6f + (1f - p) * 28f);
                }
                else if (!string.IsNullOrEmpty(extendPopupText.text))
                {
                    extendPopupText.text = "";
                }
            }
        }

        private static UnityEngine.UI.Text GetOrCreateText(
            RectTransform parent,
            string name,
            Vector2 pos,
            Vector2 size,
            Font font,
            int fontSize,
            FontStyle style)
        {
            Transform existing = parent.Find(name);
            GameObject go = existing != null ? existing.gameObject : new GameObject(name, typeof(RectTransform));
            if (existing == null) go.transform.SetParent(parent, false);

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            UnityEngine.UI.Text txt = go.GetComponent<UnityEngine.UI.Text>();
            if (txt == null) txt = go.AddComponent<UnityEngine.UI.Text>();
            txt.font = font;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;

            UnityEngine.UI.Outline outline = go.GetComponent<UnityEngine.UI.Outline>();
            if (outline == null) outline = go.AddComponent<UnityEngine.UI.Outline>();
            outline.effectColor = new Color(0.05f, 0.02f, 0.08f, 0.38f);
            outline.effectDistance = new Vector2(2f, -2f);

            return txt;
        }
    }
}
