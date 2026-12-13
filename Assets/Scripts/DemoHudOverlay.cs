using UnityEngine;

namespace ActionDemo
{
    /// <summary>
    /// Clean top-left HUD overlay showing v5 combat controls and live telemetry
    /// (Perfect Dodge 0.2~0.7s window, Perfect Counter, Skill E 5s CD, Ultimate Q 100 energy / 10s CD,
    /// Boss HP/Toughness/Paralysis, and Enemy Distance).
    /// </summary>
    public class DemoHudOverlay : MonoBehaviour
    {
        public ActionCharacterController player;
        public ThirdPersonCamera cameraController;
        public bool showHud = true;

        private GUIStyle _boxStyle;
        private GUIStyle _titleStyle;
        private GUIStyle _labelStyle;
        private GUIStyle _stateStyle;
        private GUIStyle _accentStyle;
        private Texture2D _bgTex;

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.H))
            {
                showHud = !showHud;
            }
        }

        private void EnsureStyles()
        {
            if (_boxStyle != null) return;

            _bgTex = new Texture2D(1, 1);
            _bgTex.SetPixel(0, 0, new Color(0.06f, 0.08f, 0.12f, 0.82f));
            _bgTex.Apply();

            _boxStyle = new GUIStyle(GUI.skin.box)
            {
                normal = { background = _bgTex },
                padding = new RectOffset(14, 14, 10, 10)
            };

            _titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.96f, 0.35f, 0.42f, 1f) }
            };

            _labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                normal = { textColor = new Color(0.90f, 0.92f, 0.96f, 1f) }
            };

            _stateStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.45f, 0.88f, 1f, 1f) }
            };

            _accentStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(1.0f, 0.86f, 0.36f, 1f) }
            };
        }

        private void OnGUI()
        {
            if (!showHud) return;
            EnsureStyles();

            Rect panelRect = new Rect(16f, 16f, 468f, 368f);
            GUI.Box(panelRect, GUIContent.none, _boxStyle);

            GUILayout.BeginArea(new Rect(panelRect.x + 14f, panelRect.y + 8f, panelRect.width - 28f, panelRect.height - 16f));
            GUILayout.Label("真红·改 重制战斗 Demo (完整闭环)", _titleStyle);
            GUILayout.Space(2f);
            GUILayout.Label("• 浅层龙化(强化1)：ASDW+长按右键(披风1/粉紫残影)，疾跑点左键→10m索敌飞踢", _labelStyle);
            GUILayout.Label("• 极限闪避双分支：红光0.2~0.7s右键 → 左键常规反击 / 右键二段闪+左键升龙挑飞", _labelStyle);
            GUILayout.Label("• E1 跃起下砸(5sCD)：命中浮空敌人狠砸回地追加高伤  |  敌人5普攻后1蓄力击飞重击", _labelStyle);
            GUILayout.Label("• Q1 完全龙化(强化2)：3s过场模拟(无敌/停敌/3段伤) → 13s倒计时(披风2/火焰翅)", _labelStyle);
            GUILayout.Label("• 龙化 E2 天降赤锋：A2/砸地攒R2满释放(无CD/上限5次)，挑飞+砸地并延长+0.5s!", _labelStyle);
            GUILayout.Label("• 龙化最后2s按Q：Q2.1(5m索敌1~3段穿梭) → 耗尽按Q或归零自动释放 Q2.2 跳起龙炎", _labelStyle);
            GUILayout.Label("• 左Alt/Esc：光标  |  H：显隐面板  |  敌人锁血≥1，5s不受击回满血", _labelStyle);

            if (player != null)
            {
                GUILayout.Space(4f);
                string modeTag = player.IsInDragonIntro3s ? $"【Q1过场模拟 {player.DragonIntroRemaining:F2}s】"
                               : player.IsInDragonForm ? $"【完全龙化·强化2 ({player.DragonFormTimeRemaining:F2}s)】"
                               : player.IsExecutingPerfectCounter ? "【极限反击 · 无敌!】"
                               : player.IsPerfectDodging ? "【极限闪避 · 左反击/右二段闪】"
                               : player.IsInHitstun ? $"【受击硬直 {player.HitstunRemaining:F2}s】"
                               : player.IsEnhanced1 ? "【浅层龙化·强化1】(2.5x速/4x跳)"
                               : player.IsFastRunning ? "【快跑 1.2x】"
                               : "【慢跑 1.0x】";
                GUILayout.Label($"状态: {modeTag}   动作: {FormatState(player)}",
                    (player.IsInDragonForm || player.IsInDragonIntro3s || player.IsExecutingPerfectCounter || player.IsPerfectDodging || player.IsEnhanced1) ? _accentStyle : _stateStyle);

                float enemyGap = player.GetSurfaceGapToEnemy();
                string gapText = float.IsInfinity(enemyGap) ? "无敌人" : $"{enemyGap:F2}m";
                string toughText = player.targetEnemy != null
                    ? $"{Mathf.CeilToInt(player.targetEnemy.CurrentToughness)}/{Mathf.RoundToInt(player.targetEnemy.MaxToughness)}"
                      + (player.targetEnemy.IsParalyzed ? " (瘫痪)" : "")
                    : "-";
                GUILayout.Label($"敌距: {gapText}  |  敌人韧性: {toughText}", _stateStyle);

                GUILayout.Label($"小技能[E]: {(player.IsSkillEReady ? "就绪" : player.SkillECooldownRemaining.ToString("F1") + "s")}  |  " +
                                $"大招[Q]: 能量 {Mathf.FloorToInt(player.CurrentUltEnergy)}/{Mathf.RoundToInt(player.MaxUltEnergy)} " +
                                $"{(player.UltQCooldownRemaining > 0f ? $"(CD {player.UltQCooldownRemaining:F1}s)" : player.IsUltQReadyToCast ? "[可释放!]" : "")}",
                    player.IsUltQReadyToCast ? _accentStyle : _stateStyle);

                string stamDetail = player.IsStaminaExhausted ? " [耗尽禁右键]"
                                  : player.IsStaminaRegenBlockedByDash ? $" [停回 {player.PostDashRegenCooldownRemaining:F2}s]"
                                  : "";
                GUILayout.Label($"体力: {Mathf.CeilToInt(player.CurrentStamina)}/{Mathf.RoundToInt(player.MaxStamina)}{stamDetail}  |  离地: {player.HeightAboveGround:F2}m", _stateStyle);
            }

            GUILayout.EndArea();
        }

        private static string FormatState(ActionCharacterController p)
        {
            switch (p.CurrentState)
            {
                case CharacterActionState.Idle: return "待机";
                case CharacterActionState.Jog: return "慢跑 (1.0x)";
                case CharacterActionState.FastRun: return "快跑 (1.2x)";
                case CharacterActionState.EnhancedRun: return "强化1疾驰 (2.5x)";
                case CharacterActionState.Jump: return "一段跳";
                case CharacterActionState.DoubleJump: return "二段跳";
                case CharacterActionState.Fall: return "腾空下落";
                case CharacterActionState.DashForward: return "向前突进";
                case CharacterActionState.DashBackward: return "向后突进";
                case CharacterActionState.PerfectDodge: return "极限闪避 (无敌)";
                case CharacterActionState.SecondStageDodge: return "二段闪避 (拉开身位)";
                case CharacterActionState.PerfectCounter: return "极限反击 (无敌)";
                case CharacterActionState.ChargeStrikeLaunch: return "冲锋瞬击·升龙挑飞!";
                case CharacterActionState.SprintFlyingKick: return "浅层龙化·冲锋飞踢!";
                case CharacterActionState.DragonFormIntro3s: return "Q1·沸血赤红过场!";
                case CharacterActionState.SkillECast: return "E1·空地重砸";
                case CharacterActionState.SkillE2DragonCombo: return "E2·天降赤锋 (+0.5s)!";
                case CharacterActionState.Q21ExecutionDash: return "Q2.1·赤红的处决!";
                case CharacterActionState.Q22DragonBreath: return "Q2.2·处决的龙炎!";
                case CharacterActionState.PlungeAttack: return p.IsEnhanced1 ? "强化1砸地攻击!" : "砸地攻击!";
                case CharacterActionState.NormalAttack: return $"普攻第 {p.CurrentComboStage} 段";
                case CharacterActionState.Hitstun: return "受击击退后摇";
                case CharacterActionState.KnockedAirborne: return "重击击飞!";
                default: return p.CurrentState.ToString();
            }
        }

        private void OnDestroy()
        {
            if (_bgTex != null)
            {
                Destroy(_bgTex);
            }
        }
    }
}
