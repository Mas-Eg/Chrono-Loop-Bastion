using System;
using UnityEngine;

namespace ChronoLoop.Domain
{
    [Serializable]
    public sealed class RunEconomy
    {
        [SerializeField] private int mana = 5;
        [SerializeField] private int gold = 100;
        [SerializeField] private int shards;

        public int Mana => mana;
        public int Gold => gold;
        public int Shards => shards;

        public event Action Changed;

        public RunEconomy()
        {
        }

        public RunEconomy(int initialMana, int initialGold)
        {
            mana = Mathf.Max(0, initialMana);
            gold = Mathf.Max(0, initialGold);
            shards = 0;
        }

        public bool CanSpendMana(int amount) => amount >= 0 && mana >= amount;

        public bool SpendMana(int amount) => Spend(ref mana, amount);
        public bool SpendGold(int amount) => Spend(ref gold, amount);

        private bool Spend(ref int value, int amount)
        {
            if (amount < 0 || value < amount)
                return false;

            value -= amount;
            Changed?.Invoke();
            return true;
        }

        public void AddMana(int amount)
        {
            if (amount <= 0) return;
            mana += amount;
            Changed?.Invoke();
        }

        public void AddGold(int amount)
        {
            if (amount <= 0) return;
            gold += amount;
            Changed?.Invoke();
        }

        public void AddShards(int amount)
        {
            if (amount <= 0) return;
            shards += amount;
            Changed?.Invoke();
        }
    }

    public sealed class Entropy
    {
        private int value;

        public int Value => value;
        public event Action<int> Changed;
        public event Action<int> RiftThreshold;

        public void AddRoad(int amount = 5)
        {
            int oldValue = value;
            value = Mathf.Clamp(value + amount, 0, 100);
            Changed?.Invoke(value);

            foreach (int threshold in new[] { 25, 50, 75 })
            {
                if (oldValue < threshold && value >= threshold)
                    RiftThreshold?.Invoke(threshold);
            }
        }
    }
}
