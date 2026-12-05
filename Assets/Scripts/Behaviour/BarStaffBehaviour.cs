using Common;
using Common.Fsm;
using Common.Fsm.Action;
using UnityEngine;

namespace Game {
    public class BarStaffBehaviour : BehaviourComponent {
        [SerializeField]
        private float localXExtent = 4.8f;

        [SerializeField]
        private float idleDurationMin = 3.0f;
        
        [SerializeField]
        private float idleDurationMax = 5.0f;

        [SerializeField]
        private float moveSpeed = 0.2f;

        [SerializeField]
        private float bartendProbability = 0.3f;
        
        // Note that this is supposed to be higher than the duration of any bartending animations
        [SerializeField]
        private float bartendingDuration = 15.0f;

        [SerializeField]
        private Animator animator;

        private static readonly int IDLE_TRIGGER = Animator.StringToHash("Idle");
        private static readonly int WALK_TRIGGER = Animator.StringToHash("Walk");
        private static readonly int BARTEND1_TRIGGER = Animator.StringToHash("Bartend1");
        private static readonly int BARTEND2_TRIGGER = Animator.StringToHash("Bartend2");

        // Used for lerping during movement
        private Vector3 start;
        private Vector3 destination;

        private readonly Fsm fsm = new(nameof(BarStaffBehaviour));

        private void Awake() {
            Assertion.IsTrue(this.moveSpeed > 0); // Avoid divide by zero
            Assertion.IsTrue(this.animator);
            
            PrepareFsm();
        }
        
        // Events
        private const string FINISHED = "Finished";
        private const string IDLE_PICKED = "IdlePicked";
        private const string BARTEND_PICKED = "BartendPicked";
        
        // Initial state
        private const string IDLE = "Idle";

        private void PrepareFsm() {
            // States
            FsmState idle = this.fsm.AddState(IDLE);
            FsmState walk = this.fsm.AddState("Walk");
            FsmState pick = this.fsm.AddState("Pick"); // Picks whether to Idle or Bartend
            FsmState bartending = this.fsm.AddState("Bartending");

            // Actions
            // Idle
            {
                TimedWaitAction wait = new(idle, string.Empty, FINISHED);
                
                // Action that sets a random duration
                idle.AddAction(new FsmDelegateAction(idle, delegate {
                    // Reset the rotation so it will face the customers again
                    this.transform.localRotation = Quaternion.identity;
                    PlayAnimation(IDLE_TRIGGER);
                    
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
                    PlayAnimation(WALK_TRIGGER);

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
            
            // Pick
            pick.AddAction(new FsmDelegateAction(pick, delegate(FsmState owner) {
                bool isIdlePicked = Random.value > this.bartendProbability;
                owner.SendEvent(isIdlePicked ? IDLE_PICKED : BARTEND_PICKED);
            }));
            
            // Bartending
            {
                TimedWaitAction wait = new(bartending, string.Empty, FINISHED);
                wait.Init(this.bartendingDuration);
                
                // Action to set the animator
                bartending.AddAction(new FsmDelegateAction(bartending, delegate {
                    // Reset the rotation so it will face the customers again
                    this.transform.localRotation = Quaternion.identity;
                    
                    // Select between bartend 1 and bartend 2 (50-50)
                    int selection = Random.Range(0, 2);
                    int trigger = selection == 0 ? BARTEND1_TRIGGER : BARTEND2_TRIGGER;
                    PlayAnimation(trigger);
                }));
                
                bartending.AddAction(wait);
            }

            // Transitions
            idle.AddTransition(FINISHED, walk);
            
            walk.AddTransition(FINISHED, pick);
            
            pick.AddTransition(IDLE_PICKED, idle);
            pick.AddTransition(BARTEND_PICKED, bartending);
            
            bartending.AddTransition(FINISHED, walk);
        }

        // Resets the other triggers so a leftover one can't fire later
        private void PlayAnimation(int trigger) {
            this.animator.ResetTrigger(IDLE_TRIGGER);
            this.animator.ResetTrigger(WALK_TRIGGER);
            this.animator.ResetTrigger(BARTEND1_TRIGGER);
            this.animator.SetTrigger(trigger);
        }

        public override void StartBehaviour() {
            this.fsm.Start(IDLE);
        }

        private void Update() {
            this.fsm.Update();
        }
    }
}