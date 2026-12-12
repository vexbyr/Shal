using System.Collections;
using UnityEngine;

namespace Shal
{
    // A58, уровень 3: утро после бурана. Погода уровня та же (ветер: холод растёт, костры нужны),
    // но снег уже почти кончился — SnowFall показывает только часть снегопада.
    // Ставится на объект со SnowFall.
    [RequireComponent(typeof(SnowFall))]
    public class SnowAmount : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] private float amount = 0.25f; // 1 — полный снегопад, 0 — нет снега

        private IEnumerator Start()
        {
            yield return null; // сначала LevelController объявит погоду, SnowFall её применит
            GetComponent<SnowFall>().SetAmount(amount);
        }
    }
}
