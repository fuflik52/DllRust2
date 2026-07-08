using System;
using System.Collections.Generic;
using ConVar;
using Facepunch;
using Rust.Ai.Gen2.Nav;
using UnityEngine;
using UnityEngine.AI;

namespace Rust.Ai.Gen2;

public class RustNavMeshAgent : EntityComponent<BaseEntity>, IServerComponent
{
	public enum Speeds
	{
		Sneak,
		Walk,
		Jog,
		Run,
		Sprint,
		FullSprint
	}

	public bool letUnityMoveAgentIfPossible = true;

	private static ListHashSet<RustNavMeshAgent> enabledComponents = new ListHashSet<RustNavMeshAgent>();

	private static RustNavMeshPath tempPath = new RustNavMeshPath();

	private RustNavMeshPath CurPathNS = new RustNavMeshPath();

	private NavMeshAgent _agent;

	private Vector3 previousPositionNS;

	private int? curWaypointIndex;

	[NonSerialized]
	public readonly List<Vector3> lastValidPath = new List<Vector3>();

	private bool isScientist;

	private SenseComponent senses;

	[Header("Base fields")]
	[SerializeField]
	private int _agentTypeID;

	[SerializeField]
	private float _baseOffset;

	[SerializeField]
	private float _desiredSpeed;

	[SerializeField]
	private float _angularSpeed;

	[SerializeField]
	public ResettableFloat _acceleration = new ResettableFloat(10f);

	[SerializeField]
	private float _stoppingDistance;

	[SerializeField]
	private bool _autoBraking;

	[SerializeField]
	private float _height;

	[SerializeField]
	private int _avoidancePriority;

	[SerializeField]
	private int _areaMask;

	[SerializeField]
	private bool _updatePosition = true;

	[SerializeField]
	private bool _updateRotation = true;

	private ObstacleAvoidanceType _obstacleAvoidanceType;

	private bool _isStopped;

	private Vector3 _velocityNS = Vector3.zero;

	private Vector3 _nextPositionNS = Vector3.zero;

	public Vector3? overrideDirectionWS;

	[Header("Doors")]
	public bool canOpenDoors;

	private HashSet<object> pausingSources = new HashSet<object>();

	[Header("Movement speed")]
	public float sneakSpeed = 0.6f;

	public float walkSpeed = 0.89f;

	public float jogSpeed = 2.45f;

	public float runSpeed = 4.4f;

	public float sprintSpeed = 6f;

	public float fullSprintSpeed = 9f;

	public ResettableFloat deceleration = new ResettableFloat(2f);

	public float emergencyDeceleration = 10f;

	private float currentSpeed;

	private float dampVelocity;

	[Header("Steering")]
	public bool canSteer = true;

	public float maxTurnRadius = 2f;

	[NonSerialized]
	public float currentDeviation;

	[Header("Swimming")]
	public bool canSwim;

	public float swimSpeed = 0.6f;

	public float swimSprintSpeed = 0.89f;

	public ResettableFloat desiredSwimDepth = new ResettableFloat(0.7f);

	[Header("Terrain Preferences")]
	public TerrainTopology.Enum preferedTopology = TerrainTopology.Enum.Field | TerrainTopology.Enum.Forest | TerrainTopology.Enum.Forestside | TerrainTopology.Enum.Lakeside | TerrainTopology.Enum.Mainland;

	public TerrainBiome.Enum preferedBiome = TerrainBiome.Enum.Arid | TerrainBiome.Enum.Temperate | TerrainBiome.Enum.Tundra | TerrainBiome.Enum.Arctic;

	public IndependantNavmesh independantNavmesh { get; private set; }

	public bool HasValidIndependantNavmesh
	{
		get
		{
			if (!RustNavigation.EnsureNewNavmesh())
			{
				return false;
			}
			if (independantNavmesh != null && independantNavmesh.Navmesh != null)
			{
				return independantNavmesh.Navmesh.IsValid();
			}
			return false;
		}
	}

	public OffMeshLinkData currentOffMeshLinkData
	{
		get
		{
			if (AI.useUnityNavmesh && TryGetAgent(out var agent))
			{
				return agent.currentOffMeshLinkData;
			}
			return default(OffMeshLinkData);
		}
	}

	public int agentTypeID
	{
		get
		{
			return _agentTypeID;
		}
		set
		{
			_agentTypeID = value;
			if (AI.useUnityNavmesh && TryGetAgent(out var agent))
			{
				agent.agentTypeID = value;
			}
		}
	}

	public int areaMask
	{
		get
		{
			return _areaMask;
		}
		set
		{
			_areaMask = value;
			if (AI.useUnityNavmesh && TryGetAgent(out var agent))
			{
				agent.areaMask = value;
			}
		}
	}

	public float speed
	{
		get
		{
			return _desiredSpeed;
		}
		set
		{
			_desiredSpeed = value;
			if (AI.useUnityNavmesh && TryGetAgent(out var agent))
			{
				agent.speed = value;
			}
		}
	}

	public float angularSpeed
	{
		get
		{
			return _angularSpeed;
		}
		set
		{
			_angularSpeed = value;
			if (AI.useUnityNavmesh && TryGetAgent(out var agent))
			{
				agent.angularSpeed = value;
			}
		}
	}

	public float acceleration
	{
		get
		{
			return _acceleration.Value;
		}
		set
		{
			_acceleration.Value = value;
			if (AI.useUnityNavmesh && TryGetAgent(out var agent))
			{
				agent.acceleration = value;
			}
		}
	}

	public bool updatePosition
	{
		get
		{
			return _updatePosition;
		}
		set
		{
			_updatePosition = value;
			if (AI.useUnityNavmesh && TryGetAgent(out var agent) && letUnityMoveAgentIfPossible)
			{
				agent.updatePosition = value;
			}
		}
	}

	public bool updateRotation
	{
		get
		{
			return _updateRotation;
		}
		set
		{
			_updateRotation = value;
			if (AI.useUnityNavmesh && TryGetAgent(out var agent) && letUnityMoveAgentIfPossible)
			{
				agent.updateRotation = value;
			}
		}
	}

	public float stoppingDistance
	{
		get
		{
			return _stoppingDistance;
		}
		set
		{
			_stoppingDistance = value;
			if (AI.useUnityNavmesh && TryGetAgent(out var agent))
			{
				agent.stoppingDistance = value;
			}
		}
	}

	public float height
	{
		get
		{
			return _height;
		}
		set
		{
			_height = value;
			if (AI.useUnityNavmesh && TryGetAgent(out var agent))
			{
				agent.height = value;
			}
		}
	}

	public ObstacleAvoidanceType obstacleAvoidanceType
	{
		get
		{
			return _obstacleAvoidanceType;
		}
		set
		{
			_obstacleAvoidanceType = value;
			if (AI.useUnityNavmesh && TryGetAgent(out var agent))
			{
				agent.obstacleAvoidanceType = value;
			}
		}
	}

	public int avoidancePriority
	{
		get
		{
			return _avoidancePriority;
		}
		set
		{
			_avoidancePriority = value;
			if (AI.useUnityNavmesh && TryGetAgent(out var agent))
			{
				agent.avoidancePriority = value;
			}
		}
	}

	public bool isStopped
	{
		get
		{
			return _isStopped;
		}
		set
		{
			_isStopped = value;
			if (AI.useUnityNavmesh && TryGetAgent(out var agent) && letUnityMoveAgentIfPossible)
			{
				agent.isStopped = value;
			}
		}
	}

	public bool autoBraking
	{
		get
		{
			return _autoBraking;
		}
		set
		{
			_autoBraking = value;
			if (AI.useUnityNavmesh && TryGetAgent(out var agent))
			{
				agent.autoBraking = value;
			}
		}
	}

	public float baseOffset
	{
		get
		{
			return _baseOffset;
		}
		set
		{
			_baseOffset = value;
			if (AI.useUnityNavmesh && TryGetAgent(out var agent))
			{
				agent.baseOffset = value;
			}
		}
	}

	public Vector3 nextPosition
	{
		get
		{
			if (AI.useUnityNavmesh && TryGetAgent(out var agent))
			{
				return agent.nextPosition;
			}
			return _nextPositionNS;
		}
		set
		{
			_nextPositionNS = value;
			if (AI.useUnityNavmesh && TryGetAgent(out var agent))
			{
				agent.nextPosition = value;
			}
			if (!AI.useUnityNavmesh)
			{
				TrySyncWorldPosWithNavPos();
			}
		}
	}

	public NavMeshPathStatus pathStatus
	{
		get
		{
			if (AI.useUnityNavmesh)
			{
				if (!TryGetAgent(out var agent))
				{
					return NavMeshPathStatus.PathInvalid;
				}
				return agent.pathStatus;
			}
			if (!hasPath)
			{
				return NavMeshPathStatus.PathInvalid;
			}
			return CurPathNS.status;
		}
	}

	public bool isOnOffMeshLink
	{
		get
		{
			if (AI.useUnityNavmesh && TryGetAgent(out var agent))
			{
				return agent.isOnOffMeshLink;
			}
			return false;
		}
	}

	public bool pathPending
	{
		get
		{
			if (AI.useUnityNavmesh && TryGetAgent(out var agent))
			{
				return agent.pathPending;
			}
			return false;
		}
	}

	public Vector3 steeringTarget
	{
		get
		{
			if (AI.useUnityNavmesh)
			{
				if (!TryGetAgent(out var agent))
				{
					return Vector3.zero;
				}
				return agent.steeringTarget;
			}
			return CurPathNS.corners[curWaypointIndex.Value];
		}
	}

	public Vector3 velocity
	{
		get
		{
			if (AI.useUnityNavmesh)
			{
				if (!TryGetAgent(out var agent))
				{
					return Vector3.zero;
				}
				return agent.velocity;
			}
			return _velocityNS;
		}
		set
		{
			_velocityNS = value;
			if (AI.useUnityNavmesh && TryGetAgent(out var agent))
			{
				agent.velocity = value;
			}
			if (!AI.useUnityNavmesh && AI.logIssues)
			{
				RustNavigation.LogError("Setting velocity on RustNavMeshAgent has no effect when not using Unity NavMesh. Use Move() to move the agent instead.");
			}
		}
	}

	public Vector3 desiredVelocity
	{
		get
		{
			if (AI.useUnityNavmesh)
			{
				if (!TryGetAgent(out var agent))
				{
					return Vector3.zero;
				}
				return agent.desiredVelocity;
			}
			return velocity;
		}
	}

	public bool hasPath
	{
		get
		{
			if (AI.useUnityNavmesh)
			{
				if (!TryGetAgent(out var agent))
				{
					return false;
				}
				return agent.hasPath;
			}
			return curWaypointIndex.HasValue;
		}
	}

	public Vector3 destination
	{
		get
		{
			if (AI.useUnityNavmesh)
			{
				if (!TryGetAgent(out var agent))
				{
					return Vector3.zero;
				}
				return agent.destination;
			}
			if (!hasPath)
			{
				return _nextPositionNS;
			}
			return CurPathNS.GetDestinationNS();
		}
		set
		{
			if (AI.useUnityNavmesh)
			{
				if (TryGetAgent(out var agent))
				{
					agent.destination = value;
				}
			}
			else
			{
				SetDestination(value);
			}
		}
	}

	public float remainingDistance
	{
		get
		{
			using (TimeWarning.New("RustNavMeshAgent.remainingDistance"))
			{
				if (AI.useUnityNavmesh)
				{
					if (!TryGetAgent(out var agent))
					{
						return 0f;
					}
					return agent.remainingDistance;
				}
				if (!hasPath)
				{
					return 0f;
				}
				if (!NavMeshHelpers.CalculateRemainingPathLength(CurPathNS.corners, _nextPositionNS, curWaypointIndex.Value, out var length))
				{
					return 0f;
				}
				return length;
			}
		}
	}

	public bool isOnNavMesh
	{
		get
		{
			using (TimeWarning.New("RustNavMeshAgent.isOnNavMesh"))
			{
				if (AI.useUnityNavmesh)
				{
					if (!TryGetAgent(out var agent))
					{
						return false;
					}
					return agent.isOnNavMesh;
				}
				NavMeshHit hitNS;
				return SamplePosition(_nextPositionNS, out hitNS, 1f);
			}
		}
	}

	public bool IsJumping
	{
		get
		{
			return base.baseEntity.HasFlag(BaseEntity.Flags.Reserved2);
		}
		set
		{
			base.baseEntity.SetFlag(BaseEntity.Flags.Reserved2, value);
		}
	}

	public bool IsPaused
	{
		get
		{
			foreach (object pausingSource in pausingSources)
			{
				if (ObjectEx.IsUnityNull(pausingSource))
				{
					pausingSources.Remove(pausingSource);
				}
			}
			return pausingSources.Count > 0;
		}
	}

	public bool IsSprinting => currentSpeed >= sprintSpeed;

	public bool IsSwimming
	{
		get
		{
			return base.baseEntity.HasFlag(BaseEntity.Flags.Reserved1);
		}
		set
		{
			base.baseEntity.SetFlag(BaseEntity.Flags.Reserved1, value);
		}
	}

	private bool TryGetAgent(out NavMeshAgent agent)
	{
		agent = null;
		if (_agent == null)
		{
			_agent = base.gameObject.GetComponent<NavMeshAgent>();
		}
		if (_agent == null)
		{
			if (AI.logIssues)
			{
				RustNavigation.LogError("Entity " + (base.baseEntity?.name ?? "unknown entity") + " has RustNavMeshAgent but no NavMeshAgent component. This component will not function correctly without a NavMeshAgent.");
			}
			return false;
		}
		agent = _agent;
		return true;
	}

	public void ApplySerializedSettingsToAgent(NavMeshAgent agent)
	{
		agent.baseOffset = _baseOffset;
		agent.agentTypeID = agentTypeID;
		agent.speed = _desiredSpeed;
		agent.angularSpeed = _angularSpeed;
		agent.acceleration = _acceleration.Value;
		agent.autoBraking = _autoBraking;
		agent.stoppingDistance = _stoppingDistance;
		agent.height = _height;
		agent.obstacleAvoidanceType = _obstacleAvoidanceType;
		agent.avoidancePriority = _avoidancePriority;
		agent.areaMask = _areaMask;
		agent.updatePosition = _updatePosition;
		agent.updateRotation = _updateRotation;
		agent.enabled = false;
	}

	private bool SamplePositionInternal(Vector3 positionNS, out NavMeshHit hitNS, float maxDistance)
	{
		using (TimeWarning.New("RustNavMeshAgent.SamplePositionInternal"))
		{
			hitNS = default(NavMeshHit);
			if (AI.useUnityNavmesh)
			{
				if (!TryGetAgent(out var agent))
				{
					return false;
				}
				return RustNavMesh.SamplePosition(positionNS, out hitNS, maxDistance, agent.areaMask);
			}
			if (HasValidIndependantNavmesh)
			{
				return independantNavmesh.Navmesh.SamplePosition(positionNS, out hitNS, maxDistance * Vector3.one);
			}
			if (!RustNavigation.Instance.IsDefaultNavmeshBuilt())
			{
				if (AI.logIssues)
				{
					RustNavigation.LogError(string.Format("Default navmesh is not built, cannot sample position for {0} at position {1}", base.baseEntity?.name ?? "unknown entity", positionNS));
				}
				return false;
			}
			return RustNavigation.Instance.DefaultNavmesh.SamplePosition(positionNS, out hitNS, maxDistance * Vector3.one);
		}
	}

	public bool SamplePosition(Vector3 positionNS, out NavMeshHit hitNS, float maxDistance)
	{
		using (TimeWarning.New("RustNavMeshAgent.SamplePosition"))
		{
			bool num = SamplePositionInternal(positionNS, out hitNS, maxDistance);
			float num2 = 1f;
			if (num && maxDistance > num2 && Mathf.Abs(hitNS.position.y - positionNS.y) > num2 && SampleGroundPositionWithPhysics(positionNS, out var hitInfoNS, 3.5f) && SamplePositionInternal(hitInfoNS.point, out var hitNS2, num2))
			{
				hitNS = hitNS2;
			}
			if (!num)
			{
				return false;
			}
			return true;
		}
	}

	public bool Raycast(Vector3 startNS, Vector3 endNS, out NavMeshHit hitNS)
	{
		using (TimeWarning.New("RustNavMeshAgent.Raycast"))
		{
			hitNS = default(NavMeshHit);
			if (AI.useUnityNavmesh)
			{
				if (!TryGetAgent(out var agent))
				{
					return false;
				}
				return RustNavMesh.Raycast(startNS, endNS, out hitNS, agent.areaMask);
			}
			if (HasValidIndependantNavmesh)
			{
				return independantNavmesh.Navmesh.Raycast(startNS, endNS, out hitNS);
			}
			if (!RustNavigation.Instance.IsDefaultNavmeshBuilt())
			{
				if (AI.logIssues)
				{
					RustNavigation.LogError(string.Format("Default navmesh is not built, cannot raycast for {0} from {1} to {2}", base.baseEntity?.name ?? "unknown entity", startNS, endNS));
				}
				return false;
			}
			return RustNavigation.Instance.DefaultNavmesh.Raycast(startNS, endNS, out hitNS);
		}
	}

	public bool CalculatePath(Vector3 startNS, Vector3 endNS, RustNavMeshPath pathNS)
	{
		using (TimeWarning.New("RustNavMeshAgent.CalculatePath"))
		{
			pathNS.Reset();
			bool flag = false;
			if (AI.useUnityNavmesh)
			{
				if (!TryGetAgent(out var agent))
				{
					return false;
				}
				flag = RustNavMesh.CalculatePath(startNS, endNS, agent.areaMask, pathNS);
			}
			else if (HasValidIndependantNavmesh)
			{
				flag = independantNavmesh.Navmesh.CalculatePath(startNS, endNS, pathNS);
			}
			else if (RustNavigation.Instance.IsDefaultNavmeshBuilt())
			{
				flag = RustNavigation.Instance.DefaultNavmesh.CalculatePath(startNS, endNS, pathNS);
			}
			else
			{
				flag = false;
				if (AI.logIssues)
				{
					RustNavigation.LogError(string.Format("Default navmesh is not built, cannot calculate path for {0} from {1} to {2}", base.baseEntity?.name ?? "unknown entity", startNS, endNS));
				}
			}
			if (flag)
			{
				_ = pathNS.status;
			}
			return flag;
		}
	}

	public bool CanReach(Vector3 locationNS, bool updateLastValidPath = false)
	{
		using (TimeWarning.New("RustNavMeshAgent.CanReach"))
		{
			if (!IsPositionOnNavmesh(locationNS, out var hitNS))
			{
				return false;
			}
			if (!CalculatePath(hitNS.position, tempPath))
			{
				return false;
			}
			bool result = tempPath.status == NavMeshPathStatus.PathComplete;
			if (updateLastValidPath)
			{
				lastValidPath.Clear();
				lastValidPath.AddRange(tempPath.corners);
			}
			return result;
		}
	}

	public bool SetDestinationWithParams(Vector3 targetPositionNS, bool autoBraking = true, Speeds? gait = null, float? acceleration = null, float? deceleration = null, float? deviation = null, float? swimDepth = null)
	{
		if (!SetDestination(targetPositionNS))
		{
			return false;
		}
		this.autoBraking = autoBraking;
		if (gait.HasValue)
		{
			SetGait(gait.Value);
		}
		if (acceleration.HasValue)
		{
			this.acceleration = acceleration.Value;
		}
		if (deceleration.HasValue)
		{
			this.deceleration.Value = deceleration.Value;
		}
		if (deviation.HasValue)
		{
			currentDeviation = deviation.Value;
		}
		if (swimDepth.HasValue)
		{
			desiredSwimDepth.Value = swimDepth.Value;
		}
		return true;
	}

	private void OnEnable()
	{
		enabledComponents.TryAdd(this);
		isScientist = BaseNetworkableEx.Is<ScientistNPC2>(base.baseEntity, out var _);
		TryGetComponent<SenseComponent>(out senses);
		_nextPositionNS = base.transform.position;
		if (AI.useUnityNavmesh)
		{
			_nextPositionNS = base.baseEntity.WorldToNavMeshSpace.MultiplyPoint3x4(base.transform.position);
		}
		else
		{
			independantNavmesh = IndependantNavmesh.FindNavmeshAtPosition(base.transform.position);
			if (HasValidIndependantNavmesh)
			{
				_nextPositionNS = independantNavmesh.TransformPointFromWorldSpaceToNavSpace(base.transform.position);
			}
		}
		previousPositionNS = _nextPositionNS;
	}

	private void OnDisable()
	{
		enabledComponents.Remove(this);
		if (AI.useUnityNavmesh && TryGetAgent(out var agent))
		{
			agent.enabled = false;
		}
		if (!AI.useUnityNavmesh)
		{
			ResetPath();
		}
	}

	public static void TickEnabledComponents()
	{
		for (int num = enabledComponents.Count - 1; num >= 0; num--)
		{
			RustNavMeshAgent rustNavMeshAgent = enabledComponents[num];
			if (ObjectEx.IsUnityNull(rustNavMeshAgent) || !rustNavMeshAgent.baseEntity.IsValid())
			{
				enabledComponents.RemoveAt(num);
			}
			else
			{
				rustNavMeshAgent.Tick(UnityEngine.Time.deltaTime);
			}
		}
	}

	private void Tick(float deltaTime)
	{
		try
		{
			using (TimeWarning.New("RustNavMeshAgent.Tick"))
			{
				TryGetAgent(out var agent);
				if (AI.useUnityNavmesh && agent != null)
				{
					if (letUnityMoveAgentIfPossible)
					{
						return;
					}
					if (agent.enabled && agent.isOnNavMesh)
					{
						agent.isStopped = true;
					}
					agent.updatePosition = false;
					agent.updateRotation = false;
				}
				if (updateRotation)
				{
					if (overrideDirectionWS.HasValue)
					{
						base.transform.rotation = Quaternion.RotateTowards(base.transform.rotation, Quaternion.LookRotation(overrideDirectionWS.Value), _angularSpeed * deltaTime);
					}
					else if (isScientist && senses != null)
					{
						base.transform.rotation = Quaternion.LookRotation((senses.GetEyeTransform().rotation * Vector3.forward).NormalizeXZ());
					}
				}
				if (!hasPath || IsPaused || _isStopped)
				{
					currentSpeed = Mathf.SmoothDamp(currentSpeed, (_nextPositionNS - previousPositionNS).magnitude / deltaTime, ref dampVelocity, 1f, 9999f, UnityEngine.Time.smoothDeltaTime * 10f);
					return;
				}
				float num = ((canSteer && _autoBraking) ? maxTurnRadius : _stoppingDistance);
				Vector3 vector;
				if (AI.useUnityNavmesh)
				{
					if (agent == null)
					{
						return;
					}
					vector = agent.steeringTarget;
				}
				else
				{
					if (curWaypointIndex.HasValue)
					{
						curWaypointIndex.Value.ToString();
					}
					CurPathNS.corners.Count.ToString("F2");
					bool reachedEnd = false;
					if (!NavMeshHelpers.FindNextWayPointIndex(CurPathNS.corners, _nextPositionNS, curWaypointIndex.Value, out var newWaypointIndex, out reachedEnd, num) || reachedEnd)
					{
						ResetPath();
						return;
					}
					curWaypointIndex = newWaypointIndex;
					vector = CurPathNS.corners[curWaypointIndex.Value];
				}
				Vector3 vector2 = vector - _nextPositionNS;
				Vector3 normalized = vector2.normalized;
				AdjustCurrentSpeedFromDesiredSpeed(_nextPositionNS, _autoBraking, remainingDistance, num, deltaTime);
				Vector3 vector3 = normalized * (currentSpeed * deltaTime);
				vector3 = Vector3.ClampMagnitude(vector3, vector2.magnitude);
				Move(vector3);
				_velocityNS = vector3 / deltaTime;
			}
		}
		finally
		{
			previousPositionNS = _nextPositionNS;
		}
	}

	public void ActivateCurrentOffMeshLink(bool activated)
	{
		if (AI.useUnityNavmesh && TryGetAgent(out var agent))
		{
			agent.ActivateCurrentOffMeshLink(activated);
		}
	}

	public void CompleteOffMeshLink()
	{
		if (AI.useUnityNavmesh && TryGetAgent(out var agent))
		{
			agent.CompleteOffMeshLink();
		}
	}

	public bool FindClosestEdge(out NavMeshHit hitNS)
	{
		if (AI.useUnityNavmesh && TryGetAgent(out var agent))
		{
			return agent.FindClosestEdge(out hitNS);
		}
		hitNS = default(NavMeshHit);
		return false;
	}

	public bool SetDestination(Vector3 targetPositionNS)
	{
		using (TimeWarning.New("RustNavMeshAgent.SetDestination"))
		{
			if (AI.useUnityNavmesh)
			{
				if (!TryGetAgent(out var agent))
				{
					return false;
				}
				if (!TryEnableAgent(agent))
				{
					return false;
				}
				return agent.SetDestination(targetPositionNS);
			}
			if (hasPath && CurPathNS.GetDestinationNS() == targetPositionNS)
			{
				return true;
			}
			if (!CalculatePath(_nextPositionNS, targetPositionNS, tempPath) || tempPath.status != NavMeshPathStatus.PathComplete)
			{
				return false;
			}
			if (!SetPath(tempPath))
			{
				return false;
			}
			return true;
		}
	}

	public void TryEnableInternalUnityAgent()
	{
		if (AI.useUnityNavmesh && base.enabled && TryGetAgent(out var agent))
		{
			TryEnableAgent(agent);
		}
	}

	private bool TryEnableAgent(NavMeshAgent Agent)
	{
		if (Agent.enabled)
		{
			return Agent.isOnNavMesh;
		}
		Agent.enabled = true;
		if (!Agent.isOnNavMesh)
		{
			if (AI.logIssues)
			{
				RustNavigation.LogError($"{base.baseEntity} is not on navmesh at {base.baseEntity.transform.position} in {MapHelper.PositionToString(base.baseEntity.transform.position)}");
			}
			return false;
		}
		return true;
	}

	public bool SetPath(RustNavMeshPath pathNS)
	{
		using (TimeWarning.New("RustNavMeshAgent.SetPath"))
		{
			if (AI.useUnityNavmesh)
			{
				if (!TryGetAgent(out var agent))
				{
					return false;
				}
				if (pathNS.unityPath == null)
				{
					if (AI.logIssues)
					{
						RustNavigation.LogError("Trying to set a path on a RustNavMeshAgent with useUnityNavmesh enabled, but the provided path doesn't have a Unity NavMeshPath.");
					}
					return false;
				}
				if (!TryEnableAgent(agent))
				{
					return false;
				}
				return agent.SetPath(pathNS.unityPath);
			}
			if (pathNS.status == NavMeshPathStatus.PathInvalid)
			{
				ResetPath();
				return false;
			}
			CurPathNS.CopyFrom(pathNS);
			curWaypointIndex = 1;
			_isStopped = false;
			lastValidPath.Clear();
			lastValidPath.AddRange(CurPathNS.corners);
			return true;
		}
	}

	public void Move(Vector3 deltaNS)
	{
		using (TimeWarning.New("RustNavMeshAgent.Move"))
		{
			if (AI.useUnityNavmesh && letUnityMoveAgentIfPossible)
			{
				if (TryGetAgent(out var agent) && TryEnableAgent(agent))
				{
					agent.Move(deltaNS);
				}
				return;
			}
			if (canSteer && !IsPaused)
			{
				deltaNS = AdjustMovementForSteering(deltaNS);
			}
			Vector3 movedPos = _nextPositionNS;
			if (AI.useUnityNavmesh)
			{
				if (!TryGetAgent(out var agent2))
				{
					return;
				}
				agent2.Move(deltaNS);
				movedPos = agent2.nextPosition;
			}
			else if (HasValidIndependantNavmesh)
			{
				independantNavmesh.Navmesh.Move(movedPos, movedPos + deltaNS, out movedPos);
			}
			else if (RustNavigation.Instance.IsDefaultNavmeshBuilt())
			{
				RustNavigation.Instance.DefaultNavmesh.Move(movedPos, movedPos + deltaNS, out movedPos);
			}
			_nextPositionNS = movedPos;
			TrySyncWorldPosWithNavPos();
			Vector3 vector = deltaNS.XZ3D();
			if (_updateRotation && !IsPaused && !overrideDirectionWS.HasValue && vector.magnitude > 0.001f)
			{
				Vector3 forward = vector;
				if (!AI.useUnityNavmesh && HasValidIndependantNavmesh)
				{
					forward = independantNavmesh.TransformDirectionFromNavSpaceToWorldSpace(vector);
				}
				if (canSteer)
				{
					base.transform.rotation = Quaternion.LookRotation(forward);
				}
				else
				{
					base.transform.rotation = Quaternion.RotateTowards(base.transform.rotation, Quaternion.LookRotation(forward), _angularSpeed * UnityEngine.Time.deltaTime);
				}
			}
			TryOpenDoors();
		}
	}

	private bool TrySyncWorldPosWithNavPos()
	{
		using (TimeWarning.New("RustNavMeshAgent.TrySyncWorldPosWithNavPos"))
		{
			if (!_updatePosition)
			{
				return false;
			}
			if (canSwim)
			{
				base.transform.position = CalculateSwimmingWorldPosition();
			}
			else if (!AI.useUnityNavmesh && HasValidIndependantNavmesh)
			{
				base.transform.position = independantNavmesh.TransformPointFromNavSpaceToWorldSpace(_nextPositionNS + Vector3.up * _baseOffset);
			}
			else if (AI.useUnityNavmesh)
			{
				base.transform.position = base.baseEntity.NavMeshToWorldSpace.MultiplyPoint3x4(_nextPositionNS + Vector3.up * _baseOffset);
			}
			else
			{
				base.transform.position = _nextPositionNS + Vector3.up * _baseOffset;
			}
			return true;
		}
	}

	public bool Warp(Vector3 newPositionNS)
	{
		using (TimeWarning.New("RustNavMeshAgent.Warp"))
		{
			if (AI.useUnityNavmesh)
			{
				if (!TryGetAgent(out var agent))
				{
					return false;
				}
				if (!TryEnableAgent(agent))
				{
					return false;
				}
				return agent.Warp(newPositionNS);
			}
			if (!SamplePosition(newPositionNS, out var hitNS, 1f))
			{
				return false;
			}
			_nextPositionNS = hitNS.position;
			TrySyncWorldPosWithNavPos();
			return true;
		}
	}

	public bool CalculatePath(Vector3 targetPositionNS, RustNavMeshPath pathNS)
	{
		return CalculatePath(_nextPositionNS, targetPositionNS, pathNS);
	}

	public bool Raycast(Vector3 targetPositionNS, out NavMeshHit hitNS)
	{
		return Raycast(_nextPositionNS, targetPositionNS, out hitNS);
	}

	public bool IsPositionOnNavmesh(Vector3 positionNS, out NavMeshHit hitNS)
	{
		return SamplePosition(positionNS, out hitNS, 0.5f);
	}

	public void ResetPath()
	{
		using (TimeWarning.New("RustNavMeshAgent.ResetPath"))
		{
			if (AI.useUnityNavmesh && TryGetAgent(out var agent))
			{
				agent.ResetPath();
			}
			CurPathNS.Reset();
			curWaypointIndex = null;
			autoBraking = true;
			_desiredSpeed = 0f;
			_acceleration.Reset();
			deceleration.Reset();
			currentDeviation = 0f;
		}
	}

	public bool TryOpenDoors()
	{
		if (!canOpenDoors)
		{
			return false;
		}
		bool result = false;
		using PooledList<NPCDoorTriggerBox> pooledList = Facepunch.Pool.Get<PooledList<NPCDoorTriggerBox>>();
		NPCDoorTriggerBox.AllDoors.GetNeighboors(base.baseEntity.transform.position, pooledList);
		foreach (NPCDoorTriggerBox item in pooledList)
		{
			item.TryOpenDoorFor(base.baseEntity);
			result = true;
		}
		return result;
	}

	public bool Pause(object source)
	{
		return pausingSources.Add(source);
	}

	public bool Unpause(object source)
	{
		return pausingSources.Remove(source);
	}

	private static float GetBrakingDistance(float speed, float brakingDeceleration)
	{
		float num = speed / Mathf.Max(brakingDeceleration, 0.001f);
		return 0.5f * brakingDeceleration * num * num;
	}

	public bool IsSprintingOnClient(float speed)
	{
		return speed >= sprintSpeed;
	}

	public float GetSpeedForGait(Speeds gait)
	{
		return gait switch
		{
			Speeds.Sneak => sneakSpeed, 
			Speeds.Walk => walkSpeed, 
			Speeds.Jog => jogSpeed, 
			Speeds.Run => runSpeed, 
			Speeds.Sprint => sprintSpeed, 
			Speeds.FullSprint => fullSprintSpeed, 
			_ => walkSpeed, 
		};
	}

	public void SetGait(Speeds gait)
	{
		speed = GetSpeedForGait(gait);
	}

	public void SetSpeedRatio(float ratio, Speeds minSpeed = Speeds.Sneak, Speeds maxSpeed = Speeds.Sprint, int offset = 0)
	{
		int num = Mathf.FloorToInt(Mathf.Lerp((float)minSpeed, (float)maxSpeed, ratio));
		num = Mathf.Clamp(num + offset, (int)minSpeed, (int)maxSpeed);
		SetGait((Speeds)num);
	}

	public void AdjustCurrentSpeedFromDesiredSpeed(Vector3 position, bool shouldStopAtDestination, float remainingDistance, float stoppingDistance, float dt)
	{
		float num = AdjustDesiredSpeedWhenSwimming(_desiredSpeed, sprintSpeed);
		if (shouldStopAtDestination && remainingDistance - stoppingDistance < GetBrakingDistance(currentSpeed, deceleration.Value))
		{
			currentSpeed = Mathf.Max(1f, currentSpeed - deceleration.Value * dt);
		}
		else if (currentSpeed > num)
		{
			float num2 = (currentSpeed - num) / deceleration.Value;
			float num3 = ((currentSpeed > walkSpeed && num2 > 1f) ? emergencyDeceleration : deceleration.Value);
			currentSpeed = Mathf.Max(num, currentSpeed - num3 * dt);
		}
		else if (currentSpeed < num)
		{
			currentSpeed = Mathf.Min(num, currentSpeed + _acceleration.Value * dt);
		}
	}

	public Vector3 AdjustMovementForSteering(Vector3 deltaNS)
	{
		using (TimeWarning.New("AdjustMovementForSteering"))
		{
			Vector3 target = deltaNS;
			float num = remainingDistance;
			if (Mathf.Abs(num - Vector3.Distance(_nextPositionNS, CurPathNS.GetDestinationNS())) < 5f)
			{
				target = Quaternion.AngleAxis(currentDeviation, Vector3.up) * deltaNS;
			}
			float num2 = (_autoBraking ? Mathx.RemapValClamped(num, maxTurnRadius * 2f, 0f, maxTurnRadius, 0.001f) : maxTurnRadius);
			float num3 = currentSpeed / num2;
			Vector3 current = base.baseEntity.transform.forward;
			if (!AI.useUnityNavmesh && HasValidIndependantNavmesh)
			{
				current = independantNavmesh.TransformDirectionFromWorldSpaceToNavSpace(base.baseEntity.transform.forward);
			}
			return Vector3.RotateTowards(current, target, num3 * UnityEngine.Time.deltaTime, 0f) * target.magnitude;
		}
	}

	public Vector3 CalculateSwimmingWorldPosition()
	{
		Vector3 vector = _nextPositionNS;
		if (!AI.useUnityNavmesh && HasValidIndependantNavmesh)
		{
			vector = independantNavmesh.TransformPointFromNavSpaceToWorldSpace(_nextPositionNS);
		}
		WaterLevel.WaterInfo waterInfo = WaterLevel.GetWaterInfo(vector, waves: false, volumes: false);
		if (IsSwimming = waterInfo.currentDepth > desiredSwimDepth.Value)
		{
			vector.y = base.baseEntity.transform.position.y;
			vector.y = Mathf.MoveTowards(vector.y, waterInfo.surfaceLevel - desiredSwimDepth.Value, 1f * UnityEngine.Time.deltaTime);
			vector.y = Mathf.Max(vector.y, waterInfo.terrainHeight);
		}
		return vector;
	}

	public float AdjustDesiredSpeedWhenSwimming(float desiredGroundSpeed, float groundSprintSpeed)
	{
		if (!IsSwimming || desiredGroundSpeed <= 0f)
		{
			return desiredGroundSpeed;
		}
		if (!(desiredGroundSpeed < groundSprintSpeed))
		{
			return swimSprintSpeed;
		}
		return swimSpeed;
	}

	public bool IsPositionOnFavoredTerrain(Vector3 position)
	{
		using (TimeWarning.New("IsPositionOnFavoredTerrain"))
		{
			return IsPositionAtTopologyRequirement(position, preferedTopology) && IsPositionABiomeRequirement(position, preferedBiome);
		}
	}

	public bool IsPositionAtTopologyRequirement(Vector3 position, TerrainTopology.Enum topologyRequirement)
	{
		using (TimeWarning.New("IsPositionAtTopologyRequirement"))
		{
			if (TerrainMeta.TopologyMap == null)
			{
				return false;
			}
			TerrainTopology.Enum topology = (TerrainTopology.Enum)TerrainMeta.TopologyMap.GetTopology(position);
			if ((topologyRequirement & topology) == 0)
			{
				return false;
			}
			return true;
		}
	}

	public bool IsPositionABiomeRequirement(Vector3 position, TerrainBiome.Enum biomeRequirement)
	{
		using (TimeWarning.New("IsPositionABiomeRequirement"))
		{
			if (biomeRequirement == (TerrainBiome.Enum)0)
			{
				return true;
			}
			if (TerrainMeta.BiomeMap == null)
			{
				return false;
			}
			TerrainBiome.Enum biomeMaxType = (TerrainBiome.Enum)TerrainMeta.BiomeMap.GetBiomeMaxType(position);
			if ((biomeRequirement & biomeMaxType) == 0)
			{
				return false;
			}
			return true;
		}
	}

	public bool IsInWater(Vector3 position)
	{
		using (TimeWarning.New("IsInWater"))
		{
			if (base.baseEntity.GetParentEntity() != null)
			{
				return false;
			}
			if (WaterLevel.GetWaterDepth(position, waves: false, volumes: false) >= 0.3f)
			{
				return true;
			}
			return false;
		}
	}

	public bool SamplePositionRobust(RustNavMeshAgent agent, Vector3 position, out Vector3 sample, float maxDistance)
	{
		using (TimeWarning.New("SamplePositionRobust"))
		{
			sample = position;
			NavMeshHit hitNS;
			bool num = agent.SamplePosition(position, out hitNS, maxDistance);
			float num2 = 1f;
			if (num && maxDistance > num2 && Mathf.Abs(hitNS.position.y - position.y) > num2 && SampleGroundPositionWithPhysics(position, out var hitInfoNS, 3.5f) && agent.SamplePosition(hitInfoNS.point, out var hitNS2, num2))
			{
				hitNS = hitNS2;
			}
			if (!num)
			{
				return false;
			}
			sample = hitNS.position;
			return hitNS.hit;
		}
	}

	public bool SampleGroundPositionWithPhysics(Vector3 positionNS, out RaycastHit hitInfoNS, float maxDistance = 2f, float radius = 0f, int layerMask = 1503731969)
	{
		using (TimeWarning.New("SampleGroundPositionWithPhysics"))
		{
			Vector3 vector = positionNS;
			if (!AI.useUnityNavmesh && HasValidIndependantNavmesh)
			{
				vector = independantNavmesh.TransformPointFromNavSpaceToWorldSpace(positionNS);
			}
			Vector3 origin = vector + Vector3.up * radius * 1.5f;
			float maxDistance2 = maxDistance + radius * 1.5f;
			RaycastHit hitInfo;
			bool num = GamePhysics.TraceRealm(GamePhysics.Realm.Server, new Ray(origin, Vector3.down), radius, out hitInfo, maxDistance2, layerMask, QueryTriggerInteraction.Ignore);
			hitInfoNS = hitInfo;
			if (!num)
			{
				hitInfoNS.point = positionNS;
				return false;
			}
			if (radius > 0f && hitInfoNS.distance <= 0f)
			{
				hitInfoNS.point = positionNS;
			}
			else if (!AI.useUnityNavmesh && HasValidIndependantNavmesh)
			{
				hitInfoNS.point = independantNavmesh.TransformPointFromWorldSpaceToNavSpace(hitInfo.point);
				hitInfoNS.normal = independantNavmesh.TransformDirectionFromWorldSpaceToNavSpace(hitInfo.normal);
			}
			return true;
		}
	}
}
