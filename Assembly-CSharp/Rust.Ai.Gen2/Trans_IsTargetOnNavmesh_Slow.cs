using System;
using UnityEngine.AI;

namespace Rust.Ai.Gen2;

[Serializable]
internal class Trans_IsTargetOnNavmesh_Slow : FSMSlowTransitionBase
{
	protected override bool EvaluateAtInterval(ref FSMPayload payload)
	{
		using (TimeWarning.New("Trans_IsTargetOnNavmesh_Slow"))
		{
			if (!base.Senses.FindTargetPosition(out var targetPosition))
			{
				return false;
			}
			NavMeshHit hitNS;
			return base.Agent.SamplePosition(targetPosition, out hitNS, 2f);
		}
	}
}
