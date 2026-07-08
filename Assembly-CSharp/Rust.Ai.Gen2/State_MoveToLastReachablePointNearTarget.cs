using System.Collections.Generic;
using UnityEngine;

namespace Rust.Ai.Gen2;

public class State_MoveToLastReachablePointNearTarget : State_MoveToTarget
{
	private const float maxHorizontalDist = 7f;

	private const float maxVerticalDist = 2.7f;

	private const float traceVerticalOffset = 1f;

	private Vector3 reachableDestination;

	private LockState.LockHandle targetLock;

	public static bool CanJumpFromPosToPos(BaseEntity owner, Vector3 ownerLocation, Vector3 targetPos)
	{
		if (Mathf.Abs(targetPos.y - ownerLocation.y) > 2.7f)
		{
			return false;
		}
		if (Vector3.Distance(ownerLocation, targetPos) > 7f)
		{
			return false;
		}
		if (!owner.CanSee(ownerLocation + 1f * Vector3.up, targetPos + 1f * Vector3.up))
		{
			return false;
		}
		return true;
	}

	public override EFSMStateStatus OnStateEnter(FSMPayload payload)
	{
		if (!FindReachableLocation(out reachableDestination))
		{
			return EFSMStateStatus.Failure;
		}
		targetLock = base.Senses.LockCurrentTarget();
		base.Agent.deceleration.Value = 6f;
		return base.OnStateEnter(payload);
	}

	private bool FindReachableLocation(out Vector3 location)
	{
		location = default(Vector3);
		if (!base.Senses.FindTarget(out var target) || !(target is BasePlayer basePlayer))
		{
			return false;
		}
		if (basePlayer.isMounted)
		{
			return false;
		}
		Vector3 position = target.transform.position;
		if (Vector3.Distance(Owner.transform.position, position) > 50f)
		{
			return false;
		}
		Vector3? vector = null;
		if (base.Agent.lastValidPath.Count > 0)
		{
			List<Vector3> lastValidPath = base.Agent.lastValidPath;
			Vector3 vector2 = lastValidPath[lastValidPath.Count - 1];
			if (Vector3.Distance(vector2, position) <= 7f && base.Agent.SamplePosition(vector2, out var hitNS, 7f) && CanJumpFromPosToPos(Owner, hitNS.position, position))
			{
				vector = hitNS.position;
			}
		}
		if (!vector.HasValue && base.Agent.SamplePosition(position, out var hitNS2, 7f) && CanJumpFromPosToPos(Owner, hitNS2.position, position))
		{
			vector = hitNS2.position;
		}
		if (!vector.HasValue)
		{
			return false;
		}
		location = vector.Value;
		return true;
	}

	protected override bool GetMoveDestination(out Vector3 destination)
	{
		destination = reachableDestination;
		return true;
	}

	public override EFSMStateStatus OnStateUpdate(float deltaTime)
	{
		if (Trans_TargetIsNearFire.Test(Owner, base.Senses))
		{
			float ratio = Mathx.RemapValClamped(Vector3.Distance(Owner.transform.position, reachableDestination), 4f, 16f, 0f, 1f);
			base.Agent.SetSpeedRatio(ratio, RustNavMeshAgent.Speeds.Sneak, RustNavMeshAgent.Speeds.Jog);
		}
		else
		{
			base.Agent.SetGait(speed);
		}
		return base.OnStateUpdate(deltaTime);
	}

	public override void OnStateExit()
	{
		base.OnStateExit();
		base.Senses.UnlockTarget(ref targetLock);
		base.Agent.deceleration.Reset();
	}
}
