using Common;
using UnityEngine;

namespace Game {
    /// <summary>
    /// Contains the queries to various data in the game
    /// </summary>
    public static class GameQueries {
        public static readonly Query<object, int> GET_FUNDS = new();
        public static readonly Query<int, bool> CAN_AFFORD = new();
        
        private static readonly StaticFieldsInvoker CLEAR_PROVIDERS = new(typeof(GameQueries), "ClearProvider");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic() {
            CLEAR_PROVIDERS.Execute();
        }
    }
}