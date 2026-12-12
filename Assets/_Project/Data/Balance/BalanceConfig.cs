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
        public float rideSpeed = 3.6f;             // уровень 1: верхом на Орлике (+20 % к 3)
        // A42 (решение капитана 12 дек): было 1,5 — прыжок на целый рост выглядел «по-супергеройски».
        public float dodgeDistance = 0.7f;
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

        [Header("Torch")]
        public int torchSwings = 3;            // взмахов до угасания головни
        public float torchSwingTime = 0.6f;    // один взмах, с
        public float wolfFleeTime = 3f;        // столько волк убегает после взмаха, с
        public int torchDamage = 1;            // урон головни в бою уровня 4

        [Header("Wolves")]
        public int wolfHealth = 4;             // только бой уровня 4
        public float wolfRunSpeed = 4f;
        public float wolfLungeSpeed = 9f;
        public int wolfBiteDamage = 2;
        public float wolfTelegraphTime = 0.6f; // красный контур перед рывком, с
        public float packAttackPause = 2.5f;   // пауза между атаками стаи, с
        public float wolfCircleRadiusMin = 5f;
        public float wolfCircleRadiusMax = 7f;
        public float wolfFearTorchRadius = 2f; // волк боится головни ближе этого
        public float wolfFearFireRadius = 3f;  // и костра ближе этого

        [Header("Sheep")]
        public float sheepSpeed = 3f;
        public float lameSpeedMultiplier = 0.7f;     // хромая: 3 × 0,7 = 2,1
        public float sheepLostDistance = 6f;         // дальше от Касыма — отстала
        public float sheepWanderChance = 0.02f;      // шанс уйти в Wander, в секунду (2%)
        public float lameWanderMultiplier = 2f;      // хромая: 4%
        public float fogWanderMultiplier = 2f;       // в тумане шанс ×2
        public float sheepPanicWolfDistance = 4f;    // паника, если волк ближе

        [Header("Levels")]
        public float duskTime = 120f;          // уровень 2: сумерки, с (только подгоняют)
        public float dangerFillTime = 60f;     // уровень 3: шкала «Опасность» полная, с
        public float sacrificeAutoTime = 10f;  // уровень 3: «Оставить» срабатывает сама, с
        public float sorrowDuration = 15f;     // после жертвы Касым идёт медленно, с
        public int sheepDeathsToLose = 2;      // уровень 3: столько погибших овец = поражение
        public float wolfJumpDelay = 30f;      // уровень 4: первый прыжок волка после поджига, с

        [Header("Sheep AI (роль 2)")]
        public float sheepFollowMin = 1f;          // ближе к Касыму овца стоит
        public float sheepFollowMax = 2f;          // дальше — идёт на полной скорости
        public float sheepGrazeDelay = 3f;         // Касым стоит столько секунд — овцы пасутся
        public float sheepNameShowDistance = 2f;   // имя над овцой видно ближе этого
        public float sheepWanderSpeedFactor = 0.5f; // в Wander и в загоне овца идёт вдвое медленнее
        public float sheepReturnDistance = 1.5f;   // Касым подошёл ближе — отставшая возвращается
        public float sheepSeparation = 0.6f;       // овцы не подходят друг к другу ближе этого

        [Header("Mini-games (роль 3)")]
        public int sparkHitsToFire = 3;            // MG_Spark: столько попаданий = огонь
        public float sparkMarkerSpeed = 1.2f;      // бегунок проходит шкалу столько раз в секунду
        public float sparkZoneWidth = 0.2f;        // ширина зелёной зоны, доля шкалы (0–1)
        public int sticksForFire = 6;              // уровень 2: 6 палок = костёр
    }
}
