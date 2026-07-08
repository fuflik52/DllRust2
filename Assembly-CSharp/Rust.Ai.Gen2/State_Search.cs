using System;
using System.Collections.Generic;
using Facepunch;
using UnityEngine;

namespace Rust.Ai.Gen2;

[Serializable]
public class State_Search : FSMStateBase
{
	[SerializeField]
	private float searchRadius = 10f;

	[SerializeField]
	private RustNavMeshAgent.Speeds speed;

	[SerializeField]
	private int numCloseSearchesBeforeExpanding = 2;

	public bool predict;

	public bool loop = true;

	private NPCHumanoidAnimController _clientAnim;

	private NpcBarkComponent _barkComponent;

	private Vector3 searchOriginNS;

	private int numIterations;

	private NPCHumanoidAnimController ClientAnim => _clientAnim ?? (_clientAnim = Owner.GetComponentInChildren<NPCHumanoidAnimController>());

	private NpcBarkComponent BarkComponent => _barkComponent ?? (_barkComponent = Owner.GetComponent<NpcBarkComponent>());

	public override EFSMStateStatus OnStateEnter(FSMPayload payload)
	{
		if (!base.Senses.FindTarget(out var target))
		{
			return EFSMStateStatus.Failure;
		}
		if (!base.Senses.FindLKP(target, out var lkp, applyHeightOffset: false, predict: true))
		{
			return EFSMStateStatus.Failure;
		}
		Vector3 positionNS = Owner.WorldToNavMeshSpace.MultiplyPoint(lkp);
		if (!base.Agent.SamplePosition(positionNS, out var hitNS, 3.5f) && !base.Agent.SamplePosition(positionNS, out hitNS, 20f))
		{
			return EFSMStateStatus.Failure;
		}
		searchOriginNS = hitNS.position;
		if (!TrySetSearchDestination())
		{
			return EFSMStateStatus.Failure;
		}
		if (predict)
		{
			BarkComponent.PlayVoicelineFromCategory(ENPCVoicelineCategory.Lost);
		}
		if (!predict)
		{
			using PooledList<BaseEntity> pooledList = Pool.Get<PooledList<BaseEntity>>();
			base.Senses.GetPerceivedAllies(pooledList);
			foreach (BaseEntity item in pooledList)
			{
				if (item.TryGetComponent<Scientist2FSM>(out var component) && item.TryGetComponent<SenseComponent>(out var component2) && component2.FindTarget(out var target2) && !(target2 != target))
				{
					component.SearchTrans.Trigger();
				}
			}
		}
		return base.OnStateEnter(payload);
	}

	private bool TrySetSearchDestination()
	{
		using PooledList<Vector3> pooledList = Pool.Get<PooledList<Vector3>>();
		if (numIterations < numCloseSearchesBeforeExpanding)
		{
			Eqs.SamplePositionsInMultiDonutShape(searchOriginNS, pooledList, searchRadius, searchRadius * 0.5f, 2);
		}
		else
		{
			Eqs.SamplePositionsInDonutShape(Owner.ServerNavMeshPos, pooledList, searchRadius);
		}
		if (!base.Senses.FindTargetLKP(out var lkp, applyHeightOffset: false, predict: true))
		{
			return false;
		}
		if (!base.Senses.FindTargetLKP(out var lkp2, applyHeightOffset: false, predict: true))
		{
			return false;
		}
		Matrix4x4 worldToNavMeshSpace = Owner.WorldToNavMeshSpace;
		Vector3 vector = worldToNavMeshSpace.MultiplyPoint(lkp);
		worldToNavMeshSpace.MultiplyPoint(lkp2);
		Vector3 lhs = worldToNavMeshSpace.MultiplyVector(Owner.transform.forward);
		using Eqs.PooledScoreList pooledScoreList = Pool.Get<Eqs.PooledScoreList>();
		using PooledList<ScientistNPC2> pooledList2 = Pool.Get<PooledList<ScientistNPC2>>();
		BaseEntity.Query.Server.GetBrainsInSphere(Owner.transform.position, searchRadius * 3f, pooledList2);
		foreach (Vector3 item2 in pooledList)
		{
			float num = 0f;
			if (predict)
			{
				num += Mathx.RemapValClamped(Vector3.Dot(lhs, (item2 - vector).NormalizeXZ()), -1f, 1f, 0f, 1f) * 3f;
				num += Mathx.RemapValClamped(Vector3.Distance(item2, vector), 0f, searchRadius, 0f, 1f);
			}
			else
			{
				foreach (ScientistNPC2 item3 in pooledList2)
				{
					if (!(item3 == Owner))
					{
						if (item3.TryGetComponent<RustNavMeshAgent>(out var component) && component.hasPath && component.lastValidPath.Count > 0)
						{
							float num2 = num;
							List<Vector3> lastValidPath = component.lastValidPath;
							num = num2 + Vector3.Distance(lastValidPath[lastValidPath.Count - 1], item2);
						}
						else
						{
							num += Vector3.Distance(item3.ServerNavMeshPos, item2);
						}
					}
				}
				num += UnityEngine.Random.value * 0.01f;
			}
			pooledScoreList.Add((item2, num));
		}
		pooledScoreList.SortByScoreDesc(Owner);
		Matrix4x4 navMeshToWorldSpace = Owner.NavMeshToWorldSpace;
		foreach (var item4 in pooledScoreList)
		{
			Vector3 item = item4.pos;
			if (base.Agent.SamplePosition(item, out var hitNS, 3.5f))
			{
				Vector3 position = navMeshToWorldSpace.MultiplyPoint(hitNS.position);
				if (!base.Agent.IsInWater(position) && !(Vector3.Distance(hitNS.position, Owner.ServerNavMeshPos) < 2f) && base.Agent.SetDestinationWithParams(hitNS.position, autoBraking: true, speed))
				{
					numIterations++;
					ClientAnim.IsCrouching = speed == RustNavMeshAgent.Speeds.Sneak;
					return true;
				}
			}
		}
		return false;
	}

	public override EFSMStateStatus OnStateUpdate(float deltaTime)
	{
		if (base.Agent.lastValidPath.Count > 0)
		{
			List<Vector3> lastValidPath = base.Agent.lastValidPath;
			Vector3 normalized = (lastValidPath[lastValidPath.Count - 1] - Owner.ServerNavMeshPos).normalized;
			Matrix4x4 navMeshToWorldSpace = Owner.NavMeshToWorldSpace;
			base.Agent.overrideDirectionWS = navMeshToWorldSpace.MultiplyVector(normalized);
		}
		if (!base.Agent.hasPath)
		{
			if (!loop)
			{
				return EFSMStateStatus.Success;
			}
			if (!TrySetSearchDestination())
			{
				return EFSMStateStatus.Failure;
			}
		}
		return base.OnStateUpdate(deltaTime);
	}

	public override void OnStateExit()
	{
		numIterations = 0;
		base.Agent.ResetPath();
		base.Agent.overrideDirectionWS = null;
		ClientAnim.IsCrouching = false;
		base.OnStateExit();
	}
}
