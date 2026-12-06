using System.Collections.Generic;
using Common;
using UnityEngine;
using UnityEngine.AI;

namespace Game {
    public class CustomersHandler : MonoBehaviour {
        [SerializeField]
        private GameObject customerPrefab;

        [SerializeField]
        private int initialSpawnCount = 50;

        // A point on the walkable area customers should spawn in (e.g. the sand). Spawn points must be
        // reachable from here, which keeps customers off disconnected NavMesh areas.
        [SerializeField]
        private Transform spawnAnchor;

        [SerializeField]
        private float spawnRadius = 50;

        // Generators that roaming customers sometimes walk up to. Shared by every spawned customer.
        [SerializeField]
        private Transform[] servingPoints;

        // Random picks allowed per customer before giving up on the rest
        private const int MAX_ATTEMPTS_PER_CUSTOMER = 10;

        // How far a random point may be snapped to reach the NavMesh
        private const float SAMPLE_RADIUS = 2.0f;

        private readonly List<Transform> customerTransforms = new(100);
        public List<Transform> CustomerTransforms => this.customerTransforms;

        private void Awake() {
            Assertion.NotNull(this.customerPrefab);
            Assertion.NotNull(this.spawnAnchor);
            Assertion.IsTrue(this.spawnRadius > 0);
            Assertion.NotNull(this.servingPoints);
        }

        private void Start() {
            // Spawned in Start() instead of Awake() so NavMeshSurface has already loaded its NavMesh in OnEnable
            SpawnInitialCustomers();
        }

        private void SpawnInitialCustomers() {
            if (!NavMesh.SamplePosition(this.spawnAnchor.position, out NavMeshHit anchorHit, SAMPLE_RADIUS, NavMesh.AllAreas)) {
                Debug.LogError("CustomerSpawnHandler: spawnAnchor is not on the NavMesh.", this);
                return;
            }

            Vector3 anchor = anchorHit.position;
            NavMeshPath path = new(); // Allocated once for the whole batch

            int spawned = 0;
            int maxAttempts = this.initialSpawnCount * MAX_ATTEMPTS_PER_CUSTOMER;
            for (int attempt = 0; attempt < maxAttempts && spawned < this.initialSpawnCount; ++attempt) {
                if (!TryGetSpawnPosition(anchor, path, out Vector3 position)) {
                    continue;
                }

                Quaternion rotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
                GameObject instanceGo = Instantiate(this.customerPrefab, position, rotation, this.transform);
                instanceGo.GetRequiredComponent<CustomerBehaviour>().SetServingPoints(this.servingPoints);
                this.customerTransforms.Add(instanceGo.transform);
                ++spawned;
            }

            if (spawned < this.initialSpawnCount) {
                Debug.LogWarning($"CustomerSpawnHandler: only spawned {spawned} of {this.initialSpawnCount} customers.", this);
            }
        }

        // Picks a random NavMesh point within spawnRadius of the anchor that is fully reachable from it
        private bool TryGetSpawnPosition(Vector3 anchor, NavMeshPath path, out Vector3 position) {
            Vector2 offset = Random.insideUnitCircle * this.spawnRadius;
            Vector3 candidate = anchor + new Vector3(offset.x, 0, offset.y);

            if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, SAMPLE_RADIUS, NavMesh.AllAreas)
                && NavMesh.CalculatePath(anchor, hit.position, NavMesh.AllAreas, path)
                && path.status == NavMeshPathStatus.PathComplete) {
                position = hit.position;
                return true;
            }

            position = default;
            return false;
        }

        // Returns the customer closest to startingPosition that meets the condition, or null if none does
        public GameObject ResolveNearestCustomer(Vector3 referencePosition, ICondition<GameObject> condition) {
            Assertion.NotNull(condition);

            GameObject nearest = null;
            float nearestSqrDistance = float.MaxValue;

            for (int i = 0; i < this.customerTransforms.Count; ++i) {
                Transform customerTransform = this.customerTransforms[i];
                if (!customerTransform) {
                    // Customer was destroyed but is still in the list
                    continue;
                }

                // Distance check first so the condition only runs on customers that would be closer
                float sqrDistance = (customerTransform.position - referencePosition).sqrMagnitude;
                if (sqrDistance >= nearestSqrDistance) {
                    continue;
                }

                GameObject customer = customerTransform.gameObject;
                if (!condition.IsMet(customer)) {
                    continue;
                }

                nearest = customer;
                nearestSqrDistance = sqrDistance;
            }

            return nearest;
        }
    }
}
