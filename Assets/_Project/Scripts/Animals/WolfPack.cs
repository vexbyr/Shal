using System.Collections.Generic;
using UnityEngine;

namespace Shal
{
    // Стая волков: волки — дочерние объекты. Стая решает, кто и когда атакует,
    // поэтому одновременно нападает не больше одного волка.
    public class WolfPack : MonoBehaviour
    {
        [SerializeField] private BalanceConfig balance;
        [SerializeField] private Transform player;              // Касым
        // false — волки ждут вызова Hunt(). Чтобы они при этом стояли в засаде,
        // у каждого волка должна быть галочка Start Lurking.
        [SerializeField] private bool startHunting = true;
        [SerializeField] private bool logEvents;

        // Волки, которых можно послать сейчас, от лучшего к худшему.
        private readonly List<WolfAI> candidates = new List<WolfAI>();
        private WolfAI[] wolves = new WolfAI[0];
        private float pauseTimer;     // сколько секунд никто не атакует
        private bool inCutscene;

        public IReadOnlyList<WolfAI> Wolves => wolves;

        // Кто атакует сейчас. null — никто.
        public WolfAI Attacker
        {
            get
            {
                foreach (WolfAI wolf in wolves)
                {
                    if (wolf.isActiveAndEnabled && wolf.IsAttacking)
                    {
                        return wolf;
                    }
                }
                return null;
            }
        }

        private void OnEnable()
        {
            GameEvents.OnCutsceneStart += HandleCutsceneStart;
            GameEvents.OnCutsceneEnd += HandleCutsceneEnd;
        }

        private void OnDisable()
        {
            GameEvents.OnCutsceneStart -= HandleCutsceneStart;
            GameEvents.OnCutsceneEnd -= HandleCutsceneEnd;
        }

        private void Start()
        {
            wolves = GetComponentsInChildren<WolfAI>();
            foreach (WolfAI wolf in wolves)
            {
                wolf.AttackOnOwn = false; // атакой командует стая
                if (player != null)
                {
                    wolf.Player = player;
                }
            }

            if (startHunting)
            {
                Hunt();
            }
        }

        // Тот же шаг времени, что и у WolfAI.
        private void FixedUpdate()
        {
            // На паузе и в катсцене новых атак нет, таймер стоит.
            if (IsFrozen())
            {
                return;
            }

            // Пока кто-то атакует, пауза не идёт: она считается от конца атаки.
            if (Attacker != null)
            {
                pauseTimer = 0f;
                return;
            }

            if (pauseTimer < balance.packAttackPause)
            {
                pauseTimer += Time.fixedDeltaTime;
                return;
            }

            pauseTimer = 0f; // никто не смог — попробуем снова через паузу
            OrderNextAttack();
        }

        // Все волки из засады начинают охоту.
        public void Hunt()
        {
            AudioManager.Instance?.PlaySfx("SFX_Wolf_Howl");
            foreach (WolfAI wolf in wolves)
            {
                wolf.Hunt();
            }
        }

        // Приказываем лучшему волку. Не смог — следующему.
        private void OrderNextAttack()
        {
            CollectCandidates();
            foreach (WolfAI wolf in candidates)
            {
                if (wolf.OrderAttack())
                {
                    LogAttack(wolf);
                    return;
                }
            }
        }

        // Берём только кружащих (мёртвые сюда не попадают) и сортируем по расстоянию до добычи.
        private void CollectCandidates()
        {
            candidates.Clear();
            foreach (WolfAI wolf in wolves)
            {
                if (wolf.isActiveAndEnabled && wolf.State == WolfState.Circle)
                {
                    candidates.Add(wolf);
                }
            }
            candidates.Sort((a, b) => DistanceToPrey(a).CompareTo(DistanceToPrey(b)));
        }

        // Расстояние до ближайшей отставшей овцы. Отставших нет — до Касыма.
        private float DistanceToPrey(WolfAI wolf)
        {
            Vector2 position = wolf.transform.position;
            float best = float.PositiveInfinity;

            foreach (SheepAgent sheep in SheepAgent.All)
            {
                if (IsLagging(sheep))
                {
                    best = Mathf.Min(best, Vector2.Distance(position, sheep.transform.position));
                }
            }

            if (best < float.PositiveInfinity || wolf.Player == null)
            {
                return best;
            }
            return Vector2.Distance(position, wolf.Player.position);
        }

        private bool IsLagging(SheepAgent sheep) =>
            sheep.State != SheepState.Dead && sheep.Leader != null
            && sheep.DistanceToLeader > balance.sheepLostDistance;

        private void LogAttack(WolfAI wolf)
        {
            if (logEvents)
            {
                int number = System.Array.IndexOf(wolves, wolf) + 1;
                Debug.Log($"Стая: атакует волк {number}");
            }
        }

        private bool IsFrozen() =>
            inCutscene || (GameManager.Instance != null && GameManager.Instance.IsPaused);

        private void HandleCutsceneStart(string cutsceneId) => inCutscene = true;

        private void HandleCutsceneEnd(string cutsceneId) => inCutscene = false;
    }
}
