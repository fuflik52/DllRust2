using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Rust.Ai.Gen2;

public static class NPCOverwatchSpot
{
	public static (Vector3 loc, Vector3 dir)? Find(List<Vector3> corners)
	{
		if (corners.Count < 3)
		{
			return null;
		}
		for (int num = corners.Count - 1; num >= 2; num--)
		{
			Vector3 vector = corners[num];
			Vector3 vector2 = corners[num - 1];
			Vector3 vector3 = corners[num - 2];
			Vector3 vector4 = (vector - vector2).NormalizeXZ();
			Vector3 vector5 = (vector3 - vector2).NormalizeXZ();
			Vector3 vector6 = -(vector4 + vector5).NormalizeXZ() * 0.01f;
			vector += vector6;
			vector2 += vector6;
			Vector3 vector7 = (vector2 - vector).NormalizeXZ() * 100f;
			if (NavMesh.Raycast(vector, vector + vector7, out var hit, -1) && hit.distance >= 7f)
			{
				Vector3 vector8 = corners[corners.Count - 1];
				Vector3 position = hit.position;
				if (Physics.Linecast(vector8 + 1.7f * Vector3.up, position + 1.7f * Vector3.up, out var _, 1218652417) && Physics.Linecast(vector8 + 0.2f * Vector3.up, position + 0.2f * Vector3.up, out var _, 1218652417))
				{
					return (hit.position, (vector - hit.position).normalized);
				}
			}
		}
		return null;
	}
}
