using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Rust.Ai.Gen2;

public static class NPCFlankSpot
{
	private static readonly List<Quaternion> sampleRotations = new List<Quaternion>
	{
		Quaternion.Euler(0f, 90f, 0f),
		Quaternion.Euler(0f, -90f, 0f),
		Quaternion.Euler(0f, 45f, 0f),
		Quaternion.Euler(0f, -45f, 0f)
	};

	public static bool Find(RustNavMeshAgent agent, Vector3 enemyPositionNs, RustNavMeshPath directPath, RustNavMeshPath pathToFlank, RustNavMeshPath pathFromFlankToEnemy, float flankWidth = 15f, float sampleRadius = 3.5f, float minAngle = 30f, float minSimilarity = 0.25f)
	{
		if (UnityEngine.Application.isPlaying || !UnityEngine.Application.isEditor)
		{
			agent.GetBaseEntity();
		}
		if (directPath.corners.Count < 2)
		{
			return false;
		}
		Vector3 vector = (enemyPositionNs - agent.nextPosition).NormalizeXZ() * flankWidth;
		for (int i = 0; i < sampleRotations.Count; i++)
		{
			Vector3 positionNS = enemyPositionNs + sampleRotations[i] * vector;
			if (!agent.SamplePosition(positionNS, out var hitNS, sampleRadius))
			{
				continue;
			}
			Vector3 position = hitNS.position;
			if (!agent.CalculatePath(position, enemyPositionNs, pathFromFlankToEnemy) || pathFromFlankToEnemy.status != NavMeshPathStatus.PathComplete || pathFromFlankToEnemy.corners.Count < 2)
			{
				continue;
			}
			List<Vector3> corners = directPath.corners;
			Vector3 vector2 = corners[corners.Count - 1];
			List<Vector3> corners2 = directPath.corners;
			Vector3 vector3 = (vector2 - corners2[corners2.Count - 2]).NormalizeXZ();
			List<Vector3> corners3 = pathFromFlankToEnemy.corners;
			Vector3 vector4 = corners3[corners3.Count - 1];
			List<Vector3> corners4 = pathFromFlankToEnemy.corners;
			if (Vector3.Angle(vector3, (vector4 - corners4[corners4.Count - 2]).NormalizeXZ()) < minAngle || !agent.CalculatePath(position, pathToFlank) || pathToFlank.status != NavMeshPathStatus.PathComplete || State_Flank.ComputePathsInitialSimilarity(directPath, pathToFlank) > minSimilarity)
			{
				continue;
			}
			Vector3? vector5 = null;
			if (pathToFlank.corners.Count < 2)
			{
				continue;
			}
			for (int j = 0; j < pathToFlank.corners.Count - 1; j++)
			{
				for (int num = pathFromFlankToEnemy.corners.Count - 1; num >= 1; num--)
				{
					if (Vector3.Distance(pathToFlank.corners[j], pathFromFlankToEnemy.corners[num]) < 2f && !agent.Raycast(pathToFlank.corners[j], pathFromFlankToEnemy.corners[num], out var _))
					{
						vector5 = pathToFlank.corners[j];
						break;
					}
				}
				if (vector5.HasValue)
				{
					break;
				}
			}
			if (vector5.HasValue)
			{
				position = vector5.Value;
				if (!agent.CalculatePath(position, enemyPositionNs, pathFromFlankToEnemy) || pathFromFlankToEnemy.status != NavMeshPathStatus.PathComplete)
				{
					return false;
				}
				if (pathFromFlankToEnemy.corners.Count < 2)
				{
					return false;
				}
				List<Vector3> corners5 = directPath.corners;
				Vector3 vector6 = corners5[corners5.Count - 1];
				List<Vector3> corners6 = directPath.corners;
				Vector3 vector7 = (vector6 - corners6[corners6.Count - 2]).NormalizeXZ();
				List<Vector3> corners7 = pathFromFlankToEnemy.corners;
				Vector3 vector8 = corners7[corners7.Count - 1];
				List<Vector3> corners8 = pathFromFlankToEnemy.corners;
				if (Vector3.Angle(vector7, (vector8 - corners8[corners8.Count - 2]).NormalizeXZ()) < minAngle)
				{
					return false;
				}
				if (!agent.CalculatePath(position, pathToFlank) || pathToFlank.status != NavMeshPathStatus.PathComplete)
				{
					return false;
				}
			}
			return true;
		}
		return false;
	}
}
