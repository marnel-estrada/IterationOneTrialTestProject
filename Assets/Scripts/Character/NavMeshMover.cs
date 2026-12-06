using Common;
using UnityEngine;
using UnityEngine.AI;

namespace Game {
    /// <summary>
    /// Thin wrapper over NavMeshAgent for moving a character to a point and checking arrival.
    /// </summary>
    public class NavMeshMover : MonoBehaviour {
        [SerializeField]
        private NavMeshAgent agent;

        // How far from the requested point to search for the nearest NavMesh position
        [SerializeField]
        private float sampleRadius = 1.0f;

        private void Awake() {
            Assertion.IsTrue(this.agent);
        }

        // worldPos is in world space. Returns false if no NavMesh point is near it.
        public bool MoveTo(Vector3 worldPos) {
            // Snap the target onto the NavMesh so SetDestination doesn't fail
            if (!NavMesh.SamplePosition(worldPos, out NavMeshHit hit, this.sampleRadius, NavMesh.AllAreas)) {
                return false;
            }

            this.agent.isStopped = false;
            return this.agent.SetDestination(hit.position);
        }

        // Path computation is async, so this stays false until the path is ready
        public bool HasArrived() {
            if (this.agent.pathPending) {
                return false;
            }

            if (this.agent.remainingDistance > this.agent.stoppingDistance) {
                return false;
            }

            return !this.agent.hasPath || this.agent.velocity.sqrMagnitude < 0.0001f;
        }

        public void Stop() {
            this.agent.isStopped = true;
            this.agent.ResetPath();
        }

        // Teleports onto the NavMesh without pathing, e.g. for initial placement
        public bool Warp(Vector3 worldPos) {
            return this.agent.Warp(worldPos);
        }

        // Turns the character to face the agent's movement. Call every frame while moving.
        public void FaceMovementDirection() {
            Vector3 velocity = this.agent.velocity;
            velocity.y = 0;
            if (velocity.sqrMagnitude > 0.0001f) {
                this.agent.transform.rotation = Quaternion.LookRotation(velocity, Vector3.up);
            }
        }
    }
}
