using UnityEngine;

namespace Shal
{
    // Все числа игры по разделу «Баланс» из docs/GDD.md.
    // Скорости — в юнитах в секунду (1 юнит = 16 px).
    [CreateAssetMenu(fileName = "BalanceConfig", menuName = "Shal/Balance Config")]
    public class BalanceConfig : ScriptableObject
    {
        [Header("Kasym")]
        public int playerMaxHealth = 10;
        public float walkSpeed = 3f;
        public float deepSnowSpeed = 2f;
        public float sorrowSpeed = 1.5f;
        public float dodgeDistance = 1.5f;
        public float dodgeCooldown = 1f;
        public float invulnerabilityTime = 0.8f;
        public float interactRadius = 1.2f;
        public int inventorySlots = 5;
    }
}
