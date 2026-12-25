using Layers.Walls;
using UnityEngine;

namespace Layers.Economy
{
    /// <summary>
    /// Pays the cleared layer's chunk value into the wallet every time a chunk is removed,
    /// including leftovers the wall clears automatically when a layer is finished.
    /// </summary>
    public class ChunkPayout : MonoBehaviour
    {
        [Tooltip("Wall whose cleared chunks are paid for.")]
        [SerializeField] private Wall wall;

        [Tooltip("Wallet that receives the money.")]
        [SerializeField] private Wallet wallet;

        private void OnEnable()
        {
            if (wall != null) wall.ChunkCleared += OnChunkCleared;
        }

        private void OnDisable()
        {
            if (wall != null) wall.ChunkCleared -= OnChunkCleared;
        }

        private void OnChunkCleared(int cell, int layer)
        {
            // Read the value at payout time so edits in Play mode apply to the next chunk.
            wallet.Add(wall.GetLayer(layer).ChunkValue);
        }
    }
}
