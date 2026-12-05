using Common.Fsm;
using UnityEngine;

namespace Game {
    /// <summary>
    /// We are implementing the customer behaviour using hierarchical FSM.
    /// </summary>
    public class CustomerBehaviour : MonoBehaviour {
        [SerializeField]
        private float idleDurationMin = 3.0f;
        
        [SerializeField]
        private float idleDurationMax = 5.0f;

        [SerializeField]
        private float roamRadius = 50;

        [SerializeField]
        private float minRandomSpeed = 1.0f;
        
        [SerializeField]
        private float maxRandomSpeed = 2.0f;

        // Movement speed (units/sec) at which the walk clip looks correct at Animator.speed = 1
        [SerializeField]
        private float walkAnimationSpeed = 1.4f;
        
        private readonly Fsm fsm = new(nameof(CustomerBehaviour));

        private void Awake() {
            PrepareFsm();
        }

        // Initial state
        private const string ROAM = "Roam";

        private void PrepareFsm() {
            // States
            FsmState roam = this.fsm.AddState(ROAM);

            // Actions
            float moveSpeed = Random.Range(this.minRandomSpeed, this.maxRandomSpeed);
            roam.AddAction(new CustomerRoamFsmAction(roam, this.gameObject, this.idleDurationMin,
                this.idleDurationMax, this.roamRadius, moveSpeed, this.walkAnimationSpeed));
        }

        private void Start() {
            // Started in Start() instead of Awake() so CharacterView has already picked the gender
            this.fsm.Start(ROAM);
        }

        private void Update() {
            this.fsm.Update();
        }
    }
}