using SwordArt.Core;
using SwordArt.UI;
using UnityEngine;
using UnityEngine.UI;

namespace SwordArt.World
{
    /// <summary>Toggleable north-up city map drawn from the same coordinates as the scene.</summary>
    public sealed class TokyoCityMap : MonoBehaviour
    {
        [System.Serializable]
        public struct Location
        {
            public string title;
            public Vector2 point;
            public Color color;

            public Location(string title, float x, float z, Color color)
            {
                this.title = title;
                point = new Vector2(x, z);
                this.color = color;
            }
        }

        [SerializeField] private Transform player;
        [SerializeField] private float halfExtent;
        [SerializeField] private Location[] locations;

        private const float PlotSize = 322f;
        private RectTransform _map;
        private RectTransform _playerDot;
        private Canvas _canvas;
        private bool _shown;

        public void Configure(Transform target, float extent, Location[] markers)
        {
            player = target;
            halfExtent = extent;
            locations = markers;
        }

        private void Start()
        {
            _canvas = UIKit.CreateCanvas("Tokyo Map HUD", 6, transform);
            _canvas.GetComponent<GraphicRaycaster>().enabled = false;
            var corner = Vector2.one;
            UIKit.Text(_canvas.transform, "Map key", "[M] Карта Токио", 19, Color.white, TextAnchor.MiddleRight)
                .rectTransform.PlaceAt(corner, new Vector2(-30, -31), new Vector2(220, 34));
            var panel = UIKit.Image(_canvas.transform, "Tokyo", new Color(0.035f, 0.065f, 0.11f, 0.97f), UIKit.Rounded);
            _map = panel.rectTransform.PlaceAt(corner, new Vector2(-28, -72), new Vector2(535, 397));
            var plot = UIKit.Image(_map, "Districts", new Color(0.12f, 0.16f, 0.23f));
            plot.rectTransform.Place(Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(18, 19), Vector2.one * PlotSize);
            var plotRoot = plot.rectTransform;
            Sector(plotRoot, "Акихабара", -1, 1, new Color(0.24f, 0.16f, 0.34f));
            Sector(plotRoot, "Сакура", 1, 1, new Color(0.18f, 0.29f, 0.24f));
            Sector(plotRoot, "Сибуя", -1, -1, new Color(0.35f, 0.22f, 0.19f));
            Sector(plotRoot, "Деловой район", 1, -1, new Color(0.13f, 0.25f, 0.35f));
            UIKit.Image(plotRoot, "Park grounds", new Color(0.20f, 0.32f, 0.22f))
                .rectTransform.PlaceAt(Vector2.one * 0.5f, ToPlot(new Vector2(-61.5f, -65.5f)), ToPlot(new Vector2(49, 55)));
            var road = new Color(0.42f, 0.47f, 0.54f);
            UIKit.Image(plotRoot, "East-West", road).rectTransform.PlaceAt(Vector2.one * 0.5f, Vector2.zero, new Vector2(PlotSize, 19));
            UIKit.Image(plotRoot, "North-South", road).rectTransform.PlaceAt(Vector2.one * 0.5f, Vector2.zero, new Vector2(19, PlotSize));
            UIKit.Text(_map, "Title", "ТОКИО", 26, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold)
                .rectTransform.Place(Vector2.up, Vector2.up, Vector2.up, new Vector2(18, -10), new Vector2(270, 38));
            UIKit.Text(_map, "North", "↑ СЕВЕР", 16, road * 1.5f, TextAnchor.MiddleRight)
                .rectTransform.Place(Vector2.up, Vector2.up, Vector2.up, new Vector2(194, -13), new Vector2(146, 32));

            for (int i = 0; i < locations.Length; i++)
            {
                var site = locations[i];
                Dot(plotRoot, site.title, site.color, ToPlot(site.point), 13);
                var line = new Vector2(355, 310 - i * 36);
                Dot(_map, site.title + " swatch", site.color, line, 12, Vector2.zero);
                UIKit.Text(_map, site.title, site.title, 18, Color.white).rectTransform
                    .Place(Vector2.zero, Vector2.zero, new Vector2(0, 0.5f), line + Vector2.right * 14, new Vector2(157, 28));
            }
            _playerDot = UIKit.Text(plotRoot, "Player", "▲", 25, Color.white, TextAnchor.MiddleCenter,
                FontStyle.Bold).rectTransform.PlaceAt(Vector2.one * 0.5f, Vector2.zero, new Vector2(30, 30));
            _map.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (InputGate.IsBlocked)
            {
                _canvas.enabled = false;
                return;
            }
            _canvas.enabled = true;
            if (GameManager.Instance.Input.CityMap.WasPressedThisFrame())
            {
                _shown = !_shown;
                _map.gameObject.SetActive(_shown);
            }
            if (!_shown) return;
            _playerDot.anchoredPosition = ToPlot(new Vector2(player.position.x, player.position.z));
            _playerDot.localRotation = Quaternion.Euler(0, 0, -player.eulerAngles.y);
        }

        private Vector2 ToPlot(Vector2 world) => world * (PlotSize / (halfExtent * 2));

        private static void Sector(RectTransform plot, string name, int x, int z, Color color)
        {
            Vector2 center = new Vector2(x, z) * (PlotSize * 0.25f);
            UIKit.Image(plot, name, color).rectTransform.PlaceAt(Vector2.one * 0.5f, center, Vector2.one * (PlotSize * 0.5f - 2f));
            UIKit.Text(plot, name, name, 15, new Color(0.86f, 0.91f, 0.96f), TextAnchor.MiddleCenter)
                .rectTransform.PlaceAt(Vector2.one * 0.5f, center + Vector2.up * (z * 60f), new Vector2(145, 26));
        }

        private static void Dot(Transform parent, string name, Color color, Vector2 position,
            float diameter, Vector2? anchor = null)
        {
            Vector2 origin = anchor ?? Vector2.one * 0.5f;
            UIKit.Image(parent, name, color, UIKit.Circle, false).rectTransform
                .Place(origin, origin, Vector2.one * 0.5f, position, Vector2.one * diameter);
        }
    }
}
