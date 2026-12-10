using UnityEngine;
using UnityEngine.Playables;

namespace Shal
{
    // Катсцена «там, где Касым» (CS_07 — где он оставил овцу, CS_10 — где дошёл до оврага).
    // В момент запуска весь префаб переезжает к Касыму, актёры внутри стоят рядом с ним.
    [RequireComponent(typeof(PlayableDirector))]
    public class CutsceneAnchor : MonoBehaviour
    {
        private PlayableDirector director;

        private void Awake() => director = GetComponent<PlayableDirector>();

        private void OnEnable() => director.played += MoveToKasym;

        private void OnDisable() => director.played -= MoveToKasym;

        private void MoveToKasym(PlayableDirector _)
        {
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null)
            {
                transform.position = player.transform.position;
            }
        }
    }
}
