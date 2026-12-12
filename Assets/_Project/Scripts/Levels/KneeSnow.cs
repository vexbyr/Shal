using UnityEngine;

namespace Shal
{
    // A58, уровень 3: утро после бурана, снег по колено.
    // У ног Касыма и каждой овцы — маленький сугроб (SPR_KneeSnow), он рисуется поверх ног
    // и закрывает их, как будто они идут по глубокому снегу.
    // Ставится один раз на любой объект уровня; сугробы добавляет сам.
    public class KneeSnow : MonoBehaviour
    {
        [SerializeField] private Sprite mound;                     // SPR_KneeSnow, опора внизу по центру
        [SerializeField] private float checkEvery = 1f;            // как часто искать новых овец, с

        private float timer;

        private void Start() => AddAll();

        private void Update()
        {
            timer += Time.deltaTime;
            if (timer >= checkEvery)
            {
                timer = 0f;
                AddAll(); // овцы могут появиться позже (катсцена, чекпоинт)
            }
        }

        private void AddAll()
        {
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null)
            {
                Add(player.transform);
            }
            foreach (SheepAgent sheep in FindObjectsByType<SheepAgent>(FindObjectsSortMode.None))
            {
                Add(sheep.transform);
            }
        }

        private void Add(Transform owner)
        {
            if (mound == null || owner.Find("KneeSnow") != null)
            {
                return;
            }
            SpriteRenderer body = owner.GetComponentInChildren<SpriteRenderer>();
            var go = new GameObject("KneeSnow");
            go.transform.SetParent(owner, false);
            var snow = go.AddComponent<KneeSnowFollow>();
            snow.Init(body, mound);
        }
    }
}
