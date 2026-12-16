using SwordArt.Combat;
using SwordArt.Core;
using SwordArt.NPC;
using SwordArt.World;
using UnityEditor;
using UnityEngine;
using static SwordArt.EditorTools.SceneBuilderUtils;

namespace SwordArt.EditorTools
{
    /// <summary>
    /// Builds the real-world Japanese city district: crossroads, four blocks (apartment, shop,
    /// office, park), street furniture, enterable shop and office lobby, NPCs, lighting, NavMesh.
    /// Run manually: SwordArt/Build/City.
    /// </summary>
    public static class CityBuilder
    {
        public const string ScenePath = ProjectSetup.Root + "Scenes/RealWorld/City.unity";
        public const float Half = 116f;

        [MenuItem("SwordArt/Build/City", priority = 10)]
        public static void Build()
        {
            var scene = NewScene();
            var env = Group("Environment").transform;
            var props = Group("Props").transform;
            var interactables = Group("Interactables").transform;
            var npcs = Group("NPCs").transform;
            var spawns = Group("SpawnPoints").transform;

            SetupLighting(new Vector3(34f, -126f, 0f), new Color(1f, 0.89f, 0.76f), 1.22f, new Color(0.45f, 0.55f, 0.7f), new Color(0.4f, 0.38f, 0.36f), 0.9f,
                new Color(0.62f, 0.7f, 0.82f), new Color(0.55f, 0.55f, 0.55f), new Color(0.3f, 0.28f, 0.26f), new Color(0.72f, 0.78f, 0.86f), 0.0048f, "Sky_City");
            CreateVolume("Volume_City", 0.44f, 0.11f, 8f, 1f, new Color(1f, 0.98f, 0.95f), 0.2f);

            TokyoArchitecture.PreparePalette();
            var crossings = TokyoStreets.Build(env, props);
            TokyoArchitecture.Build(env, props, interactables);
            BuildShopInterior(props, interactables);
            BuildOfficeInterior(props, interactables);
            BuildPark(props);

            // Boundaries (keep the player inside the district).
            InvisibleWall("Bound_N", new Vector3(0, 5, Half), new Vector3(Half * 2, 12, 1), env);
            InvisibleWall("Bound_S", new Vector3(0, 5, -Half), new Vector3(Half * 2, 12, 1), env);
            InvisibleWall("Bound_E", new Vector3(Half, 5, 0), new Vector3(1, 12, Half * 2), env);
            InvisibleWall("Bound_W", new Vector3(-Half, 5, 0), new Vector3(1, 12, Half * 2), env);

            var defaultSpawn = Spawn(SpawnIds.Default, new Vector3(11f, 0.1f, 11f), 225f, spawns);
            Spawn(SpawnIds.CityApartmentEntrance, new Vector3(22f, 0.1f, 8.1f), 180f, spawns);

            var nav = BakeNavMesh(ProjectSetup.Root + "Scenes/RealWorld", "City", new Vector3(0, 0.5f, 0), new Vector3(Half * 2, 4, Half * 2));
            nav.transform.SetParent(env);

            var residents = TokyoCrowd.Build(npcs, crossings);

            var player = CreateThirdPersonPlayer(defaultSpawn.transform.position, 225f, 3.6f);
            var context = CreateContext(WorldType.RealWorld, player.transform, defaultSpawn);
            int solid = ~((1 << LayerMask.NameToLayer(ProjectSetup.PlayerLayer)) |
                (1 << LayerMask.NameToLayer(ProjectSetup.CharacterLayer)));
            context.gameObject.AddComponent<TokyoSpawnBounds>().Configure(Half, solid, TokyoArchitecture.SafeLocations);
            context.gameObject.AddComponent<TokyoCityMap>().Configure(player.transform, Half, TokyoArchitecture.MapLocations);
            context.gameObject.AddComponent<TokyoStreetAudio>().Configure(player.transform, crossings);
            npcs.gameObject.AddComponent<TokyoPopulation>().Configure(player.transform, residents);

            Save(scene, ScenePath);
        }

        private static void BuildShopInterior(Transform props, Transform interactables)
        {
            var shop = Group("ShopInterior", props).transform;
            var counter = Place("Props/ShopCounter", new Vector3(-20f, 0.1f, 16.6f), 180f, interactables, ColliderMode.Box);
            counter.name = "ShopCounter";
            MakeInteractable<ShopCounter>(counter, "Купить");
            for (int i = 0; i < 3; i++)
            {
                Place("Props/ShopShelf", new Vector3(-26.3f, 0.1f, 11.5f + i * 2.4f), 90f, shop, ColliderMode.Box, SurfaceType.Metal);
                Place("Props/ShopShelf", new Vector3(-13.7f, 0.1f, 11.5f + i * 2.4f), -90f, shop, ColliderMode.Box, SurfaceType.Metal);
            }
            Place("Props/WeaponRack", new Vector3(-23.5f, 0.1f, 18.5f), 180f, shop, ColliderMode.Box, SurfaceType.Metal);
            Place("Props/WeaponRack", new Vector3(-16.5f, 0.1f, 18.5f), 180f, shop, ColliderMode.Box, SurfaceType.Metal);
            PointLight("ShopLight_A", new Vector3(-22f, 4f, 13.5f), new Color(1f, 0.97f, 0.92f), 3f, 9f, shop);
            PointLight("ShopLight_B", new Vector3(-18f, 4f, 16.5f), new Color(1f, 0.97f, 0.92f), 3f, 9f, shop);
        }

        private static void BuildOfficeInterior(Transform props, Transform interactables)
        {
            var office = Group("OfficeInterior", props).transform;
            Place("Props/ReceptionDesk", new Vector3(22f, 0.1f, -14.5f), 0f, office, ColliderMode.Box);
            for (int i = 0; i < 3; i++)
            {
                var desk = Place("Props/OfficeDesk", new Vector3(17f + i * 5f, 0.1f, -21.5f), 0f, i == 1 ? interactables : office, ColliderMode.Box);
                if (i == 1)
                {
                    desk.name = "JobTerminal";
                    MakeInteractable<JobTerminal>(desk, "Начать работу (ввод данных)");
                }
            }
            Place("Props/OfficePlant", new Vector3(14f, 0.1f, -12.3f), 0f, office, ColliderMode.Box);
            Place("Props/OfficePlant", new Vector3(30f, 0.1f, -12.3f), 0f, office, ColliderMode.Box);
            Place("Props/OfficePlant", new Vector3(30f, 0.1f, -24f), 0f, office, ColliderMode.Box);
            PointLight("OfficeLight_A", new Vector3(19f, 4f, -16f), new Color(0.95f, 0.98f, 1f), 3f, 10f, office);
            PointLight("OfficeLight_B", new Vector3(25f, 4f, -20f), new Color(0.95f, 0.98f, 1f), 3f, 10f, office);
        }

        private static void BuildPark(Transform props)
        {
            var park = Group("Park", props).transform;
            Place("Props/Fountain", new Vector3(-61f, 0.04f, -66f), 0f, park, ColliderMode.Mesh, SurfaceType.Concrete);
            float[] angles = { 45, 135, 225, 315 };
            foreach (float a in angles)
            {
                var dir = Quaternion.Euler(0, a, 0) * Vector3.forward;
                Place("Props/Bench", new Vector3(-61f, 0.04f, -66f) + dir * 6.5f, a, park, ColliderMode.Box, SurfaceType.Wood);
            }
            var rnd = new System.Random(7);
            for (int i = 0; i < 16; i++)
            {
                var p = new Vector3(-80 + (float)rnd.NextDouble() * 38, 0.04f, -80 + (float)rnd.NextDouble() * 38);
                if (Mathf.Abs(p.x + 61f) < 4.5f || Mathf.Abs(p.z + 66f) < 4.5f) continue;
                Place(i % 2 == 0 ? "Props/Tree_A" : "Props/Tree_B", p, (float)rnd.NextDouble() * 360f, park, ColliderMode.None);
            }
            Place("Props/TrashBins", new Vector3(-65f, 0.04f, -60f), 0f, park, ColliderMode.Box);
        }

    }
}
