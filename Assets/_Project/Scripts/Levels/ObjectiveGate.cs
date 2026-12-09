using System.Collections;
using UnityEngine;

namespace Shal
{
    // Преграда, которая исчезает, когда выполнена цель: ворота аула открываются,
    // когда все овцы помечены; сугроб пропускает в туман только после камня.
    // Так игрок проходит цели уровня по порядку.
    // Как исчезает: если заданы кадры swingFrames — ворота распахиваются на петле
    // (коллайдер выключается сразу, картинка остаётся открытой). Иначе преграда
    // плавно тает (прозрачность → 0) и выключается.
    public class ObjectiveGate : MonoBehaviour
    {
        [SerializeField] private ObjectiveManager objectives;
        [SerializeField] private string objectiveId = "OBJ_";
        [SerializeField] private SpriteRenderer swing;      // картинка ворот
        [SerializeField] private Sprite[] swingFrames;      // 0 — закрыты … последний — открыты
        [SerializeField] private float frameTime = 0.1f;
        [SerializeField] private float meltTime = 0.8f;

        private bool isOpen;

        private void OnEnable() => GameEvents.OnObjectiveDone += HandleObjectiveDone;

        private void OnDisable() => GameEvents.OnObjectiveDone -= HandleObjectiveDone;

        private void Start()
        {
            // Цель могла выполниться раньше (например, после загрузки чекпоинта) — открыть сразу.
            if (objectives != null && objectives.IsDone(objectiveId))
            {
                Open(true);
            }
        }

        private void HandleObjectiveDone(string id)
        {
            if (id == objectiveId)
            {
                Open(false);
            }
        }

        private void Open(bool instant)
        {
            if (isOpen)
            {
                return;
            }
            isOpen = true;
            foreach (Collider2D wall in GetComponentsInChildren<Collider2D>())
            {
                wall.enabled = false; // пройти можно сразу, анимация — только для красоты
            }

            bool hasSwing = swing != null && swingFrames != null && swingFrames.Length > 0;
            if (hasSwing)
            {
                if (instant)
                {
                    swing.sprite = swingFrames[swingFrames.Length - 1];
                }
                else
                {
                    StartCoroutine(Swing());
                }
            }
            else if (instant)
            {
                gameObject.SetActive(false);
            }
            else
            {
                StartCoroutine(Melt());
            }
        }

        private IEnumerator Swing()
        {
            foreach (Sprite frame in swingFrames)
            {
                swing.sprite = frame;
                yield return new WaitForSeconds(frameTime);
            }
        }

        private IEnumerator Melt()
        {
            SpriteRenderer[] parts = GetComponentsInChildren<SpriteRenderer>();
            for (float t = 0f; t < meltTime; t += Time.deltaTime)
            {
                foreach (SpriteRenderer part in parts)
                {
                    Color c = part.color;
                    c.a = 1f - t / meltTime;
                    part.color = c;
                }
                yield return null;
            }
            gameObject.SetActive(false);
        }
    }
}
