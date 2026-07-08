using System;
using Facepunch;
using UnityEngine;
using UnityEngine.AI;

namespace Rust.Ai.Gen2;

[Serializable]
public class State_MoveToCoverHiddenFromTarget : FSMStateBase
{
	public float searchRadius = 8f;

	public float walkDurationBeforeSprint = 1f;

	public RustNavMeshAgent.Speeds speed = RustNavMeshAgent.Speeds.Walk;

	private static RustNavMeshPath _path;

	private NpcShootingComponent _shooting;

	private NpcZoneComponent _npcZoneComponent;

	private double? remainingWalkBeforeSprintTime;

	private Vector3? lastChosenHidingSpotNS;

	private AIInformationZone _infoZone;

	private AICoverPoint heldCover;

	private static RustNavMeshPath Path => _path ?? (_path = new RustNavMeshPath());

	private NpcShootingComponent Shooting => _shooting ?? (_shooting = Owner.GetComponent<NpcShootingComponent>());

	private NpcZoneComponent NpcZoneComponent => _npcZoneComponent ?? (_npcZoneComponent = Owner.GetComponent<NpcZoneComponent>());

	private AIInformationZone InfoZone => _infoZone ?? (_infoZone = AIInformationZone.GetForPoint(Owner.transform.position));

	public override EFSMStateStatus OnStateEnter(FSMPayload payload)
	{
		if (payload.entity != null)
		{
			base.Senses.TrySetTarget(payload.entity);
			base.Senses.ForgetAllNoises();
		}
		if (!base.Senses.FindTargetLKP(out var lkp, applyHeightOffset: true))
		{
			return EFSMStateStatus.Failure;
		}
		Matrix4x4 worldToNavMeshSpace = Owner.WorldToNavMeshSpace;
		Vector3 vector = worldToNavMeshSpace.MultiplyPoint(lkp);
		Vector3 serverNavMeshPos = Owner.ServerNavMeshPos;
		using PooledList<Vector3> pooledList = Pool.Get<PooledList<Vector3>>();
		Eqs.SamplePositionsInMultiDonutShape(serverNavMeshPos, pooledList, searchRadius * 0.5f, searchRadius, 2);
		float num = Vector3.Distance(vector, serverNavMeshPos);
		using Eqs.PooledScoreList pooledScoreList = Pool.Get<Eqs.PooledScoreList>();
		foreach (Vector3 item2 in pooledList)
		{
			float num2 = 0f;
			if (num < 20f)
			{
				num2 += Mathx.RemapValClamped(Vector3.Distance(item2, vector), 0f, searchRadius, 0f, 1f);
			}
			else if (num > 50f)
			{
				num2 += Mathx.RemapValClamped(Vector3.Distance(item2, vector), 0f, searchRadius, 0f, 1f);
			}
			else if (lastChosenHidingSpotNS.HasValue)
			{
				num2 += Mathx.RemapValClamped(Vector3.Distance(item2, lastChosenHidingSpotNS.Value), 0f, searchRadius, 0f, 1f);
			}
			if (Owner.TryGetComponent<RustNavMeshAgent>(out var component) && component.FindClosestEdge(out var hitNS) && Vector3.Distance(hitNS.position, Owner.ServerNavMeshPos) < 1.5f)
			{
				num2 += 2f;
			}
			pooledScoreList.Add((item2, num2));
		}
		pooledScoreList.SortByScoreDesc(Owner);
		Matrix4x4 navMeshToWorldSpace = Owner.NavMeshToWorldSpace;
		foreach (var item3 in pooledScoreList)
		{
			Vector3 item = item3.pos;
			if (!base.Agent.SamplePosition(item, out var hitNS2, 3.5f))
			{
				continue;
			}
			Vector3 vector2 = navMeshToWorldSpace.MultiplyPoint(hitNS2.position);
			if (NpcZoneComponent.IsPointInsideZone(vector2) && !base.Agent.IsInWater(vector2) && !base.Senses.CanBeSeenAtFrom(vector2 + 1.1f * Vector3.up, lkp, "navigation") && base.Agent.CalculatePath(hitNS2.position, Path) && Path.status == NavMeshPathStatus.PathComplete)
			{
				float pathLength = Path.GetPathLength();
				if (!(pathLength < 0.5f) && !(pathLength > searchRadius * 3f) && base.Agent.SetDestinationWithParams(hitNS2.position, autoBraking: true, speed))
				{
					remainingWalkBeforeSprintTime = walkDurationBeforeSprint;
					lastChosenHidingSpotNS = hitNS2.position;
					return base.OnStateEnter(payload);
				}
			}
		}
		if (InfoZone == null)
		{
			return EFSMStateStatus.Failure;
		}
		AICoverPoint bestCoverPoint = InfoZone.GetBestCoverPoint(Owner.transform.position, lkp, 0f, searchRadius, Owner);
		if (bestCoverPoint != null && NpcZoneComponent.IsPointInsideZone(bestCoverPoint.transform.position))
		{
			Vector3 targetPositionNS = worldToNavMeshSpace.MultiplyPoint(bestCoverPoint.transform.position);
			if (base.Agent.SetDestinationWithParams(targetPositionNS, autoBraking: true, speed))
			{
				heldCover = bestCoverPoint;
				heldCover.SetUsedBy(Owner);
				remainingWalkBeforeSprintTime = walkDurationBeforeSprint;
				return base.OnStateEnter(payload);
			}
		}
		return EFSMStateStatus.Failure;
	}

	public override EFSMStateStatus OnStateUpdate(float deltaTime)
	{
		if (!base.Agent.hasPath)
		{
			return EFSMStateStatus.Success;
		}
		if (remainingWalkBeforeSprintTime.HasValue)
		{
			remainingWalkBeforeSprintTime -= deltaTime;
			if (remainingWalkBeforeSprintTime <= 0.0)
			{
				base.Agent.SetGait(RustNavMeshAgent.Speeds.Sprint);
				remainingWalkBeforeSprintTime = null;
			}
		}
		return base.OnStateUpdate(deltaTime);
	}

	public override void OnStateExit()
	{
		if (heldCover != null)
		{
			heldCover.ClearIfUsedBy(Owner);
			heldCover = null;
		}
		remainingWalkBeforeSprintTime = null;
		base.Agent.ResetPath();
		base.OnStateExit();
	}
}
