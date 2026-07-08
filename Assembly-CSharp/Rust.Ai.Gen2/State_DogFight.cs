using System;
using Facepunch;
using UnityEngine;

namespace Rust.Ai.Gen2;

[Serializable]
public class State_DogFight : FSMStateBase
{
	private bool shouldGoRightNext;

	public override EFSMStateStatus OnStateEnter(FSMPayload payload)
	{
		if (CalculatePathDestination() == EFSMStateStatus.Failure)
		{
			return EFSMStateStatus.Failure;
		}
		shouldGoRightNext = UnityEngine.Random.value > 0.5f;
		return base.OnStateEnter(payload);
	}

	public override EFSMStateStatus OnStateUpdate(float deltaTime)
	{
		if (base.Agent.hasPath)
		{
			return base.OnStateUpdate(deltaTime);
		}
		if (CalculatePathDestination() == EFSMStateStatus.Failure)
		{
			return EFSMStateStatus.Failure;
		}
		return EFSMStateStatus.None;
	}

	public override void OnStateExit()
	{
		base.Agent.ResetPath();
		base.OnStateExit();
	}

	private EFSMStateStatus CalculatePathDestination()
	{
		if (!base.Senses.FindTargetPosition(out var targetPosition))
		{
			return EFSMStateStatus.Failure;
		}
		Vector3 position = Owner.transform.position;
		Vector3 normalized = (targetPosition - position).normalized;
		Vector3 vector = (shouldGoRightNext ? Vector3.Cross(normalized, Vector3.up).normalized : Vector3.Cross(Vector3.up, normalized).normalized);
		shouldGoRightNext = !shouldGoRightNext;
		Vector3 lhs = Quaternion.AngleAxis(UnityEngine.Random.Range(-50f, 50f), Vector3.up) * vector;
		float radius;
		RustNavMeshAgent.Speeds value;
		if (UnityEngine.Random.value > 0.95f && Vector3.Distance(targetPosition, position) > 8f)
		{
			radius = UnityEngine.Random.Range(3f, 4f);
			value = RustNavMeshAgent.Speeds.Sprint;
		}
		else
		{
			radius = UnityEngine.Random.Range(1f, 2f);
			value = RustNavMeshAgent.Speeds.Walk;
		}
		using PooledList<Vector3> pooledList = Pool.Get<PooledList<Vector3>>();
		Eqs.SamplePositionsInDonutShape(position, pooledList, radius);
		using Eqs.PooledScoreList pooledScoreList = Pool.Get<Eqs.PooledScoreList>();
		foreach (Vector3 item3 in pooledList)
		{
			float item = Mathx.RemapValClamped(Vector3.Dot(lhs, (item3 - position).normalized), -1f, 1f, 0f, 1f);
			pooledScoreList.Add((item3, item));
		}
		pooledScoreList.SortByScoreDesc(Owner);
		Matrix4x4 worldToNavMeshSpace = Owner.WorldToNavMeshSpace;
		Matrix4x4 navMeshToWorldSpace = Owner.NavMeshToWorldSpace;
		foreach (var item4 in pooledScoreList)
		{
			Vector3 item2 = item4.pos;
			Vector3 positionNS = worldToNavMeshSpace.MultiplyPoint(item2);
			if (base.Agent.SamplePosition(positionNS, out var hitNS, 3.5f))
			{
				Vector3 position2 = navMeshToWorldSpace.MultiplyPoint(hitNS.position);
				if (!base.Agent.IsInWater(position2) && base.Agent.SetDestinationWithParams(hitNS.position, autoBraking: false, value))
				{
					return EFSMStateStatus.None;
				}
			}
		}
		return EFSMStateStatus.Failure;
	}
}
