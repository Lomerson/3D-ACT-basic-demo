using UnityEngine;

namespace ActionDemo
{
    /// <summary>
    /// Zelda: Breath of the Wild style circular stamina wheel UI positioned dynamically to the right of the character.
    /// Built on uGUI (ScreenSpaceOverlay Canvas + ScaleWithScreenSize 1920x1080 + Radial360 filled ring Images).
    /// Displays max 1000 stamina, green BotW arc while healthy, trailing catch-up arc while draining,
    /// and pulsing red-orange exhausted ring while locked out of right-click actions until refilled to 1000.
    /// </summary>
    public class StaminaWheelUI : MonoBehaviour
    {
        [Header("Target")]
        public ActionCharacterController player;
        public Camera worldCamera;

        [Header("Positioning (Right of Character)")]
        public Vector3 worldAnchorOffset = new Vector3(0f, 1.32f, 0f);
        public Vector2 screenSpaceOffset = new Vector2(118f, 14f);
        public float followLerpSpeed = 22f;

        [Header("UI References")]
        public RectTransform wheelRoot;
        public UnityEngine.UI.Image outerBackdropImage;
        public UnityEngine.UI.Image trackRingImage;
        public UnityEngine.UI.Image lagRingImage;
        public UnityEngine.UI.Image fillRingImage;
        public UnityEngine.UI.Text valueText;
        public UnityEngine.UI.Text statusCaptionText;
        public CanvasGroup canvasGroup;

        // Palette tokens (BotW Stamina Wheel inspired)
        private static readonly Color BotwGreen = new Color(0.28f, 0.95f, 0.42f, 1f);
        private static readonly Color BotwEnhancedGlowGreen = new Color(0.42f, 1.00f, 0.56f, 1f);
        private static readonly Color BotwLowAmber = new Color(1.00f, 0.62f, 0.18f, 1f);
        private static readonly Color BotwExhaustedRedA = new Color(1.00f, 0.25f, 0.20f, 1f);
        private static readonly Color BotwExhaustedRedB = new Color(1.00f, 0.52f, 0.34f, 1f);
        private static readonly Color LagArcColor = new Color(1.00f, 0.92f, 0.62f, 0.82f);
        private static readonly Color TrackColor = new Color(0.11f, 0.15f, 0.13f, 0.88f);
        private static readonly Color BackdropColor = new Color(0.05f, 0.08f, 0.07f, 0.55f);

        private RectTransform _canvasRect;
        private float _lagFillAmount = 1f;
        private float _shakeTimer;
        private float _refillPopTimer;
        private Vector2 _smoothedAnchoredPos;
        private bool _hasInitializedPos;

        private static Sprite _cachedRingSprite;
        private static Sprite _cachedDiscSprite;

        public static StaminaWheelUI EnsureExistsForPlayer(ActionCharacterController targetPlayer)
        {
            StaminaWheelUI existing = Object.FindObjectOfType<StaminaWheelUI>();
            if (existing != null)
            {
                if (existing.player == null) existing.player = targetPlayer;
                existing.EnsureUiHierarchyBuilt();
                return existing;
            }

            return CreateStaminaCanvas(targetPlayer);
        }

        public static StaminaWheelUI CreateStaminaCanvas(ActionCharacterController targetPlayer)
        {
            GameObject canvasGo = new GameObject("StaminaWheelCanvas");
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;

            UnityEngine.UI.CanvasScaler scaler = canvasGo.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            StaminaWheelUI ui = canvasGo.AddComponent<StaminaWheelUI>();
            ui.player = targetPlayer;
            ui.EnsureUiHierarchyBuilt();
            return ui;
        }

        public void EnsureUiHierarchyBuilt()
        {
            _canvasRect = GetComponent<RectTransform>();

            if (wheelRoot == null)
            {
                Transform found = transform.Find("StaminaWheelRoot");
                if (found != null) wheelRoot = found as RectTransform;
            }

            Sprite ringSprite = GetOrCreateRingSprite();
            Sprite discSprite = GetOrCreateDiscSprite();

            if (wheelRoot == null)
            {
                GameObject rootGo = new GameObject("StaminaWheelRoot", typeof(RectTransform));
                rootGo.transform.SetParent(transform, false);
                wheelRoot = rootGo.GetComponent<RectTransform>();
                wheelRoot.anchorMin = new Vector2(0.5f, 0.5f);
                wheelRoot.anchorMax = new Vector2(0.5f, 0.5f);
                wheelRoot.pivot = new Vector2(0.5f, 0.5f);
                wheelRoot.sizeDelta = new Vector2(108f, 108f);
                wheelRoot.anchoredPosition = screenSpaceOffset;
            }

            canvasGroup = wheelRoot.GetComponent<CanvasGroup>();
            if (canvasGroup == null)
            {
                canvasGroup = wheelRoot.gameObject.AddComponent<CanvasGroup>();
                canvasGroup.interactable = false;
                canvasGroup.blocksRaycasts = false;
            }

            if (outerBackdropImage == null)
            {
                outerBackdropImage = GetOrCreateImageChild(wheelRoot, "OuterBackdrop", new Vector2(104f, 104f), discSprite, BackdropColor, false);
            }
            else
            {
                outerBackdropImage.sprite = discSprite;
            }

            if (trackRingImage == null)
            {
                trackRingImage = GetOrCreateImageChild(wheelRoot, "TrackRing", new Vector2(92f, 92f), ringSprite, TrackColor, false);
            }
            else
            {
                trackRingImage.sprite = ringSprite;
            }

            if (lagRingImage == null)
            {
                lagRingImage = GetOrCreateImageChild(wheelRoot, "LagRing", new Vector2(92f, 92f), ringSprite, LagArcColor, true);
            }
            else
            {
                lagRingImage.sprite = ringSprite;
                ConfigureRadialImage(lagRingImage);
            }

            if (fillRingImage == null)
            {
                fillRingImage = GetOrCreateImageChild(wheelRoot, "StaminaFillRing", new Vector2(92f, 92f), ringSprite, BotwGreen, true);
            }
            else
            {
                fillRingImage.sprite = ringSprite;
                ConfigureRadialImage(fillRingImage);
            }

            Font uiFont = GetBuiltinFont();

            if (valueText == null)
            {
                valueText = GetOrCreateTextChild(wheelRoot, "StaminaValueText", Vector2.zero, new Vector2(84f, 32f), uiFont, 18, FontStyle.Bold);
                valueText.text = "1000";
            }

            if (statusCaptionText == null)
            {
                statusCaptionText = GetOrCreateTextChild(wheelRoot, "StatusCaptionText", new Vector2(0f, -64f), new Vector2(156f, 26f), uiFont, 14, FontStyle.Bold);
                statusCaptionText.text = "体力 1000";
            }
        }

        private void Awake()
        {
            EnsureUiHierarchyBuilt();
        }

        private void OnEnable()
        {
            BindPlayerEvents(true);
        }

        private void OnDisable()
        {
            BindPlayerEvents(false);
        }

        private void Start()
        {
            if (player == null)
            {
                player = Object.FindObjectOfType<ActionCharacterController>();
            }
            if (worldCamera == null)
            {
                worldCamera = Camera.main;
            }
            EnsureUiHierarchyBuilt();
            BindPlayerEvents(true);
        }

        private void BindPlayerEvents(bool subscribe)
        {
            if (player == null) return;
            player.OnBlockedExhaustedRightClick -= HandleBlockedRightClick;
            player.OnStaminaRefilledFromExhaustion -= HandleRefilledFromExhaustion;

            if (subscribe)
            {
                player.OnBlockedExhaustedRightClick += HandleBlockedRightClick;
                player.OnStaminaRefilledFromExhaustion += HandleRefilledFromExhaustion;
            }
        }

        private void HandleBlockedRightClick()
        {
            _shakeTimer = 0.28f;
        }

        private void HandleRefilledFromExhaustion()
        {
            _refillPopTimer = 0.32f;
        }

        private void LateUpdate()
        {
            if (player == null)
            {
                player = Object.FindObjectOfType<ActionCharacterController>();
                if (player == null) return;
                BindPlayerEvents(true);
            }

            if (worldCamera == null)
            {
                worldCamera = Camera.main;
            }

            float dt = Time.deltaTime;
            UpdateWheelScreenPosition(dt);
            UpdateWheelVisualState(dt);
        }

        private void UpdateWheelScreenPosition(float dt)
        {
            if (wheelRoot == null || _canvasRect == null) return;

            Vector2 desiredLocalPos = screenSpaceOffset;

            if (worldCamera != null)
            {
                Vector3 worldAnchor = player.transform.position + worldAnchorOffset;
                Vector3 screenPt = worldCamera.WorldToScreenPoint(worldAnchor);

                if (screenPt.z > 0.05f)
                {
                    if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, new Vector2(screenPt.x, screenPt.y), null, out Vector2 localPt))
                    {
                        desiredLocalPos = localPt + screenSpaceOffset;
                    }
                }
            }

            // Clamp comfortably inside safe screen margins
            Rect bounds = _canvasRect.rect;
            const float marginX = 88f;
            const float marginY = 92f;
            if (bounds.width > marginX * 2f && bounds.height > marginY * 2f)
            {
                desiredLocalPos.x = Mathf.Clamp(desiredLocalPos.x, bounds.xMin + marginX, bounds.xMax - marginX);
                desiredLocalPos.y = Mathf.Clamp(desiredLocalPos.y, bounds.yMin + marginY, bounds.yMax - marginY);
            }

            if (!_hasInitializedPos)
            {
                _smoothedAnchoredPos = desiredLocalPos;
                _hasInitializedPos = true;
            }
            else
            {
                float t = 1f - Mathf.Exp(-followLerpSpeed * dt);
                _smoothedAnchoredPos = Vector2.Lerp(_smoothedAnchoredPos, desiredLocalPos, t);
            }

            Vector2 shakeOffset = Vector2.zero;
            if (_shakeTimer > 0f)
            {
                _shakeTimer = Mathf.Max(0f, _shakeTimer - dt);
                float mag = (_shakeTimer / 0.28f) * 8.5f;
                shakeOffset.x = Mathf.Sin(Time.time * 75f) * mag;
            }

            wheelRoot.anchoredPosition = _smoothedAnchoredPos + shakeOffset;
        }

        private void UpdateWheelVisualState(float dt)
        {
            float normalized = player.StaminaNormalized;
            int displayStamina = Mathf.CeilToInt(player.CurrentStamina);
            if (player.CurrentStamina <= 0.01f) displayStamina = 0;

            if (fillRingImage != null)
            {
                fillRingImage.fillAmount = normalized;
            }

            // Smooth trailing catch-up arc when draining
            if (normalized < _lagFillAmount)
            {
                _lagFillAmount = Mathf.MoveTowards(_lagFillAmount, normalized, 0.42f * dt);
            }
            else
            {
                _lagFillAmount = normalized;
            }

            if (lagRingImage != null)
            {
                lagRingImage.fillAmount = _lagFillAmount;
                lagRingImage.enabled = !player.IsStaminaExhausted;
            }

            // Ring color & status text
            Color ringColor;
            string caption;
            Color captionColor;

            if (player.IsStaminaExhausted)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 9f);
                ringColor = Color.Lerp(BotwExhaustedRedA, BotwExhaustedRedB, pulse);
                caption = player.IsStaminaRegenBlockedByDash ? "耗尽 · 停回" : "耗尽 · 禁右键";
                captionColor = new Color(1f, 0.44f, 0.38f, 1f);
            }
            else if (player.IsEnhanced1)
            {
                ringColor = normalized <= 0.25f ? BotwLowAmber : BotwEnhancedGlowGreen;
                if (normalized < 0.999f && player.IsStaminaRegenBlockedByDash)
                    caption = "强化1 · 停回";
                else
                    caption = "强化1";
                captionColor = new Color(1f, 0.90f, 0.38f, 1f);
            }
            else
            {
                ringColor = normalized <= 0.25f ? BotwLowAmber : BotwGreen;
                if (normalized >= 0.999f)
                {
                    caption = "体力";
                    captionColor = new Color(0.82f, 0.95f, 0.86f, 0.92f);
                }
                else if (player.IsStaminaRegenBlockedByDash)
                {
                    caption = "冲刺停回";
                    captionColor = new Color(0.95f, 0.76f, 0.42f, 0.95f);
                }
                else if (player.IsGrounded && player.IsFastRunning && player.PlanarVelocity.sqrMagnitude > 0.2f)
                {
                    caption = "慢速回复";
                    captionColor = new Color(0.76f, 0.92f, 0.98f, 0.95f);
                }
                else
                {
                    caption = "回复中";
                    captionColor = new Color(0.82f, 0.95f, 0.86f, 0.92f);
                }
            }

            if (fillRingImage != null)
            {
                fillRingImage.color = ringColor;
            }

            if (valueText != null)
            {
                valueText.text = displayStamina.ToString();
                valueText.color = player.IsStaminaExhausted
                    ? new Color(1f, 0.55f, 0.48f, 1f)
                    : new Color(0.95f, 0.99f, 0.96f, 1f);
            }

            if (statusCaptionText != null)
            {
                statusCaptionText.text = caption;
                statusCaptionText.color = captionColor;
            }

            // Pop animation on full recovery from exhaustion
            float scale = 1f;
            if (_refillPopTimer > 0f)
            {
                _refillPopTimer = Mathf.Max(0f, _refillPopTimer - dt);
                float p = _refillPopTimer / 0.32f;
                scale = 1f + Mathf.Sin(p * Mathf.PI) * 0.16f;
            }

            if (wheelRoot != null)
            {
                wheelRoot.localScale = new Vector3(scale, scale, 1f);
            }

            if (canvasGroup != null)
            {
                bool activeAttention = player.IsEnhanced1 || player.IsStaminaExhausted || normalized < 0.999f || _refillPopTimer > 0f;
                float targetAlpha = activeAttention ? 1.0f : 0.84f;
                canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, targetAlpha, 4f * dt);
            }
        }

        private static UnityEngine.UI.Image GetOrCreateImageChild(
            RectTransform parent,
            string childName,
            Vector2 size,
            Sprite sprite,
            Color color,
            bool radialFilled)
        {
            Transform existing = parent.Find(childName);
            GameObject go = existing != null ? existing.gameObject : new GameObject(childName, typeof(RectTransform));
            if (existing == null)
            {
                go.transform.SetParent(parent, false);
            }

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = size;

            UnityEngine.UI.Image img = go.GetComponent<UnityEngine.UI.Image>();
            if (img == null) img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;

            if (radialFilled)
            {
                ConfigureRadialImage(img);
            }
            else
            {
                img.type = UnityEngine.UI.Image.Type.Simple;
            }

            return img;
        }

        private static void ConfigureRadialImage(UnityEngine.UI.Image img)
        {
            img.type = UnityEngine.UI.Image.Type.Filled;
            img.fillMethod = UnityEngine.UI.Image.FillMethod.Radial360;
            img.fillOrigin = (int)UnityEngine.UI.Image.Origin360.Top;
            img.fillClockwise = false;
            img.fillAmount = 1f;
        }

        private static UnityEngine.UI.Text GetOrCreateTextChild(
            RectTransform parent,
            string childName,
            Vector2 anchoredPos,
            Vector2 size,
            Font font,
            int fontSize,
            FontStyle style)
        {
            Transform existing = parent.Find(childName);
            GameObject go = existing != null ? existing.gameObject : new GameObject(childName, typeof(RectTransform));
            if (existing == null)
            {
                go.transform.SetParent(parent, false);
            }

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            UnityEngine.UI.Text txt = go.GetComponent<UnityEngine.UI.Text>();
            if (txt == null) txt = go.AddComponent<UnityEngine.UI.Text>();
            txt.font = font;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.color = Color.white;
            txt.raycastTarget = false;

            UnityEngine.UI.Outline outline = go.GetComponent<UnityEngine.UI.Outline>();
            if (outline == null) outline = go.AddComponent<UnityEngine.UI.Outline>();
            outline.effectColor = new Color(0.03f, 0.05f, 0.04f, 0.92f);
            outline.effectDistance = new Vector2(1.2f, -1.2f);

            return txt;
        }

        private static Font GetBuiltinFont()
        {
            Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (f == null) f = Resources.GetBuiltinResource<Font>("Arial.ttf");
            return f;
        }

        private static Sprite GetOrCreateRingSprite()
        {
            if (_cachedRingSprite != null) return _cachedRingSprite;
            _cachedRingSprite = GenerateSmoothAnnulusSprite(256, 0.54f, 0.93f);
            return _cachedRingSprite;
        }

        private static Sprite GetOrCreateDiscSprite()
        {
            if (_cachedDiscSprite != null) return _cachedDiscSprite;
            _cachedDiscSprite = GenerateSmoothAnnulusSprite(128, 0.0f, 0.96f);
            return _cachedDiscSprite;
        }

        private static Sprite GenerateSmoothAnnulusSprite(int size, float innerRatio, float outerRatio)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            float half = size * 0.5f;
            float aaWidth = 2.2f / half;

            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                float dy = (y + 0.5f - half) / half;
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);

                    float outerAlpha = Mathf.Clamp01((outerRatio - r) / aaWidth);
                    float innerAlpha = innerRatio <= 0.001f ? 1f : Mathf.Clamp01((r - innerRatio) / aaWidth);
                    float alpha = outerAlpha * innerAlpha;

                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();

            return Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
