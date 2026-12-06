using Common;
using Common.Signal;
using UnityEngine;

namespace Game {
    public static class GameSignals {
        public static readonly TypedSignal<int> SPEND_FUNDS = new();
        public static readonly TypedSignal<int> ADD_FUNDS = new();

        public static readonly TypedSignal<ShowGainedFunds> SHOW_GAINED_FUNDS = new();
        
        // The parameter here is the current funds
        public static readonly TypedSignal<int> FUNDS_CHANGED = new();

        // Dispatched on every world tap (not over UI, not a drag), after the tapped object's Tap()
        public static readonly TypedSignal<WorldTapped> WORLD_TAPPED = new();

        // Dispatched after a facility is purchased and set up. The parameter is the purchased facility.
        public static readonly TypedSignal<Facility> FACILITY_PURCHASED = new();

        // Dispatched after a facility's profit or time level changes, so prices read the new level
        public static readonly TypedSignal<Facility> FACILITY_UPGRADED = new();

        // Dispatched after a facility switches to its next look, including the first purchase
        public static readonly TypedSignal<Facility> FACILITY_LOOK_CHANGED = new();
        
        private static readonly StaticFieldsInvoker CLEAR_LISTENERS = new(typeof(GameSignals), "ClearListeners");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic() {
            CLEAR_LISTENERS.Execute();
        }
    }
}