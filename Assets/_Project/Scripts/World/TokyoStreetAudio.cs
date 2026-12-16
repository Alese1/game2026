using SwordArt.Audio;
using SwordArt.Core;
using UnityEngine;

namespace SwordArt.World
{
    public sealed class TokyoStreetAudio : MonoBehaviour
    {
        [SerializeField] private Transform player;
        [SerializeField] private TokyoCrossing crossing;

        private static readonly Vector3 Storefront = new Vector3(-42, 1.6f, 11);
        private float _nextStorefront = 4f;
        private float _nextCrosswalk;

        public void Configure(Transform target, TokyoCrossing signal)
        {
            player = target;
            crossing = signal;
        }

        private void Update()
        {
            var audio = GameManager.Instance.Audio;
            float now = Time.timeSinceLevelLoad;
            Vector3 position = player.position;
            if (now >= _nextCrosswalk && crossing.CanStart)
            {
                _nextCrosswalk = now + 2f;
                if (position.sqrMagnitude < 340f)
                    audio.PlayAt(Sfx.TokyoCrosswalk, new Vector3(0, 2f, 0), 0.19f, 1f, 19f);
            }
            if (now < _nextStorefront) return;
            _nextStorefront = now + Random.Range(12f, 22f);
            if ((position - Storefront).sqrMagnitude < 576f)
                audio.PlayAt(Sfx.TokyoStorefront, Storefront, 0.13f, 1f, 24f);
        }
    }
}
