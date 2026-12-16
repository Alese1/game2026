using System.Collections.Generic;
using System.Linq;
using SwordArt.AI;
using SwordArt.Combat;
using SwordArt.Core;
using SwordArt.Interaction;
using SwordArt.Inventory;
using SwordArt.Player;
using SwordArt.Tournament;
using SwordArt.UI;
using SwordArt.Weapons;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering.Universal;
using static SwordArt.EditorTools.SceneBuilderUtils;

namespace SwordArt.EditorTools
{
    /// <summary>
    /// Builds the Gun Gale Online scene: desert arena with points of interest and cover, tournament
    /// lobby (registration / logout terminals, shooting range), first-person player rig, bot prefab,
    /// safe-zone dome, tournament systems, HUD, lighting and NavMesh. Run manually: SwordArt/Build/GGO Arena.
    /// </summary>
    public static class GGOBuilder
    {
        public const string ScenePath = ProjectSetup.Root + "Scenes/GGO/GGO_Arena.unity";
        public const string BotPrefabPath = ProjectSetup.Root + "Prefabs/Characters/Bot.prefab";
        private static readonly Vector3 LobbyOrigin = new Vector3(0f, 0f, -650f);

        private static readonly List<GameObject> CoverObjects = new List<GameObject>();

        [MenuItem("SwordArt/Build/GGO Arena", priority = 12)]
        public static void Build()
        {
            CoverObjects.Clear();
            var database = AssetDatabase.LoadAssetAtPath<ItemDatabase>(ProjectSetup.Root + "ScriptableObjects/Items/ItemDatabase.asset");
            if (database.GetWeapon("weapon_ggo_aurora")?.icon == null) GGOArsenal.Build();
            var botPrefab = BuildBotPrefab();

            var scene = NewScene();
            var env = Group("Arena").transform;
            var lobbyRoot = Group("Lobby").transform;
            var systems = Group("Systems").transform;

            SetupLighting(new Vector3(36f, 138f, 0f), new Color(1f, 0.84f, 0.67f), 1.56f, new Color(0.86f, 0.58f, 0.42f), new Color(0.44f, 0.36f, 0.27f), 1.75f,
                new Color(0.64f, 0.69f, 0.78f), new Color(0.58f, 0.52f, 0.46f), new Color(0.39f, 0.33f, 0.29f), new Color(0.73f, 0.61f, 0.48f), 0.0026f, "Sky_GGO");
            CreateVolume("Volume_GGO", 0.66f, 0.12f, 10f, -6f, new Color(1f, 0.96f, 0.90f), 0.22f);
            new GGOExpansionLayout(CoverObjects).Build(env);
            BuildLobby(lobbyRoot, out var lobbySpawn, out var registerTerminal, out var logoutTerminal);

            float diameter = GGOExpansionLayout.HalfExtent * 2f;
            var nav = BakeNavMesh(ProjectSetup.Root + "Scenes/GGO", "GGO_Arena", new Vector3(0, 13, 0), new Vector3(diameter, 70, diameter));
            nav.transform.SetParent(env);
            CreateCoverPoints(env);

            var spawns = Group("SpawnPoints", systems).transform;
            var botSpawns = new List<Transform>();
            var playerSpawns = new List<Transform>();
            if (!NavMesh.SamplePosition(Ground(Vector3.zero), out var hub, 12f, NavMesh.AllAreas))
                throw new System.InvalidOperationException("GGO central NavMesh is missing.");
            var path = new NavMeshPath();
            var spawnRng = new System.Random(504);
            foreach (var district in GGOExpansionLayout.Districts)
            {
                for (int i = 0; i < 18; i++)
                {
                    float a = i * 2.39996f + (float)spawnRng.NextDouble() * .28f;
                    float r = 15f + (i % 4) * 9f;
                    var point = district + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                    var selected = i % 4 == 0 ? playerSpawns : botSpawns;
                    if (!TryNavPoint(point, hub.position, path, out var valid) ||
                        botSpawns.Any(s => (s.position - valid).sqrMagnitude < 49f) ||
                        playerSpawns.Any(s => (s.position - valid).sqrMagnitude < 49f)) continue;
                    var marker = Group((selected == botSpawns ? "BotSpawn" : "PlayerSpawn") + selected.Count, spawns).transform;
                    marker.SetPositionAndRotation(valid + Vector3.up * .06f,
                        Quaternion.LookRotation(new Vector3(-point.x, 0, -point.z)));
                    selected.Add(marker);
                }
            }
            for (int x = -204; x <= 204; x += 31)
            for (int z = -204; z <= 204; z += 31)
            {
                if (botSpawns.Count >= 105) break;
                var point = new Vector3(x + (float)spawnRng.NextDouble() * 8, 0,
                    z + (float)spawnRng.NextDouble() * 8);
                if (!TryNavPoint(point, hub.position, path, out var valid) ||
                    botSpawns.Any(s => (s.position - valid).sqrMagnitude < 19f * 19f) ||
                    playerSpawns.Any(s => (s.position - valid).sqrMagnitude < 13f * 13f)) continue;
                var marker = Group("FieldSpawn" + botSpawns.Count, spawns).transform;
                marker.SetPositionAndRotation(valid + Vector3.up * .06f,
                    Quaternion.LookRotation(new Vector3(-point.x, 0, -point.z)));
                botSpawns.Add(marker);
            }
            if (botSpawns.Count < 39 || playerSpawns.Count < 6)
                throw new System.InvalidOperationException($"Insufficient connected spawn points: {botSpawns.Count} bots / {playerSpawns.Count} players.");
            var centers = new List<Vector3> { hub.position };
            for (int x = -180; x <= 180; x += 16)
            for (int z = -180; z <= 180; z += 16)
            {
                if (TryNavPoint(new Vector3(x, 0, z), hub.position, path, out var valid)) centers.Add(valid);
            }

            var zone = BuildZone(systems, centers.ToArray());
            var player = BuildPlayer(lobbySpawn.transform);

            var tmGo = new GameObject("TournamentManager");
            tmGo.transform.SetParent(systems, false);
            var tm = tmGo.AddComponent<TournamentManager>();
            tm.Configure(player, zone, botPrefab, BuildProfiles(), botSpawns.ToArray(), playerSpawns.ToArray(), 29);
            registerTerminal.Configure(TournamentTerminal.Mode.Register, tm);
            logoutTerminal.Configure(TournamentTerminal.Mode.Logout, tm);
            var size = Place("Props/Terminal", LobbyOrigin + new Vector3(0, 0, -5.3f), 0, lobbyRoot, ColliderMode.Box);
            size.name = "Terminal_MatchSize";
            size.AddComponent<TournamentTerminal>().Configure(TournamentTerminal.Mode.Size, tm);
            size.AddComponent<WorldNameTag>().Configure("РАЗМЕР ТУРНИРА", "15 / 30 / 40", new Color(.6f, .9f, 1f), 2.1f, 14f);

            var hud = tmGo.AddComponent<GGOHUD>();
            hud.Configure(tm, Vector3.zero, GGOExpansionLayout.HalfExtent);
            hud.ConfigureDistricts(GGOExpansionLayout.Districts, GGOExpansionLayout.Labels);

            CreateContext(WorldType.Virtual, player.transform, lobbySpawn);
            Save(scene, ScenePath);
            float area = 0;
            var triangles = NavMesh.CalculateTriangulation();
            for (int i = 0; i < triangles.indices.Length; i += 3)
            {
                var a = triangles.vertices[triangles.indices[i]];
                var b = triangles.vertices[triangles.indices[i + 1]];
                var c = triangles.vertices[triangles.indices[i + 2]];
                area += Mathf.Abs(Vector3.Cross(b - a, c - a).y) * .5f;
            }
            Debug.Log($"[GGO] NavMesh projected area: {area:F0} m², {botSpawns.Count} bot spawns, {playerSpawns.Count} player spawns, {centers.Count} zone centers.");
        }

        private static bool TryNavPoint(Vector3 point, Vector3 hub, NavMeshPath path, out Vector3 valid)
        {
            valid = default;
            if (point.sqrMagnitude > 223f * 223f ||
                !NavMesh.SamplePosition(Ground(point, 90f), out var hit, 3.8f, NavMesh.AllAreas)) return false;
            valid = hit.position;
            return !Physics.CheckCapsule(valid + Vector3.up * .46f, valid + Vector3.up * 1.51f, .39f,
                       ~0, QueryTriggerInteraction.Ignore) &&
                   NavMesh.CalculatePath(hub, valid, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete;
        }

        private static List<BotProfile> BuildProfiles()
        {
            string dir = ProjectSetup.Root + "ScriptableObjects/";
            var database = AssetDatabase.LoadAssetAtPath<ItemDatabase>(dir + "Items/ItemDatabase.asset");
            var profiles = new List<BotProfile>();
            void Profile(string key, string label, WeaponType[] types, float speed, float reaction, float spread,
                float distance, float explore, float healthThreshold, Color color)
            {
                string path = dir + "Bots/Bot_GGO_" + key + ".asset";
                var profile = AssetDatabase.LoadAssetAtPath<BotProfile>(path);
                if (profile == null)
                {
                    profile = ScriptableObject.CreateInstance<BotProfile>();
                    AssetDatabase.CreateAsset(profile, path);
                }
                profile.loadout = database.items.OfType<WeaponData>().Where(w => types.Contains(w.weaponType)).ToArray();
                profile.weapon = profile.loadout.FirstOrDefault();
                profile.archetype = label;
                profile.runSpeed = speed;
                profile.walkSpeed = speed * .58f;
                profile.reactionTime = reaction;
                profile.sightRange = distance * .84f + 37;
                profile.preferredMaxDistance = distance;
                profile.preferredMinDistance = distance * .33f;
                profile.explorationRadius = explore;
                profile.spreadMultiplier = spread;
                profile.coverHealthThreshold = healthThreshold;
                profile.damageMultiplier = .51f;
                profile.perceptionInterval = .17f + reaction * .11f;
                profile.aimTime = reaction * .52f + .22f;
                profile.outfitColor = color;
                EditorUtility.SetDirty(profile);
                profiles.Add(profile);
            }
            Profile("breacher", "Штурмовик", new[] { WeaponType.Shotgun, WeaponType.SMG }, 6.1f, .37f, 2.5f, 15, 36, .34f, new Color(.51f,.29f,.19f));
            Profile("anchor", "Оборона", new[] { WeaponType.LMG }, 4.7f, .8f, 2.35f, 31, 26, .7f, new Color(.38f,.46f,.46f));
            Profile("observer", "Дальнобойный", new[] { WeaponType.SniperRifle }, 4.9f, .93f, 2.15f, 79, 45, .57f, new Color(.36f,.42f,.31f));
            Profile("runner", "Мобильный", new[] { WeaponType.SMG, WeaponType.Pistol }, 6.45f, .5f, 2.9f, 21, 69, .42f, new Color(.35f,.35f,.51f));
            Profile("raider", "Универсал", new[] { WeaponType.AssaultRifle }, 5.55f, .64f, 2.45f, 38, 48, .48f, new Color(.48f,.45f,.34f));
            return profiles;
        }

        private static void CreateCoverPoints(Transform env)
        {
            var root = Group("CoverPoints", env).transform;
            int n = 0;
            foreach (var go in CoverObjects)
            {
                var b = LocalBounds(go);
                if (b.size.y < 0.8f) continue;
                var dirs = new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right };
                foreach (var d in dirs)
                {
                    Vector3 ext = Vector3.Scale(b.extents, new Vector3(Mathf.Abs(d.x), 0, Mathf.Abs(d.z)));
                    Vector3 local = b.center + d * (ext.magnitude + 0.9f);
                    Vector3 world = go.transform.TransformPoint(new Vector3(local.x, 0, local.z));
                    if (!NavMesh.SamplePosition(world, out var hit, 1.2f, NavMesh.AllAreas)) continue;
                    var cp = new GameObject("Cover").AddComponent<CoverPoint>();
                    cp.transform.SetParent(root, false);
                    cp.transform.position = hit.position;
                    n++;
                }
            }
            Debug.Log($"[GGOBuilder] Cover points: {n}");
        }

        private static void BuildLobby(Transform root, out SwordArt.World.SpawnPoint spawn, out TournamentTerminal register, out TournamentTerminal logout)
        {
            var o = LobbyOrigin;
            Place("Environment/Lobby_Hall", o, 0f, root, ColliderMode.Mesh, SurfaceType.Metal);
            spawn = Spawn(SpawnIds.GGOLobby, o + new Vector3(0f, 0.05f, 6f), 180f, root);

            var reg = Place("Props/Terminal", o + new Vector3(-3.5f, 0f, -1.5f), 0f, root, ColliderMode.Box, SurfaceType.Metal);
            reg.name = "Terminal_Register";
            register = reg.AddComponent<TournamentTerminal>();
            reg.AddComponent<WorldNameTag>().Configure("РЕГИСТРАЦИЯ", "Bullet of Bullets", new Color(1f, 0.65f, 0.25f), 2.1f, 20f);
            var exit = Place("Props/Terminal", o + new Vector3(3.5f, 0f, -1.5f), 0f, root, ColliderMode.Box, SurfaceType.Metal);
            exit.name = "Terminal_Logout";
            logout = exit.AddComponent<TournamentTerminal>();
            exit.AddComponent<WorldNameTag>().Configure("LOG OUT", "Выход из GGO", new Color(0.4f, 0.9f, 1f), 2.1f, 20f);

            Place("Props/WeaponRack", o + new Vector3(14.6f, 0f, 0f), -90f, root, ColliderMode.Box, SurfaceType.Metal);
            Place("Environment/CrateStack", o + new Vector3(11f, 0f, 8f), 20f, root, ColliderMode.Mesh, SurfaceType.Wood);

            // Shooting range
            for (int i = 0; i < 4; i++)
            {
                var d = Place("Props/TargetDummy", o + new Vector3(-12.5f, 0f, -7f + i * 4f), 90f, root, ColliderMode.Box, SurfaceType.Metal, false);
                d.name = "TargetDummy" + i;
                var h = d.AddComponent<Health>();
                SetField(h, "autoRegenerate", true);
                SetField(h, "maxHealth", 150f);
                d.AddComponent<WorldNameTag>().Configure("Мишень", "", new Color(1f, 0.85f, 0.4f), 2.35f, 25f);
            }
            var info = new GameObject("RangeInfo");
            info.transform.SetParent(root, false);
            info.transform.position = o + new Vector3(-6f, 1f, 9.5f);
            info.AddComponent<BoxCollider>().size = new Vector3(1.5f, 2f, 0.6f);
            info.AddComponent<SwordArt.World.InfoPoint>().Configure("Инструктаж", "Инструктор BoB", new[]
            {
                "Добро пожаловать в лобби Bullet of Bullets! ЛКМ — огонь, ПКМ — прицел, R — перезарядка, 1/2/3 и колесо — смена оружия, H — аптечка.",
                "Круг в центре экрана — «bullet circle»: пуля попадёт внутрь него. Он сужается, когда вы стоите и целитесь.",
                "Красная линия — «bullet line» противника: так он предупреждает вас о выстреле. Уходите с линии!",
                "Купол безопасной зоны сжимается. Снаружи вы теряете здоровье. Последний выживший получает 500 кредитов."
            });
            Place("Props/Terminal", info.transform.position - Vector3.up, 180f, root, ColliderMode.None, SurfaceType.Metal);

            var lights = Group("LobbyLights", root).transform;
            for (int x = -1; x <= 1; x++)
            for (int z = -1; z <= 1; z += 2)
                PointLight("LobbyLight", o + new Vector3(x * 9f, 6.5f, z * 5f), new Color(0.75f, 0.85f, 1f), 3.5f, 16f, lights);
            PointLight("BannerLight", o + new Vector3(0f, 4f, -8f), new Color(1f, 0.6f, 0.25f), 3f, 10f, lights);
        }

        private static SafeZone BuildZone(Transform systems, Vector3[] centers)
        {
            var zoneGo = new GameObject("SafeZone");
            zoneGo.transform.SetParent(systems, false);
            var zone = zoneGo.AddComponent<SafeZone>();
            var dome = Prim(PrimitiveType.Sphere, "ZoneDome", Vector3.zero, Vector3.one * (GGOExpansionLayout.ZoneRadius * 2), "FX_EnergyDome", zoneGo.transform, false);
            GameObjectUtility.SetStaticEditorFlags(dome, 0);
            dome.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var marker = new GameObject("NextZoneMarker");
            marker.transform.SetParent(zoneGo.transform, false);
            var quad = Prim(PrimitiveType.Quad, "Ring", Vector3.zero, Vector3.one, "FX_ZoneRing", marker.transform, false);
            quad.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            GameObjectUtility.SetStaticEditorFlags(quad, 0);
            zone.Configure(GGOExpansionLayout.ZoneRadius, new List<ZonePhase>
            {
                new ZonePhase { waitTime = 147f, shrinkTime = 70f, targetRadius = 172f, damagePerSecond = 1.2f },
                new ZonePhase { waitTime = 102f, shrinkTime = 62f, targetRadius = 121f, damagePerSecond = 1.8f },
                new ZonePhase { waitTime = 82f, shrinkTime = 52f, targetRadius = 77f, damagePerSecond = 3f },
                new ZonePhase { waitTime = 69f, shrinkTime = 44f, targetRadius = 42f, damagePerSecond = 4.5f },
                new ZonePhase { waitTime = 58f, shrinkTime = 34f, targetRadius = 17f, damagePerSecond = 7f },
                new ZonePhase { waitTime = 45f, shrinkTime = 26f, targetRadius = 5f, damagePerSecond = 10f }
            }, dome.transform, marker.transform, centers);
            return zone;
        }

        private static GGOPlayer BuildPlayer(Transform spawn)
        {
            int playerLayer = LayerMask.NameToLayer(ProjectSetup.PlayerLayer);
            int weaponLayer = LayerMask.NameToLayer(ProjectSetup.WeaponLayer);

            var go = new GameObject("GGOPlayer");
            go.tag = "Player";
            go.transform.SetPositionAndRotation(spawn.position, spawn.rotation);
            var cc = go.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0, 0.9f, 0);
            cc.stepOffset = 0.45f;
            cc.slopeLimit = 50f;

            var cameraRoot = new GameObject("CameraRoot").transform;
            cameraRoot.SetParent(go.transform, false);
            cameraRoot.localPosition = new Vector3(0, 1.65f, 0);
            var cam = CreateMainCamera(cameraRoot, Vector3.zero, 72f, ~((1 << weaponLayer) | (1 << playerLayer)));

            var weaponCamGo = new GameObject("WeaponCamera");
            weaponCamGo.transform.SetParent(cam.transform, false);
            var weaponCam = weaponCamGo.AddComponent<Camera>();
            weaponCam.cullingMask = 1 << weaponLayer;
            weaponCam.fieldOfView = 62f;
            weaponCam.nearClipPlane = 0.01f;
            weaponCam.farClipPlane = 10f;
            var weaponData = weaponCam.GetUniversalAdditionalCameraData();
            weaponData.renderType = CameraRenderType.Overlay;
            weaponData.renderShadows = false;
            cam.GetUniversalAdditionalCameraData().cameraStack.Add(weaponCam);

            var holder = new GameObject("WeaponHolder").transform;
            holder.SetParent(cam.transform, false);
            holder.gameObject.layer = weaponLayer;

            var fps = go.AddComponent<FirstPersonController>();
            SetField(fps, "cameraRoot", cameraRoot);
            SetField(fps, "playerCamera", cam);
            go.AddComponent<Health>();
            var participant = go.AddComponent<Participant>();
            participant.Configure("Вы", true);
            var weapons = go.AddComponent<PlayerWeaponController>();
            SetField(weapons, "motor", fps);
            SetField(weapons, "playerCamera", cam);
            SetField(weapons, "weaponHolder", holder);
            SetField(weapons, "hitMask", (LayerMask)~((1 << weaponLayer) | (1 << 2)));
            var ggo = go.AddComponent<GGOPlayer>();
            ggo.Configure(fps, weapons);
            var interactor = go.AddComponent<Interactor>();
            SetField(interactor, "reachOrigin", cameraRoot);
            SetField(interactor, "reach", 2.8f);

            foreach (var t in go.GetComponentsInChildren<Transform>(true))
                if (t.gameObject.layer != weaponLayer) t.gameObject.layer = playerLayer;
            return ggo;
        }

        /// <summary>Creates/updates the bot prefab asset.</summary>
        [MenuItem("SwordArt/Build/Bot Prefab", priority = 30)]
        public static BotController BuildBotPrefab()
        {
            int layer = LayerMask.NameToLayer(ProjectSetup.CharacterLayer);
            var go = new GameObject("Bot");
            var model = CharacterModel("GGO_Soldier", go.transform);
            var agent = go.AddComponent<NavMeshAgent>();
            agent.radius = 0.35f;
            agent.height = 1.8f;
            agent.speed = 3.4f;
            agent.angularSpeed = 540f;
            agent.acceleration = 14f;
            agent.stoppingDistance = 0.5f;
            agent.autoBraking = true;
            var col = go.AddComponent<CapsuleCollider>();
            col.height = 1.62f;
            col.radius = 0.32f;
            col.center = new Vector3(0, 0.81f, 0);
            var health = go.AddComponent<Health>();
            go.AddComponent<Participant>();
            var anim = go.AddComponent<ProceduralCharacterAnimator>();
            anim.Configure(model.transform, true);

            var head = new GameObject("HeadHitbox");
            head.transform.SetParent(go.transform, false);
            head.transform.localPosition = new Vector3(0, 1.74f, 0);
            head.AddComponent<SphereCollider>().radius = 0.17f;
            head.AddComponent<Hitbox>().Configure(health, 2f);

            var eye = new GameObject("Eye").transform;
            eye.SetParent(go.transform, false);
            eye.localPosition = new Vector3(0, 1.66f, 0.12f);
            var mount = new GameObject("WeaponMount").transform;
            mount.SetParent(go.transform, false);
            mount.localPosition = new Vector3(0.12f, 1.36f, 0.38f);

            var lineGo = new GameObject("BulletLine");
            lineGo.transform.SetParent(go.transform, false);
            var line = lineGo.AddComponent<LineRenderer>();
            line.sharedMaterial = Mat("FX_Tracer");
            line.positionCount = 2;
            line.useWorldSpace = true;
            line.widthMultiplier = 1f;
            line.widthCurve = AnimationCurve.Linear(0f, 0.03f, 1f, 0.006f);
            line.startColor = new Color(1f, 0.15f, 0.1f, 0.55f);
            line.endColor = new Color(1f, 0.15f, 0.1f, 0.25f);
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.enabled = false;

            var tag = go.AddComponent<WorldNameTag>();
            var bot = go.AddComponent<BotController>();
            int mask = ~((1 << LayerMask.NameToLayer(ProjectSetup.WeaponLayer)) | (1 << 2));
            bot.ConfigureReferences(eye, mount, anim, line, tag, mask);
            SetLayerRecursive(go, layer);

            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(BotPrefabPath));
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, BotPrefabPath);
            Object.DestroyImmediate(go);
            return prefab.GetComponent<BotController>();
        }
    }
}
