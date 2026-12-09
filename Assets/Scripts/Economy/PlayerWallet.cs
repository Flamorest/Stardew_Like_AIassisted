using System;
using UnityEngine;

namespace FarmLab
{
    public sealed class PlayerWallet : MonoBehaviour
    {
        [Min(0)] public int initialCoins = 300;
        public int Coins { get; private set; } = 300;
        public event Action CoinsChanged;
        void Awake() => Coins = Mathf.Max(0, initialCoins);
        public void RestoreCoins(int value) => Coins = value;
        public void NotifyRestored() => CoinsChanged?.Invoke();
        public bool TryChangeCoins(long delta)
        {
            if (delta < -Coins || delta > (long)int.MaxValue - Coins) return false;
            if (delta == 0) return true;
            Coins += (int)delta; CoinsChanged?.Invoke(); return true;
        }
    }
}
