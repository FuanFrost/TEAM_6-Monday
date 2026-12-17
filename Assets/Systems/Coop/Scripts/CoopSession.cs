using UnityEngine;

namespace CookingGame
{
    /// <summary>Remembers, between scenes, whether the next round is played by two people.</summary>
    public static class CoopSession
    {
        public static bool TwoPlayers { get; set; }

        /// <summary>True while the loaded round is really being played by two people (set by CoopBootstrap).</summary>
        public static bool Active { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() { TwoPlayers = false; Active = false; }

        /// <summary>Menu hook: true starts the next round with two players.</summary>
        public static void Choose(bool twoPlayers) => TwoPlayers = twoPlayers;
    }
}
