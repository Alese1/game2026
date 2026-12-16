using System;
using System.Collections.Generic;
using SwordArt.Combat;
using SwordArt.UI;
using UnityEngine;
using static SwordArt.EditorTools.SceneBuilderUtils;

namespace SwordArt.EditorTools
{
    internal sealed class GGOExpansionLayout
    {
        public const float HalfExtent = 242f;
        public const float ZoneRadius = 238f;
        public static readonly Vector3[] Districts =
        {
            new(-70, 0, 68), new(92, 0, 63), new(-150, 0, -86),
            new(121, 0, -122), new(-4, 0, -111), new(8, 0, 137)
        };
        public static readonly string[] Labels = { "Квартал 9", "Литейная", "Пустошь", "Бастион", "Развязка", "Эхо" };

        private readonly List<GameObject> _cover;
        private readonly System.Random _random = new System.Random(814781);

        public GGOExpansionLayout(List<GameObject> cover) => _cover = cover;

        public void Build(Transform root)
        {
            System.IO.Directory.CreateDirectory(ProjectSetup.Root + "Scenes/GGO/GGOMeshes");
            UnityEditor.AssetDatabase.Refresh();
            var mesh = Place("GGOExpansion/ExpansionTerrain", Vector3.zero, 0, root, ColliderMode.Mesh, SurfaceType.Sand);
            mesh.name = "ExpansionTerrain";
            foreach (var renderer in mesh.GetComponentsInChildren<MeshRenderer>())
                renderer.sharedMaterial = TerrainMaterial();
            Physics.SyncTransforms();
            Roads(root);
            Urban(District("01 · QUARTER NINE", root), Districts[0]);
            Industrial(District("02 · FOUNDRY", root), Districts[1]);
            Badlands(District("03 · BADLANDS", root), Districts[2]);
            Bunker(District("04 · BASTION", root), Districts[3]);
            Interchange(District("05 · INTERCHANGE", root), Districts[4]);
            Research(District("06 · ECHO LAB", root), Districts[5]);
            ConnectorCover(root);
            Boundary(root);
            Physics.SyncTransforms();
        }

        private static Transform District(string name, Transform root) => Group(name, root).transform;
        private static Vector3 At(Vector3 p, float x, float z, float y = 0f) => p + new Vector3(x, y, z);
        private static Vector3 OnGround(Vector3 p) => Ground(p, 90f);

        private static Material TerrainMaterial()
        {
            string path = ProjectSetup.MaterialsDir + "M_GGOExpansionSand.mat";
            var sand = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(path);
            if (sand == null)
            {
                sand = new Material(Mat("M_Sand"));
                UnityEditor.AssetDatabase.CreateAsset(sand, path);
            }
            sand.SetTexture("_BaseMap", UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(
                ProjectSetup.Root + "Art/Textures/GGO_Sand.png"));
            UnityEditor.EditorUtility.SetDirty(sand);
            return sand;
        }

        private GameObject Fixture(string asset, Vector3 position, float angle, Transform root, float scale = 1f,
            bool exactMesh = false, SurfaceType surface = SurfaceType.Concrete)
        {
            var obj = Place("Environment/" + asset, OnGround(position), angle, root, exactMesh ? ColliderMode.Mesh : ColliderMode.Box,
                surface, scale: scale);
            _cover.Add(obj);
            return obj;
        }

        private GameObject Block(Transform root, string name, Vector3 p, Vector3 size, string material, bool cover = false,
            float angle = 0f, bool collider = true)
        {
            var obj = Prim(PrimitiveType.Cube, name, p, size, material, root, collider, angle);
            if (cover) _cover.Add(obj);
            if (collider) obj.AddComponent<SurfaceTag>().Surface = material.StartsWith("M_Metal") ? SurfaceType.Metal : SurfaceType.Concrete;
            return obj;
        }

        private void Ramp(Transform root, Vector3 low, Vector3 high, float width, string material)
        {
            Vector3 direction = high - low;
            var ramp = Block(root, "Walkable ramp", (low + high) / 2f - Vector3.up * .11f,
                new Vector3(width, .22f, direction.magnitude + .3f), material);
            ramp.transform.rotation = Quaternion.LookRotation(direction);
        }

        private void Flag(Transform root, string title, string code, Vector3 p, Color color)
        {
            p = OnGround(p);
            Block(root, "Signal pillar " + code, p + 2.2f * Vector3.up, new Vector3(.92f, 4.4f, .8f), "M_LobbyPanel", true);
            Block(root, "Identification light", p + 4.43f * Vector3.up, new Vector3(1.13f, .18f, 1f), "M_GlowCyan", collider: false);
            var anchor = Group(code, root);
            anchor.transform.position = p;
            anchor.AddComponent<WorldNameTag>().Configure(title, code, color, 5f, 65f);
        }

        private void Urban(Transform root, Vector3 site)
        {
            Flag(root, "КВАРТАЛ 9", "NINE / URBAN", At(site, -8, -20), new Color(1, .72f, .46f));
            for (int i = 0; i < 7; i++)
            {
                var p = OnGround(At(site, (i % 3 - 1) * 24f, i / 3 * 24f - 18f));
                if (i is 1 or 5) { UrbanTower(root, p, i); continue; }
                Fixture(i % 2 == 0 ? "Ruin_B" : "Ruin_C", p, i * 57f, root, 1.18f, true);
                Fixture("CrateStack", At(p, -5, -8), i * 33f, root, .85f);
                Fixture("Barrier", At(p, 9, -2), 90, root, 1f);
            }
            for (int i = 0; i < 6; i++)
                Fixture(i % 2 == 0 ? "Crate" : "Girders", At(site, 32, -40 + i * 12), 17 + 12 * i, root);
            Fixture("WreckedTank", At(site, -2, 20), 72, root, .68f, surface: SurfaceType.Metal);
            Fixture("WreckedTank", At(site, 17, -34), 109, root, .54f, surface: SurfaceType.Metal);
        }

        private void UrbanTower(Transform root, Vector3 p, int variation)
        {
            const string wall = "M_ConcreteRuin";
            Block(root, "Slab foundation", At(p, 0, 0, .04f), new Vector3(13.5f, .15f, 13f), wall);
            Block(root, "Roof terrace", At(p, 0, 0, 3.65f), new Vector3(13, .32f, 12.5f), "M_ConcreteDark");
            Block(root, "Rear shell", At(p, 0, 6, 2.4f), new Vector3(13, 4.8f, .4f), wall);
            Block(root, "Breach east", At(p, 6.25f, 2.4f, 2.7f), new Vector3(.48f, 5.4f, 7.3f), wall, true);
            Block(root, "Broken side wall", At(p, -6.25f, -2.4f, 1.05f), new Vector3(.48f, 2.1f, 7.3f), wall);
            for (int i = 0; i < 4; i++)
            {
                float x = -6.1f + i * 4.06f;
                Block(root, "Piers", At(p, x, -6, 1.75f), new Vector3(.54f, 3.5f, .53f), wall);
                if (i != variation % 4)
                    Block(root, "Broken upper floor pilaster", At(p, x, -5.93f, 6.12f),
                        new Vector3(.58f, 4.7f - i * .42f, .51f), wall);
            }
            Block(root, "Roof parapet", At(p, 0, -6.05f, 4.24f), new Vector3(13f, .86f, .35f), wall, true);
            Block(root, "Sheared upper façade", At(p, -2.05f, -5.93f, 6.47f),
                new Vector3(8.43f, .55f, .44f), "M_ConcreteDark", collider: false);
            Block(root, "Ruined corner core", At(p, 5.57f, 5.2f, 6.65f),
                new Vector3(1.46f, 6f, 1.54f), wall, collider: false);
            for (int i = 0; i < 4; i++)
                Block(root, "Old entry cladding", At(p, -4.55f + i * 3.04f, -6.09f, 2.92f),
                    new Vector3(1.65f, .28f, .095f), i % 2 == 0 ? "M_RustMetal" : "M_ConcreteDark", collider: false);
            Block(root, "Terrace divider", At(p, -2.5f, 1.3f, 4.48f), new Vector3(3.5f, 1.3f, .33f), wall, true);
            Block(root, "Rooftop access landing", At(p, -7.5f, 3.8f, 3.65f), new Vector3(2.4f, .32f, 5f), wall);
            Ramp(root, At(p, -7.7f, -10.6f, .08f), At(p, -7.7f, 1.4f, 3.82f), 2.8f, wall);
        }

        private void Industrial(Transform root, Vector3 site)
        {
            Flag(root, "ЛИТЕЙНАЯ", "FOUNDRY / 03", At(site, -20, -23), new Color(1f, .62f, .3f));
            Hangar(root, OnGround(At(site, -18, 8)), false);
            Hangar(root, OnGround(At(site, 18, 19)), false);
            var platform = OnGround(At(site, 26, -17));
            Block(root, "Loading platform", platform + new Vector3(0, 2.2f, 0), new Vector3(13f, .32f, 18f), "M_MetalDark");
            foreach (float x in new[] { -6.17f, 6.17f })
                Block(root, "Catwalk safety strip", At(platform, x, 0, 2.37f), new Vector3(.18f, .018f, 17.7f),
                    "M_HazardYellow", collider: false);
            foreach (float x in new[] { -5f, 5f })
            foreach (float z in new[] { -7f, 7f })
                Block(root, "Platform column", At(platform, x, z, 1f), new Vector3(.55f, 2.4f, .55f), "M_Metal", true);
            Ramp(root, At(platform, -3.2f, -18, .07f), At(platform, -3.2f, -8.7f, 2.36f), 3f, "M_Metal");
            Ramp(root, At(platform, 3.2f, 18, .07f), At(platform, 3.2f, 8.7f, 2.36f), 3f, "M_Metal");
            for (int i = 0; i < 12; i++)
            {
                var offset = At(site, -35 + (i % 6) * 8.5f, -15 - (i / 6) * 12f);
                if (i % 3 == 0) Fixture("SandbagWall", offset, 90, root);
                else Fixture(i % 2 == 0 ? "Container_Blue" : "Container_Red", offset, i % 2 * 90, root, surface: SurfaceType.Metal);
            }
            for (int i = 0; i < 4; i++)
            {
                var p = OnGround(At(site, -32 + i * 20, 36));
                var tank = Cylinder(root, "Silo", p + Vector3.up * 5, new Vector3(7, 5, 7), "M_RustMetal");
                _cover.Add(tank);
                Block(root, "High service pipe", At(p, 7, 1, 6.3f), new Vector3(14, .92f, .92f), "M_MetalDark");
            }
        }

        private void Hangar(Transform root, Vector3 p, bool military)
        {
            string mat = military ? "M_ConcreteRuin" : "M_RustMetal";
            Block(root, "Raised hangar floor", At(p, 0, 0, 0f), new Vector3(18, .24f, 22), "M_ConcreteDark");
            Block(root, "Warehouse west wall", At(p, -8.75f, 0, 2.6f), new Vector3(.44f, 5.2f, 22), mat, true);
            Block(root, "Warehouse east wall", At(p, 8.75f, 0, 2.6f), new Vector3(.44f, 5.2f, 22), mat, true);
            foreach (float z in new[] { -10.75f, 10.75f })
            {
                Block(root, "Gate left", At(p, -6.1f, z, 2.55f), new Vector3(5.3f, 5.1f, .4f), mat);
                Block(root, "Gate right", At(p, 6.1f, z, 2.55f), new Vector3(5.3f, 5.1f, .4f), mat);
                Block(root, "Portal truss", At(p, 0, z, 4.65f), new Vector3(18, 1, .38f), "M_MetalDark");
                Block(root, "Gate stripe", At(p, 0, z, 4.05f), new Vector3(5.7f, .15f, .45f), "M_HazardYellow", collider: false);
            }
            Block(root, "Roof east", At(p, 4.4f, 0, 5.75f), new Vector3(9.2f, .44f, 22.8f), mat)
                .transform.rotation = Quaternion.Euler(0, 0, -8);
            Block(root, "Roof west", At(p, -4.4f, 0, 5.75f), new Vector3(9.2f, .44f, 22.8f), mat)
                .transform.rotation = Quaternion.Euler(0, 0, 8);
            Block(root, "Interior overhead lighting", At(p, 0, 0, 5.05f), new Vector3(.22f, .11f, 13), "M_GlowCyan", collider: false);
            for (int i = 0; i < 7; i++)
            foreach (float x in new[] { -9f, 9f })
                Block(root, "Ribbed wall seam", At(p, x, -9 + i * 3f, 2.65f), new Vector3(.15f, 5.3f, .17f),
                    military ? "M_MetalDark" : "M_Metal", collider: false);
            Block(root, "Interior cover", At(p, 4.8f, 1f, .72f), new Vector3(2.8f, 1.42f, 3.3f), "M_MetalDark", true);
            Block(root, "Interior cover", At(p, -5.3f, -4f, .62f), new Vector3(3.6f, 1.24f, 1.85f), "M_ConcreteRuin", true);
        }

        private void Badlands(Transform root, Vector3 site)
        {
            Flag(root, "ПУСТОШЬ", "DUST / CONVOY", At(site, 8, 7), new Color(1f, .68f, .3f));
            for (int i = 0; i < 24; i++)
            {
                float angle = i * 2.399f;
                float radius = 9 + i * 1.75f;
                var p = At(site, Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius);
                Fixture(i % 3 == 0 ? "Rock_B" : i % 3 == 1 ? "Rock_C" : "Rock_A", p, i * 67f, root,
                    1.3f + (i % 4) * .48f, true);
            }
            Fixture("WreckedTank", At(site, -14, 14), 105, root, .9f);
            Fixture("WreckedTank", At(site, 24, 4), 35, root, 1.15f);
            Fixture("AntennaMast", At(site, -40, 16), 0, root, 1.8f);
            Fixture("Ruin_C", At(site, 30, -28), 60, root, 1.1f, true);
        }

        private void Bunker(Transform root, Vector3 site)
        {
            Flag(root, "БАСТИОН", "BASTION / 17", At(site, -9, -9), new Color(.93f, .53f, .28f));
            Hangar(root, OnGround(At(site, -20, 7)), true);
            Hangar(root, OnGround(At(site, 21, 21)), true);
            for (int i = 0; i < 6; i++)
            for (int side = -1; side <= 1; side += 2)
            {
                if (i is 2 or 3) continue;
                var p = OnGround(At(site, -30 + i * 12, side * 33));
                Block(root, "Blast wall", p + Vector3.up * 1.35f, new Vector3(11.45f, 2.7f, .65f), "M_ConcreteRuin", true);
                Fixture("SandbagWall", At(p, 3, -side * 4), 180, root);
            }
            Fixture("Platform_Tower", At(site, -33, -22), 90, root, 1.4f, true);
            Fixture("Platform_Tower", At(site, 33, 12), -90, root, 1.4f, true);
            Fixture("WreckedTank", At(site, 9, 3), 145, root);
            Fixture("WreckedTank", At(site, 8, -22), 55, root);
            Fixture("CrateStack", At(site, -12, -16), 180, root);
            Place("Props/Terminal", OnGround(At(site, 12, 31)), 90, root, ColliderMode.Box);
        }

        private void Interchange(Transform root, Vector3 site)
        {
            Flag(root, "РАЗВЯЗКА", "TRANSIT / UNDERPASS", At(site, 8, -5), new Color(.65f, .78f, .95f));
            var p = OnGround(site);
            foreach (float x in new[] { -21f, 17f })
            {
                Block(root, "Fractured bridge deck", At(p, x, 0, 3.95f), new Vector3(30, .65f, 11), "M_ConcreteRuin");
                foreach (float z in new[] { -4.3f, 4.3f })
                    Block(root, "Bridge abutment", At(p, x, z, 1.8f), new Vector3(3, 3.9f, 1.1f), "M_ConcreteDark", true);
                Block(root, "Crash barrier", At(p, x, 5.05f, 4.66f), new Vector3(28, .84f, .43f), "M_ConcreteDark", true);
                Block(root, "Crash barrier", At(p, x, -5.05f, 4.66f), new Vector3(28, .84f, .43f), "M_ConcreteDark", true);
                Block(root, "Broken lane marking", At(p, x, 0, 4.29f), new Vector3(27f, .015f, .18f), "M_RoadLine", collider: false);
            }
            Ramp(root, OnGround(At(p, -54, 0)) + .07f * Vector3.up, At(p, -35.8f, 0, 4.28f), 10f, "M_ConcreteRuin");
            Ramp(root, OnGround(At(p, 49, 0)) + .07f * Vector3.up, At(p, 31.9f, 0, 4.28f), 10f, "M_ConcreteRuin");
            Ramp(root, At(p, -4.8f, -18, .1f), At(p, -7.1f, -4.9f, 4.28f), 3f, "M_MetalDark");
            Ramp(root, At(p, 4, 18, .1f), At(p, 4, 4.9f, 4.28f), 3f, "M_MetalDark");
            for (int i = 0; i < 8; i++)
                Fixture(i % 3 == 1 ? "WreckedTank" : "Barrier", At(site, -34 + i * 9.5f, -17 + (i % 2) * 30), i * 24f, root,
                    i % 3 == 1 ? .7f : 1f);
            Fixture("Girders", At(p, -1, 9), 34, root, 1.3f);
        }

        private void Research(Transform root, Vector3 site)
        {
            Flag(root, "ЛАБОРАТОРИЯ ЭХО", "ECHO / RESEARCH", At(site, 11, -21), new Color(.48f, .95f, 1f));
            var p = OnGround(site);
            Block(root, "Reactor courtyard", At(p, 0, 0, .035f), new Vector3(40, .12f, 33), "M_LobbyPanel");
            Cylinder(root, "Reactor plinth", At(p, 0, 0, .44f), new Vector3(10, .45f, 10), "M_MetalDark");
            Cylinder(root, "Reactor shell", At(p, 0, 0, 3.25f), new Vector3(6, 3.25f, 6), "M_LobbyPanel");
            for (int i = 0; i < 8; i++)
            {
                float angle = i * 45;
                Vector3 radial = Quaternion.Euler(0, angle, 0) * Vector3.forward;
                Block(root, "Energy conduit", p + radial * 3f + Vector3.up * 3.4f, new Vector3(.27f, 5.2f, .3f),
                    "M_GlowCyan", angle: angle, collider: false);
                if (i % 2 == 1)
                    Block(root, "Equipment pod", p + radial * 13f + Vector3.up * 1.08f, new Vector3(2.65f, 2.1f, 2.5f),
                        "M_LobbyPanel", true, angle);
            }
            Hangar(root, OnGround(At(site, -27, 11)), false);
            for (int i = 0; i < 5; i++)
            {
                var pod = At(p, -19 + i * 9.5f, 16, 1.6f);
                Block(root, "Laboratory segmented wall", pod, new Vector3(6.7f, 3.2f, .39f), "M_LobbyPanel", true);
                Block(root, "Lab scan strip", pod + Vector3.up * 1.12f, new Vector3(6.55f, .12f, .47f), "M_GlowCyan", collider: false);
            }
            Place("Props/Terminal", At(p, 9.8f, 10, .1f), 180, root, ColliderMode.Box);
            PointLight("Reactor ambient", At(p, 0, 0, 6), new Color(.29f, .8f, 1f), 8, 18, root);
        }

        private static GameObject Cylinder(Transform parent, string name, Vector3 position, Vector3 scale, string material)
        {
            var cylinder = Prim(PrimitiveType.Cylinder, name, position, scale, material, parent, false);
            cylinder.AddComponent<MeshCollider>().sharedMesh = cylinder.GetComponent<MeshFilter>().sharedMesh;
            cylinder.AddComponent<SurfaceTag>().Surface = SurfaceType.Metal;
            return cylinder;
        }

        private void Roads(Transform root)
        {
            var roads = District("Primary roads", root);
            for (int i = 0; i < Districts.Length; i++)
            {
                Road(roads, Vector3.zero, Districts[i]);
                Road(roads, Districts[i], Districts[(i + 1) % Districts.Length]);
            }
        }

        private void Road(Transform roads, Vector3 a, Vector3 b)
        {
            Vector3 dir = (b - a).normalized;
            Vector3 side = Vector3.Cross(Vector3.up, dir) * 2.8f;
            int steps = Mathf.CeilToInt(Vector3.Distance(a, b) / 3.2f);
            var vertices = new List<Vector3>(steps * 2 + 2);
            var triangles = new List<int>(steps * 6);
            for (int i = 0; i <= steps; i++)
            {
                Vector3 p = Vector3.Lerp(a, b, i / (float)steps);
                vertices.Add(OnGround(p - side) + Vector3.up * .083f);
                vertices.Add(OnGround(p + side) + Vector3.up * .083f);
                if (i == 0) continue;
                int j = (i - 1) * 2;
                triangles.AddRange(new[] { j, j + 2, j + 1, j + 1, j + 2, j + 3 });
            }
            var obj = Group("Sandblown road", roads);
            var mesh = new Mesh { name = "Road_" + roads.childCount };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            const string folder = ProjectSetup.Root + "Scenes/GGO/GGOMeshes";
            string path = folder + "/" + mesh.name + ".asset";
            var stored = UnityEditor.AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (stored != null)
            {
                UnityEditor.EditorUtility.CopySerialized(mesh, stored);
                UnityEditor.EditorUtility.SetDirty(stored);
                UnityEngine.Object.DestroyImmediate(mesh);
            }
            else
            {
                UnityEditor.AssetDatabase.CreateAsset(mesh, path);
                stored = mesh;
            }
            obj.AddComponent<MeshFilter>().sharedMesh = stored;
            obj.AddComponent<MeshRenderer>().sharedMaterial = Mat("M_SandDark");
            SetStatic(obj);
        }

        private void ConnectorCover(Transform root)
        {
            var scatter = District("Field routes and shelters", root);
            var placed = new List<Vector3>();
            string[] assets = { "Rock_A", "Rock_C", "Rock_B", "Barrier", "CrateStack", "SandbagWall", "Ruin_C" };
            for (int i = 0; i < 480 && placed.Count < 155; i++)
            {
                var p = new Vector3(Float(-225, 225), 0, Float(-225, 225));
                if (p.sqrMagnitude > 231 * 231) continue;
                if (Array.Exists(Districts, d => (d - p).sqrMagnitude < 49 * 49)) continue;
                if (placed.Exists(existing => (existing - p).sqrMagnitude < 8.6f * 8.6f)) continue;
                string asset = assets[_random.Next(assets.Length)];
                Fixture(asset, p, Float(0, 360), scatter, Float(.85f, 1.58f), exactMesh: asset == "Ruin_C");
                placed.Add(p);
            }
        }

        private static void Boundary(Transform root)
        {
            var border = Group("Arena boundary", root).transform;
            for (int side = -1; side <= 1; side += 2)
            {
                InvisibleWall("North or south cliff", new Vector3(0, 12, HalfExtent * side), new Vector3(485, 85, 1), border);
                InvisibleWall("East or west cliff", new Vector3(HalfExtent * side, 12, 0), new Vector3(1, 85, 485), border);
            }
        }

        private float Float(float min, float max) => min + (float)_random.NextDouble() * (max - min);
    }
}
