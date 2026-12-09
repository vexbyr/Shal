using UnityEngine;

namespace Shal
{
    // Касым зашёл в зону → меняется погода (уровень 1: после камня начинается туман).
    // Погоду слушают холод (роль 1), овцы (роль 2) и FogOverlay.
    [RequireComponent(typeof(Collider2D))]
    public class WeatherZone : MonoBehaviour
    {
        [SerializeField] private WeatherType weather = WeatherType.FogOrWind;

        private bool used;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!used && other.attachedRigidbody != null && other.attachedRigidbody.CompareTag("Player"))
            {
                used = true;
                GameEvents.WeatherChanged(weather);
            }
        }
    }
}
