using System;
using UnityEngine;

namespace Layers.Walls
{
    /// <summary>
    /// Plain, serializable wall progress: the HP of every chunk on every layer.
    /// Holds no references to visuals or assets, so it can be saved as-is.
    /// </summary>
    [Serializable]
    public class WallState
    {
        [SerializeField] private int columns;
        [SerializeField] private int rows;
        [SerializeField] private int layerCount;

        // Indexed by layer * CellCount + cell, where cell = row * columns + column (row 0 at the bottom).
        [SerializeField] private float[] hp;

        public WallState(int columns, int rows, float[] maxHpPerLayer)
        {
            this.columns = columns;
            this.rows = rows;
            layerCount = maxHpPerLayer.Length;
            hp = new float[layerCount * CellCount];

            for (int layer = 0; layer < layerCount; layer++)
            {
                for (int cell = 0; cell < CellCount; cell++)
                {
                    hp[layer * CellCount + cell] = maxHpPerLayer[layer];
                }
            }
        }

        public int Columns => columns;
        public int Rows => rows;
        public int LayerCount => layerCount;
        public int CellCount => columns * rows;

        public int CellIndex(int column, int row) => row * columns + column;

        public float GetHp(int layer, int cell) => hp[layer * CellCount + cell];

        public void SetHp(int layer, int cell, float value) => hp[layer * CellCount + cell] = value;

        /// <summary>Topmost layer with HP left at this cell, or LayerCount when the cell is bare.</summary>
        public int GetTopLayer(int cell)
        {
            int cellCount = CellCount;
            for (int layer = 0; layer < layerCount; layer++)
            {
                if (hp[layer * cellCount + cell] > 0f) return layer;
            }
            return layerCount;
        }
    }
}
