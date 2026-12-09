using System.Collections.Generic;
using UnityEngine;

namespace Shal
{
    // Одно облачко: рамка + клетки с иконками. Всё из SpriteRenderer в мире (не Canvas).
    // Размеры в пикселях: 16 px = 1 единица (PPU 16). Низ рамки (pivot) стоит в точке объекта.
    public class BubbleView : MonoBehaviour
    {
        // Время показа (решение руководителя).
        public const float SayBase = 1.5f;       // Say/Think: 1,5 с + 0,7 с на каждую иконку
        public const float SayPerIcon = 0.7f;
        public const float MemoryStep = 0.8f;    // Memory: новая клетка раз в 0,8 с
        public const float MemoryHold = 2f;      // после последней клетки держится 2 с

        private const float Px = 1f / 16f;
        private const float CellPx = 12f;        // иконка 12x12
        private const float GapPx = 2f;          // зазор между клетками
        private const float PadPx = 6f;          // отступ рамки по бокам
        private const float FrameHeightPx = 24f; // рамка 24 px; нижние 3 px — хвостик
        private const float TailPx = 3f;
        private const int FrameOrder = 1000;     // поверх персонажей

        public Transform Who { get; private set; }
        public BubbleType Type { get; private set; }
        public bool IsActive { get; private set; }
        public int CellCount { get; private set; }
        public int VisibleCells { get; private set; }
        public float Duration { get; private set; }
        public float Age => age;
        public Coroutine BeepRoutine;

        private SpriteRenderer frame;
        // В клетке два слота: основной и «поверх» (для записи "ICON_A+ICON_B").
        private readonly List<SpriteRenderer[]> cells = new List<SpriteRenderer[]>();
        private readonly List<bool[]> slotUsed = new List<bool[]>();
        private readonly List<float> cellShowTimes = new List<float>();
        private float age;
        private Material material;

        public void Init(Material spriteMaterial)
        {
            material = spriteMaterial;
            frame = CreateRenderer("Frame", FrameOrder);
            frame.drawMode = SpriteDrawMode.Sliced;
            gameObject.SetActive(false);
        }

        // Показать облачко. sprites[i] — 1 или 2 спрайта клетки i.
        public void Show(Transform who, BubbleType type, Sprite frameSprite, List<Sprite[]> sprites)
        {
            Who = who;
            Type = type;
            CellCount = sprites.Count;
            age = 0f;
            IsActive = true;
            BeepRoutine = null;

            Duration = type == BubbleType.Memory
                ? (CellCount - 1) * MemoryStep + MemoryHold
                : SayBase + SayPerIcon * CellCount;

            gameObject.SetActive(true);
            frame.sprite = frameSprite;
            float widthPx = Mathf.Max(24f, CellCount * CellPx + (CellCount - 1) * GapPx + PadPx * 2f);
            frame.size = new Vector2(widthPx * Px, FrameHeightPx * Px);

            while (cells.Count < CellCount)
            {
                cells.Add(new[] { CreateRenderer("Icon", FrameOrder + 1), CreateRenderer("IconTop", FrameOrder + 2) });
                slotUsed.Add(new bool[2]);
            }

            cellShowTimes.Clear();
            float startX = -(CellCount * CellPx + (CellCount - 1) * GapPx) * 0.5f + CellPx * 0.5f;
            float centerY = TailPx + (FrameHeightPx - TailPx) * 0.5f;
            for (int i = 0; i < cells.Count; i++)
            {
                bool inUse = i < CellCount;
                for (int k = 0; k < 2; k++)
                {
                    bool has = inUse && k < sprites[i].Length && sprites[i][k] != null;
                    slotUsed[i][k] = has;
                    cells[i][k].gameObject.SetActive(false);
                    if (has)
                    {
                        cells[i][k].sprite = sprites[i][k];
                        cells[i][k].transform.localPosition =
                            new Vector3((startX + i * (CellPx + GapPx)) * Px, centerY * Px, 0f);
                    }
                }
                if (inUse)
                {
                    cellShowTimes.Add(type == BubbleType.Memory ? i * MemoryStep : 0f);
                }
            }
            UpdateCells();
        }

        // Время обычное (Time.deltaTime): на паузе облачко стоит.
        public void Tick()
        {
            if (!IsActive)
            {
                return;
            }
            age += Time.deltaTime;
            UpdateCells();
            if (age >= Duration)
            {
                Hide();
            }
        }

        private void UpdateCells()
        {
            int visible = 0;
            for (int i = 0; i < CellCount; i++)
            {
                bool on = age >= cellShowTimes[i];
                if (on)
                {
                    visible++;
                }
                for (int k = 0; k < 2; k++)
                {
                    cells[i][k].gameObject.SetActive(on && slotUsed[i][k]);
                }
            }
            VisibleCells = visible;
        }

        public void Hide()
        {
            IsActive = false;
            Who = null;
            BeepRoutine = null;
            StopAllCoroutines();
            gameObject.SetActive(false);
        }

        private SpriteRenderer CreateRenderer(string objName, int order)
        {
            GameObject go = new GameObject(objName);
            go.transform.SetParent(transform, false);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = order;
            if (material != null)
            {
                sr.sharedMaterial = material;
            }
            return sr;
        }
    }
}
