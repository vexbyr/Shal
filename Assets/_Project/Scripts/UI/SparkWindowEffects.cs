using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Shal
{
    // A43: «сочность» окна MG_Spark. Окно SparkWindow добавляет этот компонент само,
    // префаб UI_MG_Spark менять не нужно.
    // Удар ножом о кремень: нож дёргается к кремню, звук SFX_Spark, из кремня летят искры
    // (попал — много ярких, промах — пара тусклых). Огонь разгорелся — оранжевая вспышка на весь экран.
    // Игра в мини-игре на паузе, поэтому всё считаем по Time.unscaledDeltaTime.
    public class SparkWindowEffects : MonoBehaviour
    {
        private const float Gravity = -1800f;   // искры падают вниз (единицы холста в секунду²)
        private const float JabTime = 0.12f;    // нож туда-обратно
        private const float JabDistance = 40f;
        private const float FlashTime = 0.6f;

        private static readonly Color[] HitColors =
        {
            new Color(1f, 0.89f, 0.54f), new Color(1f, 0.62f, 0.23f), Color.white,
        };
        private static readonly Color MissColor = new Color(0.75f, 0.45f, 0.25f);

        private class Spark
        {
            public RectTransform rect;
            public Image image;
            public Vector2 velocity;
            public float life;
            public float maxLife;
        }

        private readonly List<Spark> sparks = new List<Spark>();
        private RectTransform root;
        private RectTransform flint;
        private RectTransform knife;
        private Vector3 knifeHome;
        private float jabLeft;
        private Image flash;
        private float flashLeft;

        // root — холст окна (не панель: панель прячется при успехе, а вспышка должна доиграть).
        public void Init(RectTransform windowRoot, RectTransform flintImage, RectTransform knifeImage)
        {
            root = windowRoot;
            flint = flintImage;
            knife = knifeImage;
            if (knife != null)
            {
                knifeHome = knife.localPosition;
            }
        }

        public void Strike(bool hit)
        {
            AudioManager.Instance?.PlaySfx("SFX_Spark");
            jabLeft = JabTime;
            if (root == null || flint == null)
            {
                return;
            }
            Vector2 from = root.InverseTransformPoint(flint.position);
            int count = hit ? 12 : 3;
            for (int i = 0; i < count; i++)
            {
                // Веер вверх и в стороны.
                float angle = Random.Range(20f, 160f) * Mathf.Deg2Rad;
                float speed = hit ? Random.Range(450f, 950f) : Random.Range(200f, 400f);
                Color color = hit ? HitColors[Random.Range(0, HitColors.Length)] : MissColor;
                float life = hit ? Random.Range(0.3f, 0.55f) : 0.15f;
                AddSpark(from, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed, color, life, hit ? 18f : 10f);
            }
        }

        // Огонь разгорелся.
        public void Flash()
        {
            if (root == null)
            {
                return;
            }
            if (flash == null)
            {
                flash = NewImage("FireFlash");
                RectTransform r = flash.rectTransform;
                r.anchorMin = Vector2.zero;
                r.anchorMax = Vector2.one;
                r.offsetMin = Vector2.zero;
                r.offsetMax = Vector2.zero;
            }
            flash.transform.SetAsLastSibling();
            flash.gameObject.SetActive(true);
            flashLeft = FlashTime;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            UpdateSparks(dt);
            UpdateJab(dt);
            UpdateFlash(dt);
        }

        private void UpdateSparks(float dt)
        {
            for (int i = sparks.Count - 1; i >= 0; i--)
            {
                Spark s = sparks[i];
                s.life -= dt;
                if (s.life <= 0f)
                {
                    Destroy(s.rect.gameObject);
                    sparks.RemoveAt(i);
                    continue;
                }
                s.velocity.y += Gravity * dt;
                s.rect.anchoredPosition += s.velocity * dt;
                Color c = s.image.color;
                c.a = s.life / s.maxLife; // гаснет к концу жизни
                s.image.color = c;
            }
        }

        private void UpdateJab(float dt)
        {
            if (knife == null || jabLeft <= 0f)
            {
                return;
            }
            jabLeft = Mathf.Max(0f, jabLeft - dt);
            // 0 → 1 → 0: нож доходит до кремня и возвращается.
            float t = Mathf.Sin((1f - jabLeft / JabTime) * Mathf.PI);
            Vector3 toFlint = flint != null ? (flint.localPosition - knifeHome).normalized : Vector3.right;
            knife.localPosition = knifeHome + toFlint * (JabDistance * t);
        }

        private void UpdateFlash(float dt)
        {
            if (flash == null || flashLeft <= 0f)
            {
                return;
            }
            flashLeft = Mathf.Max(0f, flashLeft - dt);
            flash.color = new Color(1f, 0.62f, 0.23f, 0.85f * flashLeft / FlashTime);
            if (flashLeft <= 0f)
            {
                flash.gameObject.SetActive(false);
            }
        }

        private void AddSpark(Vector2 position, Vector2 velocity, Color color, float life, float size)
        {
            Image image = NewImage("Spark");
            image.color = color;
            RectTransform r = image.rectTransform;
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
            r.sizeDelta = new Vector2(size, size); // квадратик — пиксельная искра
            r.anchoredPosition = position;
            sparks.Add(new Spark { rect = r, image = image, velocity = velocity, life = life, maxLife = life });
        }

        private Image NewImage(string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(root, false);
            var image = go.GetComponent<Image>();
            image.raycastTarget = false; // не мешает нажимать кнопки
            return image;
        }

        private void OnDisable()
        {
            foreach (Spark s in sparks)
            {
                if (s.rect != null)
                {
                    Destroy(s.rect.gameObject);
                }
            }
            sparks.Clear();
            if (knife != null)
            {
                knife.localPosition = knifeHome;
            }
            jabLeft = 0f;
        }
    }
}
