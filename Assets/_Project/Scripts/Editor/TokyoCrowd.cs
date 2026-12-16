using System;
using System.Collections.Generic;
using System.Linq;
using SwordArt.NPC;
using SwordArt.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using static SwordArt.EditorTools.SceneBuilderUtils;
using static SwordArt.NPC.NPCController.StopKind;
using Stop = SwordArt.NPC.NPCController.Stop;

namespace SwordArt.EditorTools
{
    internal static class TokyoCrowd
    {
        private const string ProfileFolder = ProjectSetup.Root + "ScriptableObjects/NPC";
        private static readonly string[] Names =
        {
            "Офисный работник", "Студент", "Прохожий", "Посетитель магазина",
            "Продавец", "Игрок VRMMO", "Житель района", "Гость парка"
        };

        private static readonly string[][] Lines =
        {
            new[]
            {
                "В Nishikawa Data берут на короткую смену. Терминал видно с первого этажа.",
                "Между двумя совещаниями успеваю дойти только до автомата у входа.",
                "Я выхожу через площадь за офисом. Там хотя бы есть где сесть.",
                "От перекрёстка иди на юго-восток. Наш офис — сразу за указателем."
            },
            new[]
            {
                "После лекций обычно встречаемся у большого экрана в Сибуе.",
                "Одногруппник всю неделю готовится к Bullet of Bullets. К зачёту — со вчера.",
                "У книжного яркая вывеска. Его легко найти даже после дождя.",
                "Если заблудишься, открой карту. Я так впервые нашла парк."
            },
            new[]
            {
                "Когда загорается зелёный, весь перекрёсток на секунду становится пешеходным.",
                "У входа A1 удобнее встречаться. На перекрёстке вечно кого-то теряю.",
                "В Kissa Aoi подают крепкий кофе. И всегда знают, сколько у тебя до поезда.",
                "Сегодня город шумнее обычного. Наверное, из-за турнирной афиши."
            },
            new[]
            {
                "Зашёл за зарядкой, а теперь сравниваю FullDive-гарнитуры у витрины.",
                "Игровое снаряжение продают в Arms & Gear 24, через перекрёсток на северо-запад.",
                "В аркаде до сих пор держат старые автоматы. Там собираемся после работы.",
                "Витрины Акихабары можно разглядывать часами. Чек я стараюсь читать быстрее."
            },
            new[]
            {
                "Эта гарнитура на витрине — демонстрационная. Примерять можно в магазине.",
                "Покажи чек после покупки, если лицензия ещё не появилась в инвентаре.",
                "По пути домой загляни в Machi Mart. Они открыты круглосуточно.",
                "Скоро начнётся турнир. С утра все спрашивают про экипировку."
            },
            new[]
            {
                "Регистрироваться на Bullet of Bullets надо прямо в лобби GGO.",
                "Вчера половина нашей группы смотрела отбор. Кажется, сегодня все хотят играть.",
                "Дома подключаюсь через FullDive. В Акихабаре только прицениваюсь к обновлению.",
                "До следующего турнира коплю кредиты. Работа в Nishikawa Data как раз рядом."
            },
            new[]
            {
                "Ищешь Sakura Heights? От перекрёстка направо, подъезд под навесом.",
                "Здесь тихо, даже когда на главной улице тестируют новый экран.",
                "Велосипед удобнее оставлять у автомата. У подъезда проход узкий.",
                "За домами есть короткий переулок. Им пользуются все, кто здесь живёт."
            },
            new[]
            {
                "Садись ближе к фонтану. Там почти не слышно дорогу.",
                "До парка проще дойти от метро и свернуть за торговый корпус.",
                "На обед лучше приходить пораньше. Скамейки под деревьями разбирают первыми.",
                "Друзья зовут в VRMMO, а я сегодня хочу дочитать книгу на воздухе."
            }
        };

        private static readonly Color[] Wardrobe =
        {
            new(0.19f, 0.29f, 0.41f), new(0.76f, 0.36f, 0.36f), new(0.43f, 0.55f, 0.33f),
            new(0.81f, 0.69f, 0.48f), new(0.34f, 0.40f, 0.63f), new(0.65f, 0.43f, 0.55f),
            new(0.31f, 0.59f, 0.61f), new(0.75f, 0.75f, 0.71f)
        };

        public static NPCController[] Build(Transform root, TokyoCrossing crossing)
        {
            var crowd = new List<NPCController>(40);
            var profiles = Enumerable.Range(0, Names.Length).Select(Profile).ToArray();
            var rng = new System.Random(2907);
            var landmarks = new[]
            {
                P(-14, -9.85f), P(-28, -9.75f), P(-42, -9.6f, Visit), P(-52, -9.12f, Visit),
                P(-66, -9.75f), P(-82, -10.2f), P(-94, -11.5f, Visit), P(-96, -33),
                P(-67, -35.5f), P(-47, -34.5f), P(-34, -34), P(-10, -35), P(-10.6f, -17)
            };
            var arcade = new[]
            {
                P(-16, 9.2f), P(-23.2f, 8.62f, Visit), P(-37, 9.45f), P(-46.8f, 9.7f, Visit),
                P(-66, 10.35f), P(-78.5f, 9.6f, Visit), P(-98, 10.2f), P(-92, 33.5f),
                P(-67, 33.5f), P(-39, 33.5f), P(-36, 55), P(-37, 73.8f), P(-10.2f, 69), P(-10.1f, 32)
            };
            var work = new[]
            {
                P(12.5f, -9.75f), P(21.8f, -9.45f, Visit), P(34.1f, -10.6f), P(40, -30),
                P(44, -47.3f, Rest), P(60.5f, -42, Visit), P(61.5f, -58), P(37.2f, -58),
                P(35.1f, -81.5f), P(35f, -102), P(9.7f, -97), P(9.8f, -56), P(9.7f, -33)
            };
            var homes = new[]
            {
                P(12.5f, 9.42f), P(22.8f, 8.7f, Visit), P(39.7f, 11.55f), P(50, 30.5f),
                P(68, 33.2f), P(95, 32), P(96, 56), P(73.4f, 56, Rest), P(38.5f, 56.3f),
                P(36.9f, 80), P(11, 82), P(10.5f, 34)
            };
            var garden = new[]
            {
                P(-61, -42f), P(-60, -55), P(-54.5f, -62, Rest), P(-54, -72),
                P(-61.2f, -84), P(-76, -66, Rest), P(-78, -49), P(-67, -42)
            };

            for (int i = 0; i < 11; i++)
            {
                var route = i < 5 ? CrossingLoop(crossing, i, i % 2 == 0) : landmarks;
                Add(profiles[new[] { 2, 1, 3, 5 }[i % 4]], route,
                    i < 5 ? (i * 3 + 1) % route.Length : (i * 2) % route.Length);
            }
            AddNamed("NPC_Ryo", false, landmarks, 4);
            for (int i = 0; i < 9; i++)
                Add(profiles[new[] { 3, 5, 1, 4, 5 }[i % 5]], arcade, (i * 3 + 2) % arcade.Length);
            AddNamed("NPC_Jun", false, arcade, 3);
            AddNamed("NPC_Kenta", false, Array.Empty<Stop>(), 0, P(-20, 18.25f).position);
            for (int i = 0; i < 6; i++) Add(profiles[i % 3 == 0 ? 2 : 0], work, (i * 3 + 2) % work.Length);
            AddNamed("NPC_Misaki", true, work, 1);
            for (int i = 0; i < 4; i++) Add(profiles[i == 3 ? 1 : 6], homes, i * 3);
            for (int i = 0; i < 3; i++) Add(profiles[i == 1 ? 6 : 7], garden, i * 3);
            AddNamed("NPC_Yuki", true, garden, 1);
            AddNamed("NPC_Hana", true, garden, 3);
            AddNamed("NPC_Ayano", true, garden, 6);
            return crowd.ToArray();

            void AddNamed(string asset, bool female, Stop[] route, int startingLeg, Vector3? fixedPosition = null)
            {
                var profile = AssetDatabase.LoadAssetAtPath<NPCData>(ProfileFolder + "/" + asset + ".asset");
                Add(profile, route, startingLeg, female, fixedPosition);
            }

            void Add(NPCData profile, Stop[] route, int startingLeg, bool? female = null, Vector3? fixedPosition = null)
            {
                int index = crowd.Count;
                var stops = RotateRoute(route, startingLeg, (float)rng.NextDouble());
                Vector3 position = fixedPosition ?? InitialPosition(stops, 0.23f + (float)rng.NextDouble() * 0.52f);
                if (NavMesh.SamplePosition(position, out var ground, 2.2f, TokyoCrossing.PedestrianArea)) position = ground.position;
                else Debug.LogWarning($"[Tokyo] NPC spawn lacks a nearby sidewalk: {position} ({profile.displayName})");
                bool isFemale = female ?? index % 12 is 1 or 3 or 4 or 6 or 7 or 10;
                float yaw = stops.Length > 0 ? Quaternion.LookRotation(stops[0].position - position).eulerAngles.y : 180f;
                var npc = CreateNpc(profile, isFemale ? "Character_Female" : "Character_Male", position, yaw, root, null, female.HasValue);
                npc.name = $"{npc.name}_{index + 1:00}";
                npc.ConfigureCityRoute(stops, 1.25f + (float)rng.NextDouble() * 0.8f);
                var agent = npc.GetComponent<NavMeshAgent>();
                agent.areaMask = TokyoCrossing.PedestrianArea;
                agent.avoidancePriority = 23 + (index * 19 % 53);
                agent.obstacleAvoidanceType = ObstacleAvoidanceType.MedQualityObstacleAvoidance;
                npc.GetComponent<CapsuleCollider>().isTrigger = true;
                Personalize(npc, profile, index, female.HasValue, rng);
                npc.gameObject.SetActive(false);
                crowd.Add(npc);
            }
        }

        private static NPCData Profile(int role)
        {
            string path = ProfileFolder + "/Tokyo_" + role + ".asset";
            var profile = AssetDatabase.LoadAssetAtPath<NPCData>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<NPCData>();
                AssetDatabase.CreateAsset(profile, path);
            }
            profile.displayName = Names[role];
            profile.role = Names[role];
            profile.shirtColor = Wardrobe[role];
            profile.dialogues = Lines[role].Select(line => new DialogueEntry { lines = new List<string> { line } }).ToList();
            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static Stop P(float x, float z, NPCController.StopKind kind = PassThrough, TokyoCrossing signal = null) =>
            new(new Vector3(x, TokyoStreets.SidewalkHeight, z), kind, signal);

        private static Stop[] CrossingLoop(TokyoCrossing signal, int lane, bool clockwise)
        {
            float step = (lane - 2) * 0.58f;
            var a = P(-14 + step, 9.48f);
            var b = P(-14 + step, -9.48f);
            var c = P(-9.48f, -14 + step);
            var d = P(9.48f, -14 + step);
            var e = P(14 + step, -9.48f);
            var f = P(14 + step, 9.48f);
            var g = P(9.48f, 14 + step);
            var h = P(-9.48f, 14 + step);
            Stop Cross(Stop s) => new(s.position, NPCController.StopKind.Cross, signal);
            return clockwise
                ? new[] { a, Cross(b), P(-27, -10, Visit), c, Cross(d), P(21.2f, -9.62f, Visit), e, Cross(f), P(18, 8.8f), g, Cross(h), P(-20.5f, 8.55f, Visit) }
                : new[] { b, Cross(a), P(-21, 8.75f, Visit), h, Cross(g), P(16, 11.9f), f, Cross(e), P(23.5f, -9.35f, Visit), d, Cross(c), P(-31, -10.2f, Visit) };
        }

        private static Stop[] RotateRoute(Stop[] route, int index, float spread)
        {
            var rotated = new Stop[route.Length];
            for (int i = 0; i < route.Length; i++)
            {
                int source = (index + i + 1) % route.Length;
                var stop = route[source];
                bool protectsCrossing = stop.kind == NPCController.StopKind.Cross ||
                    route[(source + 1) % route.Length].kind == NPCController.StopKind.Cross;
                if (!protectsCrossing)
                    stop.position += new Vector3(Mathf.Sin(source * 1.77f) * spread, 0, Mathf.Cos(source * 1.39f) * spread);
                rotated[i] = stop;
            }
            return rotated;
        }

        private static Vector3 InitialPosition(Stop[] route, float fraction)
        {
            var start = route[route.Length - 1].position;
            var end = route[0];
            var path = new NavMeshPath();
            int area = end.kind == NPCController.StopKind.Cross
                ? TokyoCrossing.PedestrianArea : NavMesh.AllAreas;
            if (!NavMesh.SamplePosition(start, out var startHit, 2.2f, area) ||
                !NavMesh.SamplePosition(end.position, out var endHit, 2.2f, area) ||
                !NavMesh.CalculatePath(startHit.position, endHit.position, TokyoCrossing.PedestrianArea, path) ||
                path.status != NavMeshPathStatus.PathComplete)
                return start;
            var corners = path.corners;
            if (corners.Length < 2) return startHit.position;
            return Vector3.Lerp(corners[0], corners[1], fraction);
        }

        private static void Personalize(NPCController npc, NPCData profile, int index, bool named, System.Random rng)
        {
            var model = npc.transform.Find("Model");
            float height = 0.9f + (float)rng.NextDouble() * 0.17f;
            float width = 0.83f + (float)rng.NextDouble() * 0.31f;
            model.localScale = new Vector3(width, height, width);
            var capsule = npc.GetComponent<CapsuleCollider>();
            capsule.height *= height;
            capsule.center *= height;
            capsule.radius *= width;
            var torso = model.GetComponentsInChildren<Transform>().First(t => t.name == "Torso");
            var head = torso.GetComponentsInChildren<Transform>().First(t => t.name == "Head");
            bool office = profile.role.Contains("Офис");
            if (office)
            {
                Accessory(torso, "Tie", PrimitiveType.Cube, new Vector3(0, 0.39f, 0.12f),
                    new Vector3(0.06f, 0.31f, 0.027f), "M_FabricRed");
            }
            else if (index % 4 is 0 or 1)
            {
                Accessory(torso, "Daypack", PrimitiveType.Cube, new Vector3(0, 0.32f, -0.162f),
                    new Vector3(0.29f, 0.36f, 0.15f), index % 2 == 0 ? "M_Awning" : "M_FabricRed");
                Accessory(torso, "Daypack front pocket", PrimitiveType.Cube, new Vector3(0, 0.28f, -0.247f),
                    new Vector3(0.255f, 0.14f, 0.05f), "M_Fabric");
            }
            if (index % 6 == 2)
            {
                Accessory(head, "Cap crown", PrimitiveType.Sphere, new Vector3(0, 0.231f, -0.011f),
                    new Vector3(0.27f, 0.12f, 0.27f), "M_Awning");
                Accessory(head, "Cap visor", PrimitiveType.Cube, new Vector3(0, 0.188f, 0.127f),
                    new Vector3(0.25f, 0.024f, 0.16f), "M_Awning");
            }
            else if (index % 6 == 4)
            {
                Accessory(head, "Hair bun", PrimitiveType.Sphere, new Vector3(0, 0.215f, -0.14f),
                    new Vector3(0.145f, 0.13f, 0.14f), "M_Hair");
            }
            if (named) return;
            Color shirt = Color.Lerp(profile.shirtColor, Wardrobe[(index * 5 + 3) % Wardrobe.Length], office ? 0.25f : 0.69f);
            var skin = Color.Lerp(new Color(0.96f, 0.79f, 0.67f), new Color(0.70f, 0.48f, 0.34f), (float)rng.NextDouble() * 0.8f);
            var hair = Color.Lerp(new Color(0.045f, 0.04f, 0.035f), new Color(0.28f, 0.17f, 0.1f), (float)rng.NextDouble());
            npc.GetComponent<CharacterAppearance>().Configure(shirt, Wardrobe[(index + 2) % Wardrobe.Length] * 0.41f, hair, skin);
        }

        private static void Accessory(Transform parent, string name, PrimitiveType type, Vector3 local, Vector3 size, string material)
        {
            var obj = Prim(type, name, parent.TransformPoint(local), size, material, parent, false);
            obj.transform.localPosition = local;
            obj.transform.localRotation = Quaternion.identity;
            obj.layer = parent.gameObject.layer;
            GameObjectUtility.SetStaticEditorFlags(obj, 0);
        }
    }
}
