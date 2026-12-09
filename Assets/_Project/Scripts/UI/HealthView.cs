using UnityEngine;
using UnityEngine.UI;

namespace Shal
{
    // Сердечки: одно сердечко = 1 здоровья. Полное или пустое.
    public class HealthView : MonoBehaviour
    {
        [SerializeField] private BalanceConfig balance;
        [SerializeField] private Image[] hearts; // слева направо
        [SerializeField] private Color fullColor = new Color32(0xC2, 0x30, 0x2E, 0xFF);
        [SerializeField] private Color emptyColor = new Color32(0x3A, 0x2F, 0x3B, 0xFF);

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
                hearts[i].color = i < health ? fullColor : emptyColor;
            }
        }
    }
}
