using UnityEngine;
using UnityEngine.AI;

namespace SwordArt.World
{
    /// <summary>Repairs positions from earlier city layouts before enabling the player controller.</summary>
    public sealed class TokyoSpawnBounds : MonoBehaviour
    {
        [SerializeField] private float halfExtent;
        [SerializeField] private LayerMask solidMask;
        [SerializeField] private Vector3[] safeLocations;

        public void Configure(float extent, LayerMask mask, Vector3[] sites)
        {
            halfExtent = extent;
            solidMask = mask;
            safeLocations = sites;
        }

        public Vector3 Resolve(Vector3 saved, CharacterController body, Vector3 fallback)
        {
            if (!float.IsFinite(saved.x) || !float.IsFinite(saved.y) || !float.IsFinite(saved.z)) return fallback;
            Physics.SyncTransforms();
            if (Mathf.Abs(saved.y) < 0.8f && TryAt(saved, body, out var valid) &&
                Mathf.Abs(saved.y - valid.y) <= 0.55f)
                return valid;

            var search = new Vector3(Mathf.Clamp(saved.x, -halfExtent + 1, halfExtent - 1), 0,
                Mathf.Clamp(saved.z, -halfExtent + 1, halfExtent - 1));
            Vector3 best = fallback;
            float distance = float.PositiveInfinity;
            if (NavMesh.SamplePosition(search, out var nearest, 18f, NavMesh.AllAreas))
                Consider(nearest.position);

            // Search around the saved horizontal location first, then use the district access points.
            for (float radius = 0f; radius <= 12f; radius += 0.6f)
            {
                int count = Mathf.Max(1, Mathf.CeilToInt(radius * 6.28f / 0.6f));
                for (int i = 0; i < count; i++)
                {
                    float angle = i * 2 * Mathf.PI / count;
                    Consider(search + radius * new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)));
                }
                if ((best - search).sqrMagnitude <= radius * radius + 0.05f) break;
            }
            foreach (var candidate in safeLocations) Consider(candidate);
            return best;

            void Consider(Vector3 candidate)
            {
                var offset = candidate - saved;
                float score = offset.x * offset.x + offset.z * offset.z;
                if (score >= distance || !TryAt(candidate, body, out var position)) return;
                best = position;
                distance = score;
            }
        }

        private bool TryAt(Vector3 point, CharacterController body, out Vector3 position)
        {
            position = default;
            float border = halfExtent - body.radius - 0.5f;
            if (Mathf.Abs(point.x) > border || Mathf.Abs(point.z) > border) return false;
            if (!Physics.Raycast(new Vector3(point.x, 0.75f, point.z), Vector3.down, out var floor, 0.95f,
                    solidMask, QueryTriggerInteraction.Ignore) || floor.normal.y < 0.85f)
                return false;

            position = floor.point + Vector3.up * 0.055f;
            float radius = body.radius;
            Vector3 center = position + body.center;
            float stem = Mathf.Max(0, body.height / 2 - radius);
            return !Physics.CheckCapsule(center - Vector3.up * stem, center + Vector3.up * stem, radius,
                solidMask, QueryTriggerInteraction.Ignore);
        }
    }
}
