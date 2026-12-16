using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SwordArt.AI;
using SwordArt.Audio;
using SwordArt.Core;
using SwordArt.UI;
using UnityEngine;

namespace SwordArt.Tournament
{
    /// <summary>Match lifecycle state.</summary>
    public enum MatchState
    {
        Lobby,
        Countdown,
        InProgress,
        Finished
    }

    /// <summary>Summary of a finished match, including the credit reward breakdown.</summary>
    public sealed class MatchResult
    {
        public bool Won;
        public int Placement;
        public int Participants;
        public int Kills;
        public float Duration;
        public int ParticipationReward;
        public int KillReward;
        public int PlacementReward;
        public int Total => ParticipationReward + KillReward + PlacementReward;
        public string WinnerName;
        public float SurvivalTime;
        public float DamageDealt;
        public string WeaponsUsed;
        /// <summary>Who eliminated the player ("Зона" for zone damage), null if the player survived.</summary>
        public string KillerName;
    }

    /// <summary>
    /// Bullet of Bullets tournament: lobby → registration → bot spawning → locked countdown →
    /// battle with a shrinking safe zone → last survivor wins → rewards and save.
    /// </summary>
    public sealed class TournamentManager : MonoBehaviour
    {
        private static readonly string[] DefaultBotNames =
        {
            "Viper", "Kestrel", "Dust Devil", "Hound", "Nova", "Raze", "Wraith", "Scorch", "Mirage", "Bolt", "Talon", "Rust"
        };
        private static readonly string[] Callsigns = { "North", "Zero", "Echo", "Glass", "Arc", "Relay" };

        [SerializeField] private GGOPlayer player;
        [SerializeField] private SafeZone zone;
        [SerializeField] private BotController botPrefab;
        [SerializeField] private List<BotProfile> botProfiles = new List<BotProfile>();
        [SerializeField] private Transform[] botSpawnPoints;
        [SerializeField] private Transform[] playerSpawnPoints;
        [SerializeField, Range(1, 59)] private int botCount = 29;
        [SerializeField] private int[] participantOptions = { 15, 30, 40 };
        [SerializeField] private float matchLimit = 850f;
        [SerializeField] private float countdownSeconds = 5f;

        private readonly List<Participant> _participants = new List<Participant>();
        private readonly List<BotController> _bots = new List<BotController>();
        private float _matchStart;
        private string _playerKiller;
        private float _survivalTime;

        /// <summary>Raised when the match state changes.</summary>
        public event Action<MatchState> StateChanged;

        /// <summary>Raised on each countdown second (0 = GO).</summary>
        public event Action<int> CountdownTick;

        /// <summary>Raised when someone is eliminated: (victim, killer or null).</summary>
        public event Action<Participant, Participant> ParticipantEliminated;

        /// <summary>Raised once with the final result.</summary>
        public event Action<MatchResult> MatchFinished;

        public MatchState State { get; private set; } = MatchState.Lobby;
        public SafeZone Zone => zone;
        public GGOPlayer Player => player;
        public IReadOnlyList<Participant> Participants => _participants;
        public IReadOnlyList<BotController> Bots => _bots;
        public MatchResult Result { get; private set; }
        public float MatchTime => State == MatchState.InProgress ? Time.time - _matchStart : Result?.Duration ?? 0f;
        public int ConfiguredParticipants => botCount + 1;

        /// <summary>Number of participants still alive.</summary>
        public int AliveCount
        {
            get
            {
                int n = 0;
                foreach (var p in _participants)
                    if (p != null && p.IsAlive) n++;
                return n;
            }
        }

        /// <summary>Configures the manager (used by the scene builder).</summary>
        public void Configure(GGOPlayer ggoPlayer, SafeZone safeZone, BotController prefab, List<BotProfile> profiles,
            Transform[] botSpawns, Transform[] playerSpawns, int bots)
        {
            player = ggoPlayer;
            zone = safeZone;
            botPrefab = prefab;
            botProfiles = profiles;
            botSpawnPoints = botSpawns;
            playerSpawnPoints = playerSpawns;
            botCount = bots;
        }

        private void Start()
        {
            if (player != null)
            {
                _participants.Add(player.Participant);
                player.Participant.Eliminated += OnEliminated;
                player.EnterLobby();
            }
            SetState(MatchState.Lobby);
            UI.PauseMenu.LogoutRequested += Logout;
        }

        private void OnDestroy() => UI.PauseMenu.LogoutRequested -= Logout;

        private void Update()
        {
            if (State != MatchState.InProgress || MatchTime < matchLimit) return;
            var finalists = _participants.Where(p => p.IsAlive)
                .OrderByDescending(p => p.Health.Normalized)
                .ThenByDescending(p => p.Kills)
                .ThenBy(p => Vector3.SqrMagnitude(p.transform.position - zone.Center)).ToArray();
            for (int i = 0; i < finalists.Length; i++) finalists[i].Placement = i + 1;
            StartCoroutine(EndAfterDelay(finalists.FirstOrDefault(), 1.5f));
        }

        public void CycleParticipantCount()
        {
            if (State != MatchState.Lobby || participantOptions.Length == 0) return;
            int current = Array.IndexOf(participantOptions, ConfiguredParticipants);
            botCount = Mathf.Clamp(participantOptions[(current + 1) % participantOptions.Length] - 1, 1, botSpawnPoints.Length);
            GameManager.Instance.UI.Notify($"Формат турнира: {ConfiguredParticipants} участников", NotificationKind.Info);
        }

        /// <summary>Registers the player and starts the match sequence (lobby terminal).</summary>
        public void RegisterForMatch()
        {
            if (State != MatchState.Lobby) return;
            StartCoroutine(MatchRoutine());
        }

        private IEnumerator MatchRoutine()
        {
            SpawnBots();
            var spawn = PickPlayerSpawn();
            player.PrepareForMatch(spawn.position, spawn.rotation);
            player.SetLocked(true);
            SetState(MatchState.Countdown);

            var audio = GameManager.Instance.Audio;
            for (int i = Mathf.CeilToInt(countdownSeconds); i > 0; i--)
            {
                CountdownTick?.Invoke(i);
                audio.Play2D(Sfx.Countdown, 0.7f);
                yield return new WaitForSeconds(1f);
            }
            CountdownTick?.Invoke(0);
            audio.Play2D(Sfx.CountdownGo, 0.8f);

            player.SetLocked(false);
            player.Health.Invulnerable = false;
            _matchStart = Time.time;
            SetState(MatchState.InProgress);
            if (zone != null) zone.Begin(_participants);
            foreach (var bot in _bots) bot.Activate();
            GameManager.Instance.Data.progress.tournamentsPlayed++;
        }

        private void SpawnBots()
        {
            if (botPrefab == null || botProfiles.Count == 0 || botSpawnPoints == null || botSpawnPoints.Length == 0)
            {
                Debug.LogError("[Tournament] Bot prefab, profiles or spawn points are missing.");
                return;
            }
            var names = new List<string>(DefaultBotNames.Length * Callsigns.Length);
            foreach (string prefix in Callsigns)
            foreach (string name in DefaultBotNames)
                names.Add(prefix + " " + name.Replace(" ", ""));
            var spawns = botSpawnPoints.Where(point => point != null).Distinct().ToList();
            int count = Mathf.Min(botCount, spawns.Count, names.Count);
            for (int i = 0; i < count; i++)
            {
                int s = PickBotSpawn(spawns);
                Transform spawn = spawns[s];
                spawns.RemoveAt(s);

                var bot = Instantiate(botPrefab, spawn.position, spawn.rotation);
                int n = UnityEngine.Random.Range(0, names.Count);
                string botName = names[n];
                names.RemoveAt(n);
                bot.name = "Bot_" + botName;
                bot.Initialize(this, botProfiles[i % botProfiles.Count], botName);
                _bots.Add(bot);
                _participants.Add(bot.Self);
                bot.Self.Eliminated += OnEliminated;
            }
        }

        private int PickBotSpawn(List<Transform> candidates)
        {
            if (_bots.Count == 0) return UnityEngine.Random.Range(0, candidates.Count);
            int best = 0;
            float highest = -1;
            for (int i = 0; i < candidates.Count; i++)
            {
                var location = candidates[i].position;
                float nearest = float.PositiveInfinity;
                foreach (var bot in _bots)
                    nearest = Mathf.Min(nearest, (bot.transform.position - location).sqrMagnitude);
                float score = nearest * UnityEngine.Random.Range(.87f, 1.13f);
                if (score <= highest) continue;
                highest = score;
                best = i;
            }
            return best;
        }

        private Transform PickPlayerSpawn()
        {
            if (playerSpawnPoints == null || playerSpawnPoints.Length == 0) return player.transform;
            Transform best = playerSpawnPoints[0];
            float bestScore = -1f;
            foreach (var sp in playerSpawnPoints)
            {
                float nearest = float.MaxValue;
                foreach (var b in _bots) nearest = Mathf.Min(nearest, Vector3.Distance(sp.position, b.transform.position));
                float score = nearest + UnityEngine.Random.Range(0f, 10f);
                if (score > bestScore)
                {
                    bestScore = score;
                    best = sp;
                }
            }
            return best;
        }

        private void OnEliminated(Participant victim, Participant killer)
        {
            if (State != MatchState.InProgress) return;
            if (killer != null) killer.Kills++;
            victim.Placement = AliveCount + 1;
            ParticipantEliminated?.Invoke(victim, killer);

            if (victim.IsPlayer)
            {
                _playerKiller = killer != null ? killer.DisplayName : "Зона";
                _survivalTime = MatchTime;
                StartCoroutine(player.Spectate(this));
            }
            if (AliveCount <= 1)
            {
                Participant winner = null;
                foreach (var p in _participants)
                    if (p != null && p.IsAlive) winner = p;
                if (winner != null) winner.Placement = 1;
                StartCoroutine(EndAfterDelay(winner, 1.5f));
            }
        }

        private IEnumerator EndAfterDelay(Participant winner, float delay)
        {
            if (State != MatchState.InProgress) yield break;
            SetState(MatchState.Finished);
            if (zone != null) zone.Stop();
            if (player.Health.IsAlive) player.SetLocked(true);
            foreach (var bot in _bots)
                if (bot != null) bot.Deactivate();
            yield return null;
            Result = BuildResult(winner);
            ApplyRewards(Result);
            yield return new WaitForSeconds(delay);
            MatchFinished?.Invoke(Result);
        }

        private MatchResult BuildResult(Participant winner)
        {
            var economy = GameManager.Instance.Config.economy;
            var me = player.Participant;
            bool won = winner != null && winner.IsPlayer;
            int placement = won ? 1 : Mathf.Max(1, me.Placement);
            return new MatchResult
            {
                Won = won,
                Placement = placement,
                Participants = _participants.Count,
                Kills = me.Kills,
                Duration = Time.time - _matchStart,
                ParticipationReward = economy.participationReward,
                KillReward = me.Kills * economy.rewardPerKill,
                PlacementReward = won ? economy.winReward : placement <= 3 ? economy.podiumReward : 0,
                WinnerName = won ? me.DisplayName : winner != null ? winner.DisplayName : "—",
                SurvivalTime = me.IsAlive ? Time.time - _matchStart : _survivalTime,
                DamageDealt = player.Weapons.DamageDealt,
                WeaponsUsed = string.Join(", ", player.Weapons.UsedWeapons),
                KillerName = _playerKiller
            };
        }

        private static void ApplyRewards(MatchResult result)
        {
            var gm = GameManager.Instance;
            var progress = gm.Data.progress;
            progress.totalKills += result.Kills;
            if (result.Won) progress.tournamentsWon++;
            if (progress.bestPlacement == 0 || result.Placement < progress.bestPlacement) progress.bestPlacement = result.Placement;
            gm.Currency.Add(result.Total, "tournament");
            gm.UI.Notify($"Награда за турнир: +{result.Total} кр.", NotificationKind.Credits);
            gm.SaveGame("tournament");
        }

        /// <summary>Reloads the GGO scene to start over from the lobby.</summary>
        public void ReturnToLobby()
        {
            var gm = GameManager.Instance;
            gm.SaveGame("lobby");
            gm.SceneLoader.LoadScene(SceneNames.GGO, SpawnIds.GGOLobby, "Лобби Bullet of Bullets");
        }

        /// <summary>Leaves GGO and wakes up in the apartment. An unfinished match counts as a forfeit.</summary>
        public void Logout()
        {
            var gm = GameManager.Instance;
            if (State == MatchState.InProgress || State == MatchState.Countdown)
                gm.UI.Notify("Матч покинут — награда не начислена", NotificationKind.Warning);
            gm.SaveGame("logout");
            gm.SceneLoader.LoadScene(SceneNames.Apartment, SpawnIds.ApartmentFullDive, "Выход из FullDive");
        }

        private void SetState(MatchState state)
        {
            State = state;
            StateChanged?.Invoke(state);
        }
    }
}
