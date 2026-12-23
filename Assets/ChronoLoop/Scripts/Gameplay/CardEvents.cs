using System;
using UnityEngine;
using ChronoLoop.Data;

namespace ChronoLoop.Gameplay
{
    /// <summary>Events about the card deck, so loop and entropy systems can react without referencing the deck.</summary>
    public static class CardEvents
    {
        public static event Action<TileDataSO, Vector2Int> CardPlayed;
        public static event Action<TileDataSO> CardBurned;

        public static void RaiseCardPlayed(TileDataSO card, Vector2Int cell) => CardPlayed?.Invoke(card, cell);
        public static void RaiseCardBurned(TileDataSO card) => CardBurned?.Invoke(card);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            CardPlayed = null;
            CardBurned = null;
        }
    }
}
