using System;
using UnityEngine;

namespace ActionDemo
{
    public enum CharacterActionState
    {
        Idle,
        Jog,
        FastRun,
        EnhancedRun,
        Jump,
        DoubleJump,
        Fall,
        DashForward,
        DashBackward,
        PerfectDodge,
        SecondStageDodge,
        PerfectCounter,
        ChargeStrikeLaunch,
        SprintFlyingKick,
        DragonFormIntro3s,
        SkillECast,
        SkillE2DragonCombo,
        Q21ExecutionDash,
        Q22DragonBreath,
        PlungeAttack,
        NormalAttack,
        Hitstun,
        KnockedAirborne
    }

    public enum NormalAttackSubPhase
    {
        None,
        Windup,
        Swing,
        Recovery
    }

    /// <summary>
    /// Genshin / NTE / ZZZ / BotW inspired third-person action character controller (v5):
    /// - Locomotion: Stationary + WASD = Jog (1.0x); WASD + tap RMB = Dash -> Fast Run (1.2x);
    ///   WASD + hold RMB = Dash -> Enhanced Mode 1 (cape '1' badge, 2.5x speed, 4.0x jump height).
    /// - Jump, Double Jump, and Plunge Attack (> 1.0m airborne LMB).
    /// - 5-Stage Grounded Normal Attack (overhead digit 1..5, 0.25m/0.40m step, 3~5m face / 0.1~3m snap to 0.1m, 70% blue box).
    /// - Perfect Dodge ("极限闪避"): RMB / ASDW+RMB during enemy's [0.2s ~ 0.7s) red-flash window when inside or dashing
    ///   into/through enemy attack area -> 1.0s character-only slow-motion + full invincibility.
    /// - Perfect Counter ("极限反击"): Clicking LMB during Perfect Dodge immediately cancels Perfect Dodge, rushes to enemy,
    ///   and unleashes a fast high-damage / high-toughness-break counter slash while staying 100% invincible.
    /// - Skill E (5s CD): Zero-windup instant wide AoE cleave with range, damage, and toughness break slightly higher than Perfect Counter.
    /// - Ultimate Q (10s CD): Charged by all attack hits & Skill E up to 100 energy; lights up when full; pressing Q consumes all energy & enters 10s CD.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class ActionCharacterController : MonoBehaviour
    {
        [Header("References")]
        public ThirdPersonCamera cameraController;
        public EnemyDummyController targetEnemy;

        [Header("Movement Speeds")]
        public float jogSpeed = 6.5f;
        public float fastRunMultiplier = 1.2f;
        public float enhanced1SpeedMultiplier = 2.5f;
        public float acceleration = 48f;
        public float airControlFactor = 0.68f;
        public float rotationSpeed = 960f;

        [Header("Jump & Double Jump")]
        public float baseJumpHeight = 1.85f;
        public float enhanced1JumpMultiplier = 4.0f;
        public float gravity = -26f;
        public float groundedStickVelocity = -3.5f;
        public float coyoteTime = 0.10f;
        public float jumpBufferTime = 0.10f;

        [Header("Plunge Attack (Airborne Left Click, Threshold = 1m)")]
        public float plungeHeightThreshold = 1.0f;
        public float plungeWindupDuration = 0.08f;
        public float plungeFallSpeed = -38f;
        public float plungeLandingRecovery = 0.14f;
        public float plungeDamage = 180f;
        public float plungeToughnessBreak = 75f;
        public float plungeEnergyGain = 16f;

        [Header("Dash, Perfect Dodge & Enhanced Mode 1")]
        public float forwardDashDistance = 5.8f;
        public float backwardDashDistance = 4.4f;
        public float dashDuration = 0.26f;
        public float dashCooldown = 0.26f;
        public float perfectDodgeDuration = 1.00f;
        public float enhanced1HoldThreshold = 0.22f;

        [Header("Perfect Counter (Left Click during Perfect Dodge)")]
        public float perfectCounterRushSpeed = 36f;
        public float perfectCounterMaxRushTime = 0.16f;
        public float perfectCounterStrikeDuration = 0.24f;
        public float perfectCounterBoxWidth = 2.40f;
        public float perfectCounterBoxLength = 2.60f;
        public float perfectCounterDamage = 380f;
        public float perfectCounterToughnessBreak = 160f;
        public float perfectCounterEnergyGain = 26f;

        [Header("Second-Stage Perfect Dodge (R-R) & Charge Strike Launch (R-R-L)")]
        public float secondDodgeDistance = 7.5f;
        public float secondDodgeDuration = 0.24f;
        public float chargeStrikeWindowDuration = 0.95f;
        public float chargeStrikeRushSpeed = 44f;
        public float chargeStrikeMaxRushTime = 0.28f;
        public float chargeStrikeAttackDuration = 0.24f;
        public float chargeStrikeBoxWidth = 2.50f;
        public float chargeStrikeBoxLength = 2.70f;
        public float chargeStrikeDamage = 360f;
        public float chargeStrikeToughnessBreak = 150f;
        public float chargeStrikeEnergyGain = 26f;
        public float chargeStrikeLaunchAirborneDuration = 1.25f;

        [Header("Shallow Dragon (Enhanced 1) Sprint Flying Kick (10m Auto-Target)")]
        public float flyingKickAutoTargetRange = 10.0f;
        public float flyingKickRushSpeed = 36.0f;
        public float flyingKickEnemyMaxRushTime = 0.28f;
        public float flyingKickFreeRushTime = 0.16f;
        public float flyingKickStrikeDuration = 0.18f;
        public float flyingKickBoxWidth = 2.00f;
        public float flyingKickBoxLength = 2.20f;
        public float flyingKickDamage = 260f;
        public float flyingKickToughnessBreak = 100f;
        public float flyingKickEnergyGain = 20f;

        [Header("5-Stage Normal Attack, Step & Hitbox")]
        public int maxComboStages = 5;
        public float normalSwingWindup = 0.06f;
        public float normalSwingActive = 0.14f;
        public float normalSwingRecovery = 0.12f;
        public float stage5ChargeWindup = 0.34f;
        public float stage5SwingActive = 0.16f;
        public float stage5Recovery = 0.38f;
        public float comboLinkWindow = 0.48f;
        public float stage1To4StepDistance = 0.25f;
        public float stage5StepDistance = 0.40f;
        public float attackHandHeight = 1.25f;
        public float attackBoxForwardOffset = 0.16f;
        public float normalAttackBoxWidth = 1.50f;
        public float normalAttackBoxLength = 1.75f;
        public float stage5AttackBoxWidth = 1.85f;
        public float stage5AttackBoxLength = 2.05f;
        public float normalStage1To4Damage = 100f;
        public float normalStage1To4ToughnessBreak = 40f;
        public float normalStage1To4EnergyGain = 8f;
        public float normalStage5Damage = 160f;
        public float normalStage5ToughnessBreak = 65f;
        public float normalStage5EnergyGain = 15f;

        [Header("Skill E1 (Leap-Slam + Air-Slam Bonus, 5s CD) & Ultimate Q (100 Energy, 10s CD)")]
        public float skillECooldown = 5.0f;
        public float skillELeapDuration = 0.11f;
        public float skillELeapHeight = 1.25f;
        public float skillEBoxWidth = 3.20f;
        public float skillEBoxLength = 3.40f;
        public float skillEBoxHeight = 2.40f;
        public float skillEDamage = 420f;
        public float skillEToughnessBreak = 180f;
        public float skillEAirSlamBonusDamage = 260f;
        public float skillEAirSlamBonusToughness = 100f;
        public float skillECastEnergyGain = 10f;
        public float skillEHitEnergyGain = 24f;
        public float skillEPoseDuration = 0.24f;

        public float maxUltEnergy = 100f;
        public float ultQCooldown = 10.0f;

        [Header("Full Dragon Form (Enhanced 2 / '升腾之赤'): 3s Intro + 13s Timer")]
        public float q1IntroDuration = 3.00f;
        public float q1IntroBurstDamage = 260f;
        public float q1IntroBurstToughness = 80f;
        public float dragonFormBaseDuration = 13.00f;
        public float dragonFormSpeedMultiplier = 2.2f;
        public float dragonFormJumpMultiplier = 4.0f;
        public float dragonPlungeDamage = 280f;
        public float dragonPlungeToughnessBreak = 110f;
        public float dragonNormal1To4Damage = 150f;
        public float dragonNormal1To4Toughness = 60f;
        public float dragonNormal5Damage = 240f;
        public float dragonNormal5Toughness = 95f;
        public float dragonAttackBoxWidth = 2.40f;
        public float dragonAttackBoxLength = 2.60f;
        public float dragonStage5BoxWidth = 2.85f;
        public float dragonStage5BoxLength = 3.00f;

        [Header("Dragon Resource R2 ('清醒边缘') & Skill E2 ('天降赤锋', Max 5 Casts, +0.5s Extend)")]
        public float maxR2Energy = 100f;
        public float r2GainNormal1To4 = 20f;
        public float r2GainNormal5 = 32f;
        public float r2GainPlunge = 28f;
        public float r2GainCounter = 45f;
        public int maxE2CastsPerDragonForm = 5;
        public float e2DragonTimeExtension = 0.50f;
        public float e2Stage1Duration = 0.18f;
        public float e2Stage2Duration = 0.22f;
        public float e2LeapHeight = 2.10f;
        public float e2Stage1BoxWidth = 4.20f;
        public float e2Stage1BoxLength = 4.40f;
        public float e2Stage2BoxWidth = 4.60f;
        public float e2Stage2BoxLength = 4.60f;
        public float e2Stage1Damage = 240f;
        public float e2Stage1Toughness = 100f;
        public float e2Stage2Damage = 360f;
        public float e2Stage2Toughness = 150f;

        [Header("Two-Stage Dragon Finisher: Q2.1 (5m Auto, Last 2s) & Q2.2 (Aerial Downward Breath)")]
        public float q21WindowDuration = 2.00f;
        public float q21AutoTargetRange = 5.0f;
        public float q21DashDistance = 5.6f;
        public float q21DashDuration = 0.18f;
        public float q21BoxWidth = 2.80f;
        public float q21BoxLength = 5.60f;
        public float q21Damage = 320f;
        public float q21Toughness = 120f;
        public float q22CutsceneDuration = 1.35f;
        public float q22HoverHeight = 3.20f;
        public float q22BoxWidth = 5.20f;
        public float q22BoxLength = 8.50f;
        public float q22TotalDamage = 680f;
        public float q22TotalToughness = 260f;

        [Header("Enemy Magnetism & Collision Distances (Surface Gap)")]
        public float wasdCollisionGap = 0.20f;
        public float snapLockedGap = 0.10f;
        public float snapMaxRange = 3.00f;
        public float forceFaceMaxRange = 5.00f;

        [Header("Player Hit Reaction & Heavy Knockback Launch")]
        public float hitstunDuration = 0.50f;
        public float hitKnockbackDistance = 1.45f;
        public float hitKnockbackMoveTime = 0.20f;
        public float heavyLaunchHorizontalSpeed = 12.5f;
        public float heavyLaunchUpwardVelocity = 8.4f;
        public float heavyLaunchLandingRecovery = 0.34f;

        [Header("Stamina (BotW Style, Max 1000)")]
        public float maxStamina = 1000f;
        public float staminaDrainPerSecond = 185f;
        public float staminaRegenPerSecond = 160f;
        public float fastRunStaminaRegenPerSecond = 75f;
        public float postDashRegenDelay = 0.5f;

        private static readonly Color BlueHitboxGroundColor = new Color(0.10f, 0.72f, 1.00f, 0.70f);

        private CharacterController _cc;
        private GroundHitboxProjector _attackGroundProjector;
        private GroundHitboxProjector _skillGroundProjector;
        private Vector3 _planarVelocity;
        private float _verticalVelocity;

        // Grounding & jump state
        private float _lastGroundedTime = -10f;
        private float _lastJumpPressedTime = -10f;
        private bool _isGrounded;
        private bool _jumpedSinceGrounded;
        private bool _hasDoubleJumped;
        private bool _isInDoubleJumpArc;
        private float _heightAboveGround;

        // Locomotion & Enhanced Mode 1 state
        private bool _isFastRunning;
        private bool _isEnhanced1;
        private bool _trackingEnhanced1Hold;
        private bool _earnedEnhanced1FromHold;
        private float _rmbHoldTimer;

        // Dash, Perfect Dodge & Second-Stage Dodge state
        private bool _isDashing;
        private bool _isBackwardDash;
        private bool _isPerfectDodging;
        private bool _isSecondDodging;
        private float _activeDashDuration = 0.26f;
        private float _dashTimer;
        private float _lastDashStartTime = -10f;
        private float _lastDashEndTime = -10f;
        private Vector3 _dashDirection;
        private float _currentDashDistance;
        private float _chargeStrikeWindowTimer;

        // Perfect Counter & Charge Strike Uppercut Launch state
        private enum CounterPhase { None, Rushing, Striking }
        private CounterPhase _counterPhase = CounterPhase.None;
        private float _counterPhaseTimer;
        private bool _isCurrentCounterChargeStrike;

        // Skill E1 Leap-Slam state
        private enum SkillE1Phase { None, Leaping, Slamming }
        private SkillE1Phase _skillE1Phase = SkillE1Phase.None;
        private float _skillE1Timer;
        private Vector3 _skillE1StartPos;

        // Shallow Dragon Sprint Flying Kick state
        private enum FlyingKickPhase { None, Rushing, Striking }
        private FlyingKickPhase _flyingKickPhase = FlyingKickPhase.None;
        private float _flyingKickTimer;
        private bool _flyingKickTrackingEnemy;
        private Vector3 _flyingKickDir;

        // Plunge attack state
        private enum PlungePhase { None, Windup, Diving, Recovery }
        private PlungePhase _plungePhase = PlungePhase.None;
        private float _plungePhaseTimer;
        private bool _exitEnhancedAfterPlunge;

        // 5-stage normal attack state
        private bool _isNormalAttacking;
        private int _comboStage;
        private float _attackTimer;
        private bool _queuedNextAttack;
        private float _comboWindowTimer;
        private bool _firedSwingJudgmentForCurrentStage;
        private float _attackStepTargetDist;
        private float _attackStepMovedDist;

        // Skill E & Ultimate Q / Full Dragon Form (Enhanced 2) state
        private float _skillECooldownRemaining;
        private float _skillEPoseTimer;
        private float _skillBoxDisplayTimer;
        private float _currentUltEnergy;
        private float _ultQCooldownRemaining;

        private enum DragonFormPhase { None, IntroCutscene3s, ActiveDragonForm, Q22DragonBreathCutscene }
        private DragonFormPhase _dragonFormPhase = DragonFormPhase.None;
        private float _dragonIntroRemaining;
        private int _dragonIntroBurstsFired;
        private float _dragonFormRemaining;

        // Q2.1 ("赤红的处决") & Q2.2 ("处决的龙炎") state
        private int _q21CastsUsed;
        private bool _isExecutingQ21;
        private float _q21Timer;
        private Vector3 _q21DashDir;
        private float _q22Elapsed;
        private int _q22HitsFired;
        private Vector3 _q22StartPos;

        // Dragon R2 ("清醒边缘") & E2 ("天降赤锋") state
        private float _currentR2Energy;
        private int _e2CastsUsed;
        private enum SkillE2Phase { None, LaunchUppercut, AirSlam }
        private SkillE2Phase _skillE2Phase = SkillE2Phase.None;
        private float _skillE2Timer;
        private Vector3 _skillE2StartPos;

        // Hitstun & Heavy Knockback Launch state
        private float _hitstunTimer;
        private float _hitstunElapsed;
        private Vector3 _hitKnockbackDir;
        private float _hitKnockbackMoved;
        private bool _isHeavyLaunched;
        private float _heavyLaunchRecoveryTimer;

        // Stamina state
        private float _currentStamina = 1000f;
        private bool _isStaminaExhausted;

        // Events for VFX & UI feedback
        public event Action<Vector3> OnDoubleJump;
        public event Action<Vector3> OnPlungeImpact;
        public event Action<int> OnNormalAttackSwing;
        public event Action OnPerfectDodgeTriggered;
        public event Action OnSecondDodgeTriggered;
        public event Action OnPerfectCounterStrike;
        public event Action OnChargeStrikeUppercut;
        public event Action OnFlyingKickStrike;
        public event Action<bool> OnSkillECast;
        public event Action<int> OnSkillE2PhaseTriggered;
        public event Action OnUltimateQActivated;
        public event Action OnDragonIntroBurst;
        public event Action<Vector3, Vector3> OnQ21ExecutionSlash;
        public event Action<Vector3, Vector3> OnQ22DragonBreathFire;
        public event Action<bool> OnDragonFormChanged;
        public event Action<float> OnDragonFormExtended;
        public event Action OnPlayerHit;
        public event Action OnBlockedExhaustedRightClick;
        public event Action OnStaminaRefilledFromExhaustion;
        public event Action<bool> OnEnhanced1Changed;

        public CharacterActionState CurrentState { get; private set; } = CharacterActionState.Idle;
        public float BodyRadius => _cc != null ? _cc.radius : 0.32f;
        public float BodyHeight => _cc != null ? _cc.height : 1.76f;
        public Vector3 PlanarVelocity => _planarVelocity;
        public float VerticalVelocity => _verticalVelocity;
        public bool IsGrounded => _isGrounded;
        public bool IsDashing => _isDashing;
        public bool IsBackwardDash => _isBackwardDash;
        public bool IsPerfectDodging => _isPerfectDodging;
        public bool IsSecondDodging => _isSecondDodging;
        public bool IsChargeStrikeWindowOpen => _chargeStrikeWindowTimer > 0f;
        public bool IsExecutingPerfectCounter => _counterPhase != CounterPhase.None && !_isCurrentCounterChargeStrike;
        public bool IsExecutingChargeStrike => _counterPhase != CounterPhase.None && _isCurrentCounterChargeStrike;
        public bool IsExecutingAnyCounter => _counterPhase != CounterPhase.None;
        public bool IsPerfectCounterStriking => _counterPhase == CounterPhase.Striking;
        public bool IsExecutingFlyingKick => _flyingKickPhase != FlyingKickPhase.None;
        public bool IsExecutingSkillE1 => _skillE1Phase != SkillE1Phase.None;
        public bool IsExecutingSkillE2 => _skillE2Phase != SkillE2Phase.None;
        public bool IsSkillE2Slamming => _skillE2Phase == SkillE2Phase.AirSlam;
        public bool IsInDragonIntro3s => _dragonFormPhase == DragonFormPhase.IntroCutscene3s;
        public bool IsInDragonForm => _dragonFormPhase == DragonFormPhase.ActiveDragonForm;
        public bool IsInQ22BreathCutscene => _dragonFormPhase == DragonFormPhase.Q22DragonBreathCutscene;
        public bool IsExecutingQ21 => _isExecutingQ21;
        public bool IsQ21WindowOpen => IsInDragonForm && _dragonFormRemaining <= q21WindowDuration;
        public int Q21MaxCharges => Mathf.Min(3, 1 + _e2CastsUsed);
        public int Q21ChargesRemaining => Mathf.Max(0, Q21MaxCharges - _q21CastsUsed);
        public bool CanTriggerQ21Now => IsQ21WindowOpen && Q21ChargesRemaining > 0 && !_isExecutingQ21;
        public bool CanTriggerQ22ManuallyNow => IsQ21WindowOpen && Q21ChargesRemaining <= 0 && !_isExecutingQ21;
        public float DragonIntroRemaining => Mathf.Max(0f, _dragonIntroRemaining);
        public float DragonFormTimeRemaining => Mathf.Max(0f, _dragonFormRemaining);
        public float Q22CutsceneRemaining => IsInQ22BreathCutscene ? Mathf.Max(0f, q22CutsceneDuration - _q22Elapsed) : 0f;
        public float CurrentR2Energy => _currentR2Energy;
        public float MaxR2Energy => maxR2Energy;
        public float R2EnergyNormalized => maxR2Energy > 0f ? Mathf.Clamp01(_currentR2Energy / maxR2Energy) : 0f;
        public int E2CastsUsed => _e2CastsUsed;
        public int E2CastsRemaining => Mathf.Max(0, maxE2CastsPerDragonForm - _e2CastsUsed);
        public bool IsSkillE2Ready => IsInDragonForm && _currentR2Energy >= maxR2Energy - 0.01f && _e2CastsUsed < maxE2CastsPerDragonForm && !IsExecutingSkillE2;
        public bool IsInvincible => _isPerfectDodging || _isSecondDodging || IsExecutingAnyCounter || IsInDragonIntro3s || IsExecutingSkillE2 || _isExecutingQ21 || IsInQ22BreathCutscene;
        public bool IsInHitstun => _hitstunTimer > 0f || _isHeavyLaunched;
        public bool IsHeavyLaunched => _isHeavyLaunched;
        public float HitstunRemaining => _isHeavyLaunched ? Mathf.Max(0.1f, _heavyLaunchRecoveryTimer) : Mathf.Max(0f, _hitstunTimer);
        public bool IsFastRunning => _isFastRunning;
        public bool IsEnhanced1 => _isEnhanced1;
        public bool IsPlunging => _plungePhase != PlungePhase.None;
        public bool HasDoubleJumped => _hasDoubleJumped;
        public float HeightAboveGround => _heightAboveGround;
        public float PlungeHeightThreshold => plungeHeightThreshold;
        public float CurrentStamina => _currentStamina;
        public float MaxStamina => maxStamina;
        public float StaminaNormalized => maxStamina > 0f ? Mathf.Clamp01(_currentStamina / maxStamina) : 1f;
        public bool IsStaminaExhausted => _isStaminaExhausted;
        public bool IsStaminaRegenBlockedByDash => _isDashing || (Time.time - _lastDashEndTime) < postDashRegenDelay;
        public float PostDashRegenCooldownRemaining => _isDashing ? postDashRegenDelay : Mathf.Max(0f, postDashRegenDelay - (Time.time - _lastDashEndTime));
        public bool CanTriggerPlungeNow => !_isGrounded && !IsPlunging && !IsInHitstun && _heightAboveGround > plungeHeightThreshold;

        // Skill E & Ultimate Q telemetry
        public float SkillECooldownRemaining => Mathf.Max(0f, _skillECooldownRemaining);
        public float SkillECooldownNormalized => skillECooldown > 0f ? Mathf.Clamp01(_skillECooldownRemaining / skillECooldown) : 0f;
        public bool IsSkillEReady => _skillECooldownRemaining <= 0f;
        public bool IsInSkillEPose => _skillEPoseTimer > 0f;
        public float CurrentUltEnergy => _currentUltEnergy;
        public float MaxUltEnergy => maxUltEnergy;
        public float UltEnergyNormalized => maxUltEnergy > 0f ? Mathf.Clamp01(_currentUltEnergy / maxUltEnergy) : 0f;
        public float UltQCooldownRemaining => Mathf.Max(0f, _ultQCooldownRemaining);
        public float UltQCooldownNormalized => ultQCooldown > 0f ? Mathf.Clamp01(_ultQCooldownRemaining / ultQCooldown) : 0f;
        public bool IsUltEnergyFull => _currentUltEnergy >= maxUltEnergy - 0.01f;
        public bool IsUltQReadyToCast => IsUltEnergyFull && _ultQCooldownRemaining <= 0f;

        public float CharacterMotionTimeScale => _isPerfectDodging && perfectDodgeDuration > 0.01f
            ? dashDuration / perfectDodgeDuration
            : 1f;

        // Normal attack telemetry
        public bool IsNormalAttacking => _isNormalAttacking;
        public int CurrentComboStage => _comboStage;
        public bool IsComboWindowOpen => !_isNormalAttacking && _comboStage > 0 && _comboStage < maxComboStages && _comboWindowTimer <= comboLinkWindow;
        public float ComboWindowRemaining => IsComboWindowOpen ? Mathf.Max(0f, comboLinkWindow - _comboWindowTimer) : 0f;
        public NormalAttackSubPhase AttackSubPhase { get; private set; } = NormalAttackSubPhase.None;
        public float AttackSubPhaseProgress { get; private set; }

        public float CurrentTargetRunSpeed
        {
            get
            {
                if (IsInDragonForm) return jogSpeed * dragonFormSpeedMultiplier;
                if (_isEnhanced1) return jogSpeed * enhanced1SpeedMultiplier;
                if (_isFastRunning) return jogSpeed * fastRunMultiplier;
                return jogSpeed;
            }
        }

        public float CurrentJumpHeight => (IsInDragonForm || _isEnhanced1)
            ? baseJumpHeight * (IsInDragonForm ? dragonFormJumpMultiplier : enhanced1JumpMultiplier)
            : baseJumpHeight;

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            _currentStamina = maxStamina;
            _currentUltEnergy = 0f;
        }

        private void Start()
        {
            if (cameraController == null && Camera.main != null)
            {
                cameraController = Camera.main.GetComponent<ThirdPersonCamera>();
            }

            if (_attackGroundProjector == null)
            {
                _attackGroundProjector = GroundHitboxProjector.Create("PlayerAttackGroundBox");
            }
            if (_skillGroundProjector == null)
            {
                _skillGroundProjector = GroundHitboxProjector.Create("PlayerSkillGroundBox");
            }

            if (targetEnemy == null)
            {
                targetEnemy = EnemyDummyController.EnsureExistsInScene(this);
            }

            Vector3 flatDiff = transform.position - (targetEnemy != null ? targetEnemy.transform.position : Vector3.zero);
            flatDiff.y = 0f;
            if (flatDiff.sqrMagnitude < 1.0f)
            {
                TeleportCharacter(new Vector3(0f, 0f, -4.2f));
                transform.rotation = Quaternion.identity;
            }

            if (transform.Find("VisualRoot") == null)
            {
                CharacterVisualBuilder.BuildVisualHierarchy(this, null, null, null, null, null, null);
            }
            else
            {
                CharacterVisualBuilder.EnsureCapeBadgeExists(this, null);
            }

            CharacterVisualBuilder.EnsureRuntimeArenaFloorStyle(120f);

            StaminaWheelUI staminaUi = StaminaWheelUI.EnsureExistsForPlayer(this);
            OverheadComboUI.EnsureExistsOnCanvas(staminaUi.transform, this);
            SkillIconsHudUI.EnsureExistsOnCanvas(staminaUi.transform, this);
            DragonFormTimerUI.EnsureExistsOnCanvas(staminaUi.transform, this);
            if (targetEnemy != null)
            {
                EnemyStatusTopBarUI.EnsureExistsOnCanvas(staminaUi.transform, targetEnemy);
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            UpdateCooldownsAndSkillTimers(dt);
            UpdateGroundedStatus();
            _heightAboveGround = MeasureDistanceToGroundBelow();

            // Q1 3.00s Ultimate Animation Simulation: player immovable & invincible, enemy paused, 3 burst hits!
            if (IsInDragonIntro3s)
            {
                UpdateDragonIntroCutscene(dt);
                UpdateStateEnum(false);
                return;
            }

            // Q2.2 Aerial Downward Dragon Breath Cutscene: player invincible, enemy paused!
            if (IsInQ22BreathCutscene)
            {
                UpdateQ22DragonBreathCutscene(dt);
                UpdateStateEnum(false);
                return;
            }

            // Active 13.00s Full Dragon Form countdown (auto-triggers Q2.2 when timer hits 0.00s)
            if (IsInDragonForm)
            {
                _dragonFormRemaining = Mathf.Max(0f, _dragonFormRemaining - dt);
                if (_dragonFormRemaining <= 0f && !_isExecutingQ21)
                {
                    StartQ22DragonBreathCutscene();
                    UpdateStateEnum(false);
                    return;
                }
            }

            Vector2 rawMoveInput = ReadWasdInput();
            Vector3 desiredMoveDir = ComputeCameraRelativeDirection(rawMoveInput);
            bool hasMoveInput = desiredMoveDir.sqrMagnitude > 0.001f;

            // Ultimate Q can be triggered anytime energy is full & off 10s CD (except during hitstun)
            if (!IsInHitstun && Input.GetKeyDown(KeyCode.Q))
            {
                TryActivateUltimateQ();
            }

            // Hitstun recovery (0.5s after getting hit by enemy) overrides player inputs
            if (IsInQ22BreathCutscene)
            {
                CurrentState = CharacterActionState.Q22DragonBreath;
            }
            else if (IsInDragonIntro3s)
            {
                CurrentState = CharacterActionState.DragonFormIntro3s;
            }
            else if (_isExecutingQ21)
            {
                CurrentState = CharacterActionState.Q21ExecutionDash;
            }
            else if (IsInHitstun)
            {
                UpdateHitstun(dt);
                UpdateStamina(dt, false);
                UpdateStateEnum(false);
                return;
            }

            // Perfect Counter / Charge Strike Launch execution (invincible rush + strike)
            if (IsExecutingAnyCounter)
            {
                UpdatePerfectCounter(dt);
                UpdateStamina(dt, hasMoveInput);
                UpdateStateEnum(hasMoveInput);
                return;
            }

            // Q2.1 ("赤红的处决") high-speed pierce execution
            if (_isExecutingQ21)
            {
                UpdateQ21ExecutionDash(dt);
                UpdateStateEnum(false);
                return;
            }

            // Skill E2 ("天降赤锋") 2-stage launch + air-slam execution
            if (IsExecutingSkillE2)
            {
                UpdateSkillE2Combo(dt);
                UpdateStamina(dt, false);
                UpdateStateEnum(false);
                return;
            }

            // Skill E1 Leap-Slam execution
            if (IsExecutingSkillE1)
            {
                UpdateSkillE1LeapSlam(dt);
                UpdateStamina(dt, false);
                UpdateStateEnum(false);
                return;
            }

            // Shallow Dragon Sprint Flying Kick execution
            if (IsExecutingFlyingKick)
            {
                UpdateSprintFlyingKick(dt);
                UpdateStamina(dt, false);
                UpdateStateEnum(false);
                return;
            }

            // Plunge attack overrides regular locomotion/jump/dash/combo while active
            if (IsPlunging)
            {
                UpdatePlungeAttack(dt);
                UpdateStamina(dt, hasMoveInput);
                UpdateStateEnum(hasMoveInput);
                return;
            }

            // Skill E: E2 ("天降赤锋", consumes R2, no CD, max 5 casts) during Full Dragon Form; else E1 (5s CD)
            if (Input.GetKeyDown(KeyCode.E))
            {
                if (IsInDragonForm)
                {
                    TryCastSkillE2(desiredMoveDir);
                }
                else
                {
                    TryCastSkillE(desiredMoveDir);
                }
            }

            // Right Mouse Button runs BEFORE Left Mouse Button / Normal Attack update
            HandleRightClickInput(dt, desiredMoveDir, hasMoveInput);

            // Left Mouse Button (when cursor is locked in gameplay):
            // - During Perfect Dodge -> Immediately cancel Perfect Dodge and launch Perfect Counter!
            // - Else airborne > 1.0m -> Plunge Attack
            // - Else grounded -> 5-Stage Normal Attack
            bool cursorReady = cameraController == null || (cameraController.IsCursorLocked && !cameraController.ConsumedLeftClickThisFrame);
            if (cursorReady && Input.GetMouseButtonDown(0))
            {
                HandleLeftClick(desiredMoveDir);
            }

            if (IsExecutingAnyCounter)
            {
                UpdatePerfectCounter(dt);
                UpdateStamina(dt, hasMoveInput);
                UpdateStateEnum(hasMoveInput);
                return;
            }

            if (IsExecutingSkillE1)
            {
                UpdateSkillE1LeapSlam(dt);
                UpdateStamina(dt, false);
                UpdateStateEnum(false);
                return;
            }

            if (IsExecutingFlyingKick)
            {
                UpdateSprintFlyingKick(dt);
                UpdateStamina(dt, false);
                UpdateStateEnum(false);
                return;
            }

            if (IsPlunging)
            {
                UpdatePlungeAttack(dt);
                UpdateStamina(dt, hasMoveInput);
                UpdateStateEnum(hasMoveInput);
                return;
            }

            if (!_isPerfectDodging && Input.GetKeyDown(KeyCode.Space))
            {
                HandleSpacePressed();
            }

            Vector3 attackStepDelta = UpdateNormalAttack(dt);

            float frameDeltaY;
            Vector3 horizontalDelta;

            if (_isDashing)
            {
                UpdateDash(dt, desiredMoveDir, hasMoveInput);
                frameDeltaY = ComputeVerticalDisplacement(dt);
                horizontalDelta = _planarVelocity * dt;
            }
            else if (_isNormalAttacking)
            {
                _planarVelocity = Vector3.zero;
                frameDeltaY = ComputeVerticalDisplacement(dt);
                horizontalDelta = attackStepDelta;
            }
            else
            {
                UpdateNormalMovement(dt, desiredMoveDir, hasMoveInput);
                frameDeltaY = ComputeVerticalDisplacement(dt);
                horizontalDelta = _planarVelocity * dt;
            }

            horizontalDelta = ConstrainHorizontalDeltaAgainstEnemy(transform.position, horizontalDelta, _isNormalAttacking, _isDashing);

            _cc.Move(horizontalDelta + Vector3.up * frameDeltaY);

            if (_cc.isGrounded && _verticalVelocity <= 0f)
            {
                OnLandedOnGround();
            }

            _heightAboveGround = MeasureDistanceToGroundBelow();
            UpdateStamina(dt, hasMoveInput);
            UpdateStateEnum(hasMoveInput);
        }

        private void UpdateCooldownsAndSkillTimers(float dt)
        {
            if (_skillECooldownRemaining > 0f)
            {
                _skillECooldownRemaining = Mathf.Max(0f, _skillECooldownRemaining - dt);
            }
            if (_ultQCooldownRemaining > 0f)
            {
                _ultQCooldownRemaining = Mathf.Max(0f, _ultQCooldownRemaining - dt);
            }
            if (_skillEPoseTimer > 0f)
            {
                _skillEPoseTimer = Mathf.Max(0f, _skillEPoseTimer - dt);
            }
            if (_chargeStrikeWindowTimer > 0f && !_isSecondDodging)
            {
                _chargeStrikeWindowTimer = Mathf.Max(0f, _chargeStrikeWindowTimer - dt);
            }
            if (_skillBoxDisplayTimer > 0f)
            {
                _skillBoxDisplayTimer = Mathf.Max(0f, _skillBoxDisplayTimer - dt);
                if (_skillBoxDisplayTimer <= 0f && _skillGroundProjector != null)
                {
                    _skillGroundProjector.Hide();
                }
            }
        }

        public void AddUltimateEnergy(float amount)
        {
            if (amount <= 0f || IsInDragonForm || IsInDragonIntro3s) return;
            _currentUltEnergy = Mathf.Clamp(_currentUltEnergy + amount, 0f, maxUltEnergy);
        }

        public bool TryActivateUltimateQ()
        {
            if (IsInDragonIntro3s || IsInQ22BreathCutscene) return false;

            // During Full Dragon Form final 2.00s window: Q triggers Q2.1 (1..3 dashes), then Q2.2!
            if (IsInDragonForm)
            {
                if (!IsQ21WindowOpen || _isExecutingQ21) return false;
                if (Q21ChargesRemaining > 0)
                {
                    StartQ21ExecutionDash();
                    return true;
                }
                else
                {
                    StartQ22DragonBreathCutscene();
                    return true;
                }
            }

            if (!IsUltQReadyToCast) return false;

            // Consume all R1 energy and start 3.00s Q1 cutscene simulation before entering 13.00s Full Dragon Form
            _currentUltEnergy = 0f;
            ExitEnhanced1();
            CancelNormalAttackAndResetCombo();
            _flyingKickPhase = FlyingKickPhase.None;
            _skillE1Phase = SkillE1Phase.None;
            if (_isDashing) EndDashState();
            _planarVelocity = Vector3.zero;

            _dragonFormPhase = DragonFormPhase.IntroCutscene3s;
            _dragonIntroRemaining = q1IntroDuration;
            _dragonIntroBurstsFired = 0;

            FaceEnemyImmediately();
            if (targetEnemy != null)
            {
                targetEnemy.SetCutscenePaused(true);
            }

            OnUltimateQActivated?.Invoke();
            return true;
        }

        private void UpdateDragonIntroCutscene(float dt)
        {
            _dragonIntroRemaining = Mathf.Max(0f, _dragonIntroRemaining - dt);
            float elapsed = q1IntroDuration - _dragonIntroRemaining;

            // Fire 3 staggered high-damage bursts during the 3.00s ultimate animation (at 0.6s, 1.5s, 2.4s)
            int targetBursts = elapsed >= 2.4f ? 3 : elapsed >= 1.5f ? 2 : elapsed >= 0.6f ? 1 : 0;
            while (_dragonIntroBurstsFired < targetBursts)
            {
                _dragonIntroBurstsFired++;
                OnDragonIntroBurst?.Invoke();
                if (targetEnemy != null && GetSurfaceGapToEnemy() <= 12.0f)
                {
                    targetEnemy.ReceivePlayerAttack(transform.position, q1IntroBurstDamage, q1IntroBurstToughness, true);
                }
            }

            if (_dragonIntroRemaining <= 0f)
            {
                if (targetEnemy != null)
                {
                    targetEnemy.SetCutscenePaused(false);
                }
                _dragonFormPhase = DragonFormPhase.ActiveDragonForm;
                _dragonFormRemaining = dragonFormBaseDuration;
                _currentR2Energy = 0f;
                _e2CastsUsed = 0;
                _q21CastsUsed = 0;
                _isExecutingQ21 = false;
                OnDragonFormChanged?.Invoke(true);
            }
        }

        private void StartQ21ExecutionDash()
        {
            CancelNormalAttackAndResetCombo();
            _skillE2Phase = SkillE2Phase.None;
            if (_isDashing) EndDashState();

            _q21CastsUsed++;
            _isExecutingQ21 = true;
            _q21Timer = 0f;

            // 5.0m auto-target range: face enemy if <= 5.0m, else pierce along current forward direction
            if (targetEnemy != null && GetSurfaceGapToEnemy() <= q21AutoTargetRange)
            {
                FaceEnemyImmediately();
            }
            _q21DashDir = transform.forward;
            _q21DashDir.y = 0f;
            if (_q21DashDir.sqrMagnitude < 0.0001f) _q21DashDir = Vector3.forward;
            _q21DashDir.Normalize();

            Vector3 startPos = transform.position;

            if (_attackGroundProjector != null)
            {
                _attackGroundProjector.Show(
                    startPos,
                    _q21DashDir,
                    0f,
                    q21BoxWidth,
                    q21BoxLength,
                    BlueHitboxGroundColor,
                    0.018f);
            }

            // Single wide pierce hit check along the dash path
            if (targetEnemy != null)
            {
                bool hit = GroundHitboxProjector.CuboidOverlapsVerticalCylinder(
                    startPos,
                    _q21DashDir,
                    0f,
                    q21BoxWidth,
                    q21BoxLength,
                    0f,
                    attackHandHeight + 0.6f,
                    targetEnemy.transform.position,
                    targetEnemy.bodyRadius,
                    targetEnemy.bodyHeight);

                if (hit)
                {
                    targetEnemy.ReceivePlayerAttack(startPos, q21Damage, q21Toughness, true);
                }
            }

            OnQ21ExecutionSlash?.Invoke(startPos, _q21DashDir);
            OnUltimateQActivated?.Invoke();
        }

        private void UpdateQ21ExecutionDash(float dt)
        {
            _q21Timer += dt;
            float speed = q21DashDistance / Mathf.Max(0.05f, q21DashDuration);
            Vector3 moveDelta = _q21DashDir * (speed * dt);
            // Allow sliding smoothly past enemy's flank during piercing execution dash
            moveDelta = ConstrainHorizontalDeltaAgainstEnemy(transform.position, moveDelta, false, true);
            _cc.Move(moveDelta + Vector3.up * (groundedStickVelocity * dt));

            if (_q21Timer >= q21DashDuration)
            {
                _isExecutingQ21 = false;
                if (_attackGroundProjector != null) _attackGroundProjector.Hide();
                if (_dragonFormRemaining <= 0f)
                {
                    StartQ22DragonBreathCutscene();
                }
            }
        }

        private void StartQ22DragonBreathCutscene()
        {
            CancelNormalAttackAndResetCombo();
            _isExecutingQ21 = false;
            _skillE2Phase = SkillE2Phase.None;
            if (_isDashing) EndDashState();
            if (_attackGroundProjector != null) _attackGroundProjector.Hide();

            _dragonFormPhase = DragonFormPhase.Q22DragonBreathCutscene;
            _q22Elapsed = 0f;
            _q22HitsFired = 0;
            _q22StartPos = new Vector3(transform.position.x, 0f, transform.position.z);
            _planarVelocity = Vector3.zero;
            _verticalVelocity = 0f;

            // Face enemy if within 14m before leaping up to breathe dragon flame downward
            if (targetEnemy != null && GetSurfaceGapToEnemy() <= 14.0f)
            {
                FaceEnemyImmediately();
            }

            // Pause enemy attack cycle during Q2.2 ultimate animation
            if (targetEnemy != null)
            {
                targetEnemy.SetCutscenePaused(true);
            }

            OnUltimateQActivated?.Invoke();
        }

        private void UpdateQ22DragonBreathCutscene(float dt)
        {
            _q22Elapsed += dt;

            // Phase A (0.00~0.28s): Leap up to 3.2m hover height
            // Phase B (0.28~1.05s): Hover & breathe giant crimson-pink dragon beam downward onto ground
            // Phase C (1.05~1.35s): Descend smoothly back to ground and exit Full Dragon Form
            float targetY;
            if (_q22Elapsed < 0.28f)
            {
                float t = _q22Elapsed / 0.28f;
                targetY = Mathf.Lerp(0f, q22HoverHeight, 1f - (1f - t) * (1f - t));
            }
            else if (_q22Elapsed < 1.05f)
            {
                targetY = q22HoverHeight + Mathf.Sin((_q22Elapsed - 0.28f) * 8f) * 0.08f;
            }
            else
            {
                float t = Mathf.Clamp01((_q22Elapsed - 1.05f) / Mathf.Max(0.05f, q22CutsceneDuration - 1.05f));
                targetY = Mathf.Lerp(q22HoverHeight, 0f, t * t);
            }

            float deltaY = targetY - transform.position.y;
            _cc.Move(Vector3.up * deltaY);

            // Fire downward dragon breath beam & ground hitbox at 0.30s, plus second impact pulse at 0.72s
            if (_q22HitsFired == 0 && _q22Elapsed >= 0.30f)
            {
                _q22HitsFired = 1;
                if (_skillGroundProjector != null)
                {
                    _skillGroundProjector.Show(
                        _q22StartPos,
                        transform.forward,
                        0.4f,
                        q22BoxWidth,
                        q22BoxLength,
                        BlueHitboxGroundColor,
                        0.018f);
                    _skillBoxDisplayTimer = 0.78f;
                }

                OnQ22DragonBreathFire?.Invoke(transform.position + Vector3.up * 1.45f, transform.forward);
                DealQ22BreathHitSlice(0.5f);
            }
            else if (_q22HitsFired == 1 && _q22Elapsed >= 0.72f)
            {
                _q22HitsFired = 2;
                DealQ22BreathHitSlice(0.5f);
            }

            if (_q22Elapsed >= q22CutsceneDuration)
            {
                if (_skillGroundProjector != null) _skillGroundProjector.Hide();
                ExitDragonForm();
            }
        }

        private void DealQ22BreathHitSlice(float fraction)
        {
            if (targetEnemy == null) return;

            bool hit = GroundHitboxProjector.CuboidOverlapsVerticalCylinder(
                _q22StartPos,
                transform.forward,
                0.4f,
                q22BoxWidth,
                q22BoxLength,
                0f,
                q22HoverHeight + 1.0f,
                targetEnemy.transform.position,
                targetEnemy.bodyRadius,
                targetEnemy.bodyHeight);

            if (hit)
            {
                targetEnemy.ReceivePlayerAttack(_q22StartPos, q22TotalDamage * fraction, q22TotalToughness * fraction, true);
            }
        }

        public void AddR2Energy(float amount)
        {
            if (!IsInDragonForm || amount <= 0f) return;
            _currentR2Energy = Mathf.Clamp(_currentR2Energy + amount, 0f, maxR2Energy);
        }

        public void ExtendDragonFormDuration(float extraSeconds)
        {
            if (!IsInDragonForm || extraSeconds <= 0f) return;
            _dragonFormRemaining += extraSeconds;
            OnDragonFormExtended?.Invoke(extraSeconds);
        }

        private void ExitDragonForm()
        {
            if (_dragonFormPhase == DragonFormPhase.None) return;
            _dragonFormPhase = DragonFormPhase.None;
            _dragonFormRemaining = 0f;
            _currentUltEnergy = 0f;
            _currentR2Energy = 0f;
            _e2CastsUsed = 0;
            _q21CastsUsed = 0;
            _isExecutingQ21 = false;
            _skillE2Phase = SkillE2Phase.None;
            _ultQCooldownRemaining = ultQCooldown;
            if (targetEnemy != null)
            {
                targetEnemy.SetCutscenePaused(false);
            }
            OnDragonFormChanged?.Invoke(false);
        }

        public bool TryCastSkillE2(Vector3 desiredMoveDir)
        {
            if (!IsSkillE2Ready || IsInHitstun || IsPlunging)
            {
                return false;
            }

            CancelNormalAttackAndResetCombo();
            if (_isDashing && !_isPerfectDodging && !_isSecondDodging)
            {
                EndDashState();
            }

            if (targetEnemy != null && GetSurfaceGapToEnemy() <= 8.0f)
            {
                FaceEnemyImmediately();
            }
            else if (desiredMoveDir.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.LookRotation(desiredMoveDir, Vector3.up);
            }

            // Consume all R2, increment E2 count, and extend Dragon Form timer by +0.50s!
            _currentR2Energy = 0f;
            _e2CastsUsed++;
            ExtendDragonFormDuration(e2DragonTimeExtension);

            _skillE2Phase = SkillE2Phase.LaunchUppercut;
            _skillE2Timer = 0f;
            _skillE2StartPos = transform.position;
            _planarVelocity = Vector3.zero;

            // Stage 1 immediately fires wide uppercut launch
            ExecuteSkillE2Stage1Launch();
            return true;
        }

        private void ExecuteSkillE2Stage1Launch()
        {
            if (_skillGroundProjector != null)
            {
                _skillGroundProjector.Show(
                    transform.position,
                    transform.forward,
                    attackBoxForwardOffset,
                    e2Stage1BoxWidth,
                    e2Stage1BoxLength,
                    BlueHitboxGroundColor,
                    0.017f);
                _skillBoxDisplayTimer = e2Stage1Duration;
            }

            if (targetEnemy != null)
            {
                bool hit = GroundHitboxProjector.CuboidOverlapsVerticalCylinder(
                    transform.position,
                    transform.forward,
                    attackBoxForwardOffset,
                    e2Stage1BoxWidth,
                    e2Stage1BoxLength,
                    0f,
                    skillEBoxHeight + 1.2f,
                    targetEnemy.transform.position,
                    targetEnemy.bodyRadius,
                    targetEnemy.bodyHeight + 1.2f);

                if (hit)
                {
                    targetEnemy.ReceivePlayerAttack(transform.position, e2Stage1Damage, e2Stage1Toughness, true);
                    targetEnemy.LaunchAirborne(1.25f);
                }
            }

            OnSkillE2PhaseTriggered?.Invoke(1);
        }

        private void UpdateSkillE2Combo(float dt)
        {
            _skillE2Timer += dt;

            if (_skillE2Phase == SkillE2Phase.LaunchUppercut)
            {
                // Leap up smoothly toward peak height to prepare the aerial smash
                float t = e2Stage1Duration > 0.001f ? Mathf.Clamp01(_skillE2Timer / e2Stage1Duration) : 1f;
                float desiredY = _skillE2StartPos.y + Mathf.Sin(t * Mathf.PI * 0.5f) * e2LeapHeight;
                float deltaY = desiredY - transform.position.y;
                Vector3 fwd = ConstrainHorizontalDeltaAgainstEnemy(transform.position, transform.forward * (4.0f * dt), true, false);
                _cc.Move(fwd + Vector3.up * deltaY);

                if (_skillE2Timer >= e2Stage1Duration)
                {
                    ExecuteSkillE2Stage2Slam();
                }
            }
            else if (_skillE2Phase == SkillE2Phase.AirSlam)
            {
                float t = e2Stage2Duration > 0.001f ? Mathf.Clamp01(_skillE2Timer / e2Stage2Duration) : 1f;
                float targetY = Mathf.Lerp(_skillE2StartPos.y + e2LeapHeight, 0f, Mathf.Clamp01(t * 2.2f));
                float deltaY = targetY - transform.position.y;
                _cc.Move(Vector3.up * deltaY);

                if (_skillE2Timer >= e2Stage2Duration)
                {
                    _skillE2Phase = SkillE2Phase.None;
                    _skillE2Timer = 0f;
                }
            }
        }

        private void ExecuteSkillE2Stage2Slam()
        {
            _skillE2Phase = SkillE2Phase.AirSlam;
            _skillE2Timer = 0f;

            if (_skillGroundProjector != null)
            {
                _skillGroundProjector.Show(
                    transform.position,
                    transform.forward,
                    attackBoxForwardOffset,
                    e2Stage2BoxWidth,
                    e2Stage2BoxLength,
                    BlueHitboxGroundColor,
                    0.017f);
                _skillBoxDisplayTimer = 0.28f;
            }

            if (targetEnemy != null)
            {
                bool hit = GroundHitboxProjector.CuboidOverlapsVerticalCylinder(
                    transform.position,
                    transform.forward,
                    attackBoxForwardOffset,
                    e2Stage2BoxWidth,
                    e2Stage2BoxLength,
                    0f,
                    skillEBoxHeight + 2.2f,
                    targetEnemy.transform.position,
                    targetEnemy.bodyRadius,
                    targetEnemy.bodyHeight + 2.2f);

                if (hit)
                {
                    if (targetEnemy.IsAirborne)
                    {
                        targetEnemy.SlamToGroundFromAirborne(transform.position, e2Stage2Damage, e2Stage2Toughness);
                    }
                    else
                    {
                        targetEnemy.ReceivePlayerAttack(transform.position, e2Stage2Damage, e2Stage2Toughness, true);
                    }
                }
            }

            OnSkillE2PhaseTriggered?.Invoke(2);
        }

        public bool TryCastSkillE(Vector3 desiredMoveDir)
        {
            if (_skillECooldownRemaining > 0f || IsInHitstun || IsPlunging || IsExecutingSkillE1)
            {
                return false;
            }

            CancelNormalAttackAndResetCombo();
            _flyingKickPhase = FlyingKickPhase.None;
            if (_isDashing && !_isPerfectDodging && !_isSecondDodging)
            {
                EndDashState();
            }

            if (targetEnemy != null && GetSurfaceGapToEnemy() <= forceFaceMaxRange)
            {
                FaceEnemyImmediately();
            }
            else if (desiredMoveDir.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.LookRotation(desiredMoveDir, Vector3.up);
            }

            _skillECooldownRemaining = skillECooldown;
            _skillEPoseTimer = skillELeapDuration + skillEPoseDuration;
            AddUltimateEnergy(skillECastEnergyGain);

            _skillE1Phase = SkillE1Phase.Leaping;
            _skillE1Timer = 0f;
            _skillE1StartPos = transform.position;
            _planarVelocity = Vector3.zero;
            return true;
        }

        private void UpdateSkillE1LeapSlam(float dt)
        {
            _skillE1Timer += dt;

            if (_skillE1Phase == SkillE1Phase.Leaping)
            {
                float t = skillELeapDuration > 0.001f ? Mathf.Clamp01(_skillE1Timer / skillELeapDuration) : 1f;
                float desiredY = _skillE1StartPos.y + Mathf.Sin(t * Mathf.PI) * skillELeapHeight;
                float deltaY = desiredY - transform.position.y;
                Vector3 fwdStep = ConstrainHorizontalDeltaAgainstEnemy(transform.position, transform.forward * (3.5f * dt), true, false);
                _cc.Move(fwdStep + Vector3.up * deltaY);

                if (_skillE1Timer >= skillELeapDuration)
                {
                    ExecuteSkillE1SlamImpact();
                }
            }
            else if (_skillE1Phase == SkillE1Phase.Slamming)
            {
                float dropY = transform.position.y > 0.02f ? -transform.position.y : groundedStickVelocity * dt;
                _cc.Move(Vector3.up * dropY);

                if (_skillE1Timer >= 0.14f)
                {
                    _skillE1Phase = SkillE1Phase.None;
                    _skillE1Timer = 0f;
                }
            }
        }

        private void ExecuteSkillE1SlamImpact()
        {
            _skillE1Phase = SkillE1Phase.Slamming;
            _skillE1Timer = 0f;

            if (_skillGroundProjector != null)
            {
                _skillGroundProjector.Show(
                    transform.position,
                    transform.forward,
                    attackBoxForwardOffset,
                    skillEBoxWidth,
                    skillEBoxLength,
                    BlueHitboxGroundColor,
                    0.017f);
                _skillBoxDisplayTimer = 0.24f;
            }

            bool triggeredAirSlam = false;
            if (targetEnemy != null)
            {
                bool hit = GroundHitboxProjector.CuboidOverlapsVerticalCylinder(
                    transform.position,
                    transform.forward,
                    attackBoxForwardOffset,
                    skillEBoxWidth,
                    skillEBoxLength,
                    0f,
                    skillEBoxHeight + (targetEnemy.IsAirborne ? 1.8f : 0f),
                    targetEnemy.transform.position,
                    targetEnemy.bodyRadius,
                    targetEnemy.bodyHeight + (targetEnemy.IsAirborne ? 1.8f : 0f));

                if (hit)
                {
                    if (targetEnemy.IsAirborne)
                    {
                        triggeredAirSlam = true;
                        targetEnemy.SlamToGroundFromAirborne(
                            transform.position,
                            skillEDamage + skillEAirSlamBonusDamage,
                            skillEToughnessBreak + skillEAirSlamBonusToughness);
                    }
                    else
                    {
                        targetEnemy.ReceivePlayerAttack(transform.position, skillEDamage, skillEToughnessBreak, true);
                    }
                    AddUltimateEnergy(skillEHitEnergyGain);
                }
            }

            OnSkillECast?.Invoke(triggeredAirSlam);
        }

        private void StartSecondStageDodge(Vector3 desiredMoveDir)
        {
            _isPerfectDodging = false;
            _isSecondDodging = true;
            _isDashing = true;
            _dashTimer = 0f;
            _activeDashDuration = secondDodgeDuration;
            _currentDashDistance = secondDodgeDistance;
            _chargeStrikeWindowTimer = chargeStrikeWindowDuration;
            _trackingEnhanced1Hold = false;
            _earnedEnhanced1FromHold = false;

            if (desiredMoveDir.sqrMagnitude > 0.001f)
            {
                _isBackwardDash = false;
                _dashDirection = desiredMoveDir.normalized;
                transform.rotation = Quaternion.LookRotation(_dashDirection, Vector3.up);
            }
            else if (targetEnemy != null)
            {
                _isBackwardDash = true;
                Vector3 away = transform.position - targetEnemy.transform.position;
                away.y = 0f;
                _dashDirection = away.sqrMagnitude > 0.001f ? away.normalized : -transform.forward;
                transform.rotation = Quaternion.LookRotation(-_dashDirection, Vector3.up);
            }
            else
            {
                _isBackwardDash = true;
                _dashDirection = -transform.forward;
            }

            OnSecondDodgeTriggered?.Invoke();
        }

        private void StartPerfectCounter(bool isChargeStrikeLaunch = false)
        {
            _counterPhase = CounterPhase.Rushing;
            _counterPhaseTimer = 0f;
            _isCurrentCounterChargeStrike = isChargeStrikeLaunch;

            _isDashing = false;
            _isPerfectDodging = false;
            _isSecondDodging = false;
            _chargeStrikeWindowTimer = 0f;
            _lastDashEndTime = Time.time;
            _trackingEnhanced1Hold = false;
            _earnedEnhanced1FromHold = false;
            CancelNormalAttackAndResetCombo();

            FaceEnemyImmediately();

            if (GetSurfaceGapToEnemy() <= snapLockedGap + 0.06f)
            {
                BeginPerfectCounterStrike();
            }
        }

        private void UpdatePerfectCounter(float dt)
        {
            _counterPhaseTimer += dt;

            if (_counterPhase == CounterPhase.Rushing)
            {
                FaceEnemyImmediately();

                Vector3 rushDir = transform.forward;
                if (targetEnemy != null)
                {
                    Vector3 toEnemy = targetEnemy.transform.position - transform.position;
                    toEnemy.y = 0f;
                    if (toEnemy.sqrMagnitude > 0.0001f)
                    {
                        rushDir = toEnemy.normalized;
                    }
                }

                float rushSpeed = _isCurrentCounterChargeStrike ? chargeStrikeRushSpeed : perfectCounterRushSpeed;
                float maxRush = _isCurrentCounterChargeStrike ? chargeStrikeMaxRushTime : perfectCounterMaxRushTime;

                Vector3 moveDelta = rushDir * (rushSpeed * dt);
                moveDelta = ConstrainHorizontalDeltaAgainstEnemy(transform.position, moveDelta, true, false);
                _cc.Move(moveDelta + Vector3.up * (groundedStickVelocity * dt));

                if (GetSurfaceGapToEnemy() <= snapLockedGap + 0.05f || _counterPhaseTimer >= maxRush)
                {
                    BeginPerfectCounterStrike();
                }
            }
            else if (_counterPhase == CounterPhase.Striking)
            {
                _planarVelocity = Vector3.zero;
                _cc.Move(Vector3.up * (groundedStickVelocity * dt));

                float strikeDur = _isCurrentCounterChargeStrike ? chargeStrikeAttackDuration : perfectCounterStrikeDuration;
                if (_counterPhaseTimer >= strikeDur)
                {
                    if (_attackGroundProjector != null)
                    {
                        _attackGroundProjector.Hide();
                    }
                    _counterPhase = CounterPhase.None;
                    _counterPhaseTimer = 0f;
                    _isCurrentCounterChargeStrike = false;
                }
            }
        }

        private void BeginPerfectCounterStrike()
        {
            _counterPhase = CounterPhase.Striking;
            _counterPhaseTimer = 0f;
            _planarVelocity = Vector3.zero;

            FaceEnemyImmediately();

            float boxW = _isCurrentCounterChargeStrike ? chargeStrikeBoxWidth : perfectCounterBoxWidth;
            float boxL = _isCurrentCounterChargeStrike ? chargeStrikeBoxLength : perfectCounterBoxLength;

            if (_attackGroundProjector != null)
            {
                _attackGroundProjector.Show(
                    transform.position,
                    transform.forward,
                    attackBoxForwardOffset,
                    boxW,
                    boxL,
                    BlueHitboxGroundColor,
                    0.017f);
            }

            if (targetEnemy != null)
            {
                bool hit = GroundHitboxProjector.CuboidOverlapsVerticalCylinder(
                    transform.position,
                    transform.forward,
                    attackBoxForwardOffset,
                    boxW,
                    boxL,
                    transform.position.y,
                    attackHandHeight + 0.25f,
                    targetEnemy.transform.position,
                    targetEnemy.bodyRadius,
                    targetEnemy.bodyHeight);

                if (hit)
                {
                    if (_isCurrentCounterChargeStrike)
                    {
                        targetEnemy.ReceivePlayerAttack(transform.position, chargeStrikeDamage, chargeStrikeToughnessBreak, true);
                        targetEnemy.LaunchAirborne(chargeStrikeLaunchAirborneDuration);
                        AddUltimateEnergy(chargeStrikeEnergyGain);
                        AddR2Energy(r2GainCounter);
                    }
                    else
                    {
                        targetEnemy.ReceivePlayerAttack(transform.position, perfectCounterDamage, perfectCounterToughnessBreak, true);
                        AddUltimateEnergy(perfectCounterEnergyGain);
                        AddR2Energy(r2GainCounter);
                    }
                }
            }

            if (_isCurrentCounterChargeStrike)
            {
                OnChargeStrikeUppercut?.Invoke();
            }
            else
            {
                OnPerfectCounterStrike?.Invoke();
            }
        }

        private void StartSprintFlyingKick(Vector3 desiredMoveDir)
        {
            CancelNormalAttackAndResetCombo();
            if (_isDashing)
            {
                EndDashState();
            }
            _trackingEnhanced1Hold = false;
            _earnedEnhanced1FromHold = false;

            _flyingKickPhase = FlyingKickPhase.Rushing;
            _flyingKickTimer = 0f;

            // 10m auto-target range: lock onto enemy if within 10m, else kick along current move direction
            if (targetEnemy != null && GetSurfaceGapToEnemy() <= flyingKickAutoTargetRange)
            {
                _flyingKickTrackingEnemy = true;
                FaceEnemyImmediately();
                _flyingKickDir = transform.forward;
            }
            else
            {
                _flyingKickTrackingEnemy = false;
                Vector3 dir = desiredMoveDir.sqrMagnitude > 0.001f ? desiredMoveDir.normalized : transform.forward;
                dir.y = 0f;
                _flyingKickDir = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector3.forward;
                transform.rotation = Quaternion.LookRotation(_flyingKickDir, Vector3.up);
            }

            if (_flyingKickTrackingEnemy && GetSurfaceGapToEnemy() <= snapLockedGap + 0.08f)
            {
                BeginFlyingKickStrike();
            }
        }

        private void UpdateSprintFlyingKick(float dt)
        {
            _flyingKickTimer += dt;

            if (_flyingKickPhase == FlyingKickPhase.Rushing)
            {
                if (_flyingKickTrackingEnemy && targetEnemy != null)
                {
                    FaceEnemyImmediately();
                    Vector3 toEnemy = targetEnemy.transform.position - transform.position;
                    toEnemy.y = 0f;
                    if (toEnemy.sqrMagnitude > 0.0001f)
                    {
                        _flyingKickDir = toEnemy.normalized;
                    }
                }

                float rushSpeed = _flyingKickTrackingEnemy ? flyingKickRushSpeed : flyingKickRushSpeed * 0.65f;
                Vector3 moveDelta = _flyingKickDir * (rushSpeed * dt);
                moveDelta = ConstrainHorizontalDeltaAgainstEnemy(transform.position, moveDelta, true, false);
                _cc.Move(moveDelta + Vector3.up * (groundedStickVelocity * dt));

                float maxRush = _flyingKickTrackingEnemy ? flyingKickEnemyMaxRushTime : flyingKickFreeRushTime;
                bool reachedEnemy = _flyingKickTrackingEnemy && GetSurfaceGapToEnemy() <= snapLockedGap + 0.08f;

                if (reachedEnemy || _flyingKickTimer >= maxRush)
                {
                    BeginFlyingKickStrike();
                }
            }
            else if (_flyingKickPhase == FlyingKickPhase.Striking)
            {
                _planarVelocity = Vector3.zero;
                _cc.Move(Vector3.up * (groundedStickVelocity * dt));

                if (_flyingKickTimer >= flyingKickStrikeDuration)
                {
                    if (_attackGroundProjector != null)
                    {
                        _attackGroundProjector.Hide();
                    }
                    _flyingKickPhase = FlyingKickPhase.None;
                    _flyingKickTimer = 0f;
                    _isFastRunning = false;
                    // Naturally exit Shallow Dragon (Enhanced 1) upon finishing the flying kick
                    ExitEnhanced1();
                }
            }
        }

        private void BeginFlyingKickStrike()
        {
            _flyingKickPhase = FlyingKickPhase.Striking;
            _flyingKickTimer = 0f;
            _planarVelocity = Vector3.zero;

            if (_flyingKickTrackingEnemy)
            {
                FaceEnemyImmediately();
            }

            if (_attackGroundProjector != null)
            {
                _attackGroundProjector.Show(
                    transform.position,
                    transform.forward,
                    attackBoxForwardOffset,
                    flyingKickBoxWidth,
                    flyingKickBoxLength,
                    BlueHitboxGroundColor,
                    0.017f);
            }

            if (targetEnemy != null)
            {
                bool hit = GroundHitboxProjector.CuboidOverlapsVerticalCylinder(
                    transform.position,
                    transform.forward,
                    attackBoxForwardOffset,
                    flyingKickBoxWidth,
                    flyingKickBoxLength,
                    transform.position.y,
                    attackHandHeight,
                    targetEnemy.transform.position,
                    targetEnemy.bodyRadius,
                    targetEnemy.bodyHeight);

                if (hit)
                {
                    targetEnemy.ReceivePlayerAttack(transform.position, flyingKickDamage, flyingKickToughnessBreak, true);
                    AddUltimateEnergy(flyingKickEnergyGain);
                }
            }

            OnFlyingKickStrike?.Invoke();
        }

        private void FaceEnemyImmediately()
        {
            if (targetEnemy == null) return;
            Vector3 toEnemy = targetEnemy.transform.position - transform.position;
            toEnemy.y = 0f;
            if (toEnemy.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.LookRotation(toEnemy.normalized, Vector3.up);
            }
        }

        public float GetSurfaceGapToEnemy()
        {
            if (targetEnemy == null) return float.PositiveInfinity;
            Vector3 diff = transform.position - targetEnemy.transform.position;
            diff.y = 0f;
            float sumRadii = BodyRadius + targetEnemy.bodyRadius;
            return diff.magnitude - sumRadii;
        }

        private void TeleportCharacter(Vector3 targetWorldPos)
        {
            bool wasEnabled = _cc != null && _cc.enabled;
            if (wasEnabled) _cc.enabled = false;
            transform.position = targetWorldPos;
            if (wasEnabled) _cc.enabled = true;
        }

        private Vector3 ConstrainHorizontalDeltaAgainstEnemy(Vector3 currentPos, Vector3 deltaXZ, bool isAttackStep, bool allowDashSlide)
        {
            if (targetEnemy == null) return deltaXZ;
            if (currentPos.y >= targetEnemy.bodyHeight) return deltaXZ;

            Vector3 enemyPos = targetEnemy.transform.position;
            float sumRadii = BodyRadius + targetEnemy.bodyRadius;

            Vector3 curOffset = currentPos - enemyPos;
            curOffset.y = 0f;
            float curCenterDist = curOffset.magnitude;
            float curGap = curCenterDist - sumRadii;

            float minGap = isAttackStep
                ? snapLockedGap
                : (curGap < wasdCollisionGap ? Mathf.Max(snapLockedGap, curGap) : wasdCollisionGap);

            float minCenterDist = sumRadii + minGap;

            Vector3 proposedOffset = curOffset + new Vector3(deltaXZ.x, 0f, deltaXZ.z);
            float proposedDist = proposedOffset.magnitude;

            if (proposedDist >= minCenterDist)
            {
                return deltaXZ;
            }

            if (allowDashSlide && deltaXZ.sqrMagnitude > 0.0001f && curOffset.sqrMagnitude > 0.0001f)
            {
                Vector3 radialOut = curOffset.normalized;
                Vector3 moveDir = new Vector3(deltaXZ.x, 0f, deltaXZ.z).normalized;
                if (Vector3.Dot(moveDir, -radialOut) > 0.96f)
                {
                    Vector3 tangent = new Vector3(radialOut.z, 0f, -radialOut.x);
                    proposedOffset += tangent * (deltaXZ.magnitude * 0.45f);
                }
            }

            Vector3 clampedDir;
            if (proposedOffset.sqrMagnitude > 0.0001f)
                clampedDir = proposedOffset.normalized;
            else if (curOffset.sqrMagnitude > 0.0001f)
                clampedDir = curOffset.normalized;
            else
                clampedDir = Vector3.back;

            Vector3 resolvedOffset = clampedDir * minCenterDist;
            Vector3 resolvedDelta = resolvedOffset - curOffset;
            return new Vector3(resolvedDelta.x, 0f, resolvedDelta.z);
        }

        public static Vector2 ReadWasdInput()
        {
            float x = 0f;
            float y = 0f;

            if (Input.GetKey(KeyCode.D)) x += 1f;
            if (Input.GetKey(KeyCode.A)) x -= 1f;
            if (Input.GetKey(KeyCode.W)) y += 1f;
            if (Input.GetKey(KeyCode.S)) y -= 1f;

            Vector2 input = new Vector2(x, y);
            if (input.sqrMagnitude > 1f)
            {
                input.Normalize();
            }
            return input;
        }

        private Vector3 ComputeCameraRelativeDirection(Vector2 moveInput)
        {
            if (moveInput.sqrMagnitude < 0.001f)
            {
                return Vector3.zero;
            }

            Vector3 camForward;
            Vector3 camRight;

            if (cameraController != null)
            {
                camForward = cameraController.GetPlanarForward();
                camRight = cameraController.GetPlanarRight();
            }
            else if (Camera.main != null)
            {
                camForward = Camera.main.transform.forward;
                camForward.y = 0f;
                camForward = camForward.sqrMagnitude > 0.0001f ? camForward.normalized : Vector3.forward;

                camRight = Camera.main.transform.right;
                camRight.y = 0f;
                camRight = camRight.sqrMagnitude > 0.0001f ? camRight.normalized : Vector3.right;
            }
            else
            {
                camForward = Vector3.forward;
                camRight = Vector3.right;
            }

            Vector3 dir = camForward * moveInput.y + camRight * moveInput.x;
            return dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.zero;
        }

        private void UpdateGroundedStatus()
        {
            bool ccGrounded = _cc.isGrounded;
            if (!ccGrounded && _verticalVelocity <= 0.05f)
            {
                Vector3 sphereOrigin = transform.position + Vector3.up * (_cc.radius + 0.1f);
                RaycastHit[] hits = Physics.SphereCastAll(
                    sphereOrigin,
                    _cc.radius * 0.88f,
                    Vector3.down,
                    0.15f,
                    ~0,
                    QueryTriggerInteraction.Ignore);

                for (int i = 0; i < hits.Length; i++)
                {
                    if (hits[i].collider != _cc && !hits[i].transform.IsChildOf(transform))
                    {
                        ccGrounded = true;
                        break;
                    }
                }
            }

            _isGrounded = ccGrounded;
            if (_isGrounded && _verticalVelocity <= 0.05f)
            {
                OnLandedOnGround();
            }
        }

        private void OnLandedOnGround()
        {
            _isGrounded = true;
            _lastGroundedTime = Time.time;
            _jumpedSinceGrounded = false;
            _hasDoubleJumped = false;
            _isInDoubleJumpArc = false;
        }

        public float MeasureDistanceToGroundBelow()
        {
            if (_isGrounded) return 0f;

            const float originLift = 0.15f;
            Vector3 origin = transform.position + Vector3.up * originLift;

            RaycastHit[] hits = Physics.SphereCastAll(
                origin,
                _cc != null ? _cc.radius * 0.6f : 0.2f,
                Vector3.down,
                500f,
                ~0,
                QueryTriggerInteraction.Ignore);

            float closest = float.PositiveInfinity;
            for (int i = 0; i < hits.Length; i++)
            {
                Collider col = hits[i].collider;
                if (col == null || col == _cc || hits[i].transform.IsChildOf(transform))
                    continue;
                if (col.gameObject.name.StartsWith("AirWall"))
                    continue;

                if (hits[i].distance < closest)
                {
                    closest = hits[i].distance;
                }
            }

            if (float.IsPositiveInfinity(closest))
            {
                return Mathf.Max(0f, transform.position.y);
            }

            return Mathf.Max(0f, closest - originLift);
        }

        private void HandleLeftClick(Vector3 desiredMoveDir)
        {
            // Branch 1 (R-L): Clicking LMB during Perfect Dodge -> regular Perfect Counter
            if (_isPerfectDodging)
            {
                StartPerfectCounter(isChargeStrikeLaunch: false);
                return;
            }

            // Branch 2 (R-R-L): Clicking LMB during Second-Stage Dodge or its Charge Strike window -> Uppercut Launch!
            if (_isSecondDodging || _chargeStrikeWindowTimer > 0f)
            {
                StartPerfectCounter(isChargeStrikeLaunch: true);
                return;
            }

            // Airborne Left Click:
            if (!_isGrounded)
            {
                if (!IsPlunging && _heightAboveGround > plungeHeightThreshold)
                {
                    StartPlungeAttack(exitEnhancedOnComplete: _isEnhanced1);
                }
                else if (_isEnhanced1 && !IsPlunging)
                {
                    ExitEnhanced1();
                }
                return;
            }

            // Grounded Left Click:
            // In Shallow Dragon (Enhanced 1): if sprinting/moving with ASDW -> launch Sprint Flying Kick (10m auto-target),
            // which naturally exits Enhanced 1 on finish; if stationary -> exit Enhanced 1 and start normal attack 1.
            if (_isEnhanced1)
            {
                bool isSprintingMoving = desiredMoveDir.sqrMagnitude > 0.001f || _planarVelocity.sqrMagnitude > 1.0f;
                if (isSprintingMoving && !_isDashing)
                {
                    StartSprintFlyingKick(desiredMoveDir);
                    return;
                }
                ExitEnhanced1();
            }

            if (!_isDashing)
            {
                HandleGroundedNormalAttackInput(desiredMoveDir);
            }
        }

        private void HandleGroundedNormalAttackInput(Vector3 desiredMoveDir)
        {
            if (_isNormalAttacking)
            {
                if (_comboStage > 0 && _comboStage < maxComboStages && _attackTimer >= 0.03f)
                {
                    _queuedNextAttack = true;
                }
                return;
            }

            if (_comboStage > 0 && _comboStage < maxComboStages && _comboWindowTimer <= comboLinkWindow)
            {
                StartComboStage(_comboStage + 1, desiredMoveDir);
            }
            else
            {
                StartComboStage(1, desiredMoveDir);
            }
        }

        private void StartComboStage(int stage, Vector3 desiredMoveDir)
        {
            ApplyAttackMagnetismBeforeSwing(desiredMoveDir);

            _comboStage = Mathf.Clamp(stage, 1, maxComboStages);
            _isNormalAttacking = true;
            _attackTimer = 0f;
            _queuedNextAttack = false;
            _comboWindowTimer = 0f;
            _firedSwingJudgmentForCurrentStage = false;

            _attackStepTargetDist = (_comboStage >= maxComboStages) ? stage5StepDistance : stage1To4StepDistance;
            _attackStepMovedDist = 0f;

            if (_attackGroundProjector != null)
            {
                _attackGroundProjector.Hide();
            }

            UpdateAttackSubPhaseMetrics();
        }

        private void ApplyAttackMagnetismBeforeSwing(Vector3 desiredMoveDir)
        {
            if (targetEnemy != null)
            {
                Vector3 enemyPos = targetEnemy.transform.position;
                Vector3 fromEnemy = transform.position - enemyPos;
                fromEnemy.y = 0f;

                float sumRadii = BodyRadius + targetEnemy.bodyRadius;
                float gap = fromEnemy.magnitude - sumRadii;

                if (gap >= (snapLockedGap - 0.04f) && gap <= snapMaxRange)
                {
                    Vector3 radialOut = fromEnemy.sqrMagnitude > 0.0001f ? fromEnemy.normalized : -targetEnemy.transform.forward;
                    Vector3 snapPos = enemyPos + radialOut * (sumRadii + snapLockedGap);
                    snapPos.y = transform.position.y;
                    TeleportCharacter(snapPos);
                    transform.rotation = Quaternion.LookRotation(-radialOut, Vector3.up);
                    return;
                }

                if (gap < snapLockedGap)
                {
                    FaceEnemyImmediately();
                    return;
                }

                if (gap > snapMaxRange && gap <= forceFaceMaxRange)
                {
                    FaceEnemyImmediately();
                    return;
                }
            }

            if (desiredMoveDir.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.LookRotation(desiredMoveDir, Vector3.up);
            }
        }

        public void CancelNormalAttackAndResetCombo()
        {
            _isNormalAttacking = false;
            _queuedNextAttack = false;
            _comboStage = 0;
            _attackTimer = 0f;
            _comboWindowTimer = 0f;
            _firedSwingJudgmentForCurrentStage = false;
            _attackStepTargetDist = 0f;
            _attackStepMovedDist = 0f;
            AttackSubPhase = NormalAttackSubPhase.None;
            AttackSubPhaseProgress = 0f;

            if (_attackGroundProjector != null && !IsExecutingPerfectCounter)
            {
                _attackGroundProjector.Hide();
            }
        }

        private void GetStagePhaseDurations(int stage, out float windup, out float swing, out float recovery)
        {
            if (stage >= maxComboStages)
            {
                windup = stage5ChargeWindup;
                swing = stage5SwingActive;
                recovery = stage5Recovery;
            }
            else
            {
                windup = normalSwingWindup;
                swing = normalSwingActive;
                recovery = normalSwingRecovery;
            }
        }

        private void GetStageHitboxDimensions(int stage, out float boxWidth, out float boxLength)
        {
            if (IsInDragonForm)
            {
                if (stage >= maxComboStages)
                {
                    boxWidth = dragonStage5BoxWidth;
                    boxLength = dragonStage5BoxLength;
                }
                else
                {
                    boxWidth = dragonAttackBoxWidth;
                    boxLength = dragonAttackBoxLength;
                }
                return;
            }

            if (stage >= maxComboStages)
            {
                boxWidth = stage5AttackBoxWidth;
                boxLength = stage5AttackBoxLength;
            }
            else
            {
                boxWidth = normalAttackBoxWidth;
                boxLength = normalAttackBoxLength;
            }
        }

        private Vector3 UpdateNormalAttack(float dt)
        {
            if (_isNormalAttacking)
            {
                if (!_isGrounded)
                {
                    CancelNormalAttackAndResetCombo();
                    return Vector3.zero;
                }

                _attackTimer += dt;
                GetStagePhaseDurations(_comboStage, out float windup, out float swing, out float recovery);
                float activeEnd = windup + swing;
                float totalDuration = activeEnd + recovery;

                float stepPhaseT = activeEnd > 0.0001f ? Mathf.Clamp01(_attackTimer / activeEnd) : 1f;
                float easedStepT = 1f - (1f - stepPhaseT) * (1f - stepPhaseT);
                float desiredMoved = _attackStepTargetDist * easedStepT;
                float stepDeltaMag = Mathf.Max(0f, desiredMoved - _attackStepMovedDist);
                _attackStepMovedDist += stepDeltaMag;
                Vector3 stepDelta = transform.forward * stepDeltaMag;

                GetStageHitboxDimensions(_comboStage, out float boxW, out float boxL);

                if (!_firedSwingJudgmentForCurrentStage && _attackTimer >= windup)
                {
                    _firedSwingJudgmentForCurrentStage = true;
                    OnNormalAttackSwing?.Invoke(_comboStage);
                    PerformNormalAttackSingleHitCheck(boxW, boxL);
                }

                bool showBlueBox = _attackTimer >= windup && _attackTimer <= Mathf.Min(totalDuration, activeEnd + 0.05f);
                if (_attackGroundProjector != null)
                {
                    if (showBlueBox)
                    {
                        _attackGroundProjector.Show(
                            transform.position,
                            transform.forward,
                            attackBoxForwardOffset,
                            boxW,
                            boxL,
                            BlueHitboxGroundColor,
                            0.016f);
                    }
                    else
                    {
                        _attackGroundProjector.Hide();
                    }
                }

                if (_attackTimer >= totalDuration)
                {
                    if (_attackGroundProjector != null) _attackGroundProjector.Hide();

                    if (_queuedNextAttack && _comboStage < maxComboStages)
                    {
                        Vector2 rawInput = ReadWasdInput();
                        Vector3 nextAimDir = ComputeCameraRelativeDirection(rawInput);
                        StartComboStage(_comboStage + 1, nextAimDir);
                        return stepDelta;
                    }

                    _isNormalAttacking = false;
                    _queuedNextAttack = false;
                    AttackSubPhase = NormalAttackSubPhase.None;
                    AttackSubPhaseProgress = 0f;

                    if (_comboStage >= maxComboStages)
                    {
                        _comboStage = 0;
                        _comboWindowTimer = 0f;
                    }
                    else
                    {
                        _comboWindowTimer = 0f;
                    }
                }
                else
                {
                    UpdateAttackSubPhaseMetrics();
                }

                return stepDelta;
            }

            if (_comboStage > 0)
            {
                if (!_isGrounded)
                {
                    CancelNormalAttackAndResetCombo();
                    return Vector3.zero;
                }

                _comboWindowTimer += dt;
                if (_comboWindowTimer > comboLinkWindow)
                {
                    _comboStage = 0;
                    _comboWindowTimer = 0f;
                }
            }

            return Vector3.zero;
        }

        private void PerformNormalAttackSingleHitCheck(float boxWidth, float boxLength)
        {
            if (targetEnemy == null) return;

            bool hitEnemy = GroundHitboxProjector.CuboidOverlapsVerticalCylinder(
                transform.position,
                transform.forward,
                attackBoxForwardOffset,
                boxWidth,
                boxLength,
                transform.position.y,
                attackHandHeight,
                targetEnemy.transform.position,
                targetEnemy.bodyRadius,
                targetEnemy.bodyHeight);

            if (hitEnemy)
            {
                bool isFinisher = _comboStage >= maxComboStages;
                float dmg = IsInDragonForm
                    ? (isFinisher ? dragonNormal5Damage : dragonNormal1To4Damage)
                    : (isFinisher ? normalStage5Damage : normalStage1To4Damage);
                float tough = IsInDragonForm
                    ? (isFinisher ? dragonNormal5Toughness : dragonNormal1To4Toughness)
                    : (isFinisher ? normalStage5ToughnessBreak : normalStage1To4ToughnessBreak);
                float energy = isFinisher ? normalStage5EnergyGain : normalStage1To4EnergyGain;

                targetEnemy.ReceivePlayerAttack(transform.position, dmg, tough, isFinisher || IsInDragonForm);
                AddUltimateEnergy(energy);
                AddR2Energy(isFinisher ? r2GainNormal5 : r2GainNormal1To4);
            }
        }

        private void UpdateAttackSubPhaseMetrics()
        {
            if (!_isNormalAttacking)
            {
                AttackSubPhase = NormalAttackSubPhase.None;
                AttackSubPhaseProgress = 0f;
                return;
            }

            GetStagePhaseDurations(_comboStage, out float windup, out float swing, out float recovery);
            if (_attackTimer < windup)
            {
                AttackSubPhase = NormalAttackSubPhase.Windup;
                AttackSubPhaseProgress = windup > 0.0001f ? Mathf.Clamp01(_attackTimer / windup) : 1f;
            }
            else if (_attackTimer < windup + swing)
            {
                AttackSubPhase = NormalAttackSubPhase.Swing;
                AttackSubPhaseProgress = swing > 0.0001f ? Mathf.Clamp01((_attackTimer - windup) / swing) : 1f;
            }
            else
            {
                AttackSubPhase = NormalAttackSubPhase.Recovery;
                AttackSubPhaseProgress = recovery > 0.0001f ? Mathf.Clamp01((_attackTimer - windup - swing) / recovery) : 1f;
            }
        }

        public void ApplyHitFromEnemy(Vector3 enemyWorldPos, Vector3 enemyAttackForward)
        {
            if (IsInvincible) return;

            // Full Dragon Form (Enhanced 2) grants strong hyper-armor against light hits during attacks
            if (IsInDragonForm && _isNormalAttacking)
            {
                OnPlayerHit?.Invoke();
                return;
            }

            CancelNormalAttackAndResetCombo();

            if (_isDashing)
            {
                EndDashState();
            }

            _plungePhase = PlungePhase.None;
            _flyingKickPhase = FlyingKickPhase.None;
            if (_attackGroundProjector != null) _attackGroundProjector.Hide();
            _exitEnhancedAfterPlunge = false;
            _isFastRunning = false;
            _trackingEnhanced1Hold = false;
            _earnedEnhanced1FromHold = false;
            _planarVelocity = Vector3.zero;

            Vector3 kbDir = transform.position - enemyWorldPos;
            kbDir.y = 0f;
            if (kbDir.sqrMagnitude < 0.0001f)
            {
                kbDir = enemyAttackForward;
                kbDir.y = 0f;
            }
            _hitKnockbackDir = kbDir.sqrMagnitude > 0.0001f ? kbDir.normalized : Vector3.back;
            transform.rotation = Quaternion.LookRotation(-_hitKnockbackDir, Vector3.up);

            _hitstunTimer = hitstunDuration;
            _hitstunElapsed = 0f;
            _hitKnockbackMoved = 0f;

            OnPlayerHit?.Invoke();
        }

        public void ApplyHeavyLaunchFromEnemy(Vector3 enemyWorldPos, Vector3 enemyAttackForward)
        {
            if (IsInvincible) return;

            CancelNormalAttackAndResetCombo();
            if (_isDashing) EndDashState();

            _plungePhase = PlungePhase.None;
            _flyingKickPhase = FlyingKickPhase.None;
            if (_attackGroundProjector != null) _attackGroundProjector.Hide();
            _exitEnhancedAfterPlunge = false;
            _isFastRunning = false;
            _trackingEnhanced1Hold = false;
            _earnedEnhanced1FromHold = false;

            Vector3 kbDir = transform.position - enemyWorldPos;
            kbDir.y = 0f;
            if (kbDir.sqrMagnitude < 0.0001f)
            {
                kbDir = enemyAttackForward;
                kbDir.y = 0f;
            }
            _hitKnockbackDir = kbDir.sqrMagnitude > 0.0001f ? kbDir.normalized : Vector3.back;
            transform.rotation = Quaternion.LookRotation(-_hitKnockbackDir, Vector3.up);

            _isHeavyLaunched = true;
            _hitstunTimer = 0f;
            _heavyLaunchRecoveryTimer = 0f;
            _planarVelocity = _hitKnockbackDir * heavyLaunchHorizontalSpeed;
            _verticalVelocity = heavyLaunchUpwardVelocity;
            _isGrounded = false;
            _jumpedSinceGrounded = true;

            OnPlayerHit?.Invoke();
        }

        private void UpdateHitstun(float dt)
        {
            if (_isHeavyLaunched)
            {
                if (_heavyLaunchRecoveryTimer > 0f)
                {
                    // Brief getup stagger after hitting the ground
                    _heavyLaunchRecoveryTimer = Mathf.Max(0f, _heavyLaunchRecoveryTimer - dt);
                    _planarVelocity = Vector3.MoveTowards(_planarVelocity, Vector3.zero, 28f * dt);
                    Vector3 slideDelta = ConstrainHorizontalDeltaAgainstEnemy(transform.position, _planarVelocity * dt, false, false);
                    _cc.Move(slideDelta + Vector3.up * (groundedStickVelocity * dt));

                    if (_heavyLaunchRecoveryTimer <= 0f)
                    {
                        _isHeavyLaunched = false;
                        _planarVelocity = Vector3.zero;
                    }
                    return;
                }

                // Airborne parabolic knockback arc
                float launchDeltaY = (_verticalVelocity + 0.5f * gravity * dt) * dt;
                _verticalVelocity += gravity * dt;
                Vector3 airDelta = ConstrainHorizontalDeltaAgainstEnemy(transform.position, _planarVelocity * dt, false, false);
                _cc.Move(airDelta + Vector3.up * launchDeltaY);

                if (_cc.isGrounded && _verticalVelocity <= 0f)
                {
                    OnLandedOnGround();
                    _verticalVelocity = groundedStickVelocity;
                    _heavyLaunchRecoveryTimer = heavyLaunchLandingRecovery;
                }
                return;
            }

            _hitstunTimer = Mathf.Max(0f, _hitstunTimer - dt);
            _hitstunElapsed += dt;

            float kbT = hitKnockbackMoveTime > 0.001f ? Mathf.Clamp01(_hitstunElapsed / hitKnockbackMoveTime) : 1f;
            float easedKbT = 1f - Mathf.Pow(1f - kbT, 2.5f);
            float targetKbDist = hitKnockbackDistance * easedKbT;
            float kbDeltaMag = Mathf.Max(0f, targetKbDist - _hitKnockbackMoved);
            _hitKnockbackMoved += kbDeltaMag;

            Vector3 horizDelta = _hitKnockbackDir * kbDeltaMag;
            horizDelta = ConstrainHorizontalDeltaAgainstEnemy(transform.position, horizDelta, false, false);

            float deltaY;
            if (_isGrounded && _verticalVelocity <= 0f)
            {
                _verticalVelocity = groundedStickVelocity;
                deltaY = _verticalVelocity * dt;
            }
            else
            {
                deltaY = (_verticalVelocity + 0.5f * gravity * dt) * dt;
                _verticalVelocity += gravity * dt;
            }

            _cc.Move(horizDelta + Vector3.up * deltaY);
            if (_cc.isGrounded && _verticalVelocity <= 0f)
            {
                OnLandedOnGround();
            }
        }

        private void StartPlungeAttack(bool exitEnhancedOnComplete)
        {
            CancelNormalAttackAndResetCombo();
            if (_isDashing)
            {
                EndDashState();
            }
            _trackingEnhanced1Hold = false;
            _earnedEnhanced1FromHold = false;
            _planarVelocity = Vector3.zero;
            _verticalVelocity = 0f;
            _exitEnhancedAfterPlunge = exitEnhancedOnComplete;
            _plungePhase = PlungePhase.Windup;
            _plungePhaseTimer = 0f;
        }

        private void UpdatePlungeAttack(float dt)
        {
            _plungePhaseTimer += dt;

            switch (_plungePhase)
            {
                case PlungePhase.Windup:
                    _planarVelocity = Vector3.zero;
                    _verticalVelocity = 0f;
                    if (_plungePhaseTimer >= plungeWindupDuration)
                    {
                        _plungePhase = PlungePhase.Diving;
                        _plungePhaseTimer = 0f;
                    }
                    break;

                case PlungePhase.Diving:
                    _planarVelocity = Vector3.zero;
                    _verticalVelocity = plungeFallSpeed;
                    Vector3 slideDelta = ConstrainHorizontalDeltaAgainstEnemy(transform.position, Vector3.zero, false, true);
                    _cc.Move(slideDelta + Vector3.up * (_verticalVelocity * dt));

                    UpdateGroundedStatus();
                    if (_isGrounded || _cc.isGrounded)
                    {
                        OnLandedOnGround();
                        _verticalVelocity = groundedStickVelocity;
                        _isFastRunning = false;
                        _plungePhase = PlungePhase.Recovery;
                        _plungePhaseTimer = 0f;
                        OnPlungeImpact?.Invoke(transform.position);

                        // Plunge AoE hit check (larger & stronger during Full Dragon Form for high-jump slam loop!)
                        float plungeRadius = IsInDragonForm ? 4.4f : 3.6f;
                        if (targetEnemy != null && GetSurfaceGapToEnemy() <= plungeRadius)
                        {
                            float pDmg = IsInDragonForm ? dragonPlungeDamage : plungeDamage;
                            float pTough = IsInDragonForm ? dragonPlungeToughnessBreak : plungeToughnessBreak;
                            targetEnemy.ReceivePlayerAttack(transform.position, pDmg, pTough, true);
                            AddUltimateEnergy(plungeEnergyGain);
                            AddR2Energy(r2GainPlunge);
                        }
                    }
                    break;

                case PlungePhase.Recovery:
                    _planarVelocity = Vector3.zero;
                    _verticalVelocity = groundedStickVelocity;
                    _cc.Move(Vector3.up * (_verticalVelocity * dt));
                    if (_plungePhaseTimer >= plungeLandingRecovery)
                    {
                        _plungePhase = PlungePhase.None;
                        _plungePhaseTimer = 0f;

                        if (_exitEnhancedAfterPlunge)
                        {
                            _exitEnhancedAfterPlunge = false;
                            ExitEnhanced1();
                        }
                    }
                    break;
            }
        }

        private void HandleSpacePressed()
        {
            bool canGroundJump = (_isGrounded || (Time.time - _lastGroundedTime) <= coyoteTime) && !_jumpedSinceGrounded;
            if (canGroundJump)
            {
                _lastJumpPressedTime = Time.time;
                return;
            }

            if (!_isGrounded && !_hasDoubleJumped)
            {
                ExecuteDoubleJump();
            }
        }

        private void ExecuteGroundJump()
        {
            CancelNormalAttackAndResetCombo();

            _verticalVelocity = Mathf.Sqrt(2f * Mathf.Abs(gravity) * CurrentJumpHeight);
            _isGrounded = false;
            _jumpedSinceGrounded = true;
            _hasDoubleJumped = false;
            _isInDoubleJumpArc = false;
            _lastGroundedTime = -10f;
            _lastJumpPressedTime = -10f;
            _trackingEnhanced1Hold = false;

            if (_isDashing)
            {
                if (_earnedEnhanced1FromHold && !_isStaminaExhausted)
                {
                    EnterEnhanced1();
                }
                _earnedEnhanced1FromHold = false;
                EndDashState();
                _planarVelocity = _dashDirection * CurrentTargetRunSpeed;
            }
        }

        private void ExecuteDoubleJump()
        {
            CancelNormalAttackAndResetCombo();

            _verticalVelocity = Mathf.Sqrt(2f * Mathf.Abs(gravity) * CurrentJumpHeight);
            _isGrounded = false;
            _jumpedSinceGrounded = true;
            _hasDoubleJumped = true;
            _isInDoubleJumpArc = true;
            _lastJumpPressedTime = -10f;
            _trackingEnhanced1Hold = false;
            _earnedEnhanced1FromHold = false;

            if (_isDashing)
            {
                EndDashState();
            }

            OnDoubleJump?.Invoke(transform.position);
        }

        private void HandleRightClickInput(float dt, Vector3 desiredMoveDir, bool hasMoveInput)
        {
            if (!_isGrounded)
            {
                _trackingEnhanced1Hold = false;
                _earnedEnhanced1FromHold = false;
                return;
            }

            if (_isStaminaExhausted)
            {
                _trackingEnhanced1Hold = false;
                _earnedEnhanced1FromHold = false;
                if (Input.GetMouseButtonDown(1))
                {
                    OnBlockedExhaustedRightClick?.Invoke();
                }
                return;
            }

            if (Input.GetMouseButtonDown(1))
            {
                // Branch 2 (R-R): Pressing RMB again during 1.0s Perfect Dodge triggers Second-Stage Dodge (far pull-back)!
                if (_isPerfectDodging && _dashTimer >= 0.05f)
                {
                    StartSecondStageDodge(desiredMoveDir);
                    return;
                }

                if (_isNormalAttacking || _comboStage > 0)
                {
                    CancelNormalAttackAndResetCombo();
                }

                bool started = TryStartDash(desiredMoveDir);
                if (started && hasMoveInput)
                {
                    _trackingEnhanced1Hold = true;
                    _earnedEnhanced1FromHold = false;
                    _rmbHoldTimer = 0f;
                }
                else
                {
                    _trackingEnhanced1Hold = false;
                    _earnedEnhanced1FromHold = false;
                }
            }

            if (_trackingEnhanced1Hold)
            {
                if (Input.GetMouseButton(1))
                {
                    _rmbHoldTimer += dt;
                    if (_rmbHoldTimer >= enhanced1HoldThreshold)
                    {
                        _earnedEnhanced1FromHold = true;
                        if (!_isDashing)
                        {
                            _trackingEnhanced1Hold = false;
                            EnterEnhanced1();
                        }
                    }
                }
                else
                {
                    _trackingEnhanced1Hold = false;
                }
            }
        }

        public bool TryStartDash(Vector3 desiredMoveDir)
        {
            if (!_isGrounded || _isStaminaExhausted || IsPlunging || _isDashing || IsInHitstun || IsExecutingPerfectCounter)
            {
                return false;
            }

            if (Time.time - _lastDashStartTime < dashCooldown)
            {
                return false;
            }

            if (desiredMoveDir.sqrMagnitude > 0.001f)
            {
                _isBackwardDash = false;
                _dashDirection = desiredMoveDir.normalized;
                _currentDashDistance = forwardDashDistance;
                transform.rotation = Quaternion.LookRotation(_dashDirection, Vector3.up);
                _isFastRunning = true;
            }
            else
            {
                _isBackwardDash = true;
                Vector3 backDir = -transform.forward;
                backDir.y = 0f;
                _dashDirection = backDir.sqrMagnitude > 0.001f ? backDir.normalized : Vector3.back;
                _currentDashDistance = backwardDashDistance;
                _isFastRunning = false;
            }

            bool perfect = targetEnemy != null && targetEnemy.CheckPerfectDodgeCondition(
                transform.position,
                _dashDirection,
                _currentDashDistance,
                BodyRadius);

            _isDashing = true;
            _isPerfectDodging = perfect;
            _activeDashDuration = perfect ? perfectDodgeDuration : dashDuration;
            _dashTimer = 0f;
            _lastDashStartTime = Time.time;

            if (perfect)
            {
                OnPerfectDodgeTriggered?.Invoke();
            }

            return true;
        }

        private void EndDashState()
        {
            if (_isDashing)
            {
                _isDashing = false;
                _isPerfectDodging = false;
                _isSecondDodging = false;
                _lastDashEndTime = Time.time;
            }
        }

        private void UpdateDash(float dt, Vector3 desiredMoveDir, bool hasMoveInput)
        {
            _dashTimer += dt;
            float duration = Mathf.Max(0.05f, _activeDashDuration);
            float t = Mathf.Clamp01(_dashTimer / duration);

            float speedFactor = 2.4f * Mathf.Pow(1f - t, 1.4f);
            float instantSpeed = (_currentDashDistance / duration) * speedFactor;

            if (!_isPerfectDodging)
            {
                float postDashRunSpeed = (_isEnhanced1 || _earnedEnhanced1FromHold)
                    ? jogSpeed * enhanced1SpeedMultiplier
                    : jogSpeed * fastRunMultiplier;

                if (!_isBackwardDash && hasMoveInput && t > 0.65f)
                {
                    instantSpeed = Mathf.Max(instantSpeed, postDashRunSpeed);
                }
            }

            _planarVelocity = _dashDirection * instantSpeed;

            if (_dashTimer >= duration)
            {
                EndDashState();

                if (!_isBackwardDash && _earnedEnhanced1FromHold && !_isStaminaExhausted)
                {
                    _trackingEnhanced1Hold = false;
                    _earnedEnhanced1FromHold = false;
                    EnterEnhanced1();
                }
                else if (!Input.GetMouseButton(1))
                {
                    _trackingEnhanced1Hold = false;
                }

                if (!_isBackwardDash && hasMoveInput)
                {
                    _planarVelocity = _dashDirection * CurrentTargetRunSpeed;
                }
                else
                {
                    _planarVelocity = Vector3.zero;
                    if (!hasMoveInput)
                    {
                        _isFastRunning = false;
                    }
                }
            }
        }

        private void UpdateNormalMovement(float dt, Vector3 desiredMoveDir, bool hasMoveInput)
        {
            if (!hasMoveInput)
            {
                _isFastRunning = false;
            }

            float targetSpeed = hasMoveInput ? CurrentTargetRunSpeed : 0f;
            Vector3 targetVelocity = desiredMoveDir * targetSpeed;

            float control = _isGrounded ? 1f : airControlFactor;
            _planarVelocity = Vector3.MoveTowards(_planarVelocity, targetVelocity, acceleration * control * dt);

            if (hasMoveInput)
            {
                Quaternion targetRot = Quaternion.LookRotation(desiredMoveDir, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, rotationSpeed * dt);
            }
        }

        private float ComputeVerticalDisplacement(float dt)
        {
            bool canGroundJump = (_isGrounded || (Time.time - _lastGroundedTime) <= coyoteTime) && !_jumpedSinceGrounded;
            bool bufferedJump = (Time.time - _lastJumpPressedTime) <= jumpBufferTime;

            if (!_isPerfectDodging && canGroundJump && bufferedJump)
            {
                ExecuteGroundJump();
                float jumpDeltaY = (_verticalVelocity + 0.5f * gravity * dt) * dt;
                _verticalVelocity += gravity * dt;
                return jumpDeltaY;
            }

            if (_isGrounded && _verticalVelocity < 0f)
            {
                _verticalVelocity = groundedStickVelocity;
                return _verticalVelocity * dt;
            }

            float deltaY = (_verticalVelocity + 0.5f * gravity * dt) * dt;
            _verticalVelocity += gravity * dt;
            return deltaY;
        }

        public void EnterEnhanced1()
        {
            if (IsInDragonForm || IsInDragonIntro3s) return;
            if (_isStaminaExhausted || _currentStamina <= 0f) return;
            if (_isEnhanced1) return;

            _isEnhanced1 = true;
            OnEnhanced1Changed?.Invoke(true);
        }

        public void ExitEnhanced1()
        {
            _exitEnhancedAfterPlunge = false;
            if (!_isEnhanced1) return;

            _isEnhanced1 = false;
            _trackingEnhanced1Hold = false;
            _earnedEnhanced1FromHold = false;
            OnEnhanced1Changed?.Invoke(false);
        }

        private void UpdateStamina(float dt, bool hasMoveInput)
        {
            bool isEnhancedGroundedMoving = _isEnhanced1 && _isGrounded && hasMoveInput
                                            && !_isDashing && !IsPlunging && !IsInHitstun
                                            && !_isNormalAttacking && !IsExecutingPerfectCounter;

            if (isEnhancedGroundedMoving)
            {
                _currentStamina -= staminaDrainPerSecond * dt;
                if (_currentStamina <= 0f)
                {
                    _currentStamina = 0f;
                    _isStaminaExhausted = true;
                    _isFastRunning = false;
                    ExitEnhanced1();
                }
                return;
            }

            if (_currentStamina >= maxStamina || IsStaminaRegenBlockedByDash)
            {
                return;
            }

            bool isGroundedFastRunning = _isGrounded && hasMoveInput && _isFastRunning && !_isEnhanced1
                                         && !IsPlunging && !IsInHitstun && !_isNormalAttacking && !IsExecutingPerfectCounter;
            float regenRate = isGroundedFastRunning ? fastRunStaminaRegenPerSecond : staminaRegenPerSecond;

            _currentStamina = Mathf.Min(maxStamina, _currentStamina + regenRate * dt);
            if (_currentStamina >= maxStamina)
            {
                _currentStamina = maxStamina;
                if (_isStaminaExhausted)
                {
                    _isStaminaExhausted = false;
                    OnStaminaRefilledFromExhaustion?.Invoke();
                }
            }
        }

        private void UpdateStateEnum(bool hasMoveInput)
        {
            if (IsInQ22BreathCutscene)
            {
                CurrentState = CharacterActionState.Q22DragonBreath;
            }
            else if (IsInDragonIntro3s)
            {
                CurrentState = CharacterActionState.DragonFormIntro3s;
            }
            else if (_isExecutingQ21)
            {
                CurrentState = CharacterActionState.Q21ExecutionDash;
            }
            else if (IsInHitstun)
            {
                CurrentState = _isHeavyLaunched ? CharacterActionState.KnockedAirborne : CharacterActionState.Hitstun;
            }
            else if (IsExecutingChargeStrike)
            {
                CurrentState = CharacterActionState.ChargeStrikeLaunch;
            }
            else if (IsExecutingPerfectCounter)
            {
                CurrentState = CharacterActionState.PerfectCounter;
            }
            else if (IsExecutingSkillE2)
            {
                CurrentState = CharacterActionState.SkillE2DragonCombo;
            }
            else if (IsExecutingSkillE1)
            {
                CurrentState = CharacterActionState.SkillECast;
            }
            else if (IsExecutingFlyingKick)
            {
                CurrentState = CharacterActionState.SprintFlyingKick;
            }
            else if (IsPlunging)
            {
                CurrentState = CharacterActionState.PlungeAttack;
            }
            else if (_isDashing)
            {
                if (_isSecondDodging)
                    CurrentState = CharacterActionState.SecondStageDodge;
                else if (_isPerfectDodging)
                    CurrentState = CharacterActionState.PerfectDodge;
                else
                    CurrentState = _isBackwardDash ? CharacterActionState.DashBackward : CharacterActionState.DashForward;
            }
            else if (IsInSkillEPose)
            {
                CurrentState = CharacterActionState.SkillECast;
            }
            else if (!_isGrounded)
            {
                if (_verticalVelocity > 0.1f)
                {
                    CurrentState = _isInDoubleJumpArc ? CharacterActionState.DoubleJump : CharacterActionState.Jump;
                }
                else
                {
                    CurrentState = CharacterActionState.Fall;
                }
            }
            else if (_isNormalAttacking)
            {
                CurrentState = CharacterActionState.NormalAttack;
            }
            else if (hasMoveInput || _planarVelocity.sqrMagnitude > 0.15f)
            {
                if (_isEnhanced1)
                    CurrentState = CharacterActionState.EnhancedRun;
                else if (_isFastRunning)
                    CurrentState = CharacterActionState.FastRun;
                else
                    CurrentState = CharacterActionState.Jog;
            }
            else
            {
                CurrentState = CharacterActionState.Idle;
            }
        }
    }
}
