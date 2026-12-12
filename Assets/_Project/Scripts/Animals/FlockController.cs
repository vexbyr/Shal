using System.Collections.Generic;
using UnityEngine;

namespace Shal
{
    // «Пастух» всей отары, один на сцену уровня. Даёт овцам Касыма и центр отары,
    // следит за отставшими и восстанавливает овец из сохранения.
    public class FlockController : MonoBehaviour
    {
        // Отставшая «вернулась», только когда подошла на столько ближе границы отставания.
        // Без этого запаса события сыпались бы на самой границе. В GDD этого числа нет.
        private const float LostReturnMargin = 1f;

        [SerializeField] private BalanceConfig balance;
        [SerializeField] private Transform leader; // Касым
        [SerializeField] private bool logEvents;   // писать в Console, кто отстал и вернулся

        // Номера отставших овец.
        private readonly HashSet<int> lostSheep = new HashSet<int>();
        private bool inCutscene;

        public IReadOnlyCollection<int> LostSheep => lostSheep;

        public int AliveCount
        {
            get
            {
                int count = 0;
                foreach (SheepAgent sheep in SheepAgent.All)
                {
                    if (sheep.State != SheepState.Dead)
                    {
                        count++;
                    }
                }
                return count;
            }
        }

        private bool IsReady => balance != null && leader != null;

        private void OnEnable()
        {
            GameEvents.OnSheepDied += HandleSheepDied;
            GameEvents.OnCutsceneStart += HandleCutsceneStart;
            GameEvents.OnCutsceneEnd += HandleCutsceneEnd;
        }

        private void OnDisable()
        {
            GameEvents.OnSheepDied -= HandleSheepDied;
            GameEvents.OnCutsceneStart -= HandleCutsceneStart;
            GameEvents.OnCutsceneEnd -= HandleCutsceneEnd;
        }

        // Start идёт после OnEnable всех овец сцены, поэтому все они уже в SheepAgent.All.
        private void Start()
        {
            if (!IsReady)
            {
                Debug.LogWarning("FlockController: не задан Balance или Leader.", this);
                return;
            }

            AssignLeader();
            RestoreFromSave();
        }

        private void Update()
        {
            if (IsReady)
            {
                AssignLeader(); // на случай овец, появившихся позже
            }
        }

        private void FixedUpdate()
        {
            if (!IsReady)
            {
                return;
            }

            UpdateFlockCenter();
            UpdateDistancesToFlock();

            // На паузе и в катсцене событий об отставших не шлём.
            bool paused = GameManager.Instance != null && GameManager.Instance.IsPaused;
            if (!paused && !inCutscene)
            {
                UpdateLostSheep();
            }
        }

        private void AssignLeader()
        {
            foreach (SheepAgent sheep in SheepAgent.All)
            {
                if (sheep.Leader != leader)
                {
                    sheep.Leader = leader;
                }
            }
        }

        // Центр отары — средняя точка спокойных овец (идут за Касымом или пасутся).
        private void UpdateFlockCenter()
        {
            Vector2 sum = Vector2.zero;
            int count = 0;
            foreach (SheepAgent sheep in SheepAgent.All)
            {
                if (sheep.State == SheepState.Follow || sheep.State == SheepState.Graze)
                {
                    sum += (Vector2)sheep.transform.position;
                    count++;
                }
            }

            Vector2? center = null;
            if (count > 0)
            {
                center = sum / count;
            }

            foreach (SheepAgent sheep in SheepAgent.All)
            {
                sheep.FlockCenter = center;
            }
        }

        // Для каждой овцы — расстояние до центра остальных живых овец (без неё самой,
        // иначе отставшая подтягивала бы центр к себе). Одна овца — отставать не от кого.
        private void UpdateDistancesToFlock()
        {
            Vector2 sum = Vector2.zero;
            int count = 0;
            foreach (SheepAgent sheep in SheepAgent.All)
            {
                if (sheep.State != SheepState.Dead)
                {
                    sum += (Vector2)sheep.transform.position;
                    count++;
                }
            }

            foreach (SheepAgent sheep in SheepAgent.All)
            {
                Vector2 position = sheep.transform.position;
                sheep.DistanceToFlock = sheep.State != SheepState.Dead && count > 1
                    ? Vector2.Distance(position, (sum - position) / (count - 1))
                    : 0f;
            }
        }

        private void UpdateLostSheep()
        {
            foreach (SheepAgent sheep in SheepAgent.All)
            {
                // Новую овцу без Касыма пропускаем: она ещё не в отаре.
                if (sheep.State == SheepState.Dead || sheep.Leader != leader)
                {
                    continue;
                }

                if (sheep.State == SheepState.Enclosed)
                {
                    MarkReturned(sheep.Index); // в загоне овца не потеряна
                }
                else if (sheep.DistanceToFlock > balance.sheepLostDistance)
                {
                    MarkLost(sheep.Index);
                }
                else if (sheep.DistanceToFlock < balance.sheepLostDistance - LostReturnMargin)
                {
                    MarkReturned(sheep.Index);
                }
            }
        }

        // Add вернёт false, если овца уже в списке: событие шлётся один раз.
        private void MarkLost(int index)
        {
            if (lostSheep.Add(index))
            {
                Log($"Овца {index} отстала");
                GameEvents.SheepLost(index);
            }
        }

        // Remove вернёт false, если овцы в списке не было.
        private void MarkReturned(int index)
        {
            if (lostSheep.Remove(index))
            {
                Log($"Овца {index} вернулась");
                GameEvents.SheepReturned(index);
            }
        }

        // После смены уровня овцы в сцене новые: возвращаем им имена и убираем погибших.
        private void RestoreFromSave()
        {
            if (GameManager.Instance == null)
            {
                return; // в тестовой сцене GameManager нет
            }

            foreach (SheepRecord record in GameManager.Instance.Data.sheep)
            {
                SheepAgent sheep = SheepAgent.All.Find(s => s.Index == record.index);
                if (sheep == null)
                {
                    continue;
                }

                if (!string.IsNullOrEmpty(record.name))
                {
                    sheep.SetName(record.name);
                }

                if (record.number > 0)
                {
                    sheep.SetNumber(record.number);
                }

                // Просто выключаем, без Kill(): она погибла раньше, событие уже было.
                if (!record.isAlive)
                {
                    sheep.gameObject.SetActive(false);
                }
            }
        }

        private void Log(string message)
        {
            if (logEvents)
            {
                Debug.Log(message, this);
            }
        }

        // Погибшая — не «вернулась», поэтому убираем из списка молча.
        private void HandleSheepDied(int index) => lostSheep.Remove(index);

        private void HandleCutsceneStart(string cutsceneId) => inCutscene = true;

        private void HandleCutsceneEnd(string cutsceneId) => inCutscene = false;
    }
}
