using System;
using Facepunch;
using UnityEngine;
using UnityEngine.AI;

namespace Rust.Ai.Gen2;

[Serializable]
public class State_MoveToPointWithLosOnTarget : FSMStateBase
{
	public float searchRadius = 8f;

	private static RustNavMeshPath _path;

	private NpcZoneComponent _npcZoneComponent;

	private NpcShootingComponent _shooting;

	private Vector3? lastChosenPeekNS;

	private static RustNavMeshPath Path => _path ?? (_path = new RustNavMeshPath());

	private NpcZoneComponent NpcZoneComponent => _npcZoneComponent ?? (_npcZoneComponent = Owner.GetComponent<NpcZoneComponent>());

	private NpcShootingComponent Shooting => _shooting ?? (_shooting = Owner.GetComponent<NpcShootingComponent>());

	public override EFSMStateStatus OnStateEnter(FSMPayload payload)
	{
		if (!base.Senses.FindTarget(out var target))
		{
			return EFSMStateStatus.Failure;
		}
		if (!base.Senses.FindLKP(target, out var lkp, applyHeightOffset: true))
		{
			return EFSMStateStatus.Failure;
		}
		SenseComponent.VisibilityStatus status;
		bool flag = NpcZoneComponent.IsPointInsideZone(lkp) || (base.Senses.GetVisibilityStatus(target, out status) && status.timeNotVisible < 30f);
		using PooledList<Vector3> pooledList = Pool.Get<PooledList<Vector3>>();
		Vector3 serverNavMeshPos = Owner.ServerNavMeshPos;
		if (flag)
		{
			Eqs.SamplePositionsInMultiDonutShape(serverNavMeshPos, pooledList, searchRadius * 0.5f, searchRadius, 2);
		}
		else
		{
			Eqs.SamplePositionsInMultiDonutShape(serverNavMeshPos, pooledList, searchRadius, searchRadius, 1, 4);
		}
		using Eqs.PooledScoreList pooledScoreList = Pool.Get<Eqs.PooledScoreList>();
		foreach (Vector3 item2 in pooledList)
		{
			float num = 0f;
			if (lastChosenPeekNS.HasValue)
			{
				num += Mathx.RemapValClamped(Vector3.Distance(item2, lastChosenPeekNS.Value), 0f, searchRadius, 0f, 1f);
			}
			pooledScoreList.Add((item2, num));
		}
		pooledScoreList.SortByScoreDesc(Owner);
		_ = Owner.WorldToNavMeshSpace;
		Matrix4x4 navMeshToWorldSpace = Owner.NavMeshToWorldSpace;
		foreach (var item3 in pooledScoreList)
		{
			Vector3 item = item3.pos;
			if (base.Agent.SamplePosition(item, out var hitNS, 3.5f))
			{
				Vector3 vector = navMeshToWorldSpace.MultiplyPoint(hitNS.position);
				if (NpcZoneComponent.IsPointInsideZone(vector) && (!lastChosenPeekNS.HasValue || !(Vector3.Distance(hitNS.position, lastChosenPeekNS.Value) < 2f)) && !base.Agent.IsInWater(vector) && Shooting.CanShootFromAt(vector + base.Senses.EyeOffset, lkp, "navigation") && base.Agent.CalculatePath(hitNS.position, Path) && Path.status == NavMeshPathStatus.PathComplete && !(Path.GetPathLength() > searchRadius * 3f) && base.Agent.SetDestinationWithParams(hitNS.position, autoBraking: true, RustNavMeshAgent.Speeds.Walk))
				{
					lastChosenPeekNS = hitNS.position;
					return base.OnStateEnter(payload);
				}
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
		return base.OnStateUpdate(deltaTime);
	}

	public override void OnStateExit()
	{
		base.Agent.ResetPath();
		base.OnStateExit();
	}
}
