using System;
using UnityEngine;

namespace Layers.Economy
{
    /// <summary>
    /// Holds the run's money. Other systems pay into it; UI listens to its events.
    /// </summary>
    public class Wallet : MonoBehaviour
    {
        /// <summary>The balance changed. Passes the new balance.</summary>
        public event Action<double> Changed;

        /// <summary>Money was earned. Passes the amount.</summary>
        public event Action<double> Earned;

        public WalletState State { get; private set; } = new WalletState();

        public double Balance => State.Balance;
        public double TotalEarned => State.TotalEarned;

        public void Add(double amount)
        {
            if (amount <= 0d) return;

            State.Add(amount);
            Earned?.Invoke(amount);
            Changed?.Invoke(State.Balance);
        }
    }
}
