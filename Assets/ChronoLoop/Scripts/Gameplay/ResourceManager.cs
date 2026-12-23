using UnityEngine;
using ChronoLoop;
using ChronoLoop.Data;
using ChronoLoop.Domain;

namespace ChronoLoop.Gameplay
{
    public sealed class ResourceManager : MonoBehaviour
    {
        [SerializeField] private int startMana = 5;
        [SerializeField] private int startGold = 100;
        [SerializeField, Min(0f)] private float manaPerSecond = 1f;
        public RunEconomy Wallet { get; private set; }
        private float manaClock;
        private float bonusManaPerSecond;

        /// <summary>Mana per second from structures such as Mana Wells (set by the synergy system).</summary>
        public float BonusManaPerSecond => bonusManaPerSecond;
        public float TotalManaPerSecond =>
            manaPerSecond + bonusManaPerSecond + CitadelBonuses.Get(CitadelEffectType.ManaPerSecond);
        public void SetBonusManaPerSecond(float value) => bonusManaPerSecond = Mathf.Max(0f, value);

        private int StartingMana => startMana + Mathf.RoundToInt(CitadelBonuses.Get(CitadelEffectType.StartingMana));
        private int StartingGold => startGold + Mathf.RoundToInt(CitadelBonuses.Get(CitadelEffectType.StartingGold));

        private void Awake() => Wallet = new RunEconomy(StartingMana, StartingGold);
        private void OnEnable() => CombatEvents.EnemyKilled += OnEnemyKilled;
        private void OnDisable() => CombatEvents.EnemyKilled -= OnEnemyKilled;

        private void OnEnemyKilled(EnemyController enemy, int goldReward) =>
            Wallet?.AddGold(Mathf.RoundToInt(goldReward * CitadelBonuses.KillGoldMultiplier));

        private void Update()
        {
            if (Wallet == null || TotalManaPerSecond <= 0f || Time.timeScale <= 0f) return;
            manaClock += Time.deltaTime * TotalManaPerSecond;
            int amount = Mathf.FloorToInt(manaClock);
            if (amount <= 0) return;
            manaClock -= amount;
            Wallet.AddMana(amount);
        }

        public void ResetForNewRun()
        {
            Wallet = new RunEconomy(StartingMana, StartingGold);
            manaClock = 0f;
        }

        public bool CanPlay(TileDataSO card) => card != null && Wallet != null && Wallet.CanSpendMana(card.manaCost);
        public bool TrySpendMana(int amount) => Wallet != null && Wallet.SpendMana(amount);
        public void BurnCard() => Wallet?.AddMana(1);
    }
}
