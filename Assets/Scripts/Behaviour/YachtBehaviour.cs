using Common;
using Common.Fsm;
using Common.Fsm.Action;
using UnityEngine;

namespace Game {
    /// <summary>
    /// Takes the yacht out to a random point at sea, waits there, then brings it back to its pier.
    /// The yacht only ever moves along its forward vector, turning like a boat instead of sliding,
    /// and keeps clear of the rocks in the sea.
    /// </summary>
    public class YachtBehaviour : MonoBehaviour {
        [SerializeField]
        private float pierWaitDurationMin = 8.0f;

        [SerializeField]
        private float pierWaitDurationMax = 15.0f;

        [SerializeField]
        private float seaWaitDurationMin = 6.0f;

        [SerializeField]
        private float seaWaitDurationMax = 12.0f;

        // Sea destinations are picked within this distance of the pier
        [SerializeField]
        private float seaRadius = 45.0f;

        // Keeps destinations clear of the pier and the shore
        [SerializeField]
        private float minSeaDistance = 20.0f;

        // World direction from the pier towards open sea. Destinations stay within maxSeaAngle of it.
        [SerializeField]
        private Vector3 seaDirection = new(0, 0, 1);

        [SerializeField, Range(0, 180)]
        private float maxSeaAngle = 70.0f;

        [SerializeField]
        private float moveSpeed = 5.0f;

        // Degrees per second
        [SerializeField]
        private float turnSpeed = 25.0f;

        // How far straight behind the pier the yacht lines up before gliding in bow first
        [SerializeField]
        private float approachDistance = 20.0f;

        // Rocks in the sea the yacht keeps clear of
        [SerializeField]
        private Renderer[] obstacles;

        // Space kept around each rock on top of its own size. Covers the yacht's turning arc.
        [SerializeField]
        private float obstacleClearance = 8.0f;

        private const float ARRIVE_DISTANCE = 3.0f;

        // Distance at which the yacht starts easing off before a destination
        private const float SLOW_DOWN_DISTANCE = 10.0f;

        // Speed fraction while facing away from the target. Keeps the turn tight so it doesn't circle the target.
        private const float MIN_SPEED_FACTOR = 0.15f;

        // Within this distance of the pier the yacht blends into its exact starting pose
        private const float DOCK_BLEND_DISTANCE = 3.0f;

        private const float DOCKED_DISTANCE = 0.05f;

        // Random sea picks to try before falling back to straight out to sea
        private const int MAX_TARGET_ATTEMPTS = 10;

        // Events
        private const string FINISHED = "Finished";

        // Initial state
        private const string WAIT_AT_PIER = "WaitAtPier";

        private readonly Fsm fsm = new(nameof(YachtBehaviour));

        private Vector3 pierPosition;
        private Quaternion pierRotation;
        private Vector3 seaTarget;

        private Obstacle[] obstacleAreas;

        private void Awake() {
            Assertion.IsTrue(this.pierWaitDurationMin <= this.pierWaitDurationMax);
            Assertion.IsTrue(this.seaWaitDurationMin <= this.seaWaitDurationMax);
            Assertion.IsTrue(this.minSeaDistance <= this.seaRadius);
            Assertion.IsTrue(this.moveSpeed > 0);
            Assertion.IsTrue(this.turnSpeed > 0);
            Assertion.NotNull(this.obstacles);

            // The pier is wherever the yacht is placed in the scene
            this.pierPosition = this.transform.position;
            this.pierRotation = this.transform.rotation;

            this.seaDirection.y = 0;
            Assertion.IsTrue(this.seaDirection.sqrMagnitude > 0);
            this.seaDirection.Normalize();

            // Measured once. The rocks never move.
            this.obstacleAreas = new Obstacle[this.obstacles.Length];
            for (int i = 0; i < this.obstacles.Length; ++i) {
                Renderer obstacle = this.obstacles[i];
                Assertion.IsTrue(obstacle);
                Bounds bounds = obstacle.bounds;
                Vector3 center = bounds.center;
                center.y = 0;
                float radius = Mathf.Max(bounds.extents.x, bounds.extents.z) + this.obstacleClearance;
                this.obstacleAreas[i] = new Obstacle(center, radius);
            }

            PrepareFsm();
        }

        private void Start() {
            this.fsm.Start(WAIT_AT_PIER);
        }

        private void Update() {
            this.fsm.Update();
        }

        // Point straight behind the pier along the docked heading
        private Vector3 ApproachPoint => this.pierPosition - this.pierRotation * Vector3.forward * this.approachDistance;

        private void PrepareFsm() {
            // States
            FsmState waitAtPier = this.fsm.AddState(WAIT_AT_PIER);
            FsmState sailOut = this.fsm.AddState("SailOut");
            FsmState waitAtSea = this.fsm.AddState("WaitAtSea");
            FsmState sailToApproach = this.fsm.AddState("SailToApproach");
            FsmState dock = this.fsm.AddState("Dock");

            // Actions
            // WaitAtPier
            {
                TimedWaitAction wait = new(waitAtPier, string.Empty, FINISHED);
                waitAtPier.AddAction(new FsmDelegateAction(waitAtPier, delegate {
                    wait.Init(Random.Range(this.pierWaitDurationMin, this.pierWaitDurationMax));
                }));
                waitAtPier.AddAction(wait);
            }

            // SailOut
            sailOut.AddAction(new FsmDelegateAction(sailOut, delegate {
                this.seaTarget = PickSeaTarget();
            }, delegate(FsmState owner) {
                if (SailTowards(this.seaTarget)) {
                    owner.SendEvent(FINISHED);
                }
            }));

            // WaitAtSea
            {
                TimedWaitAction wait = new(waitAtSea, string.Empty, FINISHED);
                waitAtSea.AddAction(new FsmDelegateAction(waitAtSea, delegate {
                    wait.Init(Random.Range(this.seaWaitDurationMin, this.seaWaitDurationMax));
                }));
                waitAtSea.AddAction(wait);
            }

            // SailToApproach
            sailToApproach.AddAction(new FsmDelegateAction(sailToApproach, null, delegate(FsmState owner) {
                if (SailTowards(this.ApproachPoint)) {
                    owner.SendEvent(FINISHED);
                }
            }));

            // Dock
            dock.AddAction(new FsmDelegateAction(dock, null, delegate(FsmState owner) {
                if (UpdateDocking()) {
                    owner.SendEvent(FINISHED);
                }
            }));

            // Transitions
            waitAtPier.AddTransition(FINISHED, sailOut);
            sailOut.AddTransition(FINISHED, waitAtSea);
            waitAtSea.AddTransition(FINISHED, sailToApproach);
            sailToApproach.AddTransition(FINISHED, dock);
            dock.AddTransition(FINISHED, waitAtPier);
        }

        // Random point on the sea side of the pier, between minSeaDistance and seaRadius away.
        // Both legs of the trip must pass clear of the rocks.
        private Vector3 PickSeaTarget() {
            Vector3 approach = this.ApproachPoint;
            for (int i = 0; i < MAX_TARGET_ATTEMPTS; ++i) {
                float angle = Random.Range(-this.maxSeaAngle, this.maxSeaAngle);
                Vector3 direction = Quaternion.AngleAxis(angle, Vector3.up) * this.seaDirection;
                Vector3 candidate = this.pierPosition + direction * Random.Range(this.minSeaDistance, this.seaRadius);

                if (IsPathClear(this.pierPosition, candidate) && IsPathClear(candidate, approach)) {
                    return candidate;
                }
            }

            // Straight out to sea is clear of the rocks in this scene
            return this.pierPosition + this.seaDirection * this.minSeaDistance;
        }

        private bool IsPathClear(Vector3 from, Vector3 to) {
            for (int i = 0; i < this.obstacleAreas.Length; ++i) {
                Obstacle obstacle = this.obstacleAreas[i];
                if (SqrDistanceToSegmentXZ(obstacle.center, from, to) < obstacle.radius * obstacle.radius) {
                    return false;
                }
            }

            return true;
        }

        private static float SqrDistanceToSegmentXZ(Vector3 point, Vector3 start, Vector3 end) {
            Vector2 p = new(point.x, point.z);
            Vector2 s = new(start.x, start.z);
            Vector2 segment = new Vector2(end.x, end.z) - s;
            float lengthSqr = segment.sqrMagnitude;
            float t = lengthSqr > 0 ? Mathf.Clamp01(Vector2.Dot(p - s, segment) / lengthSqr) : 0;
            return (s + segment * t - p).sqrMagnitude;
        }

        // Turns towards the target while moving along forward. Returns true once within ARRIVE_DISTANCE.
        private bool SailTowards(Vector3 target) {
            Vector3 toTarget = target - this.transform.position;
            toTarget.y = 0;
            float distance = toTarget.magnitude;
            if (distance <= ARRIVE_DISTANCE) {
                return true;
            }

            Vector3 direction = AvoidObstacles(toTarget / distance);
            float deltaTime = Time.deltaTime;
            this.transform.rotation = Quaternion.RotateTowards(this.transform.rotation,
                Quaternion.LookRotation(direction, Vector3.up), this.turnSpeed * deltaTime);

            // Slow while facing away, and ease off when close
            float facing = Mathf.Clamp01(Vector3.Dot(this.transform.forward, direction));
            float speed = this.moveSpeed * Mathf.Lerp(MIN_SPEED_FACTOR, 1.0f, facing)
                * Mathf.Clamp(distance / SLOW_DOWN_DISTANCE, MIN_SPEED_FACTOR, 1.0f);

            Vector3 position = this.transform.position + this.transform.forward * (speed * deltaTime);
            position.y = this.pierPosition.y; // Stays on the water
            this.transform.position = position;
            return false;
        }

        // Bends the heading away from any rock the yacht is too close to, e.g. on the outside of a wide turn
        private Vector3 AvoidObstacles(Vector3 direction) {
            Vector3 position = this.transform.position;
            for (int i = 0; i < this.obstacleAreas.Length; ++i) {
                Obstacle obstacle = this.obstacleAreas[i];
                Vector3 away = position - obstacle.center;
                away.y = 0;
                float distance = away.magnitude;
                if (distance >= obstacle.radius || distance < 0.0001f) {
                    continue;
                }

                // 0 at the edge of the clearance, 1 at the rock's center
                float push = (obstacle.radius - distance) / obstacle.radius;
                direction += away / distance * (push * 2.0f);
            }

            direction.y = 0;
            return direction.normalized;
        }

        // Sails to the pier, then blends into the exact starting pose. Returns true once docked.
        private bool UpdateDocking() {
            Vector3 toPier = this.pierPosition - this.transform.position;
            toPier.y = 0;
            float distance = toPier.magnitude;

            if (distance > DOCK_BLEND_DISTANCE) {
                SailTowards(this.pierPosition);
                return false;
            }

            float deltaTime = Time.deltaTime;
            float speed = this.moveSpeed * MIN_SPEED_FACTOR;
            this.transform.SetPositionAndRotation(
                Vector3.MoveTowards(this.transform.position, this.pierPosition, speed * deltaTime),
                Quaternion.RotateTowards(this.transform.rotation, this.pierRotation, this.turnSpeed * deltaTime));

            if (distance > DOCKED_DISTANCE) {
                return false;
            }

            // Snap so repeated trips never drift
            this.transform.SetPositionAndRotation(this.pierPosition, this.pierRotation);
            return true;
        }

        // Flat circle around a rock, measured once from its renderer bounds
        private readonly struct Obstacle {
            public readonly Vector3 center;
            public readonly float radius;

            public Obstacle(Vector3 center, float radius) {
                this.center = center;
                this.radius = radius;
            }
        }
    }
}
