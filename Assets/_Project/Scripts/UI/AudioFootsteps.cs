using UnityEngine;
using UnityEngine.SceneManagement;

namespace Shal
{
    // Шаги Касыма. Код игрока не меняем: сами находим PlayerController и смотрим,
    // движется ли его Rigidbody2D. Компонент добавляет AudioManager, в сцены ничего ставить не нужно.
    public class AudioFootsteps : MonoBehaviour
    {
        private const float MinSpeed = 0.1f;       // медленнее — стоит на месте
        private const float StepInterval = 0.4f;   // пауза между шагами, секунды
        private const float SearchInterval = 0.5f; // как часто искать игрока, если его нет

        private AudioSource source;
        private Rigidbody2D player;
        private float nextStep;
        private float nextSearch;

        private void Awake()
        {
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
        }

        private void Update()
        {
            if (player == null)
            {
                FindPlayer();
            }

            // На паузе и в катсцене игрок не идёт, значит и шагов нет.
            if (player == null || Time.timeScale == 0f || player.linearVelocity.magnitude < MinSpeed)
            {
                source.Stop();
                return;
            }

            // Длинную запись (несколько шагов) доигрываем, короткую (один шаг) повторяем с паузой.
            if (source.isPlaying || Time.time < nextStep)
            {
                return;
            }
            nextStep = Time.time + StepInterval;

            AudioManager audio = AudioManager.Instance;
            if (audio == null || audio.Library == null ||
                !audio.Library.TryGetClip(SurfaceId(), out AudioClip clip))
            {
                return; // клипа нет — тихо
            }
            source.clip = clip;
            source.volume = audio.SfxVolume;
            source.Play();
        }

        private void FindPlayer()
        {
            if (Time.unscaledTime < nextSearch)
            {
                return;
            }
            nextSearch = Time.unscaledTime + SearchInterval;

            PlayerController found = FindAnyObjectByType<PlayerController>();
            if (found != null)
            {
                player = found.GetComponent<Rigidbody2D>();
            }
        }

        // Уровень 1 — осенняя трава аула, дальше везде снег.
        private static string SurfaceId() =>
            SceneManager.GetActiveScene().name == "SCN_L1_Aul" ? "SFX_Steps_Grass" : "SFX_Steps_Snow";
    }
}
