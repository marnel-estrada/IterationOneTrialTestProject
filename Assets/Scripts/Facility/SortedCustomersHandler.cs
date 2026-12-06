using System.Collections.Generic;
using Common;
using UnityEngine;
using UnityEngine.AI;

namespace Game {
    /// <summary>
    /// A utility that sorts the customers by distance so that resolving the nearest would be faster.
    /// </summary>
    public class SortedCustomersHandler {
        // Customers this close by NavMesh path are taken without checking the rest
        private const float IMMEDIATE_PATH_DISTANCE = 5.0f;

        // How far a position may be snapped to reach the NavMesh
        private const float SAMPLE_RADIUS = 2.0f;

        private readonly Transform referenceTransform;
        private readonly List<CustomerEntry> customerEntries = new(100);

        // Path and corner buffer reused across calls so resolving doesn't allocate
        private readonly NavMeshPath path = new();
        private readonly Vector3[] pathCorners = new Vector3[32];

        public SortedCustomersHandler(Transform referenceTransform) {
            this.referenceTransform = referenceTransform;
        }

        public void Init(List<Transform> customerTransforms) {
            this.customerEntries.Clear();

            foreach (Transform transform in customerTransforms) {
                float sqrDistance = (transform.position - this.referenceTransform.position).sqrMagnitude;
                this.customerEntries.Add(new CustomerEntry(transform, sqrDistance));
            }

            // Nearest first
            this.customerEntries.Sort(SqrDistanceComparer.INSTANCE);
        }

        // Refreshes each entry's sqrDistance to referenceTransform, then re-sorts nearest first.
        // The owner must call this, since this class isn't a MonoBehaviour.
        public void Update() {
            Vector3 referencePosition = this.referenceTransform.position;
            for (int i = 0; i < this.customerEntries.Count; ++i) {
                CustomerEntry entry = this.customerEntries[i];

                // Destroyed customers sort last
                entry.sqrDistance = entry.transform
                    ? (entry.transform.position - referencePosition).sqrMagnitude
                    : float.MaxValue;

                this.customerEntries[i] = entry; // Write back since CustomerEntry is a struct
            }

            // Insertion sort since the list stays nearly sorted between frames (close to O(n))
            for (int i = 1; i < this.customerEntries.Count; ++i) {
                CustomerEntry current = this.customerEntries[i];
                int j = i - 1;
                while (j >= 0 && this.customerEntries[j].sqrDistance > current.sqrDistance) {
                    this.customerEntries[j + 1] = this.customerEntries[j];
                    --j;
                }

                this.customerEntries[j + 1] = current;
            }
        }

        // Returns the customer with the shortest NavMesh path to referenceTransform that meets the condition,
        // or null if none does
        public GameObject ResolveNearest(ICondition<GameObject> condition) {
            Assertion.NotNull(condition);

            if (!NavMesh.SamplePosition(this.referenceTransform.position, out NavMeshHit referenceHit, SAMPLE_RADIUS, NavMesh.AllAreas)) {
                Debug.LogError("SortedCustomersHandler: referenceTransform is not on the NavMesh.");
                return null;
            }

            Vector3 target = referenceHit.position;
            GameObject nearest = null;
            float nearestPathDistance = float.MaxValue;

            for (int i = 0; i < this.customerEntries.Count; ++i) {
                CustomerEntry entry = this.customerEntries[i];

                // A path is never shorter than the straight line, and entries are sorted by that,
                // so no later customer can beat the best path found so far
                if (entry.sqrDistance >= nearestPathDistance * nearestPathDistance) {
                    break;
                }

                if (!entry.transform) {
                    // Destroyed customers sort last, so the rest are destroyed too
                    break;
                }

                GameObject customer = entry.transform.gameObject;
                if (!condition.IsMet(customer)) {
                    continue;
                }

                if (!TryGetPathDistance(entry.transform.position, target, out float pathDistance)) {
                    continue;
                }

                if (pathDistance <= IMMEDIATE_PATH_DISTANCE) {
                    return customer;
                }

                if (pathDistance < nearestPathDistance) {
                    nearest = customer;
                    nearestPathDistance = pathDistance;
                }
            }

            return nearest;
        }

        // Length of the NavMesh path from start to target. False if no complete path exists.
        private bool TryGetPathDistance(Vector3 start, Vector3 target, out float distance) {
            distance = 0;
            if (!NavMesh.SamplePosition(start, out NavMeshHit startHit, SAMPLE_RADIUS, NavMesh.AllAreas)
                || !NavMesh.CalculatePath(startHit.position, target, NavMesh.AllAreas, this.path)
                || this.path.status != NavMeshPathStatus.PathComplete) {
                return false;
            }

            // GetCornersNonAlloc instead of path.corners, which allocates a new array each call
            int cornerCount = this.path.GetCornersNonAlloc(this.pathCorners);
            for (int i = 1; i < cornerCount; ++i) {
                distance += Vector3.Distance(this.pathCorners[i - 1], this.pathCorners[i]);
            }

            return true;
        }

        private struct CustomerEntry {
            public readonly Transform transform;
            public float sqrDistance;

            public CustomerEntry(Transform transform, float sqrDistance) {
                this.transform = transform;
                this.sqrDistance = sqrDistance;
            }
        }

        // Cached instance so sorting doesn't allocate a comparer or delegate per call
        private sealed class SqrDistanceComparer : IComparer<CustomerEntry> {
            public static readonly SqrDistanceComparer INSTANCE = new();

            public int Compare(CustomerEntry a, CustomerEntry b) {
                return a.sqrDistance.CompareTo(b.sqrDistance);
            }
        }
    }
}