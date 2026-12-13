using UnityEngine;

namespace Shal
{
    // ТОЛЬКО В РЕДАКТОРЕ: список целей уровня слева сверху и надпись «ПОБЕДА» / «ПОРАЖЕНИЕ».
    // Нужен, когда сцену уровня запускают отдельно, без SCN_Persistent:
    // тогда нет HUD и экранов UI_Win / UI_Lose, и не видно, что уровень уже засчитал.
    // В сборке на телефоне ничего не рисует.
    public class LevelDebugOverlay : MonoBehaviour
    {
        [SerializeField] private ObjectiveManager objectives;
        [SerializeField] private LevelController level;

        private void OnGUI()
        {
            // A71: при обычном запуске (через SCN_Persistent) цели и так видны в HUD —
            // белый список слева мешал. Рисуем, только когда уровень запущен отдельно.
            if (!Application.isEditor || objectives == null || GameManager.Instance != null)
            {
                return;
            }

            float scale = Screen.width / 960f;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

            GUIStyle small = new GUIStyle(GUI.skin.label) { fontSize = 16 };
            float y = 130; // ниже сердечек и шкалы холода HUD
            foreach (Objective objective in objectives.Objectives)
            {
                string mark = objective.done ? "[x] " : "[ ] ";
                GUI.Label(new Rect(10, y, 360, 24), mark + objective.id + "  " + objective.progress + "/" + objective.required, small);
                y += 22;
            }

            // Без HUD не видно подсказки у предмета: пишем клавишу и головню здесь.
            if (GameManager.Instance == null)
            {
                y += 10;
                GUI.Label(new Rect(10, y, 420, 24), "Головня: " + GameEvents.GetItemCount("ITEM_Brand") + "   (Пробел/ЛКМ — взмах, Shift — уклон)", small);
                PlayerInteractor interactor = FindAnyObjectByType<PlayerInteractor>();
                if (interactor != null && interactor.CurrentTarget != null)
                {
                    GUIStyle hint = new GUIStyle(GUI.skin.box) { fontSize = 22 };
                    GUI.Box(new Rect(330, 400, 300, 40), "[E] " + interactor.CurrentTarget.PromptKey, hint);
                }
            }

            // С SCN_Persistent победу и поражение покажут окна роли 1, здесь не дублируем.
            if (level == null || !level.IsFinished || GameManager.Instance != null)
            {
                return;
            }

            GUIStyle big = new GUIStyle(GUI.skin.box) { fontSize = 40 };
            string text = level.IsLost ? "ПОРАЖЕНИЕ" : "ПОБЕДА";
            GUI.Box(new Rect(330, 160, 300, 80), text, big);
        }
    }
}
