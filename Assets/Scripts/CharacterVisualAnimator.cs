using System.Collections;
using UnityEngine;

namespace ActionDemo
{
    /// <summary>
    /// Procedural character pose animator, cape "1" badge controller, 5-stage normal attack arm-swing
    /// (Minecraft-style swing for stages 1-4; charge-up + heavy swing + extended recovery for stage 5),
    /// and procedural action VFX (double-jump air ring, stage-5 slash wave, and plunge shockwave).
    /// </summary>
    public class CharacterVisualAnimator : MonoBehaviour
    {
        public ActionCharacterController controller;
        public Transform visualRoot;
        public Transform torso;
        public Transform head;
        public Transform leftArmPivot;
        public Transform rightArmPivot;
        public Transform leftLegPivot;
        public Transform rightLegPivot;
        public Transform scarfPivot;
        public GameObject capeBadge1;
        public GameObject capeBadge2;
        public GameObject dragonWingsRoot;
        public TrailRenderer[] dashTrails;

        private float _runCycle;
        private float _doubleJumpSpinRemaining;
        private Vector3 _baseRootLocalPos;
        private float _perfectDodgeGhostTimer;
        private float _shallowDragonGhostTimer;
        private float _hitFlashTimer;

        // Runtime-ensured attack visuals attached to RightArm hand tip
        private TrailRenderer _attackHandTrail;
        private GameObject _stage5ChargeOrb;
        private Material _chargeOrbMat;
        private MeshRenderer _visorRenderer;
        private Material _visorRuntimeMat;
        private bool _lastTrailWasShallowDragon;

        private void Awake()
        {
            if (controller == null)
            {
                controller = GetComponentInParent<ActionCharacterController>();
            }
        }

        private void OnEnable()
        {
            if (controller == null)
            {
                controller = GetComponentInParent<ActionCharacterController>();
            }
            if (controller != null)
            {
                controller.OnDoubleJump += HandleDoubleJump;
                controller.OnPlungeImpact += HandlePlungeImpact;
                controller.OnNormalAttackSwing += HandleNormalAttackSwing;
                controller.OnPlayerHit += HandlePlayerHit;
                controller.OnPerfectDodgeTriggered += HandlePerfectDodgeTriggered;
                controller.OnPerfectCounterStrike += HandlePerfectCounterStrike;
                controller.OnChargeStrikeUppercut += HandleChargeStrikeUppercut;
                controller.OnFlyingKickStrike += HandleFlyingKickStrike;
                controller.OnDragonIntroBurst += HandleDragonIntroBurst;
                controller.OnQ21ExecutionSlash += HandleQ21ExecutionSlash;
                controller.OnQ22DragonBreathFire += HandleQ22DragonBreathFire;
                controller.OnSkillECast += HandleSkillECast;
                controller.OnSkillE2PhaseTriggered += HandleSkillE2Phase;
            }
        }

        private void OnDisable()
        {
            if (controller != null)
            {
                controller.OnDoubleJump -= HandleDoubleJump;
                controller.OnPlungeImpact -= HandlePlungeImpact;
                controller.OnNormalAttackSwing -= HandleNormalAttackSwing;
                controller.OnPlayerHit -= HandlePlayerHit;
                controller.OnPerfectDodgeTriggered -= HandlePerfectDodgeTriggered;
                controller.OnPerfectCounterStrike -= HandlePerfectCounterStrike;
                controller.OnChargeStrikeUppercut -= HandleChargeStrikeUppercut;
                controller.OnFlyingKickStrike -= HandleFlyingKickStrike;
                controller.OnDragonIntroBurst -= HandleDragonIntroBurst;
                controller.OnQ21ExecutionSlash -= HandleQ21ExecutionSlash;
                controller.OnQ22DragonBreathFire -= HandleQ22DragonBreathFire;
                controller.OnSkillECast -= HandleSkillECast;
                controller.OnSkillE2PhaseTriggered -= HandleSkillE2Phase;
            }
        }

        private void Start()
        {
            if (visualRoot != null)
            {
                _baseRootLocalPos = visualRoot.localPosition;
            }

            if (capeBadge1 == null && scarfPivot != null)
            {
                Transform found = scarfPivot.Find("CrimsonScarf/CapeBadge1");
                if (found != null) capeBadge1 = found.gameObject;
            }
            if (capeBadge2 == null && scarfPivot != null)
            {
                Transform found2 = scarfPivot.Find("CrimsonScarf/CapeBadge2");
                if (found2 != null) capeBadge2 = found2.gameObject;
            }
            if (dragonWingsRoot == null && visualRoot != null)
            {
                Transform foundW = visualRoot.Find("DragonWingsRoot");
                if (foundW != null) dragonWingsRoot = foundW.gameObject;
            }

            EnsureAttackHandVisuals();
            EnsureVisorRuntimeMaterial();
            UpdateCapeBadgeVisibility();
            SetTrailsEmitting(false);
        }

        private void EnsureVisorRuntimeMaterial()
        {
            if (head == null || _visorRuntimeMat != null) return;
            Transform visorTf = head.Find("FrontVisor");
            if (visorTf == null) return;
            _visorRenderer = visorTf.GetComponent<MeshRenderer>();
            if (_visorRenderer != null)
            {
                _visorRuntimeMat = CharacterVisualBuilder.CreateRuntimeMaterial(new Color(0.20f, 0.82f, 0.98f), 0.4f, 0.8f, true);
                _visorRenderer.sharedMaterial = _visorRuntimeMat;
            }
        }

        private void EnsureAttackHandVisuals()
        {
            if (rightArmPivot == null) return;
            Transform rightArm = rightArmPivot.Find("RightArm");
            Transform attachParent = rightArm != null ? rightArm : rightArmPivot;
            Vector3 handLocalPos = rightArm != null ? new Vector3(0f, -0.92f, 0.08f) : new Vector3(0f, -0.46f, 0.04f);

            if (_attackHandTrail == null)
            {
                Transform existingTrail = attachParent.Find("AttackHandTrail");
                GameObject trailGo = existingTrail != null ? existingTrail.gameObject : new GameObject("AttackHandTrail");
                if (existingTrail == null)
                {
                    trailGo.transform.SetParent(attachParent, false);
                    trailGo.transform.localPosition = handLocalPos;
                }

                _attackHandTrail = trailGo.GetComponent<TrailRenderer>();
                if (_attackHandTrail == null) _attackHandTrail = trailGo.AddComponent<TrailRenderer>();
                _attackHandTrail.time = 0.14f;
                _attackHandTrail.startWidth = 0.16f;
                _attackHandTrail.endWidth = 0.0f;
                _attackHandTrail.minVertexDistance = 0.02f;
                _attackHandTrail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _attackHandTrail.receiveShadows = false;
                _attackHandTrail.sharedMaterial = CreateUnlitVfxMaterial(Color.white);
                _attackHandTrail.emitting = false;
            }

            if (_stage5ChargeOrb == null)
            {
                Transform existingOrb = attachParent.Find("Stage5ChargeOrb");
                if (existingOrb != null)
                {
                    _stage5ChargeOrb = existingOrb.gameObject;
                }
                else
                {
                    _stage5ChargeOrb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    _stage5ChargeOrb.name = "Stage5ChargeOrb";
                    Collider col = _stage5ChargeOrb.GetComponent<Collider>();
                    if (col != null) Destroy(col);
                    _stage5ChargeOrb.transform.SetParent(attachParent, false);
                    _stage5ChargeOrb.transform.localPosition = handLocalPos;
                }

                _chargeOrbMat = CreateUnlitVfxMaterial(new Color(1f, 0.82f, 0.28f, 0.92f));
                _stage5ChargeOrb.GetComponent<MeshRenderer>().sharedMaterial = _chargeOrbMat;
                _stage5ChargeOrb.SetActive(false);
            }
        }

        private void LateUpdate()
        {
            if (controller == null || visualRoot == null) return;

            float dt = Time.deltaTime;
            CharacterActionState state = controller.CurrentState;

            UpdateCapeBadgeVisibility();
            UpdateShallowDragonVisualTier(dt, state);

            bool showDashTrails = state == CharacterActionState.DashForward
                                  || state == CharacterActionState.DashBackward
                                  || state == CharacterActionState.PerfectDodge
                                  || state == CharacterActionState.SecondStageDodge
                                  || state == CharacterActionState.PerfectCounter
                                  || state == CharacterActionState.ChargeStrikeLaunch
                                  || state == CharacterActionState.SprintFlyingKick
                                  || state == CharacterActionState.DragonFormIntro3s
                                  || state == CharacterActionState.Q21ExecutionDash
                                  || state == CharacterActionState.Q22DragonBreath
                                  || state == CharacterActionState.SkillECast
                                  || state == CharacterActionState.SkillE2DragonCombo
                                  || state == CharacterActionState.PlungeAttack
                                  || state == CharacterActionState.EnhancedRun
                                  || (controller.IsInDragonForm && controller.PlanarVelocity.sqrMagnitude > 0.5f);
            SetTrailsEmitting(showDashTrails);

            float targetBodyPitch = 0f;
            float targetBodyYaw = 0f;
            float bobOffset = 0f;
            Quaternion targetLeftArmRot = Quaternion.Euler(0f, 0f, 6f);
            Quaternion targetRightArmRot = Quaternion.Euler(0f, 0f, -6f);
            float leftLegAngle = 0f;
            float rightLegAngle = 0f;
            float scarfPitch = 12f;

            bool isAttackSwingEmitting = false;
            bool showChargeOrb = false;
            float chargeOrbWorldSize = 0.1f;

            switch (state)
            {
                case CharacterActionState.Idle:
                    _runCycle = 0f;
                    bobOffset = Mathf.Sin(Time.time * 2.4f) * 0.015f;
                    float idleArm = Mathf.Sin(Time.time * 2.4f) * 3f;
                    targetLeftArmRot = Quaternion.Euler(idleArm, 0f, 6f);
                    targetRightArmRot = Quaternion.Euler(-idleArm, 0f, -6f);
                    scarfPitch = 10f + Mathf.Sin(Time.time * 3f) * 4f;
                    break;

                case CharacterActionState.Jog:
                case CharacterActionState.FastRun:
                case CharacterActionState.EnhancedRun:
                    ApplyRunningLegsAndArms(
                        dt,
                        state == CharacterActionState.EnhancedRun,
                        state == CharacterActionState.FastRun,
                        out targetBodyPitch,
                        out bobOffset,
                        out leftLegAngle,
                        out rightLegAngle,
                        out targetLeftArmRot,
                        out targetRightArmRot,
                        out scarfPitch);
                    break;

                case CharacterActionState.NormalAttack:
                    // Keep legs walking/running naturally if moving while swinging arm (Minecraft style!)
                    bool movingDuringAttack = controller.PlanarVelocity.sqrMagnitude > 0.2f;
                    if (movingDuringAttack)
                    {
                        ApplyRunningLegsAndArms(
                            dt,
                            controller.IsEnhanced1,
                            controller.IsFastRunning,
                            out targetBodyPitch,
                            out bobOffset,
                            out leftLegAngle,
                            out rightLegAngle,
                            out targetLeftArmRot,
                            out _,
                            out scarfPitch);
                    }
                    else
                    {
                        _runCycle = 0f;
                        leftLegAngle = -10f;
                        rightLegAngle = 12f;
                        scarfPitch = 18f;
                    }

                    ComputeNormalAttackPose(
                        controller.CurrentComboStage,
                        controller.MaxComboStageCountSafe(),
                        controller.AttackSubPhase,
                        controller.AttackSubPhaseProgress,
                        ref targetBodyPitch,
                        ref targetBodyYaw,
                        ref bobOffset,
                        ref targetLeftArmRot,
                        out targetRightArmRot,
                        ref scarfPitch,
                        out isAttackSwingEmitting,
                        out showChargeOrb,
                        out chargeOrbWorldSize);
                    break;

                case CharacterActionState.Jump:
                    targetBodyPitch = -6f;
                    targetLeftArmRot = Quaternion.Euler(-35f, 0f, 6f);
                    targetRightArmRot = Quaternion.Euler(-35f, 0f, -6f);
                    leftLegAngle = 22f;
                    rightLegAngle = -14f;
                    scarfPitch = 45f;
                    break;

                case CharacterActionState.DoubleJump:
                    targetBodyPitch = 12f;
                    targetLeftArmRot = Quaternion.Euler(-75f, 0f, 8f);
                    targetRightArmRot = Quaternion.Euler(-75f, 0f, -8f);
                    leftLegAngle = 36f;
                    rightLegAngle = -26f;
                    scarfPitch = 62f;
                    break;

                case CharacterActionState.Fall:
                    targetBodyPitch = 6f;
                    targetLeftArmRot = Quaternion.Euler(-55f, 0f, 8f);
                    targetRightArmRot = Quaternion.Euler(-55f, 0f, -8f);
                    leftLegAngle = 12f;
                    rightLegAngle = -8f;
                    scarfPitch = 65f;
                    break;

                case CharacterActionState.DashForward:
                    targetBodyPitch = 32f;
                    bobOffset = -0.06f;
                    targetLeftArmRot = Quaternion.Euler(55f, 0f, 6f);
                    targetRightArmRot = Quaternion.Euler(55f, 0f, -6f);
                    leftLegAngle = -35f;
                    rightLegAngle = 42f;
                    scarfPitch = 78f;
                    break;

                case CharacterActionState.DashBackward:
                    targetBodyPitch = -24f;
                    bobOffset = -0.05f;
                    targetLeftArmRot = Quaternion.Euler(-42f, 0f, 6f);
                    targetRightArmRot = Quaternion.Euler(-42f, 0f, -6f);
                    leftLegAngle = 32f;
                    rightLegAngle = -28f;
                    scarfPitch = -25f;
                    break;

                case CharacterActionState.PerfectDodge:
                    if (controller.IsBackwardDash)
                    {
                        targetBodyPitch = -30f;
                        bobOffset = -0.04f;
                        targetLeftArmRot = Quaternion.Euler(-56f, 0f, 18f);
                        targetRightArmRot = Quaternion.Euler(-56f, 0f, -18f);
                        leftLegAngle = 38f;
                        rightLegAngle = -32f;
                        scarfPitch = -30f;
                    }
                    else
                    {
                        targetBodyPitch = 36f;
                        bobOffset = -0.07f;
                        targetLeftArmRot = Quaternion.Euler(64f, 0f, 16f);
                        targetRightArmRot = Quaternion.Euler(64f, 0f, -16f);
                        leftLegAngle = -42f;
                        rightLegAngle = 48f;
                        scarfPitch = 82f;
                    }

                    // Spawn translucent cyan-blue slow-mo afterimages along the 1s Perfect Dodge path
                    _perfectDodgeGhostTimer -= dt;
                    if (_perfectDodgeGhostTimer <= 0f)
                    {
                        _perfectDodgeGhostTimer = 0.16f;
                        StartCoroutine(SpawnAfterimageGhostRoutine());
                    }
                    break;

                case CharacterActionState.Hitstun:
                    targetBodyPitch = -22f;
                    bobOffset = -0.08f;
                    targetLeftArmRot = Quaternion.Euler(-32f, 0f, 26f);
                    targetRightArmRot = Quaternion.Euler(-32f, 0f, -26f);
                    leftLegAngle = 18f;
                    rightLegAngle = -22f;
                    scarfPitch = -18f;
                    break;

                case CharacterActionState.KnockedAirborne:
                    targetBodyPitch = controller.IsGrounded ? -16f : -58f;
                    bobOffset = controller.IsGrounded ? -0.14f : 0.08f;
                    targetLeftArmRot = Quaternion.Euler(-78f, 0f, 44f);
                    targetRightArmRot = Quaternion.Euler(-78f, 0f, -44f);
                    leftLegAngle = 38f;
                    rightLegAngle = -26f;
                    scarfPitch = -42f;
                    break;

                case CharacterActionState.SecondStageDodge:
                    targetBodyPitch = controller.IsBackwardDash ? -36f : 38f;
                    bobOffset = -0.06f;
                    targetLeftArmRot = Quaternion.Euler(-60f, 0f, 22f);
                    targetRightArmRot = Quaternion.Euler(-60f, 0f, -22f);
                    leftLegAngle = 44f;
                    rightLegAngle = -38f;
                    scarfPitch = -35f;
                    break;

                case CharacterActionState.ChargeStrikeLaunch:
                    if (controller.IsPerfectCounterStriking)
                    {
                        targetBodyPitch = -24f;
                        targetBodyYaw = 34f;
                        bobOffset = 0.34f;
                        targetLeftArmRot = Quaternion.Euler(42f, 0f, 24f);
                        targetRightArmRot = Quaternion.Euler(-164f, -18f, -12f);
                        leftLegAngle = -22f;
                        rightLegAngle = 34f;
                        scarfPitch = 42f;
                        isAttackSwingEmitting = true;
                    }
                    else
                    {
                        targetBodyPitch = 46f;
                        bobOffset = -0.18f;
                        targetLeftArmRot = Quaternion.Euler(72f, 0f, 16f);
                        targetRightArmRot = Quaternion.Euler(72f, 0f, -16f);
                        leftLegAngle = -54f;
                        rightLegAngle = 56f;
                        scarfPitch = 88f;
                    }
                    break;

                case CharacterActionState.PerfectCounter:
                    if (controller.IsPerfectCounterStriking)
                    {
                        targetBodyPitch = 24f;
                        targetBodyYaw = -28f;
                        bobOffset = -0.06f;
                        targetLeftArmRot = Quaternion.Euler(36f, 18f, 22f);
                        targetRightArmRot = Quaternion.Euler(-24f, -62f, 22f);
                        leftLegAngle = -32f;
                        rightLegAngle = 38f;
                        scarfPitch = 78f;
                        isAttackSwingEmitting = true;
                    }
                    else
                    {
                        // High-speed invincible rush toward enemy
                        targetBodyPitch = 40f;
                        bobOffset = -0.09f;
                        targetLeftArmRot = Quaternion.Euler(65f, 0f, 14f);
                        targetRightArmRot = Quaternion.Euler(-142f, 22f, -28f);
                        leftLegAngle = -48f;
                        rightLegAngle = 52f;
                        scarfPitch = 86f;
                    }
                    break;

                case CharacterActionState.Q21ExecutionDash:
                    targetBodyPitch = 42f;
                    targetBodyYaw = -22f;
                    bobOffset = 0.08f;
                    targetLeftArmRot = Quaternion.Euler(68f, 0f, 18f);
                    targetRightArmRot = Quaternion.Euler(-38f, -52f, -18f);
                    leftLegAngle = -48f;
                    rightLegAngle = 52f;
                    scarfPitch = 88f;
                    isAttackSwingEmitting = true;
                    break;

                case CharacterActionState.Q22DragonBreath:
                    // Hovering mid-air leaning forward to breathe giant dragon flame downward!
                    targetBodyPitch = 28f;
                    bobOffset = 0.10f;
                    targetLeftArmRot = Quaternion.Euler(24f, 0f, 58f);
                    targetRightArmRot = Quaternion.Euler(24f, 0f, -58f);
                    leftLegAngle = 24f;
                    rightLegAngle = -14f;
                    scarfPitch = 84f;
                    break;

                case CharacterActionState.DragonFormIntro3s:
                    // Hovering transformation burst pose during Q1 3s cutscene
                    targetBodyPitch = -14f;
                    bobOffset = 0.42f + Mathf.Sin(Time.time * 7f) * 0.06f;
                    targetLeftArmRot = Quaternion.Euler(-22f, 0f, 68f);
                    targetRightArmRot = Quaternion.Euler(-22f, 0f, -68f);
                    leftLegAngle = 14f;
                    rightLegAngle = -14f;
                    scarfPitch = 78f;
                    break;

                case CharacterActionState.SprintFlyingKick:
                    // Dynamic forward-lunging flying kick pose (right leg extended forward, left tucked)
                    targetBodyPitch = -14f;
                    targetBodyYaw = -16f;
                    bobOffset = 0.24f;
                    targetLeftArmRot = Quaternion.Euler(46f, 0f, 22f);
                    targetRightArmRot = Quaternion.Euler(-48f, -18f, -18f);
                    leftLegAngle = 48f;
                    rightLegAngle = -84f;
                    scarfPitch = 82f;
                    break;

                case CharacterActionState.SkillE2DragonCombo:
                    if (controller.IsSkillE2Slamming)
                    {
                        targetBodyPitch = 34f;
                        targetBodyYaw = -26f;
                        bobOffset = -0.10f;
                        targetLeftArmRot = Quaternion.Euler(44f, 22f, 24f);
                        targetRightArmRot = Quaternion.Euler(48f, -38f, -24f);
                        leftLegAngle = -35f;
                        rightLegAngle = 35f;
                        scarfPitch = 86f;
                    }
                    else
                    {
                        targetBodyPitch = -26f;
                        targetBodyYaw = 32f;
                        bobOffset = 0.35f;
                        targetLeftArmRot = Quaternion.Euler(-132f, 20f, 18f);
                        targetRightArmRot = Quaternion.Euler(-166f, -24f, -18f);
                        leftLegAngle = 28f;
                        rightLegAngle = -42f;
                        scarfPitch = 48f;
                    }
                    isAttackSwingEmitting = true;
                    break;

                case CharacterActionState.SkillECast:
                    targetBodyPitch = 18f;
                    targetBodyYaw = -22f;
                    bobOffset = -0.04f;
                    targetLeftArmRot = Quaternion.Euler(-68f, 48f, 26f);
                    targetRightArmRot = Quaternion.Euler(-68f, -48f, -26f);
                    leftLegAngle = -20f;
                    rightLegAngle = 24f;
                    scarfPitch = 74f;
                    isAttackSwingEmitting = true;
                    break;

                case CharacterActionState.PlungeAttack:
                    if (controller.IsGrounded)
                    {
                        targetBodyPitch = 28f;
                        bobOffset = -0.22f;
                        targetLeftArmRot = Quaternion.Euler(-25f, 0f, 8f);
                        targetRightArmRot = Quaternion.Euler(48f, 0f, -8f);
                        leftLegAngle = -45f;
                        rightLegAngle = 35f;
                        scarfPitch = 30f;
                    }
                    else
                    {
                        targetBodyPitch = 18f;
                        targetLeftArmRot = Quaternion.Euler(-140f, 0f, 8f);
                        targetRightArmRot = Quaternion.Euler(-140f, 0f, -8f);
                        leftLegAngle = 18f;
                        rightLegAngle = -18f;
                        scarfPitch = 86f;
                    }
                    break;
            }

            UpdateAttackHandEffects(isAttackSwingEmitting, controller.CurrentComboStage >= controller.MaxComboStageCountSafe(), showChargeOrb, chargeOrbWorldSize);

            float yawSpin = 0f;
            if (_doubleJumpSpinRemaining > 0f)
            {
                float step = Mathf.Min(_doubleJumpSpinRemaining, dt * 1440f);
                _doubleJumpSpinRemaining -= step;
                yawSpin = 360f - _doubleJumpSpinRemaining;
            }

            // Character-only slow-motion blend rate during 1.0s Perfect Dodge, fast crisp blend during Normal Attack
            float charTimeScale = controller.CharacterMotionTimeScale;
            float blendRate = state == CharacterActionState.NormalAttack ? 34f
                            : state == CharacterActionState.PerfectDodge ? 18f * charTimeScale
                            : 18f;
            float lerpT = 1f - Mathf.Exp(-blendRate * dt);
            visualRoot.localPosition = Vector3.Lerp(visualRoot.localPosition, _baseRootLocalPos + Vector3.up * bobOffset, lerpT);

            if (_doubleJumpSpinRemaining > 0f)
            {
                visualRoot.localRotation = Quaternion.Euler(targetBodyPitch, yawSpin, 0f);
            }
            else
            {
                visualRoot.localRotation = Quaternion.Slerp(visualRoot.localRotation, Quaternion.Euler(targetBodyPitch, targetBodyYaw, 0f), lerpT);
            }

            if (leftArmPivot != null)
                leftArmPivot.localRotation = Quaternion.Slerp(leftArmPivot.localRotation, targetLeftArmRot, lerpT);
            if (rightArmPivot != null)
                rightArmPivot.localRotation = Quaternion.Slerp(rightArmPivot.localRotation, targetRightArmRot, lerpT);
            if (leftLegPivot != null)
                leftLegPivot.localRotation = Quaternion.Slerp(leftLegPivot.localRotation, Quaternion.Euler(leftLegAngle, 0f, 0f), lerpT);
            if (rightLegPivot != null)
                rightLegPivot.localRotation = Quaternion.Slerp(rightLegPivot.localRotation, Quaternion.Euler(rightLegAngle, 0f, 0f), lerpT);
            if (scarfPivot != null)
                scarfPivot.localRotation = Quaternion.Slerp(scarfPivot.localRotation, Quaternion.Euler(scarfPitch, 0f, 0f), lerpT);
        }

        private void ApplyRunningLegsAndArms(
            float dt,
            bool enhanced,
            bool fast,
            out float bodyPitch,
            out float bobOffset,
            out float leftLegAngle,
            out float rightLegAngle,
            out Quaternion leftArmRot,
            out Quaternion rightArmRot,
            out float scarfPitch)
        {
            float freq = enhanced ? 20f : fast ? 13.5f : 10.5f;
            float swing = enhanced ? 58f : fast ? 42f : 32f;
            _runCycle += dt * freq;

            bodyPitch = enhanced ? 22f : fast ? 13f : 7f;
            bobOffset = Mathf.Abs(Mathf.Sin(_runCycle)) * (enhanced ? 0.07f : 0.04f);
            leftLegAngle = Mathf.Sin(_runCycle) * swing;
            rightLegAngle = -leftLegAngle;
            leftArmRot = Quaternion.Euler(-leftLegAngle * 0.85f, 0f, 6f);
            rightArmRot = Quaternion.Euler(-rightLegAngle * 0.85f, 0f, -6f);
            scarfPitch = enhanced ? 72f : fast ? 48f : 32f;
        }

        private static void ComputeNormalAttackPose(
            int stage,
            int maxStage,
            NormalAttackSubPhase subPhase,
            float p,
            ref float bodyPitch,
            ref float bodyYaw,
            ref float bobOffset,
            ref Quaternion leftArmRot,
            out Quaternion rightArmRot,
            ref float scarfPitch,
            out bool emitSlashTrail,
            out bool showChargeOrb,
            out float chargeOrbSize)
        {
            emitSlashTrail = false;
            showChargeOrb = false;
            chargeOrbSize = 0.1f;

            bool isFinisher = stage >= maxStage;

            if (!isFinisher)
            {
                // Stages 1-4: identical crisp Minecraft-style right-arm chop swing
                Quaternion raisedPose = Quaternion.Euler(-126f, -12f, -18f);
                Quaternion choppedPose = Quaternion.Euler(-20f, -34f, 14f);
                Quaternion neutralPose = Quaternion.Euler(-8f, 0f, -6f);

                switch (subPhase)
                {
                    case NormalAttackSubPhase.Windup:
                        rightArmRot = Quaternion.Slerp(neutralPose, raisedPose, p);
                        bodyYaw = Mathf.Lerp(0f, 10f, p);
                        break;

                    case NormalAttackSubPhase.Swing:
                        float eased = 1f - Mathf.Pow(1f - p, 2.6f);
                        rightArmRot = Quaternion.Slerp(raisedPose, choppedPose, eased);
                        bodyYaw = Mathf.Lerp(10f, -12f, eased);
                        bodyPitch += Mathf.Lerp(0f, 7f, eased);
                        emitSlashTrail = true;
                        break;

                    default:
                        rightArmRot = Quaternion.Slerp(choppedPose, neutralPose, p);
                        bodyYaw = Mathf.Lerp(-12f, 0f, p);
                        break;
                }
            }
            else
            {
                // Stage 5: longer charge-up windup -> explosive heavy swing -> extended follow-through recovery
                Quaternion chargePose = Quaternion.Euler(-156f, 24f, -32f);
                Quaternion heavyFinishPose = Quaternion.Euler(20f, -46f, 18f);
                Quaternion neutralPose = Quaternion.Euler(0f, 0f, -6f);

                switch (subPhase)
                {
                    case NormalAttackSubPhase.Windup:
                        float chargeEase = 1f - Mathf.Pow(1f - p, 2f);
                        float tremor = Mathf.Sin(Time.time * 58f) * 3.0f * p;
                        rightArmRot = Quaternion.Slerp(neutralPose, chargePose, chargeEase) * Quaternion.Euler(tremor, 0f, tremor);
                        leftArmRot = Quaternion.Slerp(leftArmRot, Quaternion.Euler(-48f, 18f, 16f), chargeEase);
                        bodyYaw = Mathf.Lerp(0f, 28f, chargeEase);
                        bodyPitch = Mathf.Lerp(bodyPitch, -10f, chargeEase);
                        bobOffset -= 0.08f * chargeEase;
                        scarfPitch = Mathf.Lerp(scarfPitch, 36f, chargeEase);
                        showChargeOrb = true;
                        chargeOrbSize = Mathf.Lerp(0.06f, 0.25f, chargeEase);
                        break;

                    case NormalAttackSubPhase.Swing:
                        float smashEase = 1f - Mathf.Pow(1f - p, 3.2f);
                        rightArmRot = Quaternion.Slerp(chargePose, heavyFinishPose, smashEase);
                        leftArmRot = Quaternion.Euler(28f, 12f, 18f);
                        bodyYaw = Mathf.Lerp(28f, -24f, smashEase);
                        bodyPitch = Mathf.Lerp(-10f, 20f, smashEase);
                        bobOffset -= 0.06f;
                        scarfPitch = 68f;
                        emitSlashTrail = true;
                        break;

                    default:
                        // Hold heavy follow-through for the first 55% of recovery, then return smoothly
                        float returnT = p < 0.55f ? 0f : (p - 0.55f) / 0.45f;
                        rightArmRot = Quaternion.Slerp(heavyFinishPose, neutralPose, returnT);
                        leftArmRot = Quaternion.Slerp(Quaternion.Euler(28f, 12f, 18f), Quaternion.Euler(0f, 0f, 6f), returnT);
                        bodyYaw = Mathf.Lerp(-24f, 0f, returnT);
                        bodyPitch = Mathf.Lerp(20f, 0f, returnT);
                        bobOffset -= 0.06f * (1f - returnT);
                        break;
                }
            }
        }

        private void UpdateAttackHandEffects(bool emitTrail, bool isStage5, bool showOrb, float orbWorldSize)
        {
            if (_attackHandTrail != null)
            {
                _attackHandTrail.startWidth = isStage5 ? 0.28f : 0.14f;
                Gradient grad = new Gradient();
                if (isStage5)
                {
                    grad.SetKeys(
                        new[]
                        {
                            new GradientColorKey(new Color(1f, 0.88f, 0.32f), 0f),
                            new GradientColorKey(new Color(0.95f, 0.18f, 0.26f), 1f)
                        },
                        new[]
                        {
                            new GradientAlphaKey(0.95f, 0f),
                            new GradientAlphaKey(0f, 1f)
                        });
                }
                else
                {
                    grad.SetKeys(
                        new[]
                        {
                            new GradientColorKey(new Color(0.92f, 0.97f, 1f), 0f),
                            new GradientColorKey(new Color(0.45f, 0.85f, 1f), 1f)
                        },
                        new[]
                        {
                            new GradientAlphaKey(0.80f, 0f),
                            new GradientAlphaKey(0f, 1f)
                        });
                }
                _attackHandTrail.colorGradient = grad;
                _attackHandTrail.emitting = emitTrail;
            }

            if (_stage5ChargeOrb != null)
            {
                if (_stage5ChargeOrb.activeSelf != showOrb)
                {
                    _stage5ChargeOrb.SetActive(showOrb);
                }
                if (showOrb)
                {
                    Vector3 parentLossy = _stage5ChargeOrb.transform.parent != null
                        ? _stage5ChargeOrb.transform.parent.lossyScale
                        : Vector3.one;
                    _stage5ChargeOrb.transform.localScale = new Vector3(
                        orbWorldSize / Mathf.Max(0.02f, parentLossy.x),
                        orbWorldSize / Mathf.Max(0.02f, parentLossy.y),
                        orbWorldSize / Mathf.Max(0.02f, parentLossy.z));
                }
            }
        }

        private void HandleNormalAttackSwing(int stage)
        {
            if (controller != null && stage >= controller.MaxComboStageCountSafe())
            {
                StartCoroutine(SpawnStage5SlashWaveRoutine());
            }
        }

        private IEnumerator SpawnStage5SlashWaveRoutine()
        {
            Transform root = controller != null ? controller.transform : transform;
            Vector3 startPos = root.position + Vector3.up * 1.05f + root.forward * 0.65f;
            Vector3 forward = root.forward;

            GameObject wave = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wave.name = "VFX_Stage5SlashWave";
            Destroy(wave.GetComponent<Collider>());

            Material mat = CreateUnlitVfxMaterial(new Color(1f, 0.72f, 0.24f, 0.90f));
            wave.GetComponent<MeshRenderer>().sharedMaterial = mat;

            const float duration = 0.22f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = 1f - Mathf.Pow(1f - t, 2.5f);

                wave.transform.position = startPos + forward * (eased * 1.9f);
                wave.transform.rotation = Quaternion.LookRotation(forward, Vector3.up) * Quaternion.Euler(0f, 0f, -24f);
                wave.transform.localScale = new Vector3(Mathf.Lerp(0.7f, 1.95f, eased), 0.06f * (1f - t * 0.5f), 0.34f);

                Color c = mat.color;
                c.a = 0.90f * (1f - t);
                mat.color = c;
                yield return null;
            }

            Destroy(wave);
            Destroy(mat);
        }

        private void UpdateCapeBadgeVisibility()
        {
            if (controller == null) return;

            bool showDragon2 = controller.IsInDragonForm || controller.IsInDragonIntro3s || controller.IsInQ22BreathCutscene;
            bool showShallow1 = !showDragon2 && controller.IsEnhanced1;

            if (capeBadge1 != null && capeBadge1.activeSelf != showShallow1)
            {
                capeBadge1.SetActive(showShallow1);
            }
            if (capeBadge2 != null && capeBadge2.activeSelf != showDragon2)
            {
                capeBadge2.SetActive(showDragon2);
            }
            if (dragonWingsRoot != null)
            {
                if (dragonWingsRoot.activeSelf != showDragon2)
                {
                    dragonWingsRoot.SetActive(showDragon2);
                }
                if (showDragon2)
                {
                    float flap = 1f + 0.08f * Mathf.Sin(Time.time * 8f);
                    dragonWingsRoot.transform.localScale = new Vector3(flap, 1f, 1f);
                }
            }
        }

        private void HandleDragonIntroBurst()
        {
            Transform root = controller != null ? controller.transform : transform;
            StartCoroutine(SpawnExpandingDiscRoutine(
                root.position + Vector3.up * 1.1f,
                0.5f,
                4.8f,
                0.35f,
                new Color(1.00f, 0.22f, 0.62f, 0.88f)));
        }

        private void HandleQ21ExecutionSlash(Vector3 startPos, Vector3 dashDir)
        {
            StartCoroutine(SpawnQ21PierceBeamRoutine(startPos + Vector3.up * 1.05f, dashDir));
        }

        private IEnumerator SpawnQ21PierceBeamRoutine(Vector3 startPos, Vector3 dir)
        {
            GameObject streak = GameObject.CreatePrimitive(PrimitiveType.Cube);
            streak.name = "VFX_Q21ExecutionStreak";
            Destroy(streak.GetComponent<Collider>());

            Material mat = CreateUnlitVfxMaterial(new Color(1.00f, 0.22f, 0.64f, 0.95f));
            streak.GetComponent<MeshRenderer>().sharedMaterial = mat;

            const float duration = 0.24f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                streak.transform.position = startPos + dir * 2.8f;
                streak.transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
                streak.transform.localScale = new Vector3(0.28f * (1f - t * 0.5f), 0.16f * (1f - t * 0.6f), 6.2f);

                Color c = mat.color;
                c.a = 0.95f * (1f - t);
                mat.color = c;
                yield return null;
            }

            Destroy(streak);
            Destroy(mat);
        }

        private void HandleQ22DragonBreathFire(Vector3 mouthOrigin, Vector3 forward)
        {
            StartCoroutine(SpawnQ22DownwardBreathRoutine(mouthOrigin, forward));
        }

        private IEnumerator SpawnQ22DownwardBreathRoutine(Vector3 mouthOrigin, Vector3 forward)
        {
            // Giant angled crimson-pink plasma beam shooting from airborne mouth downward onto ground target zone
            Vector3 groundImpact = new Vector3(mouthOrigin.x, 0.08f, mouthOrigin.z) + forward * 4.4f;
            Vector3 beamVec = groundImpact - mouthOrigin;
            float beamLen = beamVec.magnitude;
            Vector3 beamCenter = (mouthOrigin + groundImpact) * 0.5f;

            GameObject outerBeam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            GameObject coreBeam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            GameObject groundPool = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            outerBeam.name = "VFX_Q22DragonBreathOuter";
            coreBeam.name = "VFX_Q22DragonBreathCore";
            groundPool.name = "VFX_Q22DragonBreathPool";
            Destroy(outerBeam.GetComponent<Collider>());
            Destroy(coreBeam.GetComponent<Collider>());
            Destroy(groundPool.GetComponent<Collider>());

            Material outerMat = CreateUnlitVfxMaterial(new Color(1.00f, 0.18f, 0.56f, 0.80f));
            Material coreMat = CreateUnlitVfxMaterial(new Color(1.00f, 0.88f, 0.42f, 0.96f));
            Material poolMat = CreateUnlitVfxMaterial(new Color(1.00f, 0.24f, 0.32f, 0.82f));
            outerBeam.GetComponent<MeshRenderer>().sharedMaterial = outerMat;
            coreBeam.GetComponent<MeshRenderer>().sharedMaterial = coreMat;
            groundPool.GetComponent<MeshRenderer>().sharedMaterial = poolMat;

            Quaternion beamRot = Quaternion.FromToRotation(Vector3.up, beamVec.normalized);
            outerBeam.transform.position = beamCenter;
            outerBeam.transform.rotation = beamRot;
            coreBeam.transform.position = beamCenter;
            coreBeam.transform.rotation = beamRot;
            groundPool.transform.position = groundImpact;

            const float duration = 0.78f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float fade = t < 0.75f ? 1f : (1f - (t - 0.75f) / 0.25f);
                float pulse = 1f + 0.14f * Mathf.Sin(Time.time * 36f);

                outerBeam.transform.localScale = new Vector3(1.65f * pulse * fade, beamLen * 0.5f, 1.65f * pulse * fade);
                coreBeam.transform.localScale = new Vector3(0.72f * pulse * fade, beamLen * 0.5f, 0.72f * pulse * fade);
                float poolRad = Mathf.Lerp(1.8f, 5.4f, Mathf.Clamp01(t * 2.2f)) * pulse;
                groundPool.transform.localScale = new Vector3(poolRad, 0.08f, poolRad * 1.25f);

                Color oc = outerMat.color; oc.a = 0.80f * fade; outerMat.color = oc;
                Color cc = coreMat.color; cc.a = 0.96f * fade; coreMat.color = cc;
                Color pc = poolMat.color; pc.a = 0.82f * fade; poolMat.color = pc;
                yield return null;
            }

            Destroy(outerBeam);
            Destroy(coreBeam);
            Destroy(groundPool);
            Destroy(outerMat);
            Destroy(coreMat);
            Destroy(poolMat);
        }

        private void HandleDoubleJump(Vector3 worldPos)
        {
            _doubleJumpSpinRemaining = 360f;
            StartCoroutine(SpawnExpandingDiscRoutine(
                worldPos + Vector3.up * 0.08f,
                0.35f,
                1.85f,
                0.22f,
                new Color(0.45f, 0.92f, 1f, 0.85f)));
        }

        private void HandlePerfectDodgeTriggered()
        {
            _perfectDodgeGhostTimer = 0.02f;
        }

        private void HandlePerfectCounterStrike()
        {
            StartCoroutine(SpawnCounterCrossSlashRoutine());
        }

        private void HandleFlyingKickStrike()
        {
            Transform root = controller != null ? controller.transform : transform;
            Vector3 impactPos = root.position + Vector3.up * 0.95f + root.forward * 0.95f;
            StartCoroutine(SpawnExpandingDiscRoutine(
                impactPos,
                0.28f,
                2.05f,
                0.22f,
                new Color(0.95f, 0.36f, 0.96f, 0.88f)));
        }

        private void UpdateShallowDragonVisualTier(float dt, CharacterActionState state)
        {
            bool isFullDragon = controller != null && (controller.IsInDragonForm || controller.IsInDragonIntro3s);
            bool isShallow = !isFullDragon && controller != null && controller.IsEnhanced1;

            if (_visorRuntimeMat != null)
            {
                Color targetCol = isFullDragon ? new Color(1.00f, 0.16f, 0.42f, 1f)
                                : isShallow ? new Color(0.96f, 0.38f, 1.00f, 1f)
                                : new Color(0.20f, 0.82f, 0.98f, 1f);
                float em = isFullDragon ? 3.5f : (isShallow ? 2.6f : 0.85f);
                _visorRuntimeMat.color = targetCol;
                _visorRuntimeMat.SetColor("_EmissionColor", targetCol * em);
            }

            bool usePinkPurpleTrail = isShallow || isFullDragon;
            if (dashTrails != null && _lastTrailWasShallowDragon != usePinkPurpleTrail)
            {
                _lastTrailWasShallowDragon = usePinkPurpleTrail;
                Gradient grad = new Gradient();
                if (usePinkPurpleTrail)
                {
                    grad.SetKeys(
                        new[]
                        {
                            new GradientColorKey(new Color(1.00f, 0.42f, 0.96f), 0f),
                            new GradientColorKey(new Color(0.58f, 0.16f, 0.95f), 1f)
                        },
                        new[]
                        {
                            new GradientAlphaKey(0.90f, 0f),
                            new GradientAlphaKey(0.0f, 1f)
                        });
                }
                else
                {
                    grad.SetKeys(
                        new[]
                        {
                            new GradientColorKey(new Color(1f, 0.25f, 0.35f), 0f),
                            new GradientColorKey(new Color(0.85f, 0.1f, 0.25f), 1f)
                        },
                        new[]
                        {
                            new GradientAlphaKey(0.85f, 0f),
                            new GradientAlphaKey(0.0f, 1f)
                        });
                }

                for (int i = 0; i < dashTrails.Length; i++)
                {
                    if (dashTrails[i] != null) dashTrails[i].colorGradient = grad;
                }
            }

            // Spawn subtle pink-purple speed afterimages during Shallow Dragon sprint / flying kick
            if (isShallow && (state == CharacterActionState.EnhancedRun || state == CharacterActionState.SprintFlyingKick || state == CharacterActionState.DashForward))
            {
                _shallowDragonGhostTimer -= dt;
                if (_shallowDragonGhostTimer <= 0f)
                {
                    _shallowDragonGhostTimer = 0.14f;
                    StartCoroutine(SpawnColoredAfterimageRoutine(new Color(0.92f, 0.34f, 0.98f, 0.42f), 0.24f));
                }
            }
        }

        private IEnumerator SpawnColoredAfterimageRoutine(Color tint, float duration)
        {
            if (torso == null) yield break;

            GameObject ghost = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            ghost.name = "VFX_ShallowDragonAfterimage";
            Destroy(ghost.GetComponent<Collider>());

            ghost.transform.position = torso.position;
            ghost.transform.rotation = torso.rotation;
            ghost.transform.localScale = new Vector3(0.42f, 0.56f, 0.28f);

            Material ghostMat = CreateUnlitVfxMaterial(tint);
            ghost.GetComponent<MeshRenderer>().sharedMaterial = ghostMat;

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                Color c = tint;
                c.a = tint.a * (1f - t);
                ghostMat.color = c;
                yield return null;
            }

            Destroy(ghost);
            Destroy(ghostMat);
        }

        private void HandleChargeStrikeUppercut()
        {
            Transform root = controller != null ? controller.transform : transform;
            StartCoroutine(SpawnUppercutArcRoutine(root.position + root.forward * 0.9f, root.forward));
        }

        private IEnumerator SpawnUppercutArcRoutine(Vector3 basePos, Vector3 forward)
        {
            GameObject blade = GameObject.CreatePrimitive(PrimitiveType.Cube);
            blade.name = "VFX_UppercutLaunchArc";
            Destroy(blade.GetComponent<Collider>());

            Material mat = CreateUnlitVfxMaterial(new Color(0.98f, 0.38f, 1.00f, 0.94f));
            blade.GetComponent<MeshRenderer>().sharedMaterial = mat;

            const float duration = 0.26f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = 1f - Mathf.Pow(1f - t, 3f);

                blade.transform.position = basePos + Vector3.up * Mathf.Lerp(0.35f, 2.45f, eased) + forward * (eased * 0.45f);
                blade.transform.rotation = Quaternion.LookRotation(forward, Vector3.up) * Quaternion.Euler(Mathf.Lerp(-18f, -68f, eased), 0f, 14f);
                blade.transform.localScale = new Vector3(0.18f, Mathf.Lerp(0.7f, 2.3f, eased), 0.72f * (1f - t * 0.4f));

                Color c = mat.color;
                c.a = 0.94f * (1f - t);
                mat.color = c;
                yield return null;
            }

            Destroy(blade);
            Destroy(mat);
        }

        private void HandleSkillECast(bool triggeredAirSlam)
        {
            StartCoroutine(SpawnSkillEBurstRoutine(triggeredAirSlam));
        }

        private void HandleSkillE2Phase(int phase)
        {
            Transform root = controller != null ? controller.transform : transform;
            if (phase == 1)
            {
                StartCoroutine(SpawnUppercutArcRoutine(root.position + root.forward * 1.1f, root.forward));
            }
            else
            {
                StartCoroutine(SpawnSkillEBurstRoutine(true));
                StartCoroutine(SpawnPlungeShockwaveRoutine(new Vector3(root.position.x, 0.03f, root.position.z) + root.forward * 1.6f));
            }
        }

        private IEnumerator SpawnCounterCrossSlashRoutine()
        {
            Transform root = controller != null ? controller.transform : transform;
            Vector3 center = root.position + Vector3.up * 1.12f + root.forward * 1.15f;
            Quaternion baseRot = Quaternion.LookRotation(root.forward, Vector3.up);

            GameObject slashA = GameObject.CreatePrimitive(PrimitiveType.Cube);
            GameObject slashB = GameObject.CreatePrimitive(PrimitiveType.Cube);
            slashA.name = "VFX_PerfectCounterSlashA";
            slashB.name = "VFX_PerfectCounterSlashB";
            Destroy(slashA.GetComponent<Collider>());
            Destroy(slashB.GetComponent<Collider>());

            Material mat = CreateUnlitVfxMaterial(new Color(0.32f, 0.94f, 1.00f, 0.95f));
            slashA.GetComponent<MeshRenderer>().sharedMaterial = mat;
            slashB.GetComponent<MeshRenderer>().sharedMaterial = mat;

            const float duration = 0.22f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = 1f - Mathf.Pow(1f - t, 3f);

                float span = Mathf.Lerp(0.8f, 2.55f, eased);
                float thick = 0.08f * (1f - t * 0.65f);
                slashA.transform.position = center + root.forward * (eased * 0.45f);
                slashB.transform.position = slashA.transform.position;
                slashA.transform.rotation = baseRot * Quaternion.Euler(0f, 0f, 36f);
                slashB.transform.rotation = baseRot * Quaternion.Euler(0f, 0f, -36f);
                slashA.transform.localScale = new Vector3(span, thick, 0.36f);
                slashB.transform.localScale = new Vector3(span, thick, 0.36f);

                Color c = mat.color;
                c.a = 0.95f * (1f - t);
                mat.color = c;
                yield return null;
            }

            Destroy(slashA);
            Destroy(slashB);
            Destroy(mat);
        }

        private IEnumerator SpawnSkillEBurstRoutine(bool triggeredAirSlam)
        {
            Transform root = controller != null ? controller.transform : transform;
            Vector3 center = root.position + Vector3.up * 0.08f + root.forward * 1.45f;
            Vector3 fwd = root.forward;

            GameObject wave = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            wave.name = "VFX_SkillEBurst";
            Destroy(wave.GetComponent<Collider>());

            Color baseCol = triggeredAirSlam
                ? new Color(1.00f, 0.76f, 0.22f, 0.95f)
                : new Color(0.98f, 0.24f, 0.36f, 0.88f);
            Material mat = CreateUnlitVfxMaterial(baseCol);
            wave.GetComponent<MeshRenderer>().sharedMaterial = mat;

            const float duration = 0.28f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = 1f - Mathf.Pow(1f - t, 3f);

                float endWidth = triggeredAirSlam ? 4.8f : 3.3f;
                float width = Mathf.Lerp(1.0f, endWidth, eased);
                wave.transform.position = center + fwd * (eased * 0.45f);
                wave.transform.rotation = Quaternion.LookRotation(fwd, Vector3.up);
                wave.transform.localScale = new Vector3(width, 0.035f * (1f - t * 0.5f), width * 0.9f);

                Color c = mat.color;
                c.a = baseCol.a * (1f - t);
                mat.color = c;
                yield return null;
            }

            Destroy(wave);
            Destroy(mat);
        }

        private void HandlePlayerHit()
        {
            _hitFlashTimer = 0.22f;
            if (_hitFlashTimer > 0f && controller != null)
            {
                StartCoroutine(SpawnExpandingDiscRoutine(
                    controller.transform.position + Vector3.up * 0.95f,
                    0.2f,
                    0.95f,
                    0.18f,
                    new Color(1f, 0.22f, 0.22f, 0.75f)));
            }
        }

        private IEnumerator SpawnAfterimageGhostRoutine()
        {
            if (torso == null) yield break;

            GameObject ghost = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            ghost.name = "VFX_PerfectDodgeAfterimage";
            Destroy(ghost.GetComponent<Collider>());

            ghost.transform.position = torso.position;
            ghost.transform.rotation = torso.rotation;
            ghost.transform.localScale = new Vector3(0.42f, 0.56f, 0.28f);

            Material ghostMat = CreateUnlitVfxMaterial(new Color(0.32f, 0.86f, 1.00f, 0.52f));
            ghost.GetComponent<MeshRenderer>().sharedMaterial = ghostMat;

            const float duration = 0.38f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                Color c = ghostMat.color;
                c.a = 0.52f * (1f - t);
                ghostMat.color = c;
                yield return null;
            }

            Destroy(ghost);
            Destroy(ghostMat);
        }

        private void HandlePlungeImpact(Vector3 worldPos)
        {
            _doubleJumpSpinRemaining = 0f;
            Vector3 impactPos = new Vector3(worldPos.x, 0.03f, worldPos.z);
            StartCoroutine(SpawnPlungeShockwaveRoutine(impactPos));
        }

        private IEnumerator SpawnExpandingDiscRoutine(Vector3 center, float startRadius, float endRadius, float duration, Color baseColor)
        {
            GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "VFX_AirRing";
            Destroy(ring.GetComponent<Collider>());

            Material mat = CreateUnlitVfxMaterial(baseColor);
            ring.GetComponent<MeshRenderer>().sharedMaterial = mat;
            ring.transform.position = center;

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = 1f - Mathf.Pow(1f - t, 2.5f);
                float r = Mathf.Lerp(startRadius, endRadius, eased);
                ring.transform.localScale = new Vector3(r * 2f, 0.015f * (1f - t * 0.7f), r * 2f);

                Color c = baseColor;
                c.a = baseColor.a * (1f - t);
                mat.color = c;
                yield return null;
            }

            Destroy(ring);
            Destroy(mat);
        }

        private IEnumerator SpawnPlungeShockwaveRoutine(Vector3 center)
        {
            GameObject outerDisc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            outerDisc.name = "VFX_PlungeShockwave";
            Destroy(outerDisc.GetComponent<Collider>());

            Material discMat = CreateUnlitVfxMaterial(new Color(0.96f, 0.22f, 0.30f, 0.85f));
            outerDisc.GetComponent<MeshRenderer>().sharedMaterial = discMat;
            outerDisc.transform.position = center;

            const int shardCount = 8;
            GameObject[] shards = new GameObject[shardCount];
            Material shardMat = CreateUnlitVfxMaterial(new Color(1f, 0.78f, 0.28f, 0.95f));
            for (int i = 0; i < shardCount; i++)
            {
                GameObject shard = GameObject.CreatePrimitive(PrimitiveType.Cube);
                shard.name = "VFX_PlungeShard";
                Destroy(shard.GetComponent<Collider>());
                shard.GetComponent<MeshRenderer>().sharedMaterial = shardMat;
                shards[i] = shard;
            }

            const float duration = 0.38f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = 1f - Mathf.Pow(1f - t, 3f);

                float radius = Mathf.Lerp(0.4f, 4.6f, eased);
                outerDisc.transform.localScale = new Vector3(radius * 2f, 0.025f * (1f - t * 0.6f), radius * 2f);

                Color dc = discMat.color;
                dc.a = 0.82f * (1f - t);
                discMat.color = dc;

                Color sc = shardMat.color;
                sc.a = 0.95f * (1f - t);
                shardMat.color = sc;

                for (int i = 0; i < shardCount; i++)
                {
                    float angleRad = (i / (float)shardCount) * Mathf.PI * 2f;
                    Vector3 dir = new Vector3(Mathf.Cos(angleRad), 0f, Mathf.Sin(angleRad));
                    float dist = Mathf.Lerp(0.3f, 3.8f, eased);
                    float height = Mathf.Sin((1f - t) * Mathf.PI * 0.5f) * 0.55f;
                    shards[i].transform.position = center + dir * dist + Vector3.up * (height * 0.5f);
                    shards[i].transform.rotation = Quaternion.LookRotation(dir, Vector3.up) * Quaternion.Euler(-28f, 0f, 0f);
                    shards[i].transform.localScale = new Vector3(0.14f, height + 0.08f, 0.36f * (1f - t * 0.5f));
                }

                yield return null;
            }

            for (int i = 0; i < shardCount; i++)
            {
                if (shards[i] != null) Destroy(shards[i]);
            }
            Destroy(outerDisc);
            Destroy(discMat);
            Destroy(shardMat);
        }

        private static Material CreateUnlitVfxMaterial(Color color)
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Standard");
            Material mat = new Material(shader);
            mat.color = color;
            return mat;
        }

        private void SetTrailsEmitting(bool emitting)
        {
            if (dashTrails == null) return;
            for (int i = 0; i < dashTrails.Length; i++)
            {
                if (dashTrails[i] != null)
                {
                    dashTrails[i].emitting = emitting;
                }
            }
        }
    }

    internal static class ActionCharacterControllerExtensions
    {
        public static int MaxComboStageCountSafe(this ActionCharacterController c)
        {
            return c != null && c.maxComboStages > 0 ? c.maxComboStages : 5;
        }
    }
}
