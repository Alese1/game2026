using UnityEngine;

namespace SwordArt.NPC
{
    /// <summary>Scene-owned pool. Distant actors keep their route and identity while inactive.</summary>
    public sealed class TokyoPopulation : MonoBehaviour
    {
        [SerializeField] private Transform player;
        [SerializeField] private NPCController[] residents;
        [SerializeField, Min(20f)] private float activityRadius = 108f;
        [SerializeField, Range(1, 50)] private int activeLimit = 40;

        private float _nextCheck;
        private int[] _order;
        private float[] _distance;

        public int ActiveCount { get; private set; }
        public int Capacity => residents.Length;

        public void Configure(Transform target, NPCController[] pool)
        {
            player = target;
            residents = pool;
        }

        private void Awake()
        {
            _order = new int[residents.Length];
            _distance = new float[residents.Length];
        }

        private void Update()
        {
            if (Time.time < _nextCheck) return;
            _nextCheck = Time.time + 0.45f;
            Vector3 origin = player.position;
            float enter = activityRadius * activityRadius;
            float leave = (activityRadius + 12f) * (activityRadius + 12f);
            for (int i = 0; i < residents.Length; i++)
            {
                var npc = residents[i];
                float distance = (npc.transform.position - origin).sqrMagnitude;
                float limit = npc.gameObject.activeSelf ? leave : enter;
                _distance[i] = npc.IsInConversation ? -1f : distance > limit ? float.PositiveInfinity :
                    distance * (npc.gameObject.activeSelf ? 0.9f : 1f);
                _order[i] = i;
            }

            System.Array.Sort(_distance, _order);
            ActiveCount = 0;
            for (int rank = 0; rank < _order.Length; rank++)
            {
                var npc = residents[_order[rank]];
                bool active = npc.IsInConversation || (rank < activeLimit && !float.IsPositiveInfinity(_distance[rank]));
                if (npc.gameObject.activeSelf != active) npc.gameObject.SetActive(active);
                if (active) ActiveCount++;
            }
        }
    }
}
