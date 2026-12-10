using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Shal
{
    // Задача B11 (роль 4): добавляет в AC_Kasym анимации WalkSlow, Cry, Sleep, Fall.
    // Вызывается в конце Shal → Import Kasym Sprites. Повторный запуск ничего не дублирует.
    //   WalkSlow — когда параметр Slow = true (горе после жертвы, глубокий снег). Slow ставит PlayerController
    //   роли 1: animator.SetBool("Slow", speedMode != SpeedMode.Walk). Не по Speed: на телефоне Speed
    //   зависит от наклона стика, и слабый наклон включал бы «грустную» походку (ревью роли 3, PR #46);
    //   Cry, Sleep, Fall — по GameEvents.KasymAction("Cry" / "Sleep" / "Fall"), см. KasymActions;
    //   из Sleep и Fall Касым встаёт по триггеру Stand.
    public static class KasymAnimatorSetup
    {
        private const string ControllerPath = "Assets/_Project/Animations/Characters/AC_Kasym.controller";
        private const string AnimFolder = "Assets/_Project/Animations/Characters/";
        private const string Slow = "Slow";

        public static void AddB11States()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller == null)
            {
                Debug.LogWarning("Касым B11: нет " + ControllerPath);
                return;
            }

            foreach (string trigger in new[] { "Cry", "Sleep", "Fall", "Stand" })
            {
                if (controller.parameters.All(p => p.name != trigger))
                {
                    controller.AddParameter(trigger, AnimatorControllerParameterType.Trigger);
                }
            }
            if (controller.parameters.All(p => p.name != Slow))
            {
                controller.AddParameter(Slow, AnimatorControllerParameterType.Bool);
            }

            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            AnimatorState idle = Find(machine, "Idle");
            AnimatorState walk = Find(machine, "Walk");
            if (idle == null || walk == null)
            {
                Debug.LogWarning("Касым B11: в AC_Kasym нет состояний Idle / Walk");
                return;
            }

            AddWalkSlow(controller, machine, idle, walk);

            // Плач: два круга клипа (≈ 2 с), потом сам возвращается в Idle.
            AnimatorState cry = OneShot(machine, "Cry", "Cry");
            if (cry != null && cry.transitions.Length == 0)
            {
                AnimatorStateTransition back = cry.AddTransition(idle);
                back.hasExitTime = true;
                back.exitTime = 2f;
                back.duration = 0f;
            }

            // Сон и падение: Касым лежит, пока не придёт Stand.
            foreach (string name in new[] { "Sleep", "Fall" })
            {
                AnimatorState lying = OneShot(machine, name, name);
                if (lying != null && lying.transitions.Length == 0)
                {
                    AnimatorStateTransition stand = lying.AddTransition(idle);
                    stand.hasExitTime = false;
                    stand.duration = 0f;
                    stand.AddCondition(AnimatorConditionMode.If, 0f, "Stand");
                }
            }

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            Debug.Log("Касым B11: AC_Kasym — WalkSlow, Cry, Sleep, Fall готовы.");
        }

        // Состояние с одним клипом, в которое можно попасть из любого (Any State) по триггеру.
        private static AnimatorState OneShot(AnimatorStateMachine machine, string name, string trigger)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(AnimFolder + "ANM_Kasym_" + name + ".anim");
            if (clip == null)
            {
                Debug.LogWarning("Касым B11: нет клипа ANM_Kasym_" + name);
                return null;
            }

            AnimatorState state = Find(machine, name);
            if (state == null)
            {
                state = machine.AddState(name);
                AnimatorStateTransition enter = machine.AddAnyStateTransition(state);
                enter.hasExitTime = false;
                enter.duration = 0f;
                enter.canTransitionToSelf = false;
                enter.AddCondition(AnimatorConditionMode.If, 0f, trigger);
            }
            state.motion = clip;
            return state;
        }

        // Медленная ходьба — копия дерева Walk (4 направления) с клипами WalkSlow.
        private static void AddWalkSlow(AnimatorController controller, AnimatorStateMachine machine,
            AnimatorState idle, AnimatorState walk)
        {
            AnimatorState slow = Find(machine, "WalkSlow");
            if (slow != null)
            {
                // Состояние уже есть (прошлый запуск): только переключаем переходы Walk ↔ WalkSlow на Slow.
                WireSlow(walk, slow);
                return;
            }
            if (!(walk.motion is BlendTree walkTree))
            {
                return;
            }

            var tree = new BlendTree
            {
                name = "WalkSlow",
                blendType = walkTree.blendType,
                blendParameter = walkTree.blendParameter,
                blendParameterY = walkTree.blendParameterY,
                useAutomaticThresholds = false,
                hideFlags = HideFlags.HideInHierarchy
            };
            AssetDatabase.AddObjectToAsset(tree, controller);
            foreach (ChildMotion child in walkTree.children)
            {
                string slowName = child.motion.name.Replace("_Walk_", "_WalkSlow_");
                var slowClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(AnimFolder + slowName + ".anim");
                if (slowClip == null)
                {
                    Debug.LogWarning("Касым B11: нет клипа " + slowName + " — WalkSlow не добавлен");
                    Object.DestroyImmediate(tree, true);
                    return;
                }
                tree.AddChild(slowClip, child.position);
            }

            slow = machine.AddState("WalkSlow");
            slow.motion = tree;

            WireSlow(walk, slow);
            Quick(slow.AddTransition(idle)).AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");

            // Взмах, уклон и урон работают и при медленной ходьбе — как у Walk.
            foreach (AnimatorStateTransition t in walk.transitions)
            {
                if (t.destinationState == null || t.destinationState == idle || t.destinationState == slow)
                {
                    continue;
                }
                AnimatorStateTransition copy = slow.AddTransition(t.destinationState);
                copy.hasExitTime = t.hasExitTime;
                copy.exitTime = t.exitTime;
                copy.duration = t.duration;
                foreach (AnimatorCondition c in t.conditions)
                {
                    copy.AddCondition(c.mode, c.threshold, c.parameter);
                }
            }
        }

        // Проверка в Play (и показ на защите): команды Касыму без прохождения уровня.
        [MenuItem("Shal/Role 4/Kasym test (Play mode)/Cry")] private static void TestCry() => GameEvents.KasymAction("Cry");
        [MenuItem("Shal/Role 4/Kasym test (Play mode)/Sleep")] private static void TestSleep() => GameEvents.KasymAction("Sleep");
        [MenuItem("Shal/Role 4/Kasym test (Play mode)/Fall")] private static void TestFall() => GameEvents.KasymAction("Fall");
        [MenuItem("Shal/Role 4/Kasym test (Play mode)/Stand")] private static void TestStand() => GameEvents.KasymAction("Stand");
        [MenuItem("Shal/Role 4/Kasym test (Play mode)/Slow walk on")] private static void SlowOn() => SetMode(SpeedMode.Sorrow);
        [MenuItem("Shal/Role 4/Kasym test (Play mode)/Slow walk off")] private static void SlowOff() => SetMode(SpeedMode.Walk);

        [MenuItem("Shal/Role 4/Kasym test (Play mode)/Cry", true)]
        [MenuItem("Shal/Role 4/Kasym test (Play mode)/Sleep", true)]
        [MenuItem("Shal/Role 4/Kasym test (Play mode)/Fall", true)]
        [MenuItem("Shal/Role 4/Kasym test (Play mode)/Stand", true)]
        [MenuItem("Shal/Role 4/Kasym test (Play mode)/Slow walk on", true)]
        [MenuItem("Shal/Role 4/Kasym test (Play mode)/Slow walk off", true)]
        private static bool InPlay() => Application.isPlaying;

        private static void SetMode(SpeedMode mode)
        {
            PlayerController player = Object.FindAnyObjectByType<PlayerController>();
            if (player != null)
            {
                player.SetSpeedMode(mode);
                // Пока PlayerController (роль 1) сам не ставит Slow — ставим здесь, только для проверки.
                player.GetComponent<Animator>().SetBool(Slow, mode != SpeedMode.Walk);
            }
        }

        // Walk → WalkSlow, когда Slow = true; обратно — когда false. Старые переходы между ними удаляем.
        private static void WireSlow(AnimatorState walk, AnimatorState slow)
        {
            foreach (AnimatorStateTransition t in walk.transitions.Where(t => t.destinationState == slow).ToArray())
            {
                walk.RemoveTransition(t);
            }
            foreach (AnimatorStateTransition t in slow.transitions.Where(t => t.destinationState == walk).ToArray())
            {
                slow.RemoveTransition(t);
            }
            Quick(walk.AddTransition(slow)).AddCondition(AnimatorConditionMode.If, 0f, Slow);
            Quick(slow.AddTransition(walk)).AddCondition(AnimatorConditionMode.IfNot, 0f, Slow);
        }

        private static AnimatorStateTransition Quick(AnimatorStateTransition t)
        {
            t.hasExitTime = false;
            t.duration = 0f;
            return t;
        }

        private static AnimatorState Find(AnimatorStateMachine machine, string name) =>
            machine.states.Select(s => s.state).FirstOrDefault(s => s.name == name);
    }
}
