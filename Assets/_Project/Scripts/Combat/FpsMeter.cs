using System.Collections.Generic;
using UnityEngine;

namespace Shal
{
    // Счётчик кадров для замеров: текущий FPS, средний и минимальный за последние 5 секунд.
    // Работает только в редакторе и в Development Build, в обычной сборке сам выключается.
    public class FpsMeter : MonoBehaviour
    {
        private const float Window = 5f;         // за сколько секунд средний и минимальный
        private const float TextInterval = 0.5f; // как часто обновлять цифры на экране

        // Длительности кадров за последние Window секунд, старые — в начале очереди.
        private readonly Queue<float> frames = new Queue<float>();
        private float windowTime;   // сумма всех длительностей в очереди
        private float textTime;     // сколько прошло с прошлого обновления цифр
        private int textFrames;     // и сколько кадров за это время
        private float logTime;
        private string text = "FPS ...";
        private GUIStyle style;

        // Debug.isDebugBuild — true в редакторе и в Development Build.
        private void Awake() => enabled = Debug.isDebugBuild;

        private void Update()
        {
            // unscaled — чтобы пауза игры (timeScale = 0) не ломала замер.
            float frame = Time.unscaledDeltaTime;
            frames.Enqueue(frame);
            windowTime += frame;
            while (windowTime > Window && frames.Count > 1)
            {
                windowTime -= frames.Dequeue();
            }

            textTime += frame;
            textFrames++;
            if (textTime < TextInterval)
            {
                return;
            }

            float worst = 0f;
            foreach (float time in frames)
            {
                worst = Mathf.Max(worst, time);
            }

            float current = textFrames / textTime;
            float average = frames.Count / windowTime;
            float minimum = 1f / worst; // самый долгий кадр = самый низкий FPS
            text = $"FPS {current:0}\navg {average:0.0}\nmin {minimum:0.0}";

            // В сборке раз в 5 секунд пишем те же цифры в лог: их видно через adb logcat.
            logTime += textTime;
            if (logTime >= Window && !Application.isEditor)
            {
                logTime = 0f;
                Debug.Log($"FpsMeter: avg {average:0.0}, min {minimum:0.0}, worst {worst * 1000f:0.0} ms");
            }

            textTime = 0f;
            textFrames = 0;
        }

        // Рисуем вверху по центру: углы заняты игровыми кнопками и полосками.
        private void OnGUI()
        {
            if (style == null)
            {
                style = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter };
                style.normal.textColor = Color.white;
            }

            // Размер шрифта от высоты экрана, чтобы читалось на любом телефоне.
            style.fontSize = Mathf.Max(18, Screen.height / 24);
            float width = style.fontSize * 8f;
            float height = style.fontSize * 4f;
            float top = Screen.height - Screen.safeArea.yMax; // под вырезом экрана
            GUI.Box(new Rect((Screen.width - width) / 2f, top, width, height), text, style);
        }
    }
}
