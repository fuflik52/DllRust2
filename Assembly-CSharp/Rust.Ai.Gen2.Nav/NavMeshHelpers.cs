using System.Collections.Generic;
using UnityEngine;

namespace Rust.Ai.Gen2.Nav;

public static class NavMeshHelpers
{
	public static bool FindNextWayPointIndex(List<Vector3> path, Vector3 currentPosition, int curWaypointIndex, out int newWaypointIndex, out bool reachedEnd, float stoppingDistance = 0.1f)
	{
		using (TimeWarning.New("RustNavigation.FindNextWayPointIndex"))
		{
			newWaypointIndex = curWaypointIndex;
			reachedEnd = false;
			if (path == null || path.Count == 0)
			{
				return false;
			}
			if (path.Count == 1)
			{
				newWaypointIndex = 0;
				reachedEnd = true;
				return true;
			}
			curWaypointIndex = Mathf.Clamp(curWaypointIndex, 1, path.Count - 1);
			Vector3 vector = path[curWaypointIndex - 1];
			Vector3 vector2 = path[curWaypointIndex];
			if (Vector3.Dot((currentPosition - vector2).NormalizeXZ(), (vector2 - vector).NormalizeXZ()) >= 0f)
			{
				if (curWaypointIndex >= path.Count - 1)
				{
					reachedEnd = true;
				}
				else
				{
					newWaypointIndex = curWaypointIndex + 1;
				}
				return true;
			}
			if (curWaypointIndex == path.Count - 1 && Vector3.Distance(currentPosition, vector2) <= stoppingDistance)
			{
				reachedEnd = true;
				return true;
			}
			return true;
		}
	}

	public static bool CalculateRemainingPathLength(List<Vector3> path, Vector3 currentPosition, int curWaypointIndex, out float length)
	{
		using (TimeWarning.New("RustNavigation.CalculateRemainingPathLength"))
		{
			length = 0f;
			if (path == null || path.Count == 0)
			{
				return false;
			}
			if (path.Count == 1)
			{
				length = Vector3.Distance(currentPosition, path[0]);
				return true;
			}
			curWaypointIndex = Mathf.Clamp(curWaypointIndex, 1, path.Count - 1);
			Vector3 b = path[curWaypointIndex];
			length += Vector3.Distance(currentPosition, b);
			for (int i = curWaypointIndex; i < path.Count - 1; i++)
			{
				length += Vector3.Distance(path[i], path[i + 1]);
			}
			return true;
		}
	}
}
