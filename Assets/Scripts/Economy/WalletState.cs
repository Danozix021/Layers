using System;
using UnityEngine;

namespace Layers.Economy
{
    /// <summary>
    /// Plain, serializable money for the current run. Reset by a renovation, so it holds
    /// no permanent progress. Stored as double because incremental numbers grow large.
    /// </summary>
    [Serializable]
    public class WalletState
    {
        [SerializeField] private double balance;
        [SerializeField] private double totalEarned;

        /// <summary>Money the player has right now.</summary>
        public double Balance => balance;

        /// <summary>All money earned this run, ignoring spending. Renovation tokens will be based on it.</summary>
        public double TotalEarned => totalEarned;

        public void Add(double amount)
        {
            balance += amount;
            totalEarned += amount;
        }
    }
}
