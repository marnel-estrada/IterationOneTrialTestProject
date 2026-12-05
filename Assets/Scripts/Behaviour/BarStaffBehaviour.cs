using Common;
using Common.Fsm;
using Common.Fsm.Action;
using UnityEngine;

namespace Game {
    public class BarStaffBehaviour : Behaviour {
        [SerializeField]
        private float localXExtent = 4.8f;

        [SerializeField]
        private float idleDurationMin = 3.0f;
        
        [SerializeField]
        private float idleDurationMax = 5.0f;

        [SerializeField]
        private float moveSpeed = 0.2f;

        // Used for lerping during movement
        private Vector3 start;
        private Vector3 destination;

        private readonly Fsm fsm = new(nameof(BarStaffBehaviour));

        private void Awake() {
            Assertion.IsTrue(this.moveSpeed > 0); // Avoid divide by zero
            
            PrepareFsm();
        }
        
        // Events
        private const string FINISHED = "Finished";
        
        // Initial state
        private const string IDLE = "Idle";

        private void PrepareFsm() {
            // States
            FsmState idle = this.fsm.AddState(IDLE);
            FsmState walk = this.fsm.AddState("Walk");

            // Actions
            // Idle
            {
                TimedWaitAction wait = new(idle, string.Empty, FINISHED);
                
                // Action that sets a random duration
                idle.AddAction(new FsmDelegateAction(idle, delegate {
                    // Reset the rotation so it will face the customers again
                    this.transform.localRotation = Quaternion.identity;
                    
                    float waitDuration = Random.Range(this.idleDurationMin, this.idleDurationMax);
                    wait.Init(waitDuration);
                }));
                
                idle.AddAction(wait);
            }
            
            // Walk
            {
                // Action that stores the positions and rotates to target
                walk.AddAction(new FsmDelegateAction(walk, delegate {
                    this.start = this.transform.localPosition;

                    float targetLocalX = Random.Range(-this.localXExtent, this.localXExtent);
                    this.destination = new Vector3(targetLocalX, this.start.y, this.start.z);
                    
                    // Rotate
                    Vector3 dir = this.destination - this.start;
                    if (dir.sqrMagnitude > 0.0001f) {
                        transform.localRotation = Quaternion.LookRotation(dir, Vector3.up);
                    }
                }));

                MoveAction move = new(walk);
                
                // Action that initializes MoveAction
                walk.AddAction(new FsmDelegateAction(walk, delegate {
                    float distance = (this.destination - this.start).magnitude;
                    float duration = distance / this.moveSpeed;
                    move.Init(this.transform, this.start, this.destination, duration, 
                        FINISHED, Space.Self);
                }));
                
                walk.AddAction(move);
            }

            // Transitions
            idle.AddTransition(FINISHED, walk);
            
            walk.AddTransition(FINISHED, idle);
        }

        public override void StartBehaviour() {
            this.fsm.Start(IDLE);
        }

        private void Update() {
            this.fsm.Update();
        }
    }
}