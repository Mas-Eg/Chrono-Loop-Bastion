using UnityEngine;
using ChronoLoop;

namespace ChronoLoop.Gameplay
{
    public sealed class CitadelHealth : MonoBehaviour
    {
        [SerializeField, Min(1)] private int maxHp = 20;
        public int HP { get; private set; }
        /// <summary>Base hit points plus the Central Tower bonus.</summary>
        public int MaxHP => Mathf.Max(1, maxHp + CitadelBonuses.CitadelMaxHpBonus);
        public event System.Action<int> Changed;
        public event System.Action Fallen;

        private void Awake() => HP = MaxHP;
        public void Damage(int amount)
        {
            if (amount <= 0 || HP <= 0) return;
            HP = Mathf.Max(0, HP - amount);
            Changed?.Invoke(HP);
            if (HP == 0) Fallen?.Invoke();
        }
        public void ResetHealth()
        {
            HP = MaxHP;
            Changed?.Invoke(HP);
        }
        public void Restore(int amount)
        {
            if (amount <= 0 || HP <= 0) return;
            HP = Mathf.Min(MaxHP, HP + amount);
            Changed?.Invoke(HP);
        }
    }
}
