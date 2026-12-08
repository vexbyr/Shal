using System.Collections.Generic;
using UnityEngine;

namespace Shal
{
    // Общий список опасностей (волков). Овца спрашивает его
    // и поэтому ничего не знает про скрипт волка.
    public static class Threats
    {
        private static readonly List<Transform> threats = new List<Transform>();

        public static void Register(Transform t)
        {
            if (!threats.Contains(t))
            {
                threats.Add(t);
            }
        }

        public static void Unregister(Transform t) => threats.Remove(t);

        // Ищет ближайшую опасность не дальше radius. Нашли — true и её позиция.
        public static bool TryGetNearest(Vector2 from, float radius, out Vector2 position)
        {
            position = Vector2.zero;
            bool found = false;
            float best = radius;

            foreach (Transform threat in threats)
            {
                // Уничтоженный объект Unity равен null — пропускаем.
                if (threat == null)
                {
                    continue;
                }

                float distance = Vector2.Distance(from, threat.position);
                if (distance <= best)
                {
                    best = distance;
                    position = threat.position;
                    found = true;
                }
            }
            return found;
        }
    }
}
