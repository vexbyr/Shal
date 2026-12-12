using UnityEngine;

namespace Shal
{
    // Здоровье Касыма. Другие роли обращаются к нему только через GameEvents.
    public class PlayerHealth : MonoBehaviour
    {
        [SerializeField] private BalanceConfig balance;

        private float invulnerableUntil;
        private bool inCutscene; // во время катсцены урон не проходит

        public int Health { get; private set; }
        public bool IsDead => Health <= 0;
        public bool IsInvulnerable => Time.time < invulnerableUntil;

        private void Awake()
        {
            Health = balance.playerMaxHealth;
        }

        private void OnEnable()
        {
            GameEvents.DamagePlayerRequest = TakeDamage;
            GameEvents.PlayerHealthRequest = GetHealth;
            GameEvents.OnPlayerRestored += Restore;
            GameEvents.OnHealPlayer += Heal; // A39
            GameEvents.OnCutsceneStart += HandleCutsceneStart;
            GameEvents.OnCutsceneEnd += HandleCutsceneEnd;
        }

        private void OnDisable()
        {
            GameEvents.OnPlayerRestored -= Restore;
            GameEvents.OnHealPlayer -= Heal; // A39
            GameEvents.OnCutsceneStart -= HandleCutsceneStart;
            GameEvents.OnCutsceneEnd -= HandleCutsceneEnd;

            // Если уже появился другой Касым (новый уровень), его подключение не трогаем.
            if (GameEvents.PlayerHealthRequest?.Target != (object)this)
            {
                return;
            }

            GameEvents.DamagePlayerRequest = null;
            GameEvents.PlayerHealthRequest = null;
        }

        // Чтобы UI сразу показал сердечки.
        private void Start() => GameEvents.PlayerDamaged(Health);

        public void TakeDamage(int amount)
        {
            if (amount <= 0 || IsDead || IsInvulnerable || inCutscene)
            {
                return;
            }

            Health = Mathf.Max(Health - amount, 0);
            invulnerableUntil = Time.time + balance.invulnerabilityTime;
            GameEvents.PlayerDamaged(Health);

            // Сюда попадаем один раз: мёртвый больше не получает урон.
            if (IsDead)
            {
                GameEvents.PlayerDied();
            }
        }

        public void Restore()
        {
            Health = balance.playerMaxHealth;
            invulnerableUntil = 0f;
            GameEvents.PlayerDamaged(Health);
        }

        // A39: лечение (баурсак). Не выше максимума; мёртвого не лечим.
        private void Heal(int amount)
        {
            if (amount <= 0 || IsDead)
            {
                return;
            }

            Health = Mathf.Min(Health + amount, balance.playerMaxHealth);
            GameEvents.PlayerDamaged(Health); // HUD перерисует сердечки
        }

        private int GetHealth() => Health;

        private void HandleCutsceneStart(string cutsceneId) => inCutscene = true;

        private void HandleCutsceneEnd(string cutsceneId) => inCutscene = false;
    }
}
