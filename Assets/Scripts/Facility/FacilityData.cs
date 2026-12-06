using UnityEngine;

namespace Game {
    [CreateAssetMenu(fileName = "FacilityData", menuName = "Game/FacilityData", order = 0)]
    public class FacilityData : ScriptableObject {
        public string name = "Bar";
        
        public int purchasePrice = 5000;

        public LevelGrowth costGrowth = new(50, 1.04f);
        public LevelGrowth profitGrowth = new(10, 1.024f);
        public LevelGrowth timeGrowth = new(2, 0.95f);

        public LevelGrowth slotCostGrowth = new(250, 1.2f);

        // Profit, time and seat upgrades combined that advance the facility to its next look
        public int upgradesPerLook = 10;
    }
}