using Common;
using UnityEngine;
using UnityEngine.AI;

namespace Game {
    /// <summary>
    /// Plays the customer's Animator states and keeps the walk clip in step with the agent's speed.
    /// </summary>
    public class CustomerAnimation : MonoBehaviour {
        [SerializeField]
        private Animator animator;

        [SerializeField]
        private NavMeshAgent navAgent;

        [SerializeField]
        private CharacterView characterView;

        // Movement speed (units/sec) at which the walk clip looks correct at Animator.speed = 1
        [SerializeField]
        private float walkAnimationSpeed = 1.4f;

        // Clip played by the SitDrink state. Its length is used to fit one play into the drink duration.
        [SerializeField]
        private AnimationClip sitDrinkClip;

        // Number of stand idle states in Customer.controller, chosen through the IdleIndex parameter
        [SerializeField]
        private int idleVariantCount = 5;

        private static readonly int IDLE_INDEX = Animator.StringToHash("IdleIndex");
        private static readonly int IDLE_TRIGGER = Animator.StringToHash("Idle");
        private static readonly int MALE_WALK_TRIGGER = Animator.StringToHash("MaleWalk");
        private static readonly int FEMALE_WALK_TRIGGER = Animator.StringToHash("FemaleWalk");
        private static readonly int SIT_DRINK_TRIGGER = Animator.StringToHash("SitDrink");

        private void Awake() {
            Assertion.IsTrue(this.animator);
            Assertion.IsTrue(this.navAgent);
            Assertion.IsTrue(this.characterView);
            Assertion.IsTrue(this.walkAnimationSpeed > 0); // Avoid divide by zero
            Assertion.IsTrue(this.sitDrinkClip);
            Assertion.IsTrue(this.idleVariantCount > 0);
        }

        public void PlayIdle() {
            this.animator.speed = 1.0f;

            // Picks which idle state the Idle trigger transitions to
            this.animator.SetInteger(IDLE_INDEX, Random.Range(0, this.idleVariantCount));
            Play(IDLE_TRIGGER);
        }

        public void PlayWalk() {
            // Gender is read here instead of cached because CharacterView picks it on Awake
            int walkTrigger = this.characterView.gender == Gender.Male ? MALE_WALK_TRIGGER : FEMALE_WALK_TRIGGER;
            Play(walkTrigger);
        }

        // Plays the drink so one loop of the clip lasts the whole drink duration
        public void PlaySitDrink(float drinkDuration) {
            this.animator.speed = drinkDuration > 0 ? this.sitDrinkClip.length / drinkDuration : 1.0f;
            Play(SIT_DRINK_TRIGGER);
        }

        // Scales the walk animation to the agent's actual speed to avoid foot sliding
        public void UpdateWalkSpeed() {
            float currentSpeed = this.navAgent.velocity.magnitude;
            this.animator.speed = currentSpeed / this.walkAnimationSpeed;
        }

        public void ResetSpeed() {
            this.animator.speed = 1.0f;
        }

        // Resets the other triggers so a leftover one can't fire later
        private void Play(int trigger) {
            this.animator.ResetTrigger(IDLE_TRIGGER);
            this.animator.ResetTrigger(MALE_WALK_TRIGGER);
            this.animator.ResetTrigger(FEMALE_WALK_TRIGGER);
            this.animator.ResetTrigger(SIT_DRINK_TRIGGER);
            this.animator.SetTrigger(trigger);
        }
    }
}
