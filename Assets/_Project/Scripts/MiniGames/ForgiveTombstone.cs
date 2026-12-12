using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Shal
{
    // MG_Forgive (уровень 2): у надгробия удерживать «Действие» 2 с — «Попросить прощения».
    // Окна нет: удержание и шкалу уже делает PlayerInteractor (роль 1).
    // В инспекторе: promptKey = LOC_Act_Forgive, holdSeconds = 2, objectiveId — цель уровня.
    // A51: после прощения Касым говорит «Простите, аруахи…» (окно диалога), а надгробие мягко светится —
    // духи предков приняли просьбу. Свет создаётся сам, в сцене ничего ставить не нужно.
    public class ForgiveTombstone : Interactable
    {
        [SerializeField] private ObjectiveManager objectives;
        [SerializeField] private string objectiveId = "OBJ_";
        [SerializeField] private DialogueData line;                              // «Простите, аруахи…»
        [SerializeField] private Color glowColor = new Color(0.75f, 0.85f, 1f);  // холодный лунный свет
        [SerializeField] private float glowIntensity = 1.2f;
        [SerializeField] private float glowRadius = 2.5f;
        [SerializeField] private float glowRise = 1.5f;    // за сколько секунд свечение разгорается
        [SerializeField] private float glowStay = 0.35f;   // потом остаётся слабым (доля от яркости)

        private bool forgiven;

        // Для тех, кому нужно знать о прощении (кроме анимации — она идёт через GameEvents).
        public static event Action Forgiven;

        public override bool CanInteract() => !forgiven;

        public override void Interact()
        {
            forgiven = true;
            GameEvents.KasymAction("Kneel"); // Касым встаёт на колени (ANM_Kasym_Kneel, роль 1)
            Forgiven?.Invoke();
            if (line != null)
            {
                GameEvents.ShowDialogue(line);
            }
            StartCoroutine(Glow());

            if (objectives != null)
            {
                objectives.Complete(objectiveId);
            }
        }

        // Свет над надгробием: разгорается, потом гаснет до слабого — и так остаётся.
        // Время реальное (unscaled): окно диалога ставит игру на паузу, а свечение должно идти во время реплики.
        private IEnumerator Glow()
        {
            var lightObject = new GameObject("ForgiveGlow");
            lightObject.transform.SetParent(transform, false);
            lightObject.transform.localPosition = new Vector3(0f, 0.6f, 0f);
            var glow = lightObject.AddComponent<Light2D>();
            glow.lightType = Light2D.LightType.Point;
            glow.color = glowColor;
            glow.pointLightInnerRadius = 0.3f;
            glow.pointLightOuterRadius = glowRadius;

            for (float t = 0f; t < glowRise; t += Time.unscaledDeltaTime)
            {
                glow.intensity = Mathf.Lerp(0f, glowIntensity, t / glowRise);
                yield return null;
            }
            for (float t = 0f; t < glowRise; t += Time.unscaledDeltaTime)
            {
                glow.intensity = Mathf.Lerp(glowIntensity, glowIntensity * glowStay, t / glowRise);
                yield return null;
            }
            glow.intensity = glowIntensity * glowStay;
        }
    }
}
