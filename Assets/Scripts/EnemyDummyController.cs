using UnityEngine;

namespace ActionDemo
{
    /// <summary>
    /// Immobile, super-armor boss/dummy stationed at the center of the arena (0, 0, 0) (v6):
    /// - Locked >= 1 HP (never dies); refills to 100% Max HP if undamaged for 5.0 seconds.
    /// - Toughness (max 1000, ~25 normal hits) NEVER auto-regenerates unless broken to 0 (triggers 1/5 HP instant damage,
    ///   Paralysis for 2s + 8s recovery without reducing toughness).
    /// - Attack Cycle: Every 5 normal attacks is followed by 1 Heavy Charged Attack (slowly raises arm, sword enlarges & glows
    ///   bright fiery red-gold over 1.45s, wider red box, launches player backward into the air on hit).
    /// - Launchable Airborne State: Launch skills (Charge Strike / E2) lift enemy airborne for ~1.2s (interrupting attack cycle),
    ///   and E1 / E2 air-slams slam it violently back to the ground with bonus damage & heavy stagger.
    /// - Cutscene Pause: Supports pausing attack cycle during Q1 3s intro & Q2.2 Dragon Breath cutscene.
    /// </summary>
    public class EnemyDummyController : MonoBehaviour
    {
        [Header("Dimensions (Larger than Player)")]
        public float bodyRadius = 0.44f;
        public float bodyHeight = 2.32f;
        public float handHeight = 1.65f;

        [Header("HP (1-HP Lock & 5s Out-of-Combat Full Regen) & Toughness")]
        public float maxHp = 10000f;
        public float outOfCombatHpRegenDelay = 5.0f;
        public float maxToughness = 1000f;
        public float toughnessBreakHpRatio = 0.20f;
        public float paralysisRegenDelay = 2.0f;
        public float paralysisRegenDuration = 8.0f;

        [Header("Attack Cycle (5 Normal Attacks + 1 Heavy Charged Launch Attack)")]
        public float attackInterval = 3.0f;
        public int normalAttacksBeforeHeavy = 5;
        public float perfectDodgeWindowStartDelay = 0.20f;
        public float redEyeLeadTime = 0.70f;
        public float heavyPerfectDodgeStartDelay = 0.50f;
        public float heavyChargeLeadTime = 1.45f;
        public float attackBoxForwardOffset = 0.18f;
        public float attackBoxWidth = 4.60f;
        public float attackBoxLength = 4.80f;
        public float heavyAttackBoxWidth = 5.60f;
        public float heavyAttackBoxLength = 5.80f;
        public float redBoxDisplayDuration = 0.28f;

        [Header("Airborne Launch & Hit Tilt Reaction")]
        public float airbornePeakHeight = 1.65f;
        public float slamStaggerDuration = 0.70f;
        public float hitTiltAngle = 13f;
        public float heavyHitTiltAngle = 19f;
        public float hitTiltRecoverSpeed = 11f;

        [Header("Visual References")]
        public Transform visualRoot;
        public Transform rightArmPivot;
        public Transform leftArmPivot;
        public Transform heavyBladeTransform;
        public Transform eyeGlintFlareRoot;
        public Transform paralysisVfxRoot;
        public MeshRenderer leftEyeRenderer;
        public MeshRenderer rightEyeRenderer;

        private static readonly Color RedHitboxGroundColor = new Color(1.00f, 0.16f, 0.18f, 0.70f);
        private static readonly Color HeavyRedHitboxColor = new Color(1.00f, 0.08f, 0.10f, 0.72f);
        private static readonly Color EyeIdleColor = new Color(0.55f, 0.14f, 0.18f, 1f);
        private static readonly Color EyeFlashBrightColor = new Color(1.00f, 0.08f, 0.12f, 1f);
        private static readonly Color EyeParalyzedDimColor = new Color(0.22f, 0.24f, 0.28f, 1f);
        private static readonly Color BladeBaseColor = new Color(0.42f, 0.18f, 0.52f, 1f);
        private static readonly Color BladeChargedGlowColor = new Color(1.00f, 0.36f, 0.12f, 1f);

        private ActionCharacterController _player;
        private GroundHitboxProjector _groundProjector;
        private Vector3 _lockedPosition = Vector3.zero;

        private enum AttackState { Waiting, TelegraphRedFlash, Swinging }
        private AttackState _attackState = AttackState.Waiting;
        private float _cycleTimer;
        private float _stateTimer;
        private int _normalAttacksCompleted;
        private bool _isCurrentAttackHeavy;
        private Vector3 _lockedAttackForward = Vector3.back;

        // HP, Toughness, Paralysis, Airborne & Cutscene state
        private float _currentHp = 10000f;
        private float _lastDamagedTime = -100f;
        private float _currentToughness = 1000f;
        private bool _isParalyzed;
        private float _paralysisTimer;
        private bool _isAirborne;
        private float _airborneTimer;
        private float _airborneDuration = 1.2f;
        private float _slamStaggerTimer;
        private bool _isCutscenePaused;

        // Visual animation state
        private Vector2 _currentTiltAngles;
        private float _currentSlumpOffset;
        private float _currentSlumpPitch;
        private float _currentAirborneHeight;
        private float _armorHitFlashTimer;
        private Vector3 _bladeBaseScale = new Vector3(0.10f, 0.18f, 1.25f);
        private Vector3 _bladeBaseLocalPos = new Vector3(0f, -0.68f, 0.48f);

        private Material _eyeRuntimeMat;
        private Material _flareRuntimeMat;
        private Material _armorRuntimeMat;
        private Material _bladeRuntimeMat;
        private Material _paralysisVfxMat;
        private Color _armorBaseColor = new Color(0.20f, 0.21f, 0.26f, 1f);

        public bool IsInPerfectDodgeWindow
        {
            get
            {
                if (_isParalyzed || _isAirborne || _slamStaggerTimer > 0f || _isCutscenePaused) return false;
                if (_attackState != AttackState.TelegraphRedFlash) return false;
                float startDelay = _isCurrentAttackHeavy ? heavyPerfectDodgeStartDelay : perfectDodgeWindowStartDelay;
                float leadTime = _isCurrentAttackHeavy ? heavyChargeLeadTime : redEyeLeadTime;
                return _stateTimer >= startDelay && _stateTimer < leadTime;
            }
        }

        public Vector3 LockedAttackForward => _lockedAttackForward;
        public float CurrentHp => _currentHp;
        public float MaxHp => maxHp;
        public float HpNormalized => maxHp > 0f ? Mathf.Clamp01(_currentHp / maxHp) : 1f;
        public float CurrentToughness => _currentToughness;
        public float MaxToughness => maxToughness;
        public float ToughnessNormalized => maxToughness > 0f ? Mathf.Clamp01(_currentToughness / maxToughness) : 1f;
        public bool IsParalyzed => _isParalyzed;
        public bool IsRecoveringToughness => _isParalyzed && _paralysisTimer >= paralysisRegenDelay;
        public bool IsAirborne => _isAirborne;
        public bool IsInSlamStagger => _slamStaggerTimer > 0f;
        public bool IsHeavyAttackCharging => _attackState == AttackState.TelegraphRedFlash && _isCurrentAttackHeavy;
        public int NormalAttacksSinceHeavy => _normalAttacksCompleted;
        public float OutOfCombatRegenCountdown => _currentHp < maxHp ? Mathf.Max(0f, outOfCombatHpRegenDelay - (Time.time - _lastDamagedTime)) : 0f;

        public static EnemyDummyController EnsureExistsInScene(ActionCharacterController player)
        {
            EnemyDummyController existing = Object.FindObjectOfType<EnemyDummyController>();
            if (existing != null)
            {
                existing._player = player;
                existing.EnsureVisualHierarchy();
                return existing;
            }

            GameObject go = new GameObject("CenterEnemy");
            go.transform.position = Vector3.zero;
            go.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            EnemyDummyController enemy = go.AddComponent<EnemyDummyController>();
            enemy._player = player;
            enemy.EnsureVisualHierarchy();
            return enemy;
        }

        private void Awake()
        {
            _lockedPosition = Vector3.zero;
            transform.position = _lockedPosition;
            _currentHp = maxHp;
            _currentToughness = maxToughness;
            EnsureVisualHierarchy();
        }

        private void Start()
        {
            if (_player == null)
            {
                _player = Object.FindObjectOfType<ActionCharacterController>();
            }

            if (_groundProjector == null)
            {
                _groundProjector = GroundHitboxProjector.Create("EnemyAttackGroundBox");
            }

            _currentHp = maxHp;
            _currentToughness = maxToughness;
            _cycleTimer = 1.6f;

            EnemyStatusTopBarUI.EnsureExistsForEnemy(this);
        }

        public void SetCutscenePaused(bool paused)
        {
            _isCutscenePaused = paused;
            if (paused)
            {
                if (_groundProjector != null) _groundProjector.Hide();
            }
        }

        private void Update()
        {
            transform.position = _lockedPosition;

            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (_player == null)
            {
                _player = Object.FindObjectOfType<ActionCharacterController>();
            }

            // Out-of-combat HP regeneration: 5.0s without taking damage refills HP to 100% (toughness never auto-regens unless broken)
            if (_currentHp < maxHp && (Time.time - _lastDamagedTime) >= outOfCombatHpRegenDelay)
            {
                _currentHp = maxHp;
            }

            if (!_isCutscenePaused)
            {
                if (_isAirborne)
                {
                    UpdateAirborne(dt);
                }
                else if (_slamStaggerTimer > 0f)
                {
                    _slamStaggerTimer = Mathf.Max(0f, _slamStaggerTimer - dt);
                }

                if (_isParalyzed)
                {
                    UpdateParalysis(dt);
                }
                else if (!_isAirborne && _slamStaggerTimer <= 0f)
                {
                    UpdateAttackCycle(dt);
                }
            }

            UpdateVisualPoseAndEffects(dt);
        }

        private void UpdateAirborne(float dt)
        {
            _airborneTimer += dt;
            if (_airborneTimer >= _airborneDuration)
            {
                _isAirborne = false;
                _airborneTimer = 0f;
            }
        }

        private void UpdateParalysis(float dt)
        {
            _paralysisTimer += dt;

            // After 2.0s delay, Toughness recovers linearly over 8.0s (cannot decrease during recovery)
            if (_paralysisTimer > paralysisRegenDelay)
            {
                float regenElapsed = _paralysisTimer - paralysisRegenDelay;
                float t = paralysisRegenDuration > 0.01f ? Mathf.Clamp01(regenElapsed / paralysisRegenDuration) : 1f;
                _currentToughness = maxToughness * t;

                if (t >= 1f)
                {
                    // Toughness fully recovered -> exit Paralysis (HP follows 5s out-of-combat rule, not reset here)
                    _currentToughness = maxToughness;
                    _isParalyzed = false;
                    _paralysisTimer = 0f;
                    _attackState = AttackState.Waiting;
                    _cycleTimer = 1.5f;
                }
            }
        }

        private void EnterParalysis()
        {
            _isParalyzed = true;
            _paralysisTimer = 0f;
            _currentToughness = 0f;

            CancelActiveAttack();

            // Instantly deduct 1/5 of Max HP (clamped >= 1 HP lock)
            DeductHp(maxHp * toughnessBreakHpRatio);
        }

        private void CancelActiveAttack()
        {
            _attackState = AttackState.Waiting;
            _stateTimer = 0f;
            _isCurrentAttackHeavy = false;
            if (_groundProjector != null) _groundProjector.Hide();
            if (eyeGlintFlareRoot != null && eyeGlintFlareRoot.gameObject.activeSelf)
            {
                eyeGlintFlareRoot.gameObject.SetActive(false);
            }
        }

        private void DeductHp(float amount)
        {
            if (amount <= 0f) return;
            _lastDamagedTime = Time.time;
            // Strict 1-HP lock so the dummy enemy never dies
            _currentHp = Mathf.Max(1f, _currentHp - amount);
        }

        /// <summary>
        /// Launches the enemy airborne (~1.2s) on uppercut/launch skills (Charge Strike / E2 first hit),
        /// interrupting its current normal attack cycle.
        /// </summary>
        public void LaunchAirborne(float duration = 1.2f)
        {
            CancelActiveAttack();
            _isAirborne = true;
            _airborneTimer = 0f;
            _airborneDuration = Mathf.Max(0.4f, duration);
            _slamStaggerTimer = 0f;
        }

        /// <summary>
        /// Slams an airborne enemy violently back to the ground (E1 / E2 air-slam follow-up),
        /// applying bonus HP damage, bonus toughness break, and heavy stagger.
        /// </summary>
        public void SlamToGroundFromAirborne(Vector3 attackerWorldPos, float bonusHpDamage, float bonusToughnessDamage)
        {
            _isAirborne = false;
            _airborneTimer = 0f;
            _slamStaggerTimer = slamStaggerDuration;
            ReceivePlayerAttack(attackerWorldPos, bonusHpDamage, bonusToughnessDamage, true);
        }

        private void UpdateAttackCycle(float dt)
        {
            _cycleTimer += dt;

            switch (_attackState)
            {
                case AttackState.Waiting:
                    if (_cycleTimer >= attackInterval)
                    {
                        _cycleTimer -= attackInterval;
                        BeginRedEyeTelegraph();
                    }
                    break;

                case AttackState.TelegraphRedFlash:
                    _stateTimer += dt;
                    float leadTime = _isCurrentAttackHeavy ? heavyChargeLeadTime : redEyeLeadTime;
                    if (_stateTimer >= leadTime)
                    {
                        ExecuteMeleeAttack();
                    }
                    break;

                case AttackState.Swinging:
                    _stateTimer += dt;
                    if (_stateTimer >= redBoxDisplayDuration)
                    {
                        if (_groundProjector != null) _groundProjector.Hide();
                        _attackState = AttackState.Waiting;
                        _isCurrentAttackHeavy = false;
                    }
                    break;
            }
        }

        private void BeginRedEyeTelegraph()
        {
            // Every 5 normal attacks is followed by 1 Heavy Charged Launch Attack
            if (_normalAttacksCompleted >= normalAttacksBeforeHeavy)
            {
                _isCurrentAttackHeavy = true;
                _normalAttacksCompleted = 0;
            }
            else
            {
                _isCurrentAttackHeavy = false;
                _normalAttacksCompleted++;
            }

            if (_player != null)
            {
                Vector3 toPlayer = _player.transform.position - transform.position;
                toPlayer.y = 0f;
                if (toPlayer.sqrMagnitude > 0.001f)
                {
                    _lockedAttackForward = toPlayer.normalized;
                    transform.rotation = Quaternion.LookRotation(_lockedAttackForward, Vector3.up);
                }
                else
                {
                    _lockedAttackForward = transform.forward;
                }
            }
            else
            {
                _lockedAttackForward = transform.forward;
            }

            _attackState = AttackState.TelegraphRedFlash;
            _stateTimer = 0f;
        }

        private void ExecuteMeleeAttack()
        {
            _attackState = AttackState.Swinging;
            _stateTimer = 0f;

            float boxW = _isCurrentAttackHeavy ? heavyAttackBoxWidth : attackBoxWidth;
            float boxL = _isCurrentAttackHeavy ? heavyAttackBoxLength : attackBoxLength;
            Color boxCol = _isCurrentAttackHeavy ? HeavyRedHitboxColor : RedHitboxGroundColor;

            if (_groundProjector != null)
            {
                _groundProjector.Show(
                    transform.position,
                    _lockedAttackForward,
                    attackBoxForwardOffset,
                    boxW,
                    boxL,
                    boxCol,
                    0.013f);
            }

            if (_player != null && !_player.IsInvincible)
            {
                bool hitPlayer = GroundHitboxProjector.CuboidOverlapsVerticalCylinder(
                    transform.position,
                    _lockedAttackForward,
                    attackBoxForwardOffset,
                    boxW,
                    boxL,
                    0f,
                    _isCurrentAttackHeavy ? handHeight + 0.55f : handHeight,
                    _player.transform.position,
                    _player.BodyRadius,
                    _player.BodyHeight);

                if (hitPlayer)
                {
                    if (_isCurrentAttackHeavy)
                    {
                        _player.ApplyHeavyLaunchFromEnemy(transform.position, _lockedAttackForward);
                    }
                    else
                    {
                        _player.ApplyHitFromEnemy(transform.position, _lockedAttackForward);
                    }
                }
            }
        }

        public bool CheckPerfectDodgeCondition(Vector3 dashStartPos, Vector3 dashDir, float dashDist, float playerRadius)
        {
            if (!IsInPerfectDodgeWindow) return false;
            if (dashStartPos.y > handHeight + (_isCurrentAttackHeavy ? 0.55f : 0f)) return false;

            float boxW = _isCurrentAttackHeavy ? heavyAttackBoxWidth : attackBoxWidth;
            float boxL = _isCurrentAttackHeavy ? heavyAttackBoxLength : attackBoxLength;

            return GroundHitboxProjector.SweptCircleIntersectsBoxXZ(
                transform.position,
                _lockedAttackForward,
                attackBoxForwardOffset,
                boxW,
                boxL,
                dashStartPos,
                dashDir,
                dashDist,
                playerRadius);
        }

        public void ReceivePlayerAttack(Vector3 attackerWorldPos, float hpDamage, float toughnessDamage, bool isHeavyHit)
        {
            Vector3 pushDir = transform.position - attackerWorldPos;
            pushDir.y = 0f;
            if (pushDir.sqrMagnitude < 0.0001f) pushDir = -transform.forward;
            pushDir.Normalize();

            Vector3 localPush = transform.InverseTransformDirection(pushDir);
            float mag = isHeavyHit ? heavyHitTiltAngle : hitTiltAngle;
            _currentTiltAngles = new Vector2(localPush.z * mag, -localPush.x * mag);
            _armorHitFlashTimer = 0.11f;

            DeductHp(hpDamage);

            if (!_isParalyzed && toughnessDamage > 0f)
            {
                _currentToughness = Mathf.Max(0f, _currentToughness - toughnessDamage);
                if (_currentToughness <= 0f)
                {
                    EnterParalysis();
                }
            }
        }

        private void UpdateVisualPoseAndEffects(float dt)
        {
            if (visualRoot == null) return;

            _currentTiltAngles = Vector2.Lerp(_currentTiltAngles, Vector2.zero, 1f - Mathf.Exp(-hitTiltRecoverSpeed * dt));

            // Parabolic airborne lift (peaks cleanly at airbornePeakHeight)
            float targetAirHeight = 0f;
            float targetAirPitch = 0f;
            if (_isAirborne)
            {
                float t = Mathf.Clamp01(_airborneTimer / Mathf.Max(0.1f, _airborneDuration));
                // Quick rise, soft hover, crisp fall
                targetAirHeight = Mathf.Sin(t * Mathf.PI) * airbornePeakHeight;
                targetAirPitch = -18f * Mathf.Sin(t * Mathf.PI);
            }
            _currentAirborneHeight = Mathf.Lerp(_currentAirborneHeight, targetAirHeight, 1f - Mathf.Exp(-18f * dt));

            bool isSlumped = _isParalyzed || _slamStaggerTimer > 0f;
            float targetSlumpOffset = isSlumped ? -0.22f : 0f;
            float targetSlumpPitch = isSlumped ? 26f : 0f;
            float slumpBlend = 1f - Mathf.Exp(-12f * dt);
            _currentSlumpOffset = Mathf.Lerp(_currentSlumpOffset, targetSlumpOffset, slumpBlend);
            _currentSlumpPitch = Mathf.Lerp(_currentSlumpPitch, targetSlumpPitch, slumpBlend);

            visualRoot.localPosition = new Vector3(0f, _currentSlumpOffset + _currentAirborneHeight, 0f);
            visualRoot.localRotation = Quaternion.Euler(_currentTiltAngles.x + _currentSlumpPitch + targetAirPitch, 0f, _currentTiltAngles.y);

            // Arm & heavy charged blade visuals
            float targetRightArmPitch = 0f;
            float targetRightArmYaw = 0f;
            float targetLeftArmPitch = 0f;
            float bladeChargeFactor = 0f;

            if (_isAirborne)
            {
                targetRightArmPitch = -65f;
                targetLeftArmPitch = -65f;
            }
            else if (isSlumped)
            {
                targetRightArmPitch = -24f;
                targetLeftArmPitch = -24f;
            }
            else if (_attackState == AttackState.TelegraphRedFlash)
            {
                float lead = _isCurrentAttackHeavy ? heavyChargeLeadTime : redEyeLeadTime;
                float p = Mathf.Clamp01(_stateTimer / Mathf.Max(0.01f, lead));
                float eased = 1f - Mathf.Pow(1f - p, 2f);
                if (_isCurrentAttackHeavy)
                {
                    // Slowly raises arm high overhead with glowing enlarged sword
                    targetRightArmPitch = Mathf.Lerp(0f, -168f, eased);
                    targetRightArmYaw = Mathf.Lerp(0f, 18f, eased);
                    targetLeftArmPitch = Mathf.Lerp(0f, -52f, eased);
                    bladeChargeFactor = eased;
                }
                else
                {
                    targetRightArmPitch = Mathf.Lerp(0f, -138f, eased);
                    targetRightArmYaw = Mathf.Lerp(0f, 24f, eased);
                    targetLeftArmPitch = Mathf.Lerp(0f, -35f, eased);
                }
            }
            else if (_attackState == AttackState.Swinging)
            {
                float p = Mathf.Clamp01(_stateTimer / Mathf.Max(0.01f, redBoxDisplayDuration));
                float eased = 1f - Mathf.Pow(1f - p, 3.2f);
                targetRightArmPitch = Mathf.Lerp(_isCurrentAttackHeavy ? -168f : -138f, 42f, eased);
                targetRightArmYaw = Mathf.Lerp(24f, -38f, eased);
                targetLeftArmPitch = 22f;
                bladeChargeFactor = _isCurrentAttackHeavy ? (1f - eased * 0.5f) : 0f;
            }

            float armBlend = 1f - Mathf.Exp(-(_isCurrentAttackHeavy && _attackState == AttackState.TelegraphRedFlash ? 8f : 24f) * dt);
            if (rightArmPivot != null)
            {
                rightArmPivot.localRotation = Quaternion.Slerp(
                    rightArmPivot.localRotation,
                    Quaternion.Euler(targetRightArmPitch, targetRightArmYaw, -10f),
                    armBlend);
            }
            if (leftArmPivot != null)
            {
                leftArmPivot.localRotation = Quaternion.Slerp(
                    leftArmPivot.localRotation,
                    Quaternion.Euler(targetLeftArmPitch, 0f, 10f),
                    armBlend);
            }

            // Enlarge & illuminate heavy blade during Heavy Attack charge
            if (heavyBladeTransform != null)
            {
                float scaleMul = Mathf.Lerp(1.0f, 1.95f, bladeChargeFactor);
                heavyBladeTransform.localScale = new Vector3(
                    _bladeBaseScale.x * Mathf.Lerp(1f, 1.55f, bladeChargeFactor),
                    _bladeBaseScale.y * Mathf.Lerp(1f, 1.55f, bladeChargeFactor),
                    _bladeBaseScale.z * scaleMul);
                heavyBladeTransform.localPosition = new Vector3(
                    _bladeBaseLocalPos.x,
                    _bladeBaseLocalPos.y,
                    _bladeBaseLocalPos.z + (scaleMul - 1f) * 0.55f);
            }

            if (_bladeRuntimeMat != null)
            {
                Color bladeCol = Color.Lerp(BladeBaseColor, BladeChargedGlowColor, bladeChargeFactor);
                _bladeRuntimeMat.color = bladeCol;
                if (bladeChargeFactor > 0.02f)
                {
                    _bladeRuntimeMat.EnableKeyword("_EMISSION");
                    float pulse = 1.6f + 1.4f * Mathf.Sin(Time.time * 18f);
                    _bladeRuntimeMat.SetColor("_EmissionColor", BladeChargedGlowColor * (bladeChargeFactor * pulse));
                }
                else
                {
                    _bladeRuntimeMat.SetColor("_EmissionColor", Color.black);
                }
            }

            // Red-Eye Danger Glint Flare
            if (eyeGlintFlareRoot != null)
            {
                if (!_isParalyzed && !_isAirborne && !_isCutscenePaused && _attackState == AttackState.TelegraphRedFlash)
                {
                    if (!eyeGlintFlareRoot.gameObject.activeSelf)
                        eyeGlintFlareRoot.gameObject.SetActive(true);

                    float lead = _isCurrentAttackHeavy ? heavyChargeLeadTime : redEyeLeadTime;
                    float p = Mathf.Clamp01(_stateTimer / Mathf.Max(0.01f, lead));
                    float peakScale = _isCurrentAttackHeavy ? 2.15f : 1.48f;
                    float flareScale = p < 0.18f
                        ? Mathf.Lerp(0.3f, peakScale, p / 0.18f)
                        : Mathf.Lerp(peakScale, peakScale * 0.55f, (p - 0.18f) / 0.82f);

                    if (Camera.main != null)
                    {
                        Vector3 eyePos = transform.position + transform.forward * 0.22f + Vector3.up * 2.02f;
                        eyeGlintFlareRoot.position = eyePos;
                        eyeGlintFlareRoot.rotation = Quaternion.LookRotation(eyePos - Camera.main.transform.position, Vector3.up);
                    }
                    eyeGlintFlareRoot.localScale = Vector3.one * flareScale;
                }
                else if (eyeGlintFlareRoot.gameObject.activeSelf)
                {
                    eyeGlintFlareRoot.gameObject.SetActive(false);
                }
            }

            // Paralysis orbiting electric stun rings & sparks VFX
            if (paralysisVfxRoot != null)
            {
                if (_isParalyzed)
                {
                    if (!paralysisVfxRoot.gameObject.activeSelf)
                        paralysisVfxRoot.gameObject.SetActive(true);

                    paralysisVfxRoot.localPosition = new Vector3(0f, 2.38f + Mathf.Sin(Time.time * 5f) * 0.05f, 0.10f);
                    paralysisVfxRoot.localRotation = Quaternion.Euler(14f * Mathf.Sin(Time.time * 3.2f), Time.time * 220f, 12f * Mathf.Cos(Time.time * 3.2f));
                    float pulse = 1f + 0.12f * Mathf.Sin(Time.time * 12f);
                    paralysisVfxRoot.localScale = Vector3.one * pulse;
                }
                else if (paralysisVfxRoot.gameObject.activeSelf)
                {
                    paralysisVfxRoot.gameObject.SetActive(false);
                }
            }

            if (_eyeRuntimeMat != null)
            {
                Color eyeCol = _isParalyzed ? EyeParalyzedDimColor
                             : _attackState == AttackState.TelegraphRedFlash ? EyeFlashBrightColor
                             : EyeIdleColor;
                float emissionMul = _isParalyzed ? 0.15f : (_attackState == AttackState.TelegraphRedFlash ? 3.5f : 0.7f);
                _eyeRuntimeMat.color = eyeCol;
                _eyeRuntimeMat.SetColor("_EmissionColor", eyeCol * emissionMul);
            }

            if (_armorRuntimeMat != null)
            {
                if (_armorHitFlashTimer > 0f)
                {
                    _armorHitFlashTimer = Mathf.Max(0f, _armorHitFlashTimer - dt);
                    _armorRuntimeMat.color = Color.Lerp(_armorBaseColor, new Color(0.78f, 0.80f, 0.88f, 1f), _armorHitFlashTimer / 0.11f);
                }
                else
                {
                    _armorRuntimeMat.color = _armorBaseColor;
                }
            }
        }

        public void EnsureVisualHierarchy()
        {
            if (visualRoot == null)
            {
                Transform existing = transform.Find("EnemyVisualRoot");
                if (existing != null) visualRoot = existing;
            }

            _armorRuntimeMat = CharacterVisualBuilder.CreateRuntimeMaterial(_armorBaseColor, 0.35f, 0.50f, false);
            Material trimMat = CharacterVisualBuilder.CreateRuntimeMaterial(BladeBaseColor, 0.25f, 0.6f, false);
            _bladeRuntimeMat = CharacterVisualBuilder.CreateRuntimeMaterial(BladeBaseColor, 0.35f, 0.75f, false);
            Material headMat = CharacterVisualBuilder.CreateRuntimeMaterial(new Color(0.13f, 0.14f, 0.18f), 0.3f, 0.55f, false);
            _eyeRuntimeMat = CharacterVisualBuilder.CreateRuntimeMaterial(EyeIdleColor, 0.1f, 0.9f, true);

            Shader unlitShader = Shader.Find("Sprites/Default");
            if (unlitShader == null) unlitShader = Shader.Find("Standard");
            _flareRuntimeMat = new Material(unlitShader)
            {
                mainTexture = Texture2D.whiteTexture,
                color = new Color(1f, 0.12f, 0.16f, 0.94f)
            };
            _paralysisVfxMat = new Material(unlitShader)
            {
                mainTexture = Texture2D.whiteTexture,
                color = new Color(1f, 0.86f, 0.22f, 0.92f)
            };

            if (visualRoot != null)
            {
                Transform rArm = visualRoot.Find("RightArmPivot");
                if (rArm != null)
                {
                    rightArmPivot = rArm;
                    Transform bladeTf = rArm.Find("EnemyHeavyBlade");
                    if (bladeTf != null)
                    {
                        heavyBladeTransform = bladeTf;
                        MeshRenderer bladeMr = bladeTf.GetComponent<MeshRenderer>();
                        if (bladeMr != null) bladeMr.sharedMaterial = _bladeRuntimeMat;
                    }
                }
                Transform lArm = visualRoot.Find("LeftArmPivot");
                if (lArm != null) leftArmPivot = lArm;
                Transform flare = visualRoot.Find("RedEyeGlintFlare");
                if (flare != null)
                {
                    eyeGlintFlareRoot = flare;
                    foreach (MeshRenderer mr in flare.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        mr.sharedMaterial = _flareRuntimeMat;
                    }
                }

                Transform headTf = visualRoot.Find("EnemyHead");
                if (headTf != null)
                {
                    leftEyeRenderer = headTf.Find("LeftEye")?.GetComponent<MeshRenderer>();
                    rightEyeRenderer = headTf.Find("RightEye")?.GetComponent<MeshRenderer>();
                    if (leftEyeRenderer != null) leftEyeRenderer.sharedMaterial = _eyeRuntimeMat;
                    if (rightEyeRenderer != null) rightEyeRenderer.sharedMaterial = _eyeRuntimeMat;
                }

                foreach (string armorPart in new[] { "EnemyTorso", "LeftLeg", "RightLeg", "LeftArmPivot/LeftArm", "RightArmPivot/RightArm" })
                {
                    MeshRenderer partMr = visualRoot.Find(armorPart)?.GetComponent<MeshRenderer>();
                    if (partMr != null) partMr.sharedMaterial = _armorRuntimeMat;
                }

                EnsureParalysisVfxChildren();
                return;
            }

            GameObject rootGo = new GameObject("EnemyVisualRoot");
            rootGo.transform.SetParent(transform, false);
            rootGo.transform.localPosition = Vector3.zero;
            visualRoot = rootGo.transform;

            GameObject torso = CreateVisualPart(PrimitiveType.Capsule, "EnemyTorso", visualRoot,
                new Vector3(0f, 1.36f, 0f), new Vector3(0.66f, 0.48f, 0.42f), _armorRuntimeMat);

            CreateVisualPart(PrimitiveType.Cube, "EnemyChestArmor", torso.transform,
                new Vector3(0f, 0.14f, 0.42f), new Vector3(0.72f, 0.52f, 0.36f), trimMat);

            CreateVisualPart(PrimitiveType.Cube, "LeftPauldron", visualRoot,
                new Vector3(-0.44f, 1.72f, 0f), new Vector3(0.26f, 0.22f, 0.34f), trimMat);
            CreateVisualPart(PrimitiveType.Cube, "RightPauldron", visualRoot,
                new Vector3(0.44f, 1.72f, 0f), new Vector3(0.26f, 0.22f, 0.34f), trimMat);

            GameObject head = CreateVisualPart(PrimitiveType.Cube, "EnemyHead", visualRoot,
                new Vector3(0f, 2.02f, 0f), new Vector3(0.38f, 0.40f, 0.38f), headMat);

            GameObject lEye = CreateVisualPart(PrimitiveType.Cube, "LeftEye", head.transform,
                new Vector3(-0.22f, 0.05f, 0.50f), new Vector3(0.24f, 0.11f, 0.08f), _eyeRuntimeMat);
            GameObject rEye = CreateVisualPart(PrimitiveType.Cube, "RightEye", head.transform,
                new Vector3(0.22f, 0.05f, 0.50f), new Vector3(0.24f, 0.11f, 0.08f), _eyeRuntimeMat);
            leftEyeRenderer = lEye.GetComponent<MeshRenderer>();
            rightEyeRenderer = rEye.GetComponent<MeshRenderer>();

            GameObject flareRoot = new GameObject("RedEyeGlintFlare");
            flareRoot.transform.SetParent(visualRoot, false);
            flareRoot.transform.localPosition = new Vector3(0f, 2.04f, 0.24f);
            eyeGlintFlareRoot = flareRoot.transform;

            CreateVisualPart(PrimitiveType.Cube, "GlintHorizontalStreak", eyeGlintFlareRoot,
                Vector3.zero, new Vector3(1.35f, 0.065f, 0.02f), _flareRuntimeMat);
            CreateVisualPart(PrimitiveType.Cube, "GlintVerticalStreak", eyeGlintFlareRoot,
                Vector3.zero, new Vector3(0.075f, 0.62f, 0.02f), _flareRuntimeMat);
            CreateVisualPart(PrimitiveType.Sphere, "GlintCore", eyeGlintFlareRoot,
                Vector3.zero, new Vector3(0.24f, 0.24f, 0.06f), _flareRuntimeMat);
            flareRoot.SetActive(false);

            GameObject lArmPiv = new GameObject("LeftArmPivot");
            lArmPiv.transform.SetParent(visualRoot, false);
            lArmPiv.transform.localPosition = new Vector3(-0.46f, 1.66f, 0f);
            leftArmPivot = lArmPiv.transform;
            CreateVisualPart(PrimitiveType.Capsule, "LeftArm", leftArmPivot,
                new Vector3(0f, -0.34f, 0f), new Vector3(0.20f, 0.34f, 0.20f), _armorRuntimeMat);

            GameObject rArmPiv = new GameObject("RightArmPivot");
            rArmPiv.transform.SetParent(visualRoot, false);
            rArmPiv.transform.localPosition = new Vector3(0.46f, 1.66f, 0f);
            rightArmPivot = rArmPiv.transform;
            CreateVisualPart(PrimitiveType.Capsule, "RightArm", rightArmPivot,
                new Vector3(0f, -0.34f, 0f), new Vector3(0.20f, 0.34f, 0.20f), _armorRuntimeMat);

            GameObject bladeGo = CreateVisualPart(PrimitiveType.Cube, "EnemyHeavyBlade", rightArmPivot,
                _bladeBaseLocalPos, _bladeBaseScale, _bladeRuntimeMat);
            heavyBladeTransform = bladeGo.transform;

            CreateVisualPart(PrimitiveType.Capsule, "LeftLeg", visualRoot,
                new Vector3(-0.18f, 0.48f, 0f), new Vector3(0.22f, 0.48f, 0.22f), _armorRuntimeMat);
            CreateVisualPart(PrimitiveType.Capsule, "RightLeg", visualRoot,
                new Vector3(0.18f, 0.48f, 0f), new Vector3(0.22f, 0.48f, 0.22f), _armorRuntimeMat);

            EnsureParalysisVfxChildren();
        }

        private void EnsureParalysisVfxChildren()
        {
            if (visualRoot == null) return;

            Transform existing = visualRoot.Find("ParalysisStunVfx");
            if (existing != null)
            {
                paralysisVfxRoot = existing;
                foreach (MeshRenderer mr in existing.GetComponentsInChildren<MeshRenderer>(true))
                {
                    mr.sharedMaterial = _paralysisVfxMat;
                }
                return;
            }

            GameObject stunRoot = new GameObject("ParalysisStunVfx");
            stunRoot.transform.SetParent(visualRoot, false);
            stunRoot.transform.localPosition = new Vector3(0f, 2.38f, 0.10f);
            paralysisVfxRoot = stunRoot.transform;

            const int starNodes = 6;
            for (int i = 0; i < starNodes; i++)
            {
                float angle = (i / (float)starNodes) * Mathf.PI * 2f;
                Vector3 pos = new Vector3(Mathf.Cos(angle) * 0.56f, (i % 2 == 0 ? 0.05f : -0.05f), Mathf.Sin(angle) * 0.56f);
                GameObject spark = CreateVisualPart(PrimitiveType.Cube, "StunShard_" + i, paralysisVfxRoot,
                    pos, new Vector3(0.14f, 0.14f, 0.14f), _paralysisVfxMat);
                spark.transform.localRotation = Quaternion.Euler(45f, i * 60f, 35f);
            }

            for (int i = 0; i < 4; i++)
            {
                float angle = (i / 4f) * Mathf.PI * 2f + 0.4f;
                Vector3 pos = new Vector3(Mathf.Cos(angle) * 0.72f, -0.95f, Mathf.Sin(angle) * 0.72f);
                GameObject bolt = CreateVisualPart(PrimitiveType.Cube, "ElectricArc_" + i, paralysisVfxRoot,
                    pos, new Vector3(0.06f, 0.42f, 0.06f), _paralysisVfxMat);
                bolt.transform.localRotation = Quaternion.Euler(22f, i * 90f, 28f);
            }

            stunRoot.SetActive(false);
        }

        private static GameObject CreateVisualPart(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 localScale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;

            Collider col = go.GetComponent<Collider>();
            if (col != null)
            {
                if (Application.isPlaying)
                    Destroy(col);
                else
                    DestroyImmediate(col);
            }
            return go;
        }
    }
}
