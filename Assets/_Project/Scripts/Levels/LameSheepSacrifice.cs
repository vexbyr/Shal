using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Playables;

namespace Shal
{
    // Уровень 3, «Жертва хромой овцы» (GDD «Сюжет»).
    // Касым зашёл в зону (вторая половина пути) → шкала «Опасность» растёт 60 с.
    // Полна → стоп-кадр и одна кнопка «Оставить [имя]»; через 10 с срабатывает сама.
    // После выбора: овца остаётся (в поражение не считается), катсцена CS_07,
    // 15 с Касым идёт медленно.
    // Окна UI_DangerBar и UI_Choice читают Progress / IsChoosing / ChoiceTimeLeft и вызывают Choose().
    [RequireComponent(typeof(Collider2D))]
    public class LameSheepSacrifice : MonoBehaviour
    {
        private enum Phase { Waiting, Filling, Choosing, Done }

        [SerializeField] private BalanceConfig balance;
        [SerializeField] private ObjectiveManager objectives;
        [SerializeField] private LevelController level;
        [SerializeField] private string objectiveId = "OBJ_L3_Farewell";
        // CS_07_Farewell (префаб роли 4). Пусто — катсцены нет.
        [SerializeField] private PlayableDirector farewellCutscene;
        // Временно, пока нет окон UI_DangerBar / UI_Choice: шкала и кнопка рисуются сами.
        [SerializeField] private bool showDebugGui = true;

        private Phase phase = Phase.Waiting;
        private float fillTime;
        private float choiceStartTime;
        private SheepAgent lameSheep;

        // 0..1 — заполненность шкалы «Опасность».
        public float Progress => balance == null ? 0f : Mathf.Clamp01(fillTime / balance.dangerFillTime);
        public bool IsFilling => phase == Phase.Filling;
        public bool IsChoosing => phase == Phase.Choosing;
        // Сколько секунд осталось до автоматического «Оставить».
        public float ChoiceTimeLeft => Mathf.Max(0f, balance.sacrificeAutoTime - (Time.unscaledTime - choiceStartTime));
        // Имя из мини-игры уровня 1; если имени нет (сцена запущена отдельно) — номер овцы.
        public string LameSheepName
        {
            get
            {
                if (lameSheep == null)
                {
                    return "";
                }
                return lameSheep.SheepName.Length > 0 ? lameSheep.SheepName : "№" + lameSheep.Index;
            }
        }

        public event Action ChoiceStarted;
        public event Action Sacrificed;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (phase != Phase.Waiting || other.attachedRigidbody == null || !other.attachedRigidbody.CompareTag("Player"))
            {
                return;
            }

            lameSheep = FindLameSheep();
            if (lameSheep == null)
            {
                // Хромая уже погибла раньше — прощаться не с кем, цель засчитываем.
                Finish();
                return;
            }
            phase = Phase.Filling;
        }

        private void Update()
        {
            if (phase == Phase.Filling)
            {
                // Хромая погибла, пока росла шкала, — выбирать уже нечего.
                if (lameSheep == null || lameSheep.State == SheepState.Dead)
                {
                    Finish();
                    return;
                }

                fillTime += Time.deltaTime;
                if (Progress >= 1f)
                {
                    StartChoice();
                }
            }
            else if (phase == Phase.Choosing && ChoiceTimeLeft <= 0f)
            {
                Choose();
            }
        }

        private void StartChoice()
        {
            phase = Phase.Choosing;
            choiceStartTime = Time.unscaledTime;
            SetPause(true); // стоп-кадр
            ChoiceStarted?.Invoke();
        }

        // Кнопка «Оставить [имя]».
        public void Choose()
        {
            if (phase != Phase.Choosing)
            {
                return;
            }

            SetPause(false);

            // Сначала отмечаем жертву, потом овца «погибает» — LevelController её не посчитает.
            if (level != null)
            {
                level.MarkSacrificed(lameSheep.Index);
            }
            lameSheep.Kill();
            Sacrificed?.Invoke();

            if (farewellCutscene != null)
            {
                farewellCutscene.Play();
            }
            StartCoroutine(Sorrow());
            Finish();
        }

        // 15 с Касым идёт медленно (SpeedMode.Sorrow, роль 1).
        private IEnumerator Sorrow()
        {
            GameObject player = GameObject.FindWithTag("Player");
            PlayerController controller = player != null ? player.GetComponent<PlayerController>() : null;
            if (controller == null)
            {
                yield break;
            }

            controller.SetSpeedMode(SpeedMode.Sorrow);
            yield return new WaitForSeconds(balance.sorrowDuration);
            controller.SetSpeedMode(SpeedMode.Walk);
        }

        private void Finish()
        {
            if (phase == Phase.Done)
            {
                return;
            }
            phase = Phase.Done;
            if (objectives != null)
            {
                objectives.Complete(objectiveId);
            }
        }

        private static SheepAgent FindLameSheep()
        {
            foreach (SheepAgent sheep in SheepAgent.All)
            {
                if (sheep.IsLame && sheep.State != SheepState.Dead)
                {
                    return sheep;
                }
            }
            return null;
        }

        private static void SetPause(bool paused)
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.SetPaused(paused);
            }
            else
            {
                Time.timeScale = paused ? 0f : 1f; // сцена запущена отдельно, без SCN_Persistent
            }
        }

        // ВРЕМЕННО: шкала и кнопка, пока роль 1 не сделала UI_DangerBar и UI_Choice.
        private void OnGUI()
        {
            if (!showDebugGui || (phase != Phase.Filling && phase != Phase.Choosing))
            {
                return;
            }

            float scale = Screen.width / 960f;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

            GUIStyle text = new GUIStyle(GUI.skin.label) { fontSize = 22 };
            GUI.Label(new Rect(330, 4, 300, 30), "Опасность", text);
            GUI.Box(new Rect(330, 34, 300, 20), "");
            Color old = GUI.color;
            GUI.color = Color.red;
            GUI.DrawTexture(new Rect(330, 34, 300 * Progress, 20), Texture2D.whiteTexture);
            GUI.color = old;

            if (phase == Phase.Choosing)
            {
                string label = "Оставить " + LameSheepName + "  (" + Mathf.CeilToInt(ChoiceTimeLeft) + ")";
                GUIStyle button = new GUIStyle(GUI.skin.button) { fontSize = 26 };
                if (GUI.Button(new Rect(280, 200, 400, 120), label, button))
                {
                    Choose();
                }
            }
        }
    }
}
