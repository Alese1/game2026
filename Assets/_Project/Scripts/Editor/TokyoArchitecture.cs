using System.Linq;
using SwordArt.Combat;
using SwordArt.Core;
using SwordArt.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static SwordArt.EditorTools.SceneBuilderUtils;

namespace SwordArt.EditorTools
{
    internal static class TokyoArchitecture
    {
        private const float Street = TokyoStreets.SidewalkHeight;
        private const string TokyoModels = "Tokyo/";

        public static readonly Vector3[] SafeLocations =
        {
            At(11, 11), At(22, 8.1f), At(-20, 8.2f), At(22, -9.3f), At(-45, -59), At(-49, -9),
            At(-64, 10), At(64, 10), At(64, -10), At(-64, -10), At(10, 64), At(-10, 64),
            At(10, -64), At(-10, -64), At(39, 56), At(-38, 55), At(47, -42)
        };

        public static readonly TokyoCityMap.Location[] MapLocations =
        {
            new("Квартира", 22, 14, new Color(1f, 0.66f, 0.66f)),
            new("Магазин GGO", -20, 14, new Color(0.44f, 1f, 0.85f)),
            new("Работа", 22, -18, new Color(0.56f, 0.78f, 1f)),
            new("Парк Сакура", -61, -66, new Color(0.67f, 0.89f, 0.47f)),
            new("Метро A1", -50, -11, new Color(1f, 0.83f, 0.48f)),
            new("Перекрёсток", 0, 0, new Color(0.9f, 0.74f, 1f))
        };

        public static void PreparePalette()
        {
            const string path = ProjectSetup.MaterialsDir + "M_TokyoAsphalt.mat";
            var asphalt = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (asphalt == null)
            {
                asphalt = new Material(Mat("M_Asphalt"));
                AssetDatabase.CreateAsset(asphalt, path);
            }
            asphalt.SetColor("_BaseColor", new Color(0.29f, 0.30f, 0.33f));
            EditorUtility.SetDirty(asphalt);
        }

        public static void Build(Transform env, Transform props, Transform interactables)
        {
            var signs = new Signs();
            var central = Group("Shibuya · commercial frontage", env).transform;
            var technology = Group("Akihabara · electronics district", env).transform;
            var residential = Group("Sakura Heights · residential lanes", env).transform;
            var offices = Group("Nishikawa · business district", env).transform;
            var park = Group("Sakura Park · greenway", env).transform;

            BuildLandmarks(central, technology, residential, offices, interactables, signs);
            BuildShibuya(central, props, interactables, signs);
            BuildAkihabara(technology, props, signs);
            BuildResidential(residential, props, signs);
            BuildOffices(offices, props, signs);
            BuildParkGround(park, signs);
            BuildSkyline(env);
        }

        private static void BuildLandmarks(Transform central, Transform technology, Transform residential, Transform offices,
            Transform interactables, Signs signs)
        {
            Building("Buildings/Building_Apartment", 22, 16, 180, residential, ColliderMode.Box, y: 0, name: "ApartmentBuilding_Home");
            var door = Group("Door_Apartment", interactables);
            door.transform.position = new Vector3(22f, 1.2f, 9.79f);
            door.AddComponent<BoxCollider>().size = new Vector3(2.18f, 2.4f, 0.38f);
            door.AddComponent<SceneDoor>().Configure(SceneNames.Apartment, SpawnIds.ApartmentDoor, "Войти домой", "Квартира");
            signs.Panel(4, new Vector3(22, 3.87f, 9.63f), 3.2f, 0, residential, height: 1.22f);

            Building("Buildings/Building_Shop", -20, 14, 180, technology, ColliderMode.Mesh, y: 0);
            signs.Panel(6, new Vector3(-20, 4.11f, 8.74f), 5.5f, 0, technology, height: 1.28f);
            Building("Buildings/Building_Office", 22, -18, 0, offices, ColliderMode.Mesh, y: 0);
            signs.Panel(5, new Vector3(22, 4.35f, -10.62f), 5.5f, 180, offices, height: 1f);
            Building(TokyoModels + "CrossingGalleria", -22, -22, 0, central);
            signs.Panel(0, new Vector3(-22, 13.1f, -13.42f), 14.2f, 180, central, true);
            signs.Panel(13, new Vector3(-10.92f, 8.1f, -20.0f), 7.9f, -90, central, true);
            signs.Panel(12, new Vector3(-22, 4.22f, -13.36f), 4.5f, 180, central, height: 1.15f);

            foreach (var item in new[]
            {
                (new Vector3(11.7f, 1.93f, 16.0f), 0f, 11),
                (new Vector3(-11.3f, 1.93f, 18.6f), -90f, 1),
                (new Vector3(33.4f, 1.93f, -10.2f), 180f, 15),
                (new Vector3(-11.9f, 1.93f, -18.3f), -90f, 0)
            })
                signs.Directory(item.Item3, item.Item1, item.Item2, central);
        }

        private static void BuildShibuya(Transform parent, Transform props, Transform interactables, Signs signs)
        {
            Building(TokyoModels + "ArcadeExchange", -40, -20, 0, parent);
            signs.Panel(7, new Vector3(-40, 4.1f, -13.42f), 5.0f, 180, parent, height: 1.2f);
            Building(TokyoModels + "MetroEntrance", -52, -13.3f, 0, parent);
            signs.Panel(8, new Vector3(-52, 2.92f, -10.72f), 3.5f, 180, parent, height: 0.53f);
            Building("Buildings/Building_Tower_B", -62, -22, 0, parent);
            Building(TokyoModels + "CrossingGalleria", -84, -22, 0, parent, scale: 0.86f);
            signs.Panel(12, new Vector3(-84, 7.1f, -14.55f), 8f, 180, parent);
            Building(TokyoModels + "ArcadeExchange", -104, -20, 0, parent);
            signs.Panel(9, new Vector3(-104, 4.26f, -13.41f), 5.2f, 180, parent, height: 1.3f);

            for (int i = 0; i < 4; i++)
            {
                float z = -45 - i * 19.5f;
                Building(i % 2 == 0 ? TokyoModels + "GlassAnnex" : "Buildings/Building_Tower_A", -20.5f, z, 90,
                    parent, scale: 0.86f + (i % 3) * 0.065f);
                Building(i % 2 == 0 ? "Buildings/Building_Tower_B" : TokyoModels + "ArcadeExchange", -104, z,
                    i % 2 == 0 ? 90 : 0, parent, scale: 0.88f + (i % 3) * 0.11f);
            }
            Paving("Metro forecourt", -51, -9.4f, 12, 3.5f, props);
            Paving("Galleria promenade", -27, -11.25f, 34, 4.5f, props);
            Paving("Park approach", -64, -34, 46f, 5f, props);
            Place("Props/BusStop", At(-35, -8.7f), 180, props, ColliderMode.None);
            Place("Props/Planter", At(-31.5f, -12.8f), 0, props, ColliderMode.Box);
            Place("Props/Bench", At(-56.5f, -11.4f), -90, props, ColliderMode.Box);
            Place("Props/TrashBins", At(-47, -12.3f), 90, props, ColliderMode.Box);

            var poster = Group("Bullet of Bullets street poster", interactables);
            poster.transform.position = new Vector3(-37.15f, 1.24f, -8.82f);
            poster.AddComponent<BoxCollider>().size = new Vector3(1.55f, 0.81f, 0.22f);
            poster.AddComponent<InfoPoint>().Configure("Прочитать афишу", "Bullet of Bullets", new[]
            {
                "Открыта регистрация на Bullet of Bullets. Подключение через FullDive, запись в лобби Gun Gale Online.",
                "Афиши и демонстрационные гарнитуры можно посмотреть в Акихабаре, напротив перекрёстка."
            });
            signs.Panel(3, poster.transform.position + Vector3.forward * 0.12f, 1.56f, 180, props);
        }

        private static void BuildAkihabara(Transform parent, Transform props, Signs signs)
        {
            float[] front = { -40, -58, -79, -102 };
            int[] tiles = { 1, 2, 14, 9 };
            for (int i = 0; i < front.Length; i++)
            {
                float x = front[i];
                bool large = i == 2;
                float z = large ? 20f : 18f;
                float facade = z - (large ? 8.5f : 6.5f);
                Building(large ? TokyoModels + "CrossingGalleria" : TokyoModels + "ArcadeExchange", x, z, 180, parent);
                signs.Panel(tiles[i], new Vector3(x, i == 0 ? 11 : 7.2f, facade - 0.09f), large ? 11f : 8.8f, 0,
                    parent, true);
                signs.Panel(i == 0 ? 3 : tiles[i], new Vector3(x, 4.19f, facade - 0.1f), 5.7f, 0, parent, height: 1.25f);
                if (i < 3)
                {
                    signs.Stack(new Vector3(x + (large ? 10.5f : 6.05f), 8.1f, facade - 0.7f),
                        0, parent, 2, 14, 3);
                    string neon = i == 1 ? "M_NeonBlue" : "M_NeonPink";
                    float margin = large ? 9.5f : 5.35f;
                    foreach (float side in new[] { -1f, 1f })
                        Prim(PrimitiveType.Cube, "Arcade façade lighting", new Vector3(x + side * margin, 5.1f, facade - 0.23f),
                            new Vector3(0.08f, 3.4f, 0.08f), neon, parent, false);
                    Prim(PrimitiveType.Cube, "Arcade canopy lighting", new Vector3(x, 3.32f, facade - 1.45f),
                        new Vector3(margin * 1.67f, 0.052f, 0.08f), neon, parent, false);
                }
                Paving("Store frontage", x, 9.8f, large ? 19f : 13f, 3.65f, props);
            }
            Paving("Electronics service lane", -62, 33.5f, 96, 4.1f, props);
            for (int i = 0; i < 4; i++)
            {
                float z = 39f + i * 19.8f;
                Building(i % 2 == 0 ? TokyoModels + "ArcadeExchange" : "Buildings/Building_Tower_B", -19.1f, z, 90, parent);
                Building(i % 2 == 0 ? TokyoModels + "GlassAnnex" : "Buildings/Building_Tower_A", -52f - (i % 2) * 4, z + 7,
                    90, parent, scale: 0.88f);
                Building(i % 2 == 0 ? "Buildings/Building_Tower_A" : TokyoModels + "ArcadeExchange", -81f, z + 7, 180, parent);
                Building(i % 2 == 0 ? "Buildings/Building_Tower_B" : "Buildings/House_B", -103f, z + 4, 90, parent);
            }
            foreach (float x in new[] { -33f, -66f, -92f })
            {
                Place("Props/VendingMachine", At(x, 12.45f), 180, props, ColliderMode.Box);
                Place("Props/Tree_A", At(x - 2, 9.75f), 0, props, ColliderMode.None);
            }
            Place("Props/FullDive_Headset", new Vector3(-56.5f, 1.29f, 11.48f), 180, props, ColliderMode.None, scale: 1.7f);
            Prim(PrimitiveType.Cube, "Product plinth", new Vector3(-56.5f, 0.66f, 11.42f),
                new Vector3(0.9f, 1.25f, 0.7f), "M_MetalDark", props);
            Place(TokyoModels + "CityBicycle", At(-28, 9.3f), 20, props, ColliderMode.Box);
            Place(TokyoModels + "CityBicycle", At(-29.6f, 9.3f), 14, props, ColliderMode.Box);
        }

        private static void BuildResidential(Transform parent, Transform props, Signs signs)
        {
            Building(TokyoModels + "ArcadeExchange", 44, 18, 180, parent, scale: 0.65f);
            signs.Panel(9, new Vector3(44, 2.75f, 13.67f), 3.8f, 0, parent, height: 0.83f);
            for (int row = 0; row < 4; row++)
            {
                float z = 19f + row * 24f;
                for (int col = 0; col < 4; col++)
                {
                    float x = 57f + col * 14.9f + (row % 2) * 1.4f;
                    float setback = (col % 3) * 1.25f;
                    string house = ((row + col) % 3) switch
                    {
                        0 => TokyoModels + "House_TokyoTownhouse",
                        1 => TokyoModels + "House_TokyoCourtyard",
                        _ => "Buildings/House_A"
                    };
                    float yaw = row % 2 == 0 ? (col % 3 == 1 ? -90 : 180) : (col % 3 == 0 ? 90 : 0);
                    Building(house, x, z + setback, yaw, parent, scale: 0.9f + (col % 3) * 0.08f);
                }
                Paving("Residential lane", 72, z + 11.4f, 79f, 3.35f, props);
                if (row == 0) continue;
                Building(row == 3 ? "Buildings/Building_Tower_B" : "Buildings/Building_Apartment", 23, z, 90,
                    parent, scale: 0.91f + row * 0.035f);
                Building(TokyoModels + "House_TokyoTownhouse", 44, z + 4, 180, parent, scale: 0.98f);
            }

            var poles = Group("Residential utilities", props).transform;
            for (int i = 0; i < 5; i++)
            {
                var point = At(38.5f, 19 + i * 19.7f);
                Place("Props/UtilityPole", point, 90, poles, ColliderMode.None);
                if (i == 4) continue;
                var next = point + Vector3.forward * 19.7f;
                foreach (float x in new[] { -0.42f, 0.42f })
                {
                    var edge = point + new Vector3(x, 5.2f, 0);
                    var end = next + new Vector3(x, 5.2f, 0);
                    var middle = (edge + end) * 0.5f - Vector3.up * 0.43f;
                    Cable(edge, middle, poles);
                    Cable(middle, end, poles);
                }
            }
            foreach (var pos in new[] { At(27, 9.55f), At(43, 12.1f), At(63.8f, 30.1f), At(66, 55.1f), At(91, 79.2f) })
                Place(TokyoModels + "CityBicycle", pos, 10f, props, ColliderMode.Box);
            foreach (var pos in new[] { At(32, 11.7f), At(50, 29f), At(70, 52), At(92, 78), At(46, 103) })
                Place("Props/Tree_B", pos, 30, props, ColliderMode.None);
            foreach (var pos in new[] { At(27, 47), At(53.5f, 33), At(74, 76), At(103, 101) })
                Place("Props/VendingMachine", pos, 180, props, ColliderMode.Box);
            for (int i = 0; i < 6; i++)
                Prim(PrimitiveType.Cube, "Residential fence", At(55 + i * 9f, 28) + Vector3.up * 0.46f,
                    new Vector3(2.65f, 0.91f, 0.14f), "M_ConcreteDark", props);
        }

        private static void BuildOffices(Transform parent, Transform props, Signs signs)
        {
            Building(TokyoModels + "GlassAnnex", 48, -20, 0, parent);
            Building(TokyoModels + "GlassAnnex", 88, -24, 0, parent, scale: 1.12f);
            signs.Panel(15, new Vector3(48, 4.35f, -11.34f), 7.7f, 180, parent, height: 1.43f);
            for (int row = 0; row < 4; row++)
            {
                float z = -43.5f - row * 19.8f;
                Building(row % 2 == 0 ? TokyoModels + "GlassAnnex" : "Buildings/Building_Tower_A", 20.5f, z, -90,
                    parent, scale: 0.87f + (row % 2) * 0.12f);
                if (row != 0)
                    Building(row % 2 == 0 ? "Buildings/Building_Tower_B" : TokyoModels + "ArcadeExchange",
                        53, z, 0, parent, scale: 1.03f);
                Building(row % 2 == 0 ? TokyoModels + "GlassAnnex" : "Buildings/Building_Tower_B",
                    row % 2 == 0 ? 76 : 99, z - 2, -90, parent, scale: 0.96f);
            }
            Paving("Business plaza", 49, -42.5f, 27f, 21f, props);
            Paving("Business promenade", 35, -58, 4.25f, 89f, props);
            for (int i = 0; i < 4; i++)
            {
                var pos = At(40 + i * 6.1f, -39f - (i % 2) * 6);
                Place("Props/Planter", pos, 90, props, ColliderMode.Box);
                Place("Props/Bench", pos + Vector3.back * 1.9f, 0, props, ColliderMode.Box);
                Place(i % 2 == 0 ? "Props/Tree_A" : "Props/Tree_B", pos, 90, props, ColliderMode.None);
            }
            Place("Props/BusStop", At(70, -9.3f), 180, props, ColliderMode.None);
            Place("Props/Planter", At(31.7f, -13f), 90, props, ColliderMode.Box);
        }

        private static void BuildParkGround(Transform parent, Signs signs)
        {
            Slab("Sakura lawn", new Vector3(-86, -0.10f, -93), new Vector3(-37, 0.04f, -38), "M_Grass", parent);
            Paving("East–west footpath", -61f, -66f, 52, 4.3f, parent, 0.055f);
            Paving("North–south footpath", -61f, -65f, 4.3f, 58, parent, 0.056f);
            Paving("Fountain court", -61f, -66f, 12.4f, 12.4f, parent, 0.06f);
            Paving("Park gate", -61f, -40f, 8.6f, 5.2f, parent, 0.064f);
            signs.Directory(10, new Vector3(-56, 1.94f, -39.3f), 180, parent);
            for (int i = 0; i < 7; i++)
            {
                var pos = At(-38.8f, -45f - i * 6.2f);
                Place("Props/Tree_A", pos, i * 43, parent, ColliderMode.None, scale: 0.82f + (i % 3) * 0.12f);
                Place("Props/Tree_B", At(-84.2f, pos.z - 2), i * 28, parent, ColliderMode.None, scale: 1.14f);
            }
        }

        private static void BuildSkyline(Transform env)
        {
            var skyline = Group("Background Tokyo blocks", env).transform;
            Slab("City beyond boundary", new Vector3(-206, -1.15f, -206), new Vector3(206, -0.54f, 206), "M_Concrete", skyline, false);
            for (int i = 0; i < 12; i++)
            {
                float t = -151f + i * 26.8f;
                float outer = 132f + (i % 3) * 9;
                string model = i % 3 == 0 ? TokyoModels + "GlassAnnex" :
                    i % 3 == 1 ? "Buildings/Building_Tower_A" : "Buildings/Building_Tower_B";
                float scale = 0.96f + (i % 5) * 0.16f;
                Building(model, t, outer, 180, skyline, ColliderMode.None, scale, -0.54f);
                Building(model, t + 12, -outer - 4, 0, skyline, ColliderMode.None, scale * 1.08f, -0.54f);
                if (Mathf.Abs(t) > 109) continue;
                Building(model, outer + 4, t, -90, skyline, ColliderMode.None, scale, -0.54f);
                Building(model, -outer, t + 8, 90, skyline, ColliderMode.None, scale * 1.14f, -0.54f);
            }
        }

        private static void Paving(string name, float x, float z, float width, float depth, Transform parent, float height = 0.039f)
        {
            Prim(PrimitiveType.Cube, name, new Vector3(x, height - 0.005f, z), new Vector3(width, 0.01f, depth),
                "M_Concrete", parent, false);
        }

        private static void Cable(Vector3 a, Vector3 b, Transform parent)
        {
            var cable = Prim(PrimitiveType.Cube, "Overhead utility line", (a + b) / 2,
                new Vector3(0.033f, 0.033f, Vector3.Distance(a, b)), "M_MetalDark", parent, false);
            cable.transform.rotation = Quaternion.LookRotation(b - a);
        }

        private static Vector3 At(float x, float z) => new Vector3(x, Street, z);

        private static void Building(string model, float x, float z, float yaw, Transform parent, ColliderMode collision = ColliderMode.Box,
            float scale = 1f, float y = Street, string name = null)
        {
            var go = Place(model, new Vector3(x, y, z), yaw, parent, collision, SurfaceType.Concrete, scale: scale);
            if (name != null) go.name = name;
            var renderers = go.GetComponentsInChildren<Renderer>();
            if (collision == ColliderMode.None)
            {
                foreach (var renderer in renderers) renderer.shadowCastingMode = ShadowCastingMode.Off;
                var lod = go.AddComponent<LODGroup>();
                lod.SetLODs(new[] { new LOD(0.022f, renderers) });
                lod.RecalculateBounds();
            }
            if (collision != ColliderMode.Box || !go.TryGetComponent<BoxCollider>(out var box)) return;
            // Clear the space below the projecting canopies while keeping the building footprint solid.
            float depth = model.EndsWith("CrossingGalleria") || model.EndsWith("GlassAnnex") ? 17 :
                model.EndsWith("ArcadeExchange") ? 13 : model.EndsWith("Building_Apartment") ? 12 :
                model.Contains("House_") ? 7 : box.size.z;
            if (depth >= box.size.z) return;
            box.center = new Vector3(box.center.x, box.center.y, 0);
            box.size = new Vector3(box.size.x, box.size.y, depth);
        }

        private sealed class Signs
        {
            private const string AtlasPath = ProjectSetup.Root + "Art/Textures/TokyoSigns.png";
            private const string MaterialPath = Generated + "Tokyo/TokyoSignAtlas.mat";
            private const string MeshPath = Generated + "Tokyo/TokyoSignTiles.asset";
            private readonly Mesh[] _tiles;
            private readonly Material _material;

            public Signs()
            {
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(AtlasPath);
                _material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
                if (_material == null)
                {
                    _material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                    AssetDatabase.CreateAsset(_material, MaterialPath);
                }
                _material.SetTexture("_BaseMap", texture);
                EditorUtility.SetDirty(_material);

                _tiles = new Mesh[16];
                var assets = AssetDatabase.LoadAllAssetsAtPath(MeshPath).OfType<Mesh>().ToArray();
                for (int index = 0; index < _tiles.Length; index++)
                {
                    string name = "Sign " + index;
                    var mesh = index == 0 ? AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath) :
                        assets.FirstOrDefault(m => m.name == name);
                    if (mesh == null)
                    {
                        mesh = MakeTile(name, index);
                        if (index == 0) AssetDatabase.CreateAsset(mesh, MeshPath);
                        else AssetDatabase.AddObjectToAsset(mesh, MeshPath);
                    }
                    _tiles[index] = mesh;
                }
            }

            public void Directory(int index, Vector3 position, float yaw, Transform parent)
            {
                var basePosition = position - Vector3.up * 1.17f;
                Prim(PrimitiveType.Cube, "Directory post", basePosition, new Vector3(0.12f, 1.75f, 0.13f),
                    "M_MetalDark", parent, false);
                Panel(index, position, 2.3f, yaw, parent, true);
            }

            public void Stack(Vector3 position, float yaw, Transform parent, params int[] index)
            {
                for (int i = 0; i < index.Length; i++)
                    Panel(index[i], position + Vector3.up * ((1 - i) * 1.05f), 2.05f, yaw, parent, true);
            }

            public void Panel(int index, Vector3 position, float width, float yaw, Transform parent, bool frame = false, float? height = null)
            {
                float panelHeight = height ?? width / 2f;
                var face = Quaternion.Euler(0, yaw, 0);
                if (frame)
                    Prim(PrimitiveType.Cube, "Screen frame", position + face * Vector3.forward * 0.09f,
                        new Vector3(width + 0.16f, panelHeight + 0.15f, 0.16f), "M_MetalDark", parent, false, yaw);
                var board = Group(_tiles[index].name, parent);
                board.transform.SetPositionAndRotation(position, face);
                board.transform.localScale = new Vector3(width, panelHeight * 2, 1f);
                board.AddComponent<MeshFilter>().sharedMesh = _tiles[index];
                var renderer = board.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = _material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                GameObjectUtility.SetStaticEditorFlags(board, StaticEditorFlags.BatchingStatic);
            }

            private static Mesh MakeTile(string name, int index)
            {
                const float padding = 0.00195f;
                Vector2 min = new Vector2(index % 4, 3 - index / 4) / 4 + Vector2.one * padding;
                Vector2 max = min + Vector2.one * (0.25f - padding * 2f);
                var mesh = new Mesh
                {
                    name = name,
                    vertices = new[] { new Vector3(-0.5f, -0.25f), new Vector3(-0.5f, 0.25f), new Vector3(0.5f, 0.25f), new Vector3(0.5f, -0.25f) },
                    uv = new[] { min, new Vector2(min.x, max.y), max, new Vector2(max.x, min.y) },
                    triangles = new[] { 0, 1, 2, 0, 2, 3 }
                };
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
