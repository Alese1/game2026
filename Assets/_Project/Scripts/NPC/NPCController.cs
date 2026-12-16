using SwordArt.Audio;
using SwordArt.Core;
using SwordArt.Interaction;
using SwordArt.World;
using UnityEngine;
using UnityEngine.AI;

namespace SwordArt.NPC
{
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class NPCController : InteractableBase
    {
        public enum StopKind { PassThrough, Visit, Rest, Cross }

        [System.Serializable]
        public struct Stop
        {
            public Vector3 position;
            public StopKind kind;
            public TokyoCrossing signal;

            public Stop(Vector3 position, StopKind kind = StopKind.PassThrough, TokyoCrossing signal = null)
            {
                this.position = position;
                this.kind = kind;
                this.signal = signal;
            }
        }

        [SerializeField] private NPCData data;
        [Tooltip("Optional patrol route. Without waypoints the NPC stays idle.")]
        [SerializeField] private Transform[] waypoints;
        [SerializeField] private Vector2 idleTimeRange = new Vector2(2f, 6f);
        [SerializeField] private Stop[] cityRoute;
        [SerializeField] private float cityWalkSpeed;

        private readonly StateMachine _machine = new StateMachine();
        private NavMeshAgent _agent;
        private IdleState _idle;
        private WalkingState _walking;
        private WalkingState _crossing;
        private InteractingState _interacting;
        private PauseState _waiting;
        private PauseState _visiting;
        private PauseState _resting;
        private NavMeshPath _path;
        private int _waypointIndex;
        private int _dialogueIndex;
        private float _stepDistance;

        public NPCData Data => data;
        public bool IsInConversation => _interacting != null && _machine.Current == _interacting;
        public string CurrentStateName => _machine.Current switch
        {
            PauseState pause => pause.Label,
            WalkingState movement => movement.IsCrossing ? "Crossing" : "Walking",
            InteractingState => "Interacting",
            IdleState => "Idle",
            _ => "None"
        };

        public override string Prompt => data == null ? "E — Поговорить" : $"E — Поговорить ({data.displayName})";

        /// <summary>Configures the NPC (used by scene builders).</summary>
        public void Configure(NPCData npcData, Transform[] route)
        {
            data = npcData;
            waypoints = route;
        }

        public void ConfigureCityRoute(Stop[] stops, float speed)
        {
            cityRoute = stops;
            cityWalkSpeed = speed;
        }

        private int RouteLength => cityRoute?.Length > 0 ? cityRoute.Length : waypoints?.Length ?? 0;
        private bool CityRoute => cityRoute?.Length > 0;
        private Stop NextStop => CityRoute ? cityRoute[_waypointIndex] : new Stop(waypoints[_waypointIndex].position);

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _path = new NavMeshPath();
            _idle = new IdleState(this);
            _walking = new WalkingState(this, false);
            _crossing = new WalkingState(this, true);
            _interacting = new InteractingState(this);
            _waiting = new PauseState(this, "Waiting", 0.12f, 0.4f);
            _visiting = new PauseState(this, "Visiting", 2.5f, 6f);
            _resting = new PauseState(this, "Resting", 5f, 10f);
        }

        private void Start()
        {
            if (cityWalkSpeed > 0f) _agent.speed = cityWalkSpeed;
            else if (data != null) _agent.speed = data.walkSpeed;
            _agent.angularSpeed = 360f;
            _agent.acceleration = 6f;
            _agent.stoppingDistance = 0.2f;
            _machine.ChangeState(_idle);
        }

        private void OnDisable()
        {
            if (_agent == null || IsInConversation) return;
            _machine.ChangeState(_idle);
        }

        private void Update()
        {
            if (IsInConversation && _interacting.Partner == null) Resume();
            _machine.Tick(Time.deltaTime);
        }

        public override bool CanInteract(Interactor interactor) => base.CanInteract(interactor) && _machine.Current != _interacting;

        public override void Interact(Interactor interactor)
        {
            _interacting.Partner = interactor.transform;
            _machine.ChangeState(_interacting);
            var lines = data != null && data.dialogues.Count > 0 ? data.dialogues[_dialogueIndex % data.dialogues.Count].lines : null;
            _dialogueIndex++;
            string speaker = data != null ? data.displayName : name;
            GameManager.Instance.UI.Dialogue.Show(speaker, lines, Resume);
        }

        private void Resume()
        {
            if (this == null || !isActiveAndEnabled) return;
            _machine.ChangeState(_idle);
        }

        private bool AgentReady => _agent != null && _agent.enabled && _agent.isOnNavMesh;

        private void StopMoving()
        {
            if (!AgentReady) return;
            _agent.isStopped = true;
            _agent.velocity = Vector3.zero;
        }

        private void Advance(StopKind kind)
        {
            _waypointIndex = (_waypointIndex + 1) % RouteLength;
            _machine.ChangeState(kind switch
            {
                StopKind.Visit => _visiting,
                StopKind.Rest => _resting,
                _ => _idle
            });
        }

        private void StartNextLeg()
        {
            if (RouteLength == 0 || !AgentReady) return;
            var next = NextStop;
            bool crossing = next.kind == StopKind.Cross;
            if (crossing && next.signal != null && !next.signal.CanStart &&
                (_machine.Current == _waiting ||
                 NavMesh.SamplePosition(transform.position, out _, 0.32f, TokyoCrossing.PedestrianArea)))
            {
                _machine.ChangeState(_waiting);
                return;
            }

            _machine.ChangeState(crossing ? _crossing : _walking);
        }

        private sealed class IdleState : IState
        {
            private readonly NPCController _npc;
            private float _duration;
            public IdleState(NPCController npc) => _npc = npc;

            public void Enter()
            {
                _duration = _npc.CityRoute ? Random.Range(0.15f, 0.85f)
                    : Random.Range(_npc.idleTimeRange.x, _npc.idleTimeRange.y);
                _npc.StopMoving();
            }

            public void Tick(float dt)
            {
                if (_npc._machine.TimeInState >= _duration) _npc.StartNextLeg();
            }

            public void Exit() { }
        }

        private sealed class PauseState : IState
        {
            private readonly NPCController _npc;
            private readonly float _minimum;
            private readonly float _maximum;
            private float _duration;

            public string Label { get; }

            public PauseState(NPCController npc, string label, float minimum, float maximum)
            {
                _npc = npc;
                Label = label;
                _minimum = minimum;
                _maximum = maximum;
            }

            public void Enter()
            {
                _duration = Random.Range(_minimum, _maximum);
                _npc.StopMoving();
            }

            public void Tick(float dt)
            {
                if (_npc._machine.TimeInState >= _duration) _npc.StartNextLeg();
            }

            public void Exit() { }
        }

        private sealed class WalkingState : IState
        {
            private readonly NPCController _npc;
            private bool _hasPath;
            public bool IsCrossing { get; }

            public WalkingState(NPCController npc, bool crossing)
            {
                _npc = npc;
                IsCrossing = crossing;
            }

            public void Enter()
            {
                var agent = _npc._agent;
                int destinationMask = _npc.CityRoute ? TokyoCrossing.PedestrianArea : NavMesh.AllAreas;
                agent.areaMask = IsCrossing ? destinationMask | TokyoCrossing.CrossingArea : destinationMask;
                _hasPath = _npc.AgentReady &&
                    NavMesh.SamplePosition(_npc.NextStop.position, out var target, 2.2f, destinationMask) &&
                    agent.CalculatePath(target.position, _npc._path) &&
                    _npc._path.status == NavMeshPathStatus.PathComplete &&
                    agent.SetPath(_npc._path);
                if (_hasPath) agent.isStopped = false;
                else _npc.StopMoving();
            }

            public void Tick(float dt)
            {
                var agent = _npc._agent;
                if (!_hasPath || !_npc.AgentReady)
                {
                    _npc.Advance(StopKind.PassThrough);
                    return;
                }
                _npc.PlayFootstep(agent.velocity.magnitude, dt);
                bool arrived = !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.1f;
                if (arrived) _npc.Advance(_npc.NextStop.kind);
                else if (_npc._machine.TimeInState > 55f)
                {
                    // A crossing must finish on the receiving sidewalk before normal routing resumes.
                    if (IsCrossing) _npc._machine.ChangeState(_npc._idle);
                    else _npc.Advance(StopKind.PassThrough);
                }
            }

            public void Exit() { }
        }

        private void PlayFootstep(float speed, float dt)
        {
            if (speed < 0.25f) return;
            _stepDistance += speed * dt;
            if (_stepDistance < 0.75f) return;
            _stepDistance -= 0.75f;
            var gm = GameManager.Instance;
            var listener = Camera.main;
            if (gm != null && listener != null && (listener.transform.position - transform.position).sqrMagnitude < 121f)
                gm.Audio.PlayAt(Sfx.Footstep, transform.position, 0.32f, 1f, 11f);
        }

        private sealed class InteractingState : IState
        {
            private readonly NPCController _npc;
            public Transform Partner;
            public InteractingState(NPCController npc) => _npc = npc;

            public void Enter()
            {
                _npc.StopMoving();
            }

            public void Tick(float dt)
            {
                if (Partner == null) return;
                Vector3 dir = Partner.position - _npc.transform.position;
                dir.y = 0f;
                if (dir.sqrMagnitude < 0.01f) return;
                var look = Quaternion.LookRotation(dir);
                _npc.transform.rotation = Quaternion.RotateTowards(_npc.transform.rotation, look, 360f * dt);
            }

            public void Exit() => Partner = null;
        }
    }
}
