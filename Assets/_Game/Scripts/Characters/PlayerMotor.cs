using UnityEngine;
using UnityEngine.AI;

namespace DarkRealms
{
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class PlayerMotor : MonoBehaviour
    {
        [SerializeField] private MovementSettings settings;
        private NavMeshAgent agent;
        private Vector3 spawn;
        private NavMeshPath path;
        internal float StickSpeed { get; private set; }
        public float DefaultSpeed => settings.Speed;
        internal void ApplySpeed(float speed) => GetComponent<NavMeshAgent>().speed = Mathf.Clamp(speed, 0, 30);

        public bool IsNavigating => agent != null && agent.isOnNavMesh &&
            (agent.pathPending || (agent.hasPath && agent.remainingDistance > agent.stoppingDistance));

        public void Configure(MovementSettings movementSettings) => settings = movementSettings;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            spawn = transform.position;
            path = new NavMeshPath();
            agent.speed = settings.Speed;
            agent.acceleration = settings.Acceleration;
            agent.angularSpeed = settings.TurnSpeed;
            agent.stoppingDistance = settings.ArrivalRadius;
        }

        private void Start()
        {
            // Scene navigation surfaces register in OnEnable. Native scene components can enable earlier.
            agent.enabled = true;
            if (agent.isOnNavMesh)
                Debug.Log("Ravenwatch: hero navigation ready.", this);
            else
                Debug.LogError("Ravenwatch: the hero spawn is outside the loaded NavMesh.", this);
        }

        public bool TryMove(Vector3 point, out Vector3 destination)
        {
            destination = default;
            if (!agent.isOnNavMesh)
                return false;

            var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            if (!NavMesh.SamplePosition(point, out var hit, settings.ProjectionRadius, filter)
                || !agent.CalculatePath(hit.position, path)
                || path.status != NavMeshPathStatus.PathComplete
                || !agent.SetPath(path))
                return false;

            destination = hit.position;
            return true;
        }

        public void ResetToSpawn()
        {
            if (agent.Warp(spawn))
                agent.ResetPath();
        }

        public bool ChangeCheckpoint(Vector3 position)
        {
            if (!agent.Warp(position))
                return false;
            spawn = transform.position;
            agent.ResetPath();
            return true;
        }

        public bool StepToward(Vector3 point, float distance)
        {
            if (!agent.isOnNavMesh)
                return false;
            Vector3 direction = point - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude < .04f)
                return false;

            var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            Vector3 tip = agent.nextPosition + direction.normalized * Mathf.Min(distance, direction.magnitude);
            if (NavMesh.Raycast(agent.nextPosition, tip, out var obstruction, filter))
                tip = obstruction.position - direction.normalized * .18f;
            if (!CombatTargeting.InRange(transform.position, tip, .25f) && agent.Warp(tip))
            {
                agent.ResetPath();
                return true;
            }
            return false;
        }

        public void Stop()
        {
            if (agent.isOnNavMesh && (agent.hasPath || agent.pathPending))
                agent.ResetPath();
        }

        internal void MoveWithStick(Vector3 direction)
        {
            StickSpeed = 0f;
            if (!agent.isOnNavMesh || direction.sqrMagnitude < .001f)
                return;
            Stop();
            var start = transform.position;
            agent.Move(direction * (agent.speed * Time.deltaTime));
            CombatTargeting.Face(transform, start + direction);
            StickSpeed = Time.deltaTime > 0f
                ? (agent.nextPosition - start).magnitude / Time.deltaTime : 0f;
        }
    }
}
