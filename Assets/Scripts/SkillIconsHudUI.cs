using UnityEngine;

namespace ActionDemo
{
    /// <summary>
    /// Bottom-right Genshin / NTE style circular Skill E and Ultimate Q HUD icons:
    /// - Skill E (smaller circular icon): zero-windup high-output cleave, 5s radial cooldown sweep & countdown.
    /// - Ultimate Q (larger circular icon): outer radial energy ring charged by attacks & Skill E;
    ///   dims while charging / on CD, lights up brilliantly with golden halo when energy reaches 100%;
    ///   pressing Q consumes all energy and enters 10s radial cooldown.
    /// </summary>
    public class SkillIconsHudUI : MonoBehaviour
    {
        public ActionCharacterController player;

        [Header("Skill E UI References")]
        public RectTransform skillERoot;
        public UnityEngine.UI.Image skillECoreDisc;
        public UnityEngine.UI.Image skillERingBorder;
        public UnityEngine.UI.Image skillECooldownOverlay;
        public UnityEngine.UI.Text skillECenterText;
        public UnityEngine.UI.Text skillEKeyText;

        [Header("Ultimate Q UI References")]
        public RectTransform ultQRoot;
        public UnityEngine.UI.Image ultQReadyHalo;
        public UnityEngine.UI.Image ultQCoreDisc;
        public UnityEngine.UI.Image ultQEnergyTrackRing;
        public UnityEngine.UI.Image ultQEnergyFillRing;
        public UnityEngine.UI.Image ultQCooldownOverlay;
        public UnityEngine.UI.Text ultQCenterText;
        public UnityEngine.UI.Text ultQKeyText;

        private static readonly Color SkillEReadyCore = new Color(0.16f, 0.34f, 0.48f, 0.92f);
        private static readonly Color SkillEReadyRing = new Color(0.36f, 0.90f, 1.00f, 1.00f);
        private static readonly Color SkillECdCore = new Color(0.11f, 0.14f, 0.19f, 0.85f);
        private static readonly Color SkillECdRing = new Color(0.32f, 0.38f, 0.46f, 0.70f);

        private static readonly Color UltDimCore = new Color(0.15f, 0.14f, 0.19f, 0.86f);
        private static readonly Color UltReadyCoreA = new Color(0.96f, 0.36f, 0.24f, 0.96f);
        private static readonly Color UltReadyCoreB = new Color(1.00f, 0.68f, 0.22f, 0.98f);
        private static readonly Color UltEnergyRingCharging = new Color(0.95f, 0.74f, 0.26f, 0.95f);
        private static readonly Color UltEnergyRingFull = new Color(1.00f, 0.94f, 0.46f, 1.00f);
        private static readonly Color CooldownDarkSweep = new Color(0.04f, 0.05f, 0.08f, 0.78f);

        private float _skillEPopTimer;
        private float _ultQPopTimer;

        private static Sprite _discSprite;
        private static Sprite _thinRingSprite;
        private static Sprite _haloRingSprite;

        public static SkillIconsHudUI EnsureExistsOnCanvas(Transform canvasTransform, ActionCharacterController targetPlayer)
        {
            SkillIconsHudUI ui = canvasTransform.GetComponent<SkillIconsHudUI>();
            if (ui == null) ui = Object.FindObjectOfType<SkillIconsHudUI>();
            if (ui == null) ui = canvasTransform.gameObject.AddComponent<SkillIconsHudUI>();

            ui.player = targetPlayer;
            ui.EnsureBuilt();
            return ui;
        }

        public void EnsureBuilt()
        {
            Sprite disc = GetOrCreateDiscSprite();
            Sprite ring = GetOrCreateRingSprite();
            Sprite halo = GetOrCreateHaloSprite();
            Font font = GetBuiltinFont();

            Transform containerTf = transform.Find("BottomRightSkillsContainer");
            RectTransform container;
            if (containerTf != null)
            {
                container = containerTf as RectTransform;
            }
            else
            {
                GameObject cGo = new GameObject("BottomRightSkillsContainer", typeof(RectTransform));
                cGo.transform.SetParent(transform, false);
                container = cGo.GetComponent<RectTransform>();
            }

            // Anchor strictly to Bottom-Right of 1920x1080 reference screen
            container.anchorMin = new Vector2(1f, 0f);
            container.anchorMax = new Vector2(1f, 0f);
            container.pivot = new Vector2(1f, 0f);
            container.anchoredPosition = new Vector2(-36f, 36f);
            container.sizeDelta = new Vector2(280f, 140f);

            // 1. Skill E Circular Icon (78x78, left of Ultimate Q)
            skillERoot = GetOrCreateNode(container, "SkillEIcon", new Vector2(-156f, 52f), new Vector2(78f, 78f));
            GetOrCreateCircleImage(skillERoot, "ShadowDisc", new Vector2(84f, 84f), disc, new Color(0.03f, 0.05f, 0.08f, 0.65f), false);
            skillECoreDisc = GetOrCreateCircleImage(skillERoot, "CoreDisc", new Vector2(74f, 74f), disc, SkillEReadyCore, false);
            skillECooldownOverlay = GetOrCreateCircleImage(skillERoot, "CooldownSweep", new Vector2(74f, 74f), disc, CooldownDarkSweep, true);
            skillERingBorder = GetOrCreateCircleImage(skillERoot, "BorderRing", new Vector2(78f, 78f), ring, SkillEReadyRing, false);
            skillECenterText = GetOrCreateLabel(skillERoot, "CenterLabel", Vector2.zero, new Vector2(74f, 36f), font, 20, FontStyle.Bold, Color.white);
            skillEKeyText = GetOrCreateKeyBadge(skillERoot, "KeyBadgeE", new Vector2(0f, -46f), disc, font, "E");

            // 2. Ultimate Q Circular Icon (100x100, bottom-right anchor spot)
            ultQRoot = GetOrCreateNode(container, "UltimateQIcon", new Vector2(-54f, 62f), new Vector2(100f, 100f));
            ultQReadyHalo = GetOrCreateCircleImage(ultQRoot, "ReadyGlowHalo", new Vector2(118f, 118f), halo, new Color(1f, 0.82f, 0.28f, 0.75f), false);
            GetOrCreateCircleImage(ultQRoot, "ShadowDisc", new Vector2(104f, 104f), disc, new Color(0.03f, 0.05f, 0.08f, 0.70f), false);
            ultQCoreDisc = GetOrCreateCircleImage(ultQRoot, "CoreDisc", new Vector2(86f, 86f), disc, UltDimCore, false);
            ultQCooldownOverlay = GetOrCreateCircleImage(ultQRoot, "CooldownSweep", new Vector2(86f, 86f), disc, CooldownDarkSweep, true);
            ultQEnergyTrackRing = GetOrCreateCircleImage(ultQRoot, "EnergyTrackRing", new Vector2(98f, 98f), ring, new Color(0.18f, 0.20f, 0.26f, 0.85f), false);
            ultQEnergyFillRing = GetOrCreateCircleImage(ultQRoot, "EnergyFillRing", new Vector2(98f, 98f), ring, UltEnergyRingCharging, true);
            ultQEnergyFillRing.fillClockwise = true;
            ultQCenterText = GetOrCreateLabel(ultQRoot, "CenterLabel", Vector2.zero, new Vector2(88f, 40f), font, 21, FontStyle.Bold, Color.white);
            ultQKeyText = GetOrCreateKeyBadge(ultQRoot, "KeyBadgeQ", new Vector2(0f, -57f), disc, font, "Q");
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
            player.OnSkillECast -= HandleSkillECast;
            player.OnSkillE2PhaseTriggered -= HandleSkillE2Cast;
            player.OnUltimateQActivated -= HandleUltQCast;

            if (subscribe)
            {
                player.OnSkillECast += HandleSkillECast;
                player.OnSkillE2PhaseTriggered += HandleSkillE2Cast;
                player.OnUltimateQActivated += HandleUltQCast;
            }
        }

        private void HandleSkillECast(bool _)
        {
            _skillEPopTimer = 0.20f;
        }

        private void HandleSkillE2Cast(int phase)
        {
            if (phase == 1) _skillEPopTimer = 0.24f;
        }

        private void HandleUltQCast()
        {
            _ultQPopTimer = 0.28f;
        }

        private void LateUpdate()
        {
            if (player == null)
            {
                player = Object.FindObjectOfType<ActionCharacterController>();
                if (player == null) return;
                BindEvents(true);
            }

            float dt = Time.deltaTime;
            UpdateSkillEVisuals(dt);
            UpdateUltimateQVisuals(dt);
        }

        private void UpdateSkillEVisuals(float dt)
        {
            if (skillERoot == null) return;

            if (player.IsInDragonForm)
            {
                // E2 ("天降赤锋") mode: no CD, driven by R2 ("清醒边缘") energy, max 5 casts
                bool e2Ready = player.IsSkillE2Ready;
                float r2Norm = player.R2EnergyNormalized;
                int remCasts = player.E2CastsRemaining;

                if (skillECoreDisc != null)
                {
                    skillECoreDisc.color = e2Ready
                        ? new Color(0.76f, 0.16f, 0.56f, 0.96f)
                        : new Color(0.18f, 0.12f, 0.22f, 0.88f);
                }
                if (skillERingBorder != null)
                {
                    skillERingBorder.type = UnityEngine.UI.Image.Type.Filled;
                    skillERingBorder.fillMethod = UnityEngine.UI.Image.FillMethod.Radial360;
                    skillERingBorder.fillOrigin = (int)UnityEngine.UI.Image.Origin360.Top;
                    skillERingBorder.fillClockwise = true;
                    skillERingBorder.fillAmount = remCasts > 0 ? r2Norm : 0f;
                    skillERingBorder.color = e2Ready
                        ? new Color(1.00f, 0.48f, 1.00f, 1f)
                        : new Color(0.86f, 0.34f, 0.92f, 0.92f);
                }
                if (skillECooldownOverlay != null)
                {
                    skillECooldownOverlay.enabled = false;
                }
                if (skillECenterText != null)
                {
                    if (remCasts <= 0)
                    {
                        skillECenterText.text = "上限";
                        skillECenterText.fontSize = 16;
                        skillECenterText.color = new Color(0.65f, 0.65f, 0.72f, 1f);
                    }
                    else if (e2Ready)
                    {
                        skillECenterText.text = $"赤锋\n{remCasts}";
                        skillECenterText.fontSize = 15;
                        skillECenterText.color = new Color(1.00f, 0.94f, 0.62f, 1f);
                    }
                    else
                    {
                        skillECenterText.text = $"{Mathf.FloorToInt(r2Norm * 100f)}%";
                        skillECenterText.fontSize = 18;
                        skillECenterText.color = new Color(0.95f, 0.74f, 1.00f, 1f);
                    }
                }
            }
            else
            {
                bool ready = player.IsSkillEReady;
                float cdRem = player.SkillECooldownRemaining;
                float cdNorm = player.SkillECooldownNormalized;

                if (skillECoreDisc != null)
                {
                    skillECoreDisc.color = ready ? SkillEReadyCore : SkillECdCore;
                }
                if (skillERingBorder != null)
                {
                    skillERingBorder.type = UnityEngine.UI.Image.Type.Simple;
                    skillERingBorder.color = ready ? SkillEReadyRing : SkillECdRing;
                }
                if (skillECooldownOverlay != null)
                {
                    skillECooldownOverlay.enabled = !ready;
                    skillECooldownOverlay.fillAmount = cdNorm;
                }
                if (skillECenterText != null)
                {
                    if (ready)
                    {
                        skillECenterText.text = "重砸";
                        skillECenterText.fontSize = 18;
                        skillECenterText.color = new Color(0.86f, 0.98f, 1.00f, 1f);
                    }
                    else
                    {
                        skillECenterText.text = $"{cdRem:F1}";
                        skillECenterText.fontSize = 21;
                        skillECenterText.color = new Color(0.95f, 0.96f, 0.98f, 1f);
                    }
                }
            }

            float scale = 1f;
            if (_skillEPopTimer > 0f)
            {
                _skillEPopTimer = Mathf.Max(0f, _skillEPopTimer - dt);
                scale = 1f + Mathf.Sin((_skillEPopTimer / 0.20f) * Mathf.PI) * 0.18f;
            }
            skillERoot.localScale = new Vector3(scale, scale, 1f);
        }

        private void UpdateUltimateQVisuals(float dt)
        {
            if (ultQRoot == null) return;

            bool inDragon = player.IsInDragonForm || player.IsInDragonIntro3s || player.IsInQ22BreathCutscene;
            if (inDragon)
            {
                bool q21Ready = player.CanTriggerQ21Now;
                bool q22Ready = player.CanTriggerQ22ManuallyNow;
                bool highlight = q21Ready || q22Ready || player.IsInQ22BreathCutscene;

                if (ultQEnergyFillRing != null)
                {
                    ultQEnergyFillRing.fillAmount = player.IsInDragonForm
                        ? Mathf.Clamp01(player.DragonFormTimeRemaining / Mathf.Max(0.1f, player.dragonFormBaseDuration))
                        : 1f;
                    ultQEnergyFillRing.color = highlight ? UltEnergyRingFull : new Color(0.95f, 0.36f, 0.88f, 0.92f);
                }

                if (ultQReadyHalo != null)
                {
                    ultQReadyHalo.enabled = highlight;
                    if (highlight)
                    {
                        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 10f);
                        ultQReadyHalo.color = new Color(1.00f, 0.32f, 0.62f, Mathf.Lerp(0.45f, 0.95f, pulse));
                        float haloScale = Mathf.Lerp(0.98f, 1.12f, pulse);
                        ultQReadyHalo.rectTransform.localScale = new Vector3(haloScale, haloScale, 1f);
                    }
                }

                if (ultQCoreDisc != null)
                {
                    ultQCoreDisc.color = highlight
                        ? Color.Lerp(UltReadyCoreA, new Color(0.96f, 0.24f, 0.72f, 0.98f), 0.5f + 0.5f * Mathf.Sin(Time.time * 10f))
                        : new Color(0.24f, 0.12f, 0.28f, 0.90f);
                }

                if (ultQCooldownOverlay != null) ultQCooldownOverlay.enabled = false;

                if (ultQCenterText != null)
                {
                    if (player.IsInQ22BreathCutscene)
                    {
                        ultQCenterText.text = "龙炎!";
                        ultQCenterText.fontSize = 22;
                        ultQCenterText.color = new Color(1.00f, 0.92f, 0.45f, 1f);
                    }
                    else if (q21Ready)
                    {
                        ultQCenterText.text = $"处决\nx{player.Q21ChargesRemaining}";
                        ultQCenterText.fontSize = 18;
                        ultQCenterText.color = new Color(1.00f, 0.96f, 0.76f, 1f);
                    }
                    else if (q22Ready)
                    {
                        ultQCenterText.text = "龙炎";
                        ultQCenterText.fontSize = 22;
                        ultQCenterText.color = new Color(1.00f, 0.92f, 0.45f, 1f);
                    }
                    else
                    {
                        ultQCenterText.text = $"{player.DragonFormTimeRemaining:F1}s";
                        ultQCenterText.fontSize = 18;
                        ultQCenterText.color = new Color(0.95f, 0.76f, 1.00f, 0.95f);
                    }
                }

                float dScale = highlight ? (1f + 0.05f * Mathf.Sin(Time.time * 10f)) : 1f;
                if (_ultQPopTimer > 0f)
                {
                    _ultQPopTimer = Mathf.Max(0f, _ultQPopTimer - dt);
                    dScale = 1f + Mathf.Sin((_ultQPopTimer / 0.28f) * Mathf.PI) * 0.22f;
                }
                ultQRoot.localScale = new Vector3(dScale, dScale, 1f);
                return;
            }

            float energyNorm = player.UltEnergyNormalized;
            bool energyFull = player.IsUltEnergyFull;
            bool onCd = player.UltQCooldownRemaining > 0f;
            bool readyToCast = player.IsUltQReadyToCast;

            if (ultQEnergyFillRing != null)
            {
                ultQEnergyFillRing.fillAmount = energyNorm;
                ultQEnergyFillRing.color = energyFull ? UltEnergyRingFull : UltEnergyRingCharging;
            }

            if (ultQReadyHalo != null)
            {
                ultQReadyHalo.enabled = readyToCast;
                if (readyToCast)
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 6.5f);
                    ultQReadyHalo.color = new Color(1.00f, 0.84f, 0.28f, Mathf.Lerp(0.38f, 0.88f, pulse));
                    float haloScale = Mathf.Lerp(0.98f, 1.08f, pulse);
                    ultQReadyHalo.rectTransform.localScale = new Vector3(haloScale, haloScale, 1f);
                }
            }

            if (ultQCoreDisc != null)
            {
                if (readyToCast)
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 6.5f);
                    ultQCoreDisc.color = Color.Lerp(UltReadyCoreA, UltReadyCoreB, pulse);
                }
                else
                {
                    ultQCoreDisc.color = UltDimCore;
                }
            }

            if (ultQCooldownOverlay != null)
            {
                ultQCooldownOverlay.enabled = onCd;
                ultQCooldownOverlay.fillAmount = player.UltQCooldownNormalized;
            }

            if (ultQCenterText != null)
            {
                if (onCd)
                {
                    ultQCenterText.text = $"{player.UltQCooldownRemaining:F1}";
                    ultQCenterText.fontSize = 23;
                    ultQCenterText.color = new Color(0.94f, 0.96f, 0.99f, 1f);
                }
                else if (readyToCast)
                {
                    ultQCenterText.text = "爆发";
                    ultQCenterText.fontSize = 22;
                    ultQCenterText.color = new Color(1.00f, 0.98f, 0.82f, 1f);
                }
                else
                {
                    int pct = Mathf.FloorToInt(energyNorm * 100f);
                    ultQCenterText.text = $"{pct}%";
                    ultQCenterText.fontSize = 19;
                    ultQCenterText.color = new Color(0.76f, 0.78f, 0.84f, 0.92f);
                }
            }

            float scale = readyToCast ? (1f + 0.03f * Mathf.Sin(Time.time * 6.5f)) : 1f;
            if (_ultQPopTimer > 0f)
            {
                _ultQPopTimer = Mathf.Max(0f, _ultQPopTimer - dt);
                scale = 1f + Mathf.Sin((_ultQPopTimer / 0.28f) * Mathf.PI) * 0.22f;
            }
            ultQRoot.localScale = new Vector3(scale, scale, 1f);
        }

        private static RectTransform GetOrCreateNode(RectTransform parent, string name, Vector2 anchoredPos, Vector2 size)
        {
            Transform existing = parent.Find(name);
            GameObject go = existing != null ? existing.gameObject : new GameObject(name, typeof(RectTransform));
            if (existing == null) go.transform.SetParent(parent, false);

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            return rt;
        }

        private static UnityEngine.UI.Image GetOrCreateCircleImage(
            RectTransform parent,
            string name,
            Vector2 size,
            Sprite sprite,
            Color color,
            bool radialFilled)
        {
            Transform existing = parent.Find(name);
            GameObject go = existing != null ? existing.gameObject : new GameObject(name, typeof(RectTransform));
            if (existing == null) go.transform.SetParent(parent, false);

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
                img.type = UnityEngine.UI.Image.Type.Filled;
                img.fillMethod = UnityEngine.UI.Image.FillMethod.Radial360;
                img.fillOrigin = (int)UnityEngine.UI.Image.Origin360.Top;
                img.fillClockwise = true;
                img.fillAmount = 0f;
            }
            else
            {
                img.type = UnityEngine.UI.Image.Type.Simple;
            }

            return img;
        }

        private static UnityEngine.UI.Text GetOrCreateLabel(
            RectTransform parent,
            string name,
            Vector2 pos,
            Vector2 size,
            Font font,
            int fontSize,
            FontStyle style,
            Color color)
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
            txt.color = color;
            txt.raycastTarget = false;

            UnityEngine.UI.Outline outline = go.GetComponent<UnityEngine.UI.Outline>();
            if (outline == null) outline = go.AddComponent<UnityEngine.UI.Outline>();
            outline.effectColor = new Color(0.03f, 0.04f, 0.08f, 0.95f);
            outline.effectDistance = new Vector2(1.4f, -1.4f);

            return txt;
        }

        private static UnityEngine.UI.Text GetOrCreateKeyBadge(
            RectTransform parent,
            string name,
            Vector2 pos,
            Sprite discSprite,
            Font font,
            string keyLabel)
        {
            Transform existing = parent.Find(name);
            GameObject badgeGo = existing != null ? existing.gameObject : new GameObject(name, typeof(RectTransform));
            if (existing == null) badgeGo.transform.SetParent(parent, false);

            RectTransform rt = badgeGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(28f, 24f);

            UnityEngine.UI.Image bg = badgeGo.GetComponent<UnityEngine.UI.Image>();
            if (bg == null) bg = badgeGo.AddComponent<UnityEngine.UI.Image>();
            bg.sprite = discSprite;
            bg.color = new Color(0.10f, 0.12f, 0.17f, 0.94f);
            bg.raycastTarget = false;

            UnityEngine.UI.Text txt = GetOrCreateLabel(rt, "KeyText", Vector2.zero, new Vector2(28f, 24f), font, 14, FontStyle.Bold, new Color(0.92f, 0.95f, 1f, 1f));
            txt.text = keyLabel;
            return txt;
        }

        private static Font GetBuiltinFont()
        {
            Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (f == null) f = Resources.GetBuiltinResource<Font>("Arial.ttf");
            return f;
        }

        private static Sprite GetOrCreateDiscSprite()
        {
            if (_discSprite != null) return _discSprite;
            _discSprite = GenerateSmoothAnnulus(128, 0f, 0.96f);
            return _discSprite;
        }

        private static Sprite GetOrCreateRingSprite()
        {
            if (_thinRingSprite != null) return _thinRingSprite;
            _thinRingSprite = GenerateSmoothAnnulus(192, 0.80f, 0.96f);
            return _thinRingSprite;
        }

        private static Sprite GetOrCreateHaloSprite()
        {
            if (_haloRingSprite != null) return _haloRingSprite;
            _haloRingSprite = GenerateSmoothAnnulus(192, 0.72f, 0.98f);
            return _haloRingSprite;
        }

        private static Sprite GenerateSmoothAnnulus(int size, float innerRatio, float outerRatio)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            float half = size * 0.5f;
            float aaWidth = 2.4f / half;

            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                float dy = (y + 0.5f - half) / half;
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);

                    float outerA = Mathf.Clamp01((outerRatio - r) / aaWidth);
                    float innerA = innerRatio <= 0.001f ? 1f : Mathf.Clamp01((r - innerRatio) / aaWidth);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, outerA * innerA);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
