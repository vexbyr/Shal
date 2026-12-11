using UnityEngine;
using UnityEngine.Tilemaps;

namespace Shal
{
    // Следы Касыма на снегу (A28). Скрипт уровня, код игрока не трогает:
    // сам находит Касыма по тегу Player и, когда тот прошёл шаг, кладёт отпечаток.
    // Следы остаются только на снежных тайлах (в ауле и на осенней траве их нет)
    // и постепенно бледнеют — снег их заметает. В буран заметает в 2 раза быстрее.
    // Отпечатков ограниченное число (пул): старые переиспользуются, новых объектов в игре не создаётся.
    public class SnowTrail : MonoBehaviour
    {
        [SerializeField] private Tilemap ground;          // Tilemap «Ground» уровня
        [SerializeField] private Sprite footprint;        // SPR_Footprint
        [SerializeField] private float step = 0.45f;      // юнитов между отпечатками
        [SerializeField] private float side = 0.15f;      // левая и правая нога — чуть в стороны от пути
        [SerializeField] private float lifetime = 12f;    // секунд, пока след не заметёт
        [SerializeField] private int maxPrints = 80;

        private const string SnowTilePrefix = "TS_Steppe_Snow";

        private SpriteRenderer[] prints;
        private float[] bornAt;
        private int next;
        private Transform player;
        private Vector3 lastStep;
        private bool leftFoot;
        private float fadeTime;

        private void Awake()
        {
            fadeTime = lifetime;
            prints = new SpriteRenderer[maxPrints];
            bornAt = new float[maxPrints];
            for (int i = 0; i < maxPrints; i++)
            {
                var go = new GameObject("Footprint");
                go.transform.SetParent(transform, false);
                prints[i] = go.AddComponent<SpriteRenderer>();
                prints[i].sprite = footprint;
                prints[i].sortingOrder = -7; // над землёй (−10), под тенями (−5) и всеми объектами
                go.SetActive(false);
            }
        }

        private void OnEnable() => GameEvents.OnWeatherChanged += HandleWeatherChanged;

        private void OnDisable() => GameEvents.OnWeatherChanged -= HandleWeatherChanged;

        private void HandleWeatherChanged(WeatherType weather) =>
            fadeTime = weather == WeatherType.NightOrBlizzard ? lifetime / 2f : lifetime;

        private void Update()
        {
            if (player == null)
            {
                GameObject found = GameObject.FindWithTag("Player");
                if (found == null)
                {
                    return;
                }
                player = found.transform;
                lastStep = player.position;
            }

            Vector3 feet = player.position; // у Касыма точка опоры — у ног
            Vector3 moved = feet - lastStep;
            if (moved.magnitude >= step)
            {
                // Перпендикуляр к направлению шага: левая нога — в одну сторону, правая — в другую.
                Vector3 across = new Vector3(-moved.y, moved.x, 0f).normalized * side;
                Vector3 spot = feet + (leftFoot ? across : -across);
                if (IsSnow(spot))
                {
                    Place(spot);
                }
                leftFoot = !leftFoot;
                lastStep = feet;
            }

            Fade();
        }

        private bool IsSnow(Vector3 position)
        {
            if (ground == null)
            {
                return false;
            }
            TileBase tile = ground.GetTile(ground.WorldToCell(position));
            return tile != null && tile.name.StartsWith(SnowTilePrefix);
        }

        private void Place(Vector3 position)
        {
            SpriteRenderer print = prints[next];
            print.transform.position = position;
            print.color = Color.white;
            print.gameObject.SetActive(true);
            bornAt[next] = Time.time;
            next = (next + 1) % prints.Length; // самый старый след уходит под новый
        }

        // След бледнеет: первые 60 % времени виден чётко, потом плавно исчезает.
        private void Fade()
        {
            for (int i = 0; i < prints.Length; i++)
            {
                if (!prints[i].gameObject.activeSelf)
                {
                    continue;
                }
                float age = (Time.time - bornAt[i]) / fadeTime;
                if (age >= 1f)
                {
                    prints[i].gameObject.SetActive(false);
                    continue;
                }
                float alpha = age < 0.6f ? 1f : 1f - (age - 0.6f) / 0.4f;
                prints[i].color = new Color(1f, 1f, 1f, alpha);
            }
        }
    }
}
