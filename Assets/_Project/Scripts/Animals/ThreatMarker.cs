using UnityEngine;

namespace Shal
{
    // Помечает объект как опасный для овец. Сейчас для теста, позже — на волке.
    public class ThreatMarker : MonoBehaviour
    {
        private void OnEnable() => Threats.Register(transform);

        private void OnDisable() => Threats.Unregister(transform);
    }
}
