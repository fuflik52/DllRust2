using System;
using System.Collections.Generic;
using Facepunch;
using UnityEngine;
using UnityEngine.AI;

namespace Rust.Ai.Gen2;

[Serializable]
public class State_Patrol : FSMStateBase
{
	[SerializeField]
	private Vector2 distanceRange = new Vector2(4f, 6f);

	[SerializeField]
	private float homeRadius = 10f;

	[SerializeField]
	private RustNavMeshAgent.Speeds speed;

	private NPCHumanoidAnimController _clientAnim;

	private NpcShootingComponent _shooting;

	private NpcZoneComponent _npcZoneComponent;

	private Vector3? spawnPositionNS;

	private Vector3? desiredEndDirection;

	private static RustNavMeshPath _path;

	private NPCHumanoidAnimController ClientAnim => _clientAnim ?? (_clientAnim = Owner.GetComponentInChildren<NPCHumanoidAnimController>());

	private NpcShootingComponent Shooting => _shooting ?? (_shooting = Owner.GetComponent<NpcShootingComponent>());

	private NpcZoneComponent NpcZoneComponent => _npcZoneComponent ?? (_npcZoneComponent = Owner.GetComponent<NpcZoneComponent>());

	private static RustNavMeshPath Path => _path ?? (_path = new RustNavMeshPath());

	public override EFSMStateStatus OnStateEnter(FSMPayload payload)
	{
		Reset();
		if (!spawnPositionNS.HasValue)
		{
			spawnPositionNS = Owner.ServerNavMeshPos;
		}
		if (!TrySetPatrolDestination())
		{
			return EFSMStateStatus.Failure;
		}
		ClientAnim.IsRelaxed = true;
		ClientAnim.IsAiming = false;
		Shooting.AllowShooting = false;
		return base.OnStateEnter(payload);
	}

	private bool TrySetPatrolDestination()
	{
		Vector3 serverNavMeshPos = Owner.ServerNavMeshPos;
		bool flag = Vector3.Distance(spawnPositionNS.Value, serverNavMeshPos) > homeRadius;
		using PooledList<Vector3> pooledList = Pool.Get<PooledList<Vector3>>();
		float radius = UnityEngine.Random.Range(distanceRange.x, distanceRange.y);
		Eqs.SamplePositionsInDonutShape(serverNavMeshPos, pooledList, radius);
		using Eqs.PooledScoreList pooledScoreList = Pool.Get<Eqs.PooledScoreList>();
		Vector3 normalized = (spawnPositionNS.Value - serverNavMeshPos).normalized;
		foreach (Vector3 item2 in pooledList)
		{
			float num = 0f;
			num = ((!flag) ? (num + UnityEngine.Random.value) : (num + Mathx.RemapValClamped(Vector3.Dot(normalized, (item2 - serverNavMeshPos).normalized), -1f, 1f, 0f, 1f)));
			pooledScoreList.Add((item2, num));
		}
		pooledScoreList.SortByScoreDesc(Owner);
		Matrix4x4 navMeshToWorldSpace = Owner.NavMeshToWorldSpace;
		foreach (var item3 in pooledScoreList)
		{
			Vector3 item = item3.pos;
			if (!base.Agent.SamplePosition(item, out var hitNS, 3.5f))
			{
				continue;
			}
			Vector3 vector = navMeshToWorldSpace.MultiplyPoint(hitNS.position);
			if (!NpcZoneComponent.IsPointInsideZone(vector) || base.Agent.IsInWater(vector) || !base.Agent.CalculatePath(hitNS.position, Path))
			{
				continue;
			}
			if (Path.status != NavMeshPathStatus.PathComplete)
			{
				Vector3 vector2 = navMeshToWorldSpace.MultiplyPoint(Path.GetDestinationNS());
				if (!NpcZoneComponent.IsPointInsideZone(vector2) || base.Agent.IsInWater(vector2))
				{
					continue;
				}
			}
			base.Agent.SetPath(Path);
			base.Agent.speed = base.Agent.GetSpeedForGait(speed);
			if (base.Agent.lastValidPath.Count >= 2)
			{
				List<Vector3> lastValidPath = base.Agent.lastValidPath;
				Vector3 vector3 = lastValidPath[lastValidPath.Count - 1];
				List<Vector3> lastValidPath2 = base.Agent.lastValidPath;
				Vector3 vector4 = (vector3 - lastValidPath2[lastValidPath2.Count - 2]).NormalizeXZ() * 3f;
				Vector3 direction = navMeshToWorldSpace.MultiplyVector(vector4);
				List<Vector3> lastValidPath3 = base.Agent.lastValidPath;
				Vector3 vector5 = navMeshToWorldSpace.MultiplyPoint(lastValidPath3[lastValidPath3.Count - 1]);
				if (base.Senses.Trace(vector5 + base.Senses.EyeOffset, direction, out var hitInfo, 1218519041, "patrol"))
				{
					desiredEndDirection = hitInfo.normal.WithY(0f);
				}
			}
			return true;
		}
		return false;
	}

	public override EFSMStateStatus OnStateUpdate(float deltaTime)
	{
		if (!base.Agent.hasPath)
		{
			return EFSMStateStatus.Success;
		}
		if (desiredEndDirection.HasValue && !base.Agent.overrideDirectionWS.HasValue && base.Agent.remainingDistance < 2.5f)
		{
			base.Agent.overrideDirectionWS = desiredEndDirection.Value;
		}
		return base.OnStateUpdate(deltaTime);
	}

	public override void OnStateExit()
	{
		ClientAnim.IsRelaxed = false;
		ClientAnim.IsAiming = true;
		Shooting.AllowShooting = true;
		desiredEndDirection = null;
		base.Agent.overrideDirectionWS = null;
		base.Agent.ResetPath();
		base.OnStateExit();
	}

	private void Reset()
	{
		base.Senses.ClearTarget();
		base.Blackboard.Clear();
		if (Owner is BaseCombatEntity { healthFraction: <1f, SecondsSinceAttacked: >120f } baseCombatEntity)
		{
			baseCombatEntity.SetHealth(Owner.MaxHealth());
		}
	}
}
