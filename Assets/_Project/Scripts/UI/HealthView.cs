using UnityEngine;
using UnityEngine.UI;

namespace Shal
{
    // Сердечки: одно сердечко = 1 здоровья. Полное или пустое.
    public class HealthView : MonoBehaviour
    {
        [SerializeField] private BalanceConfig balance;
        [SerializeField] private Image[] hearts; // слева направо
        [SerializeField] private Sprite fullHeart;
        [SerializeField] private Sprite emptyHeart;

        private void OnEnable()
        {
            GameEvents.OnPlayerDamaged += Show;
            Show(GameEvents.GetPlayerHealth()); // Касым мог появиться раньше HUD
        }

        private void OnDisable() => GameEvents.OnPlayerDamaged -= Show;

        private void Show(int health)
        {
            for (int i = 0; i < hearts.Length; i++)
            {
                hearts[i].gameObject.SetActive(i < balance.playerMaxHealth);
                hearts[i].sprite = i < health ? fullHeart : emptyHeart;
            }
        }
    }
}
