using System.Collections.Generic;
using SwordArt.World;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using static SwordArt.EditorTools.SceneBuilderUtils;

namespace SwordArt.EditorTools
{
    internal static class TokyoStreets
    {
        internal const float RoadHalf = 7.5f;
        internal const float SidewalkHeight = 0.03f;
        private const float RoadHeight = -0.07f;
        private const float Half = CityBuilder.Half;
        private const float CrossWidth = 3.8f;
        private static readonly float[] CrossingSites = { -64f, -14f, 14f, 64f };

        public static TokyoCrossing Build(Transform env, Transform props)
        {
            var ground = Group("Street surfaces", env).transform;
            var markings = Group("Road markings and tactile paving", env).transform;
            var furniture = Group("Streetscape", props).transform;
            foreach (int x in new[] { -1, 1 })
            foreach (int z in new[] { -1, 1 })
            {
                Vector3 a = new Vector3(x * RoadHalf, -0.52f, z * RoadHalf);
                Vector3 b = new Vector3(x * Half, SidewalkHeight, z * Half);
                Slab("Sidewalk block", Vector3.Min(a, b), Vector3.Max(a, b), "M_Sidewalk", ground);
            }
            Surface(ground, "Intersection", -RoadHalf, RoadHalf, -RoadHalf, RoadHalf, false);
            BuildRoad(true, ground, markings, furniture);
            BuildRoad(false, ground, markings, furniture);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                for (int i = -5; i <= 5; i++)
                {
                    var stripe = new Vector3(i * 1.24f, RoadHeight + 0.008f, i * 1.24f * sign);
                    Prim(PrimitiveType.Cube, "Scramble stripe", stripe, new Vector3(0.62f, 0.005f, 2.7f),
                        "M_RoadLine", markings, false, -sign * 45f);
                }
            }
            var lamps = new List<Renderer>();
            for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
            {
                Place("Props/StreetLamp", new Vector3(18.3f * x, SidewalkHeight, 8.7f * z),
                    z > 0 ? 180 : 0, furniture, ColliderMode.None);
                lamps.Add(SignalHead(new Vector3(8.75f * x, SidewalkHeight, 10.9f * z), x > 0 ? 90f : -90f, furniture));
                lamps.Add(SignalHead(new Vector3(10.9f * x, SidewalkHeight, 8.75f * z), z > 0 ? 0f : 180f, furniture));
            }
            var crossing = Group("Shibuya pedestrian phase", furniture).AddComponent<TokyoCrossing>();
            crossing.Configure(lamps.ToArray(), Mat("M_GlowCyan"), Mat("M_GlowOrange"), 0f);
            PointLight("Galleria forecourt", new Vector3(-15, 3.4f, -12), new Color(1f, 0.79f, 0.62f), 2.4f, 11f, furniture);
            PointLight("Arcade frontage", new Vector3(-41, 4.5f, 10), new Color(0.69f, 0.59f, 1f), 2.8f, 14f, furniture);
            return crossing;
        }

        private static void BuildRoad(bool alongX, Transform ground, Transform marks, Transform furniture)
        {
            float start = -Half;
            foreach (float site in CrossingSites)
            {
                if (site > 0 && start < 0)
                {
                    RoadStrip(alongX, start, -RoadHalf, false, ground);
                    start = RoadHalf;
                }
                RoadStrip(alongX, start, site - CrossWidth / 2, false, ground);
                RoadStrip(alongX, site - CrossWidth / 2, site + CrossWidth / 2, true, ground);
                start = site + CrossWidth / 2;

                float line = RoadHeight + 0.008f;
                for (int i = -7; i <= 7; i++)
                    Mark(alongX, "Zebra", site, line, i * 0.92f, CrossWidth - 0.15f, 0.48f, "M_RoadLine", marks);
                for (int side = -1; side <= 1; side += 2)
                {
                    Mark(alongX, "Stop bar", site - (alongX ? side : -side) * 3.35f, line,
                        side * RoadHalf / 2, 0.23f, RoadHalf - 0.22f, "M_RoadLine", marks);
                    Mark(alongX, "Tactile approach", site, SidewalkHeight + 0.008f, side * (RoadHalf + 0.44f),
                        CrossWidth, 0.62f, "M_HazardYellow", marks);
                    for (int row = 0; row < 2; row++)
                    for (int i = -5; i <= 5; i++)
                        Mark(alongX, "Tactile stud", site + i * 0.31f, SidewalkHeight + 0.02f,
                            side * (RoadHalf + 0.3f + row * 0.23f), 0.075f, 0.075f, "M_HazardYellow", marks);
                }
            }
            RoadStrip(alongX, start, Half, false, ground);

            for (float t = -110; t <= 110; t += 4.4f)
            {
                if (Mathf.Abs(t) < 19 || Mathf.Abs(Mathf.Abs(t) - 64) < 5f) continue;
                Mark(alongX, "Centre stripe", t, RoadHeight + 0.008f, 0f, 2.65f, 0.13f, "M_HazardYellow", marks);
                for (int side = -1; side <= 1; side += 2)
                {
                    Mark(alongX, "Lane divider", t, RoadHeight + 0.008f, side * 3.76f, 2.15f, 0.095f, "M_RoadLine", marks);
                    Mark(alongX, "Road edge", t, RoadHeight + 0.008f, side * 7.16f, 4.39f, 0.11f, "M_RoadLine", marks);
                }
            }

            foreach (float t in new[] { -102f, -78f, -48f, -26f, 27f, 47f, 80f, 104f })
            for (int side = -1; side <= 1; side += 2)
            {
                var pos = Coordinate(alongX, t + (side > 0 ? 2.7f : 0), SidewalkHeight, side * 8.6f);
                Place("Props/StreetLamp", pos, alongX ? (side > 0 ? 180f : 0f) : (side > 0 ? -90f : 90f),
                    furniture, ColliderMode.None);
                Mark(alongX, "Paving trim", t, SidewalkHeight + 0.005f, side * 9.15f,
                    7.3f, 0.17f, "M_Concrete", marks);
                if (Mathf.Abs(t) > 34f) Guardrail(alongX, t + 5f, side * 8.05f, furniture);
                var lane = Coordinate(alongX, t, RoadHeight + 0.013f, side * 5.6f);
                var direction = alongX ? Vector3.right * side : Vector3.back * side;
                Arrow(lane, direction, marks);
            }
        }

        private static void RoadStrip(bool alongX, float start, float end, bool crossing, Transform parent)
        {
            if (end - start < 0.001f) return;
            if (alongX) Surface(parent, "Shibuya Avenue", start, end, -RoadHalf, RoadHalf, crossing);
            else Surface(parent, "Station Avenue", -RoadHalf, RoadHalf, start, end, crossing);
        }

        private static void Surface(Transform parent, string name, float x0, float x1, float z0, float z1, bool crossing)
        {
            var road = Slab(crossing ? "Marked crossing" : name,
                new Vector3(x0, -0.52f, z0), new Vector3(x1, RoadHeight, z1), "M_TokyoAsphalt", parent);
            var modifier = road.AddComponent<NavMeshModifier>();
            modifier.overrideArea = true;
            modifier.area = crossing ? 3 : 1;
        }

        private static Renderer SignalHead(Vector3 point, float yaw, Transform parent)
        {
            var forward = Quaternion.Euler(0, yaw, 0) * Vector3.back;
            Prim(PrimitiveType.Cylinder, "Signal post", point + Vector3.up * 1.34f,
                new Vector3(0.085f, 1.34f, 0.085f), "M_Metal", parent, false);
            var box = point + Vector3.up * 2.52f;
            Prim(PrimitiveType.Cube, "Pedestrian signal", box, new Vector3(0.41f, 0.61f, 0.34f), "M_MetalDark", parent, false, yaw);
            var lens = Prim(PrimitiveType.Cube, "Pedestrian indicator", box + forward * 0.18f,
                new Vector3(0.22f, 0.24f, 0.025f), "M_GlowOrange", parent, false, yaw);
            GameObjectUtility.SetStaticEditorFlags(lens, 0);
            Prim(PrimitiveType.Cube, "Signal visor", box + forward * 0.2f + Vector3.up * 0.25f,
                new Vector3(0.38f, 0.07f, 0.23f), "M_MetalDark", parent, false, yaw);
            return lens.GetComponent<Renderer>();
        }

        private static void Guardrail(bool alongX, float along, float across, Transform parent)
        {
            foreach (float height in new[] { 0.39f, 0.74f })
                Mark(alongX, "Guard rail", along, height, across, 4f, 0.066f, "M_Metal", parent, 0.07f);
            foreach (int offset in new[] { -2, 0, 2 })
                Mark(alongX, "Guard rail post", along + offset, 0.42f, across, 0.09f, 0.09f, "M_MetalDark", parent, 0.78f);
        }

        private static void Arrow(Vector3 tip, Vector3 direction, Transform parent)
        {
            float yaw = Quaternion.LookRotation(direction).eulerAngles.y;
            Prim(PrimitiveType.Cube, "Left-hand lane arrow", tip - direction * 0.58f,
                new Vector3(0.13f, 0.006f, 1.06f), "M_RoadLine", parent, false, yaw);
            var side = Vector3.Cross(Vector3.up, direction);
            Prim(PrimitiveType.Cube, "Arrow head", tip + side * 0.19f,
                new Vector3(0.12f, 0.006f, 0.62f), "M_RoadLine", parent, false, yaw - 39f);
            Prim(PrimitiveType.Cube, "Arrow head", tip - side * 0.19f,
                new Vector3(0.12f, 0.006f, 0.62f), "M_RoadLine", parent, false, yaw + 39f);
        }

        private static Vector3 Coordinate(bool x, float along, float y, float across) =>
            x ? new Vector3(along, y, across) : new Vector3(across, y, along);

        private static void Mark(bool x, string name, float along, float y, float across, float length, float depth,
            string material, Transform parent, float height = 0.006f)
        {
            Prim(PrimitiveType.Cube, name, Coordinate(x, along, y, across), Coordinate(x, length, height, depth),
                material, parent, false);
        }
    }
}
