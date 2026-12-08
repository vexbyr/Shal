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

        [Header("Cold")]
        public float coldMax = 100f;
        // Изменение холода в секунду: туман и ночь греют шкалу вверх, огонь — вниз.
        public float coldRateFog = 1f;
        public float coldRateNight = 2f;
        public float coldRateNearFire = 5f;
        public float fireWarmRadius = 3f;
        // При полной шкале Касым теряет coldDamage здоровья раз в coldDamageInterval секунд.
        public int coldDamage = 1;
        public float coldDamageInterval = 3f;

        [Header("Sheep")]
        public float sheepSpeed = 3f;
        // Хромая овца идёт медленнее: 3 × 0,7 = 2,1.
        public float sheepLameSpeedFactor = 0.7f;
        // Дальше этого от Касыма овца считается отставшей.
        public float sheepLostDistance = 6f;
        // Шанс уйти в сторону (Wander) в секунду: 0,02 = 2%.
        public float sheepWanderChance = 0.02f;
        public float sheepLameWanderMultiplier = 2f;
        public float sheepFogWanderMultiplier = 2f;
        // Волк ближе этого — овца паникует.
        public float sheepPanicRadius = 4f;
        // Следование: ближе Min овца стоит, дальше Max идёт на полной скорости.
        public float sheepFollowMin = 1f;
        public float sheepFollowMax = 2f;
        // Сколько секунд Касым должен стоять, чтобы овцы начали пастись.
        public float sheepGrazeDelay = 3f;
        // Имя над овцой видно, когда Касым ближе этого.
        public float sheepNameShowDistance = 2f;
        // В Wander и в загоне овца идёт медленнее.
        public float sheepWanderSpeedFactor = 0.5f;
        // Касым подошёл ближе этого — отставшая овца возвращается.
        public float sheepReturnDistance = 1.5f;
        // Овцы стараются не подходить друг к другу ближе этого.
        public float sheepSeparation = 0.6f;
    }
}
