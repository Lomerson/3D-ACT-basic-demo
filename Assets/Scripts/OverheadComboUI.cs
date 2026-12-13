using UnityEngine;

namespace ActionDemo
{
    /// <summary>
    /// Displays the active normal attack stage number (1..5) directly above the character's head.
    /// Strictly hidden (no number shown, never shows "0") whenever the character is NOT actively executing
    /// a normal attack or immediately when a normal attack is cancelled/interrupted.
    /// </summary>
    public class OverheadComboUI : MonoBehaviour
    {
        public ActionCharacterController player;
        public Camera worldCamera;
        public Vector3 headWorldOffset = new Vector3(0f, 2.08f, 0f);

        public RectTransform numberRoot;
        public UnityEngine.UI.Text numberText;

        public RectTransform perfectDodgeBannerRoot;
        public UnityEngine.UI.Text perfectDodgeBannerText;

        private RectTransform _canvasRect;
        private int _lastDisplayedStage = -1;
        private float _popTimer;

        public static OverheadComboUI EnsureExistsOnCanvas(Transform canvasTransform, ActionCharacterController targetPlayer)
        {
            OverheadComboUI existing = canvasTransform.GetComponent<OverheadComboUI>();
            if (existing == null)
            {
                existing = Object.FindObjectOfType<OverheadComboUI>();
            }
            if (existing == null)
            {
                existing = canvasTransform.gameObject.AddComponent<OverheadComboUI>();
            }

            existing.player = targetPlayer;
            existing.EnsureBuilt();
            return existing;
        }

        public void EnsureBuilt()
        {
            _canvasRect = GetComponent<RectTransform>();
            Font uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (uiFont == null) uiFont = Resources.GetBuiltinResource<Font>("Arial.ttf");

            if (numberRoot == null)
            {
                Transform found = transform.Find("OverheadComboNumber");
                if (found != null) numberRoot = found as RectTransform;
            }

            if (numberRoot == null)
            {
                GameObject go = new GameObject("OverheadComboNumber", typeof(RectTransform));
                go.transform.SetParent(transform, false);
                numberRoot = go.GetComponent<RectTransform>();
                numberRoot.anchorMin = new Vector2(0.5f, 0.5f);
                numberRoot.anchorMax = new Vector2(0.5f, 0.5f);
                numberRoot.pivot = new Vector2(0.5f, 0.5f);
                numberRoot.sizeDelta = new Vector2(96f, 64f);
            }

            numberText = numberRoot.GetComponent<UnityEngine.UI.Text>();
            if (numberText == null)
            {
                numberText = numberRoot.gameObject.AddComponent<UnityEngine.UI.Text>();
            }
            numberText.font = uiFont;
            numberText.fontSize = 38;
            numberText.fontStyle = FontStyle.Bold;
            numberText.alignment = TextAnchor.MiddleCenter;
            numberText.horizontalOverflow = HorizontalWrapMode.Overflow;
            numberText.verticalOverflow = VerticalWrapMode.Overflow;
            numberText.raycastTarget = false;

            UnityEngine.UI.Outline outline = numberRoot.GetComponent<UnityEngine.UI.Outline>();
            if (outline == null) outline = numberRoot.gameObject.AddComponent<UnityEngine.UI.Outline>();
            outline.effectColor = new Color(0.03f, 0.05f, 0.09f, 0.95f);
            outline.effectDistance = new Vector2(2f, -2f);

            numberRoot.gameObject.SetActive(false);

            // Subtle side callout badge for Perfect Dodge ("极限闪避") so overhead area stays purely for combo numbers 1..5
            if (perfectDodgeBannerRoot == null)
            {
                Transform foundBanner = transform.Find("PerfectDodgeCallout");
                if (foundBanner != null) perfectDodgeBannerRoot = foundBanner as RectTransform;
            }

            if (perfectDodgeBannerRoot == null)
            {
                GameObject bGo = new GameObject("PerfectDodgeCallout", typeof(RectTransform));
                bGo.transform.SetParent(transform, false);
                perfectDodgeBannerRoot = bGo.GetComponent<RectTransform>();
                perfectDodgeBannerRoot.anchorMin = new Vector2(0.5f, 0.5f);
                perfectDodgeBannerRoot.anchorMax = new Vector2(0.5f, 0.5f);
                perfectDodgeBannerRoot.pivot = new Vector2(0.5f, 0.5f);
                perfectDodgeBannerRoot.sizeDelta = new Vector2(220f, 44f);
            }

            perfectDodgeBannerText = perfectDodgeBannerRoot.GetComponent<UnityEngine.UI.Text>();
            if (perfectDodgeBannerText == null)
            {
                perfectDodgeBannerText = perfectDodgeBannerRoot.gameObject.AddComponent<UnityEngine.UI.Text>();
            }
            perfectDodgeBannerText.font = uiFont;
            perfectDodgeBannerText.fontSize = 24;
            perfectDodgeBannerText.fontStyle = FontStyle.BoldAndItalic;
            perfectDodgeBannerText.alignment = TextAnchor.MiddleCenter;
            perfectDodgeBannerText.horizontalOverflow = HorizontalWrapMode.Overflow;
            perfectDodgeBannerText.verticalOverflow = VerticalWrapMode.Overflow;
            perfectDodgeBannerText.color = new Color(0.42f, 0.95f, 1f, 1f);
            perfectDodgeBannerText.text = "极限闪避 · 无敌";
            perfectDodgeBannerText.raycastTarget = false;

            UnityEngine.UI.Outline bOutline = perfectDodgeBannerRoot.GetComponent<UnityEngine.UI.Outline>();
            if (bOutline == null) bOutline = perfectDodgeBannerRoot.gameObject.AddComponent<UnityEngine.UI.Outline>();
            bOutline.effectColor = new Color(0.05f, 0.08f, 0.16f, 0.95f);
            bOutline.effectDistance = new Vector2(1.8f, -1.8f);

            perfectDodgeBannerRoot.gameObject.SetActive(false);
        }

        private void Awake()
        {
            EnsureBuilt();
        }

        private void Start()
        {
            if (player == null) player = Object.FindObjectOfType<ActionCharacterController>();
            if (worldCamera == null) worldCamera = Camera.main;
            EnsureBuilt();
        }

        private void LateUpdate()
        {
            if (player == null)
            {
                player = Object.FindObjectOfType<ActionCharacterController>();
                if (player == null) return;
            }
            if (worldCamera == null)
            {
                worldCamera = Camera.main;
            }

            UpdateOverheadComboDigit();
            UpdatePerfectDodgeCallout();
        }

        private void UpdateOverheadComboDigit()
        {
            if (numberRoot == null || numberText == null) return;

            // Requirement 1: Show digit ONLY while actively executing a normal attack (stages 1..5).
            // Hide completely when not attacking or when cancelled/interrupted (never display 0).
            bool show = player.IsNormalAttacking && player.CurrentComboStage >= 1;
            if (!show)
            {
                if (numberRoot.gameObject.activeSelf)
                {
                    numberRoot.gameObject.SetActive(false);
                }
                _lastDisplayedStage = -1;
                return;
            }

            if (worldCamera == null || _canvasRect == null) return;

            Vector3 worldHead = player.transform.position + headWorldOffset;
            Vector3 screenPt = worldCamera.WorldToScreenPoint(worldHead);
            if (screenPt.z <= 0.05f)
            {
                numberRoot.gameObject.SetActive(false);
                return;
            }

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    _canvasRect,
                    new Vector2(screenPt.x, screenPt.y),
                    null,
                    out Vector2 localPt))
            {
                numberRoot.anchoredPosition = localPt;
            }

            int stage = player.CurrentComboStage;
            if (stage != _lastDisplayedStage)
            {
                _lastDisplayedStage = stage;
                _popTimer = 0.12f;
                numberText.text = stage.ToString();

                bool isFinisher = stage >= player.maxComboStages;
                numberText.fontSize = isFinisher ? 46 : 38;
                numberText.color = isFinisher
                    ? new Color(1.00f, 0.84f, 0.26f, 1f)
                    : new Color(0.86f, 0.96f, 1.00f, 1f);
            }

            float scale = 1f;
            if (_popTimer > 0f)
            {
                _popTimer = Mathf.Max(0f, _popTimer - Time.deltaTime);
                scale = 1f + (_popTimer / 0.12f) * 0.35f;
            }
            numberRoot.localScale = new Vector3(scale, scale, 1f);

            if (!numberRoot.gameObject.activeSelf)
            {
                numberRoot.gameObject.SetActive(true);
            }
        }

        private void UpdatePerfectDodgeCallout()
        {
            if (perfectDodgeBannerRoot == null) return;

            bool showSpecial = player.IsPerfectDodging
                               || player.IsSecondDodging
                               || player.IsChargeStrikeWindowOpen
                               || player.IsExecutingAnyCounter;
            if (!showSpecial || worldCamera == null || _canvasRect == null)
            {
                if (perfectDodgeBannerRoot.gameObject.activeSelf)
                {
                    perfectDodgeBannerRoot.gameObject.SetActive(false);
                }
                return;
            }

            if (perfectDodgeBannerText != null)
            {
                if (player.IsExecutingChargeStrike)
                {
                    perfectDodgeBannerText.text = "冲锋瞬击 · 升龙挑飞!";
                    perfectDodgeBannerText.color = new Color(1.00f, 0.48f, 1.00f, 1f);
                }
                else if (player.IsExecutingPerfectCounter)
                {
                    perfectDodgeBannerText.text = "极限反击 · 无敌!";
                    perfectDodgeBannerText.color = new Color(1.00f, 0.86f, 0.28f, 1f);
                }
                else if (player.IsSecondDodging || player.IsChargeStrikeWindowOpen)
                {
                    perfectDodgeBannerText.text = "二段闪避 · 左键冲锋瞬击!";
                    perfectDodgeBannerText.color = new Color(0.98f, 0.56f, 1.00f, 1f);
                }
                else
                {
                    perfectDodgeBannerText.text = "极限闪避 · 左反击 / 右二段闪";
                    perfectDodgeBannerText.color = new Color(0.42f, 0.95f, 1.00f, 1f);
                }
            }

            Vector3 anchor = player.transform.position + new Vector3(0f, 1.65f, 0f);
            Vector3 screenPt = worldCamera.WorldToScreenPoint(anchor);
            if (screenPt.z > 0.05f && RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    _canvasRect,
                    new Vector2(screenPt.x, screenPt.y),
                    null,
                    out Vector2 localPt))
            {
                perfectDodgeBannerRoot.anchoredPosition = localPt + new Vector2(-145f, 36f);
            }

            if (!perfectDodgeBannerRoot.gameObject.activeSelf)
            {
                perfectDodgeBannerRoot.gameObject.SetActive(true);
            }
        }
    }
}
