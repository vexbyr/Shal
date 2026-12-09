using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Playables;

namespace Shal
{
    // Стоит на корне каждого префаба катсцены Prefabs/Cutscenes/CS_XX рядом с PlayableDirector.
    // Как только Timeline начинает играть — GameEvents.CutsceneStart(ID): Касым, овцы, волки, HUD
    // сами выключаются. Доиграл или пропустили — GameEvents.CutsceneEnd(ID): всё включается обратно.
    //
    // Запустить можно двумя способами, оба работают одинаково:
    // 1) по ID из любого скрипта: CutsceneDirector.Play("CS_05_Sleep");
    // 2) как сейчас у роли 3: ссылкой на PlayableDirector и director.Play();
    // 3) галочкой playOnStart — сама в начале уровня.
    [RequireComponent(typeof(PlayableDirector))]
    public class CutsceneDirector : MonoBehaviour
    {
        [SerializeField] private string cutsceneId = "CS_";
        [SerializeField] private bool playOnStart; // для катсцен в начале уровня (CS_06_Revenge)

        // Все катсцены, которые сейчас есть в загруженных сценах, по ID.
        private static readonly Dictionary<string, CutsceneDirector> all = new Dictionary<string, CutsceneDirector>();

        // Катсцена, которая играет прямо сейчас (null — никакая).
        public static CutsceneDirector Current { get; private set; }

        public string Id => cutsceneId;

        private PlayableDirector director;

        // Если в редакторе выключена перезагрузка домена, static-поля переживают Play —
        // очищаем их перед каждым запуском игры.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            all.Clear();
            Current = null;
        }

        private void Awake()
        {
            director = GetComponent<PlayableDirector>();
            director.playOnAwake = false;
            // С «Hold» Timeline не заканчивается сам, и событие конца не пришло бы никогда.
            director.extrapolationMode = DirectorWrapMode.None;
        }

        private void OnEnable()
        {
            all[cutsceneId] = this;
            director.played += HandlePlayed;
            director.stopped += HandleStopped;
        }

        private void OnDisable()
        {
            director.played -= HandlePlayed;
            director.stopped -= HandleStopped;
            if (all.TryGetValue(cutsceneId, out CutsceneDirector registered) && registered == this)
            {
                all.Remove(cutsceneId);
            }

            // Сцену выгрузили посреди катсцены: иначе управление осталось бы выключенным.
            if (Current == this)
            {
                Finish();
            }
        }

        private void Start()
        {
            if (playOnStart)
            {
                director.Play();
            }
        }

        // Запуск по ID. false — такой катсцены в загруженных сценах нет (или уже играет другая).
        public static bool Play(string id)
        {
            if (Current != null)
            {
                Debug.LogWarning($"CutsceneDirector: {id} не запущена — уже идёт {Current.cutsceneId}");
                return false;
            }
            if (!all.TryGetValue(id, out CutsceneDirector cutscene))
            {
                Debug.LogWarning($"CutsceneDirector: катсцены {id} нет в загруженных сценах");
                return false;
            }
            cutscene.director.Play();
            return true;
        }

        // Кнопка «Пропустить»: перематываем в последний кадр (актёры встают в конечные позиции) и останавливаем.
        public static void SkipCurrent()
        {
            if (Current == null)
            {
                return;
            }
            PlayableDirector playing = Current.director;
            playing.time = playing.duration;
            playing.Evaluate();
            playing.Stop(); // вызовет HandleStopped → CutsceneEnd, а LevelController роли 3 загрузит следующий уровень
        }

        private void HandlePlayed(PlayableDirector playable)
        {
            if (Current == this)
            {
                return;
            }
            Current = this;
            CutsceneSkipButton.EnsureExists();
            GameEvents.CutsceneStart(cutsceneId);
        }

        private void HandleStopped(PlayableDirector playable)
        {
            if (Current == this)
            {
                Finish();
            }
        }

        private void Finish()
        {
            Current = null;
            GameEvents.CutsceneEnd(cutsceneId);
        }
    }
}
