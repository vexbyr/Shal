using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Shal
{
    // Настроение уровня: включает пост-обработку на камере, пока уровень загружен.
    // Сам эффект (приглушённые цвета, контраст, виньетка, лёгкое свечение огня)
    // задаёт Volume с профилем VP_Gloom на этом же объекте.
    // Камера живёт в SCN_Persistent (роль 1), поэтому в меню пост-обработка
    // выключается обратно — меню остаётся как было.
    public class LevelMood : MonoBehaviour
    {
        private UniversalAdditionalCameraData cameraData;
        private bool wasOn;

        private void OnEnable()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                return;
            }
            cameraData = cam.GetUniversalAdditionalCameraData();
            wasOn = cameraData.renderPostProcessing;
            cameraData.renderPostProcessing = true;
        }

        private void OnDisable()
        {
            if (cameraData != null)
            {
                cameraData.renderPostProcessing = wasOn;
            }
        }
    }
}
