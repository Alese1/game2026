using UnityEngine;

namespace SwordArt.World
{
    /// <summary>Shared scramble phase for the pedestrian signals at one intersection.</summary>
    public sealed class TokyoCrossing : MonoBehaviour
    {
        public const int PedestrianArea = 1;
        public const int CrossingArea = 1 << 3;

        [SerializeField] private Renderer[] pedestrianLamps;
        [SerializeField] private Material walk;
        [SerializeField] private Material stop;
        [SerializeField] private float phaseOffset;

        private bool? _lastWalk;
        private float Phase => Mathf.Repeat(Time.time + phaseOffset, 38f);
        public bool CanStart => Phase < 7f;

        public void Configure(Renderer[] lamps, Material walkMaterial, Material stopMaterial, float offset)
        {
            pedestrianLamps = lamps;
            walk = walkMaterial;
            stop = stopMaterial;
            phaseOffset = offset;
        }

        private void Update()
        {
            bool showingWalk = Phase < 24f && (Phase < 20f || Mathf.FloorToInt(Phase * 3) % 2 == 0);
            if (_lastWalk == showingWalk) return;
            _lastWalk = showingWalk;
            foreach (var lamp in pedestrianLamps)
                lamp.sharedMaterial = showingWalk ? walk : stop;
        }
    }
}
