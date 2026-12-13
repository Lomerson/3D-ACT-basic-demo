using UnityEngine;

namespace ActionDemo
{
    /// <summary>
    /// Top-center boss HUD displaying:
    /// 1) Wide Red HP Bar (length 620px, height 22px) with damage catch-up lag fill & numeric HP readout.
    /// 2) Narrower Gray Toughness Bar of the EXACT same length (length 620px, height 9px) directly beneath the HP bar,
    ///    plus a clear paralysis status indicator when Toughness is broken.
    /// </summary>
    public class EnemyStatusTopBarUI : MonoBehaviour
    {
        public EnemyDummyController enemy;

        [Header("Layout Dimensions")]
        public float barLength = 620f;
        public float hpBarHeight = 22f;
        public float toughnessBarHeight = 9f;

        [Header("UI References")]
        public RectTransform containerRoot;
        public UnityEngine.UI.Image hpLagFillImage;
        public UnityEngine.UI.Image hpFillImage;
        public UnityEngine.UI.Image toughnessFillImage;
        public UnityEngine.UI.Text headerTitleText;
        public UnityEngine.UI.Text hpValueText;
        public UnityEngine.UI.Text paralysisBannerText;

        private static readonly Color HpRedColor = new Color(0.90f, 0.17f, 0.21f, 1f);
        private static readonly Color HpParalyzedRedColor = new Color(0.98f, 0.30f, 0.22f, 1f);
        private static readonly Color HpLagColor = new Color(1.00f, 0.88f, 0.56f, 0.88f);
        private static readonly Color ToughnessGrayColor = new Color(0.70f, 0.74f, 0.80f, 1f);
        private static readonly Color ToughnessRecoverGrayA = new Color(0.54f, 0.58f, 0.65f, 1f);
        private static readonly Color ToughnessRecoverGrayB = new Color(0.84f, 0.88f, 0.94f, 1f);
        private static readonly Color FrameDarkColor = new Color(0.06f, 0.08f, 0.11f, 0.88f);
        private static readonly Color TrackInnerColor = new Color(0.14f, 0.16f, 0.20f, 0.92f);

        private float _hpLagFill = 1f;
        private static Sprite _whiteSprite;

        public static EnemyStatusTopBarUI EnsureExistsForEnemy(EnemyDummyController targetEnemy)
        {
            EnemyStatusTopBarUI existing = Object.FindObjectOfType<EnemyStatusTopBarUI>();
            if (existing != null)
            {
                if (existing.enemy == null) existing.enemy = targetEnemy;
                existing.EnsureBuilt();
                return existing;
            }

            StaminaWheelUI existingCanvasUi = Object.FindObjectOfType<StaminaWheelUI>();
            if (existingCanvasUi != null)
            {
                return EnsureExistsOnCanvas(existingCanvasUi.transform, targetEnemy);
            }

            GameObject canvasGo = new GameObject("StaminaWheelCanvas");
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;

            UnityEngine.UI.CanvasScaler scaler = canvasGo.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            return EnsureExistsOnCanvas(canvasGo.transform, targetEnemy);
        }

        public static EnemyStatusTopBarUI EnsureExistsOnCanvas(Transform canvasTransform, EnemyDummyController targetEnemy)
        {
            EnemyStatusTopBarUI ui = canvasTransform.GetComponent<EnemyStatusTopBarUI>();
            if (ui == null) ui = Object.FindObjectOfType<EnemyStatusTopBarUI>();
            if (ui == null) ui = canvasTransform.gameObject.AddComponent<EnemyStatusTopBarUI>();

            ui.enemy = targetEnemy;
            ui.EnsureBuilt();
            return ui;
        }

        public void EnsureBuilt()
        {
            Sprite barSprite = GetOrCreateWhiteSprite();
            Font uiFont = GetBuiltinFont();

            if (containerRoot == null)
            {
                Transform found = transform.Find("EnemyTopStatusContainer");
                if (found != null) containerRoot = found as RectTransform;
            }

            if (containerRoot == null)
            {
                GameObject rootGo = new GameObject("EnemyTopStatusContainer", typeof(RectTransform));
                rootGo.transform.SetParent(transform, false);
                containerRoot = rootGo.GetComponent<RectTransform>();
            }

            // Anchor strictly to Top-Center of 1920x1080 reference screen
            containerRoot.anchorMin = new Vector2(0.5f, 1f);
            containerRoot.anchorMax = new Vector2(0.5f, 1f);
            containerRoot.pivot = new Vector2(0.5f, 1f);
            containerRoot.anchoredPosition = new Vector2(0f, -22f);
            containerRoot.sizeDelta = new Vector2(barLength + 16f, 92f);

            // Title & HP numeric text row at top of container
            headerTitleText = GetOrCreateText(
                containerRoot,
                "EnemyTitleText",
                new Vector2(-barLength * 0.5f, -12f),
                new Vector2(260f, 24f),
                new Vector2(0f, 0.5f),
                TextAnchor.MiddleLeft,
                uiFont,
                16,
                FontStyle.Bold,
                new Color(0.94f, 0.96f, 0.99f, 1f));
            headerTitleText.text = "中央守卫 · 霸体机关";

            hpValueText = GetOrCreateText(
                containerRoot,
                "EnemyHpValueText",
                new Vector2(barLength * 0.5f, -12f),
                new Vector2(260f, 24f),
                new Vector2(1f, 0.5f),
                TextAnchor.MiddleRight,
                uiFont,
                15,
                FontStyle.Bold,
                new Color(1.00f, 0.86f, 0.86f, 1f));

            // 1. Wide Red HP Bar (exact length = barLength = 620px, height = 22px)
            const float hpCenterY = -39f;
            GetOrCreateSimpleImage(containerRoot, "HpOuterFrame", new Vector2(0f, hpCenterY), new Vector2(barLength + 6f, hpBarHeight + 6f), barSprite, FrameDarkColor);
            GetOrCreateSimpleImage(containerRoot, "HpTrackBg", new Vector2(0f, hpCenterY), new Vector2(barLength, hpBarHeight), barSprite, TrackInnerColor);
            hpLagFillImage = GetOrCreateHorizontalFillImage(containerRoot, "HpLagFill", new Vector2(0f, hpCenterY), new Vector2(barLength, hpBarHeight), barSprite, HpLagColor);
            hpFillImage = GetOrCreateHorizontalFillImage(containerRoot, "HpMainFill", new Vector2(0f, hpCenterY), new Vector2(barLength, hpBarHeight), barSprite, HpRedColor);

            // 2. Narrower Gray Toughness Bar of the EXACT same length (barLength = 620px, height = 9px)
            float toughCenterY = hpCenterY - (hpBarHeight * 0.5f) - 8f - (toughnessBarHeight * 0.5f);
            GetOrCreateSimpleImage(containerRoot, "ToughnessOuterFrame", new Vector2(0f, toughCenterY), new Vector2(barLength + 6f, toughnessBarHeight + 4f), barSprite, FrameDarkColor);
            GetOrCreateSimpleImage(containerRoot, "ToughnessTrackBg", new Vector2(0f, toughCenterY), new Vector2(barLength, toughnessBarHeight), barSprite, TrackInnerColor);
            toughnessFillImage = GetOrCreateHorizontalFillImage(containerRoot, "ToughnessMainFill", new Vector2(0f, toughCenterY), new Vector2(barLength, toughnessBarHeight), barSprite, ToughnessGrayColor);

            // 3. Paralysis notification caption below Toughness bar
            float bannerY = toughCenterY - (toughnessBarHeight * 0.5f) - 15f;
            paralysisBannerText = GetOrCreateText(
                containerRoot,
                "ParalysisStateText",
                new Vector2(0f, bannerY),
                new Vector2(barLength, 22f),
                new Vector2(0.5f, 0.5f),
                TextAnchor.MiddleCenter,
                uiFont,
                14,
                FontStyle.Bold,
                new Color(1.00f, 0.84f, 0.30f, 1f));
            paralysisBannerText.text = "";
        }

        private void Awake()
        {
            EnsureBuilt();
        }

        private void Start()
        {
            if (enemy == null) enemy = Object.FindObjectOfType<EnemyDummyController>();
            EnsureBuilt();
        }

        private void LateUpdate()
        {
            if (enemy == null)
            {
                enemy = Object.FindObjectOfType<EnemyDummyController>();
                if (enemy == null) return;
            }

            float dt = Time.deltaTime;
            float hpNorm = enemy.HpNormalized;
            float toughNorm = enemy.ToughnessNormalized;

            if (hpFillImage != null)
            {
                hpFillImage.fillAmount = hpNorm;
                hpFillImage.color = enemy.IsParalyzed ? HpParalyzedRedColor : HpRedColor;
            }

            if (hpNorm < _hpLagFill)
            {
                _hpLagFill = Mathf.MoveTowards(_hpLagFill, hpNorm, 0.38f * dt);
            }
            else
            {
                _hpLagFill = hpNorm;
            }

            if (hpLagFillImage != null)
            {
                hpLagFillImage.fillAmount = _hpLagFill;
            }

            if (toughnessFillImage != null)
            {
                toughnessFillImage.fillAmount = toughNorm;
                if (enemy.IsParalyzed)
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 8f);
                    toughnessFillImage.color = Color.Lerp(ToughnessRecoverGrayA, ToughnessRecoverGrayB, pulse);
                }
                else
                {
                    toughnessFillImage.color = ToughnessGrayColor;
                }
            }

            if (hpValueText != null)
            {
                hpValueText.text = $"HP {Mathf.CeilToInt(enemy.CurrentHp)} / {Mathf.RoundToInt(enemy.MaxHp)}";
            }

            if (paralysisBannerText != null)
            {
                if (enemy.IsParalyzed)
                {
                    paralysisBannerText.text = enemy.IsRecoveringToughness
                        ? "【瘫痪中 · 韧性恢复中（期间韧性免伤）】"
                        : "【破韧瘫痪! 扣除 1/5 最大血量 · 无法攻击】";
                }
                else if (enemy.IsAirborne)
                {
                    paralysisBannerText.text = "【浮空中 · E技能可发动空地砸击追加!】";
                }
                else if (enemy.IsHeavyAttackCharging)
                {
                    paralysisBannerText.text = "【警告：蓄力猛攻击飞预警!】";
                }
                else
                {
                    paralysisBannerText.text = "";
                }
            }
        }

        private static UnityEngine.UI.Image GetOrCreateSimpleImage(
            RectTransform parent,
            string childName,
            Vector2 anchoredPos,
            Vector2 size,
            Sprite sprite,
            Color color)
        {
            Transform existing = parent.Find(childName);
            GameObject go = existing != null ? existing.gameObject : new GameObject(childName, typeof(RectTransform));
            if (existing == null) go.transform.SetParent(parent, false);

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            UnityEngine.UI.Image img = go.GetComponent<UnityEngine.UI.Image>();
            if (img == null) img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = sprite;
            img.color = color;
            img.type = UnityEngine.UI.Image.Type.Simple;
            img.raycastTarget = false;
            return img;
        }

        private static UnityEngine.UI.Image GetOrCreateHorizontalFillImage(
            RectTransform parent,
            string childName,
            Vector2 anchoredPos,
            Vector2 size,
            Sprite sprite,
            Color color)
        {
            UnityEngine.UI.Image img = GetOrCreateSimpleImage(parent, childName, anchoredPos, size, sprite, color);
            img.type = UnityEngine.UI.Image.Type.Filled;
            img.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            img.fillOrigin = (int)UnityEngine.UI.Image.OriginHorizontal.Left;
            img.fillAmount = 1f;
            return img;
        }

        private static UnityEngine.UI.Text GetOrCreateText(
            RectTransform parent,
            string childName,
            Vector2 anchoredPos,
            Vector2 size,
            Vector2 pivot,
            TextAnchor alignment,
            Font font,
            int fontSize,
            FontStyle style,
            Color color)
        {
            Transform existing = parent.Find(childName);
            GameObject go = existing != null ? existing.gameObject : new GameObject(childName, typeof(RectTransform));
            if (existing == null) go.transform.SetParent(parent, false);

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            UnityEngine.UI.Text txt = go.GetComponent<UnityEngine.UI.Text>();
            if (txt == null) txt = go.AddComponent<UnityEngine.UI.Text>();
            txt.font = font;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.alignment = alignment;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.color = color;
            txt.raycastTarget = false;

            UnityEngine.UI.Outline outline = go.GetComponent<UnityEngine.UI.Outline>();
            if (outline == null) outline = go.AddComponent<UnityEngine.UI.Outline>();
            outline.effectColor = new Color(0.03f, 0.04f, 0.07f, 0.94f);
            outline.effectDistance = new Vector2(1.3f, -1.3f);

            return txt;
        }

        private static Font GetBuiltinFont()
        {
            Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (f == null) f = Resources.GetBuiltinResource<Font>("Arial.ttf");
            return f;
        }

        private static Sprite GetOrCreateWhiteSprite()
        {
            if (_whiteSprite != null) return _whiteSprite;

            Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            Color[] cols = new Color[16];
            for (int i = 0; i < 16; i++) cols[i] = Color.white;
            tex.SetPixels(cols);
            tex.Apply();

            _whiteSprite = Sprite.Create(tex, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f), 100f);
            return _whiteSprite;
        }
    }
}
