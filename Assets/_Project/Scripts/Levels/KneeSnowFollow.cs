using UnityEngine;

namespace Shal
{
    // A58: один сугроб у ног (его создаёт KneeSnow). Каждый кадр стоит у нижнего края спрайта
    // хозяина и рисуется на 1 выше него — ноги «утонули» в снегу. Хозяин спрятан — сугроб тоже.
    public class KneeSnowFollow : MonoBehaviour
    {
        private SpriteRenderer body;
        private SpriteRenderer snow;

        public void Init(SpriteRenderer ownerBody, Sprite mound)
        {
            body = ownerBody;
            snow = gameObject.AddComponent<SpriteRenderer>();
            snow.sprite = mound;
            snow.spriteSortPoint = SpriteSortPoint.Pivot;
        }

        private void LateUpdate()
        {
            if (body == null)
            {
                return;
            }
            bool visible = body.enabled && body.gameObject.activeInHierarchy && body.sprite != null;
            snow.enabled = visible;
            if (!visible)
            {
                return;
            }
            // Низ картинки хозяина (ноги) — там и сугроб. Невысоким (овца ниже Касыма) сугроб опускаем,
            // иначе он закроет всё туловище: у Касыма (1,5 юнита) — 0, у овцы (~0,75) — на 1 пиксель ниже.
            float drop = Mathf.Lerp(0.06f, 0f, Mathf.InverseLerp(0.75f, 1.5f, body.bounds.size.y));
            transform.position = new Vector3(body.bounds.center.x, body.bounds.min.y - drop, transform.parent.position.z);
            snow.sortingLayerID = body.sortingLayerID;
            snow.sortingOrder = body.sortingOrder + 1;
        }
    }
}
