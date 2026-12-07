using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Shal
{
    // Говорит камере Cinemachine, за кем следить: находит Касыма в сцене.
    [RequireComponent(typeof(CinemachineCamera))]
    public class PlayerCameraBinder : MonoBehaviour
    {
        private CinemachineCamera followCamera;

        private void Awake()
        {
            followCamera = GetComponent<CinemachineCamera>();
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
        }

        private void Start()
        {
            BindToPlayer();
        }

        // Уровни грузятся поверх (Additive): Касым может появиться позже камеры.
        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            BindToPlayer();
        }

        private void BindToPlayer()
        {
            // Уже следим. Если старого Касыма выгрузили вместе с уровнем, Follow == null.
            if (followCamera.Follow != null)
            {
                return;
            }

            PlayerController player = FindAnyObjectByType<PlayerController>();
            if (player == null)
            {
                Debug.LogWarning("PlayerCameraBinder: в сцене нет PlayerController, камере не за кем следить.");
                return;
            }

            followCamera.Follow = player.transform;
            // Сразу встать на нового Касыма, а не плыть к нему от старого места.
            followCamera.PreviousStateIsValid = false;
        }
    }
}
