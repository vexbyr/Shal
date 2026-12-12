using System.Collections;
using Unity.Cinemachine;
using UnityEngine;

namespace Shal
{
    // A48, уровень 1: в буране вдали проступает мазар.
    // 1) Пока Касым идёт к мазару, над туманом виден тёмный силуэт мазара — чем ближе, тем чётче.
    // 2) Касым вошёл в зону: он стоит, камера 2 с показывает мазар и возвращается.
    // 3) Касым говорит «Переждём там» (окно диалога), цель «Увидеть мазар» выполнена.
    // Дальше — цель «Дойти до мазара» (ObjectiveTrigger у двери мазара), после неё — уровень 2.
    [RequireComponent(typeof(Collider2D))]
    public class MazarReveal : MonoBehaviour
    {
        [SerializeField] private ObjectiveManager objectives;
        [SerializeField] private string objectiveId = "OBJ_L1_SeeMazar";
        [SerializeField] private CinemachineCamera mazarCamera; // смотрит на мазар, обычно выключена
        [SerializeField] private DialogueData line;              // «Переждём там»
        [SerializeField] private SpriteRenderer silhouette;      // тёмная копия мазара поверх тумана
        [SerializeField] private float showTime = 2f;            // сколько камера смотрит на мазар
        [SerializeField] private float blendTime = 2f;           // столько камера летит туда (блэнд CinemachineBrain)
        [SerializeField] private float seeFrom = 26f;            // с этого расстояния силуэт начинает проступать
        [SerializeField] private float clearAt = 14f;            // отсюда силуэт виден лучше всего
        [SerializeField] private float maxAlpha = 0.8f;

        private Transform player;
        private bool shown;

        private void Start()
        {
            GameObject found = GameObject.FindWithTag("Player");
            player = found != null ? found.transform : null;
            if (mazarCamera != null)
            {
                mazarCamera.gameObject.SetActive(false);
            }
        }

        private void Update()
        {
            if (silhouette == null || player == null)
            {
                return;
            }

            // Далеко — силуэта нет, ближе — проступает, совсем рядом (туман вокруг Касыма расступается) — снова пропадает,
            // и виден уже настоящий мазар.
            float distance = Vector2.Distance(player.position, silhouette.transform.position);
            float alpha = Mathf.InverseLerp(seeFrom, clearAt, distance) * Mathf.InverseLerp(3f, 6f, distance) * maxAlpha;
            Color color = silhouette.color;
            color.a = alpha;
            silhouette.color = color;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (shown || other.attachedRigidbody == null || !other.attachedRigidbody.CompareTag("Player"))
            {
                return;
            }
            shown = true;
            StartCoroutine(Show(other.attachedRigidbody));
        }

        private IEnumerator Show(Rigidbody2D body)
        {
            // Касым стоит: выключаем управление и гасим скорость.
            var controller = body.GetComponent<PlayerController>();
            if (controller != null)
            {
                controller.enabled = false;
            }
            body.linearVelocity = Vector2.zero;

            // Камера мазара включена — CinemachineBrain плавно переводит туда кадр, потом обратно.
            if (mazarCamera != null)
            {
                mazarCamera.gameObject.SetActive(true);
                yield return new WaitForSeconds(blendTime + showTime);
                mazarCamera.gameObject.SetActive(false);
                yield return new WaitForSeconds(blendTime);
            }

            if (line != null)
            {
                bool ended = false;
                System.Action<string, int> onEnded = (id, choice) => { if (id == line.Id) ended = true; };
                GameEvents.OnDialogueEnded += onEnded;
                GameEvents.ShowDialogue(line);
                while (!ended)
                {
                    yield return null;
                }
                GameEvents.OnDialogueEnded -= onEnded;
            }

            if (controller != null)
            {
                controller.enabled = true;
            }
            objectives.Complete(objectiveId);
        }
    }
}
