using UnityEngine;

namespace Shal
{
    // ТОЛЬКО ДЛЯ ПРОВЕРКИ в Test_Role3: временные кнопки вместо окон роли 4.
    // Нажми Play — слева панель MG_Spark, справа панель MG_MarkSheep.
    // В настоящие сцены SCN_* не ставить: там будут окна UI_MG_Spark и UI_NameSheep.
    public class MiniGameTester : MonoBehaviour
    {
        [SerializeField] private SparkGame spark;
        [SerializeField] private MarkSheepGame markSheep;

        // Инвентаря (роль 1) в тестовой сцене нет — притворяемся, что предметы есть.
        private bool hasPaint = true;
        private bool hasKnifeAndFlint = true;

        private string sheepIndexText = "1";
        private string numberText = "7";
        private string nameText = "";
        private string message = "Нажми кнопку, чтобы начать";

        private void OnEnable()
        {
            GameEvents.ItemCountRequest = FakeItemCount;
            GameEvents.OnFireLit += HandleFireLit;
            GameEvents.OnSheepMarked += HandleSheepMarked;
            spark.OnFail += HandleSparkFail;
        }

        private void OnDisable()
        {
            if (GameEvents.ItemCountRequest == FakeItemCount)
            {
                GameEvents.ItemCountRequest = null;
            }
            GameEvents.OnFireLit -= HandleFireLit;
            GameEvents.OnSheepMarked -= HandleSheepMarked;
            spark.OnFail -= HandleSparkFail;
        }

        private int FakeItemCount(string itemId)
        {
            if (itemId == "ITEM_Paint")
            {
                return hasPaint ? 1 : 0;
            }
            if (itemId == "ITEM_Knife" || itemId == "ITEM_Flint")
            {
                return hasKnifeAndFlint ? 1 : 0;
            }
            return 0;
        }

        private void HandleFireLit(Vector2 position) => message = "ОГОНЬ! Пришло событие OnFireLit " + position;

        private void HandleSparkFail() => message = "Промах — искра погасла, попадания = 0";

        private void HandleSheepMarked(int index, string sheepName) =>
            message = "Пришло событие OnSheepMarked: овца " + index + " → «" + sheepName + "»";

        private void OnGUI()
        {
            // Всё крупно: экран считаем шириной 960, остальное Unity растянет.
            float scale = Screen.width / 960f;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

            GUI.Label(new Rect(20, 10, 920, 30), message);
            DrawSparkPanel(new Rect(20, 50, 440, 470));
            DrawMarkPanel(new Rect(500, 50, 440, 470));
        }

        private void DrawSparkPanel(Rect area)
        {
            GUILayout.BeginArea(area, "MG_Spark (искра)", GUI.skin.window);
            hasKnifeAndFlint = GUILayout.Toggle(hasKnifeAndFlint, " Есть нож и кремень");

            if (!spark.IsOpen)
            {
                if (GUILayout.Button("Открыть MG_Spark", GUILayout.Height(60)))
                {
                    spark.OpenAt(new Vector2(3f, 4f));
                    message = spark.IsOpen ? "Тапай, когда белый бегунок в зелёной зоне" : "Не открылась: нет ножа или кремня";
                }
                GUILayout.EndArea();
                return;
            }

            GUILayout.Label("Попадания: " + spark.Hits + " / " + spark.HitsNeeded);

            // Шкала: серый фон, зелёная зона, белый бегунок.
            Rect bar = GUILayoutUtility.GetRect(400, 40);
            DrawRect(bar, Color.gray);
            DrawRect(new Rect(bar.x + bar.width * spark.ZoneStart, bar.y,
                bar.width * (spark.ZoneEnd - spark.ZoneStart), bar.height), Color.green);
            DrawRect(new Rect(bar.x + bar.width * spark.MarkerPosition - 3, bar.y - 5, 6, bar.height + 10), Color.white);

            if (GUILayout.Button("ТАП", GUILayout.Height(120)))
            {
                spark.Tap();
            }
            if (GUILayout.Button("Закрыть", GUILayout.Height(40)))
            {
                spark.Close();
                message = "MG_Spark закрыта без огня";
            }
            GUILayout.EndArea();
        }

        private void DrawMarkPanel(Rect area)
        {
            GUILayout.BeginArea(area, "MG_MarkSheep (метка овцы)", GUI.skin.window);
            hasPaint = GUILayout.Toggle(hasPaint, " Есть ведро краски");

            if (!markSheep.IsOpen)
            {
                GUILayout.Label("Какая овца (индекс):");
                sheepIndexText = GUILayout.TextField(sheepIndexText, 3);
                if (GUILayout.Button("Открыть MG_MarkSheep", GUILayout.Height(60)))
                {
                    int.TryParse(sheepIndexText, out int index);
                    markSheep.OpenFor(index);
                    message = markSheep.IsOpen ? "Введи номер и имя, потом «Готово»" : "Не открылась: нет краски";
                }
                GUILayout.EndArea();
                return;
            }

            GUILayout.Label("Овца " + markSheep.SheepIndex);
            GUILayout.Label("№ (1–99):");
            numberText = GUILayout.TextField(numberText, 3);
            GUILayout.Label("Имя (до 12 букв, пустое = случайное):");
            nameText = GUILayout.TextField(nameText, 20);

            if (GUILayout.Button("Случайное имя", GUILayout.Height(40)))
            {
                nameText = markSheep.RandomName();
            }
            if (GUILayout.Button("Готово", GUILayout.Height(60)))
            {
                int.TryParse(numberText, out int number);
                markSheep.Submit(number, nameText);
                nameText = "";
            }
            if (GUILayout.Button("Закрыть", GUILayout.Height(40)))
            {
                markSheep.Close();
                message = "MG_MarkSheep закрыта без метки";
            }
            GUILayout.EndArea();
        }

        private static void DrawRect(Rect rect, Color color)
        {
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = old;
        }
    }
}
