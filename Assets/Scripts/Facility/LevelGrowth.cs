using System;
using UnityEngine;

namespace Game {
    [Serializable]
    public struct LevelGrowth {
        public float initial;
        public float coefficient;

        public LevelGrowth(float initial, float coefficient) {
            this.initial = initial;
            this.coefficient = coefficient;
        }

        public float ValueAt(int level) => this.initial * Mathf.Pow(this.coefficient, level);

        public float NextLevelDifference(int level) => ValueAt(level + 1) - ValueAt(level);
        
        public int NextLevelFloorDifference(int level) => 
            Mathf.FloorToInt(ValueAt(level + 1)) - Mathf.FloorToInt(ValueAt(level));
    }
}