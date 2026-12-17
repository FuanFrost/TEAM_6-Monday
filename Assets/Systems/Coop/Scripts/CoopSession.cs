using UnityEngine;

namespace CookingGame
{
    /// <summary>Remembers, between scenes, whether the next round is played by two people.</summary>
    public static class CoopSession
    {
        public static bool TwoPlayers { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => TwoPlayers = false;

        /// <summary>Menu hook: true starts the next round with two players.</summary>
        public static void Choose(bool twoPlayers) => TwoPlayers = twoPlayers;
    }
}
