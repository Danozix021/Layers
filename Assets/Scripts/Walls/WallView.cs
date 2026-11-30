using System;
using UnityEngine;

namespace Layers.Walls
{
    /// <summary>
    /// Draws a Wall: one grid of chunk sprites per layer, stacked, over a bare-wall backdrop.
    /// Visuals only; it reacts to Wall events and never changes wall state.
    /// </summary>
    [RequireComponent(typeof(Wall))]
    public class WallView : MonoBehaviour
    {
        [Tooltip("Prefab spawned for every chunk on every layer.")]
        [SerializeField] private WallChunkView chunkPrefab;

        [Tooltip("Sprite shown where every layer has been scraped away. Sized to the wall automatically.")]
        [SerializeField] private SpriteRenderer backdrop;

        [Tooltip("Sorting order of the backdrop. Layers are drawn above it, top layer highest.")]
        [SerializeField] private int backdropSortingOrder;

        private Wall wall;
        private WallChunkView[] chunks = Array.Empty<WallChunkView>();
        private int cellCount;
        private bool built;

        private void Awake() => wall = GetComponent<Wall>();

        private void OnEnable()
        {
            wall.Rebuilt += Rebuild;
            wall.AppearanceChanged += Refresh;
            wall.ChunkDamaged += OnChunkDamaged;
            wall.ChunkCleared += OnChunkCleared;
        }

        private void OnDisable()
        {
            wall.Rebuilt -= Rebuild;
            wall.AppearanceChanged -= Refresh;
            wall.ChunkDamaged -= OnChunkDamaged;
            wall.ChunkCleared -= OnChunkCleared;
        }

        // The wall may have built before this view subscribed.
        private void Start()
        {
            if (!built && wall.State != null) Rebuild();
        }

        private void Rebuild()
        {
            if (chunkPrefab == null)
            {
                Debug.LogError("WallView has no Chunk Prefab assigned.", this);
                return;
            }

            for (int i = 0; i < chunks.Length; i++)
            {
                if (chunks[i] != null) Destroy(chunks[i].gameObject);
            }

            WallState state = wall.State;
            cellCount = state.CellCount;
            chunks = new WallChunkView[state.LayerCount * cellCount];
            for (int i = 0; i < chunks.Length; i++)
            {
                chunks[i] = Instantiate(chunkPrefab, transform);
            }

            built = true;
            Refresh();
        }

        // Re-applies position, size, colors and HP to every chunk from the current settings and state.
        private void Refresh()
        {
            WallState state = wall.State;
            WallSettings settings = wall.Settings;
            float size = settings.ChunkSize;
            float visualSize = Mathf.Max(0f, size - settings.ChunkGap);
            Vector2 wallSize = new Vector2(state.Columns, state.Rows) * size;
            Vector2 half = wallSize * 0.5f;

            for (int layer = 0; layer < state.LayerCount; layer++)
            {
                WallMaterialDefinition material = wall.GetLayer(layer);
                float maxHp = wall.GetMaxHp(layer);
                int sortingOrder = backdropSortingOrder + state.LayerCount - layer;

                for (int cell = 0; cell < cellCount; cell++)
                {
                    int column = cell % state.Columns;
                    int row = cell / state.Columns;
                    Vector2 local = new Vector2(column + 0.5f, row + 0.5f) * size - half;

                    WallChunkView chunk = chunks[layer * cellCount + cell];
                    chunk.Configure(local, visualSize, material.FreshColor, material.DamagedColor,
                        settings.MinDamagedScale, sortingOrder);

                    float hp = state.GetHp(layer, cell);
                    chunk.SetHealth(hp / maxHp);
                    chunk.gameObject.SetActive(hp > 0f);
                }
            }

            if (backdrop != null)
            {
                backdrop.transform.localPosition = Vector3.zero;
                backdrop.transform.localScale = new Vector3(wallSize.x, wallSize.y, 1f);
                backdrop.color = settings.BareWallColor;
                backdrop.sortingOrder = backdropSortingOrder;
            }
        }

        private void OnChunkDamaged(int cell, int layer, float hpFraction)
        {
            chunks[layer * cellCount + cell].SetHealth(hpFraction);
        }

        private void OnChunkCleared(int cell, int layer)
        {
            chunks[layer * cellCount + cell].gameObject.SetActive(false);
        }
    }
}
