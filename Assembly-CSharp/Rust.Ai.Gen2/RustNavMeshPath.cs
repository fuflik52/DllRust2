using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Rust.Ai.Gen2;

public class RustNavMeshPath
{
	public readonly List<Vector3> corners = new List<Vector3>();

	public NavMeshPathStatus status = NavMeshPathStatus.PathInvalid;

	public NavMeshPath unityPath;

	public float GetPathLength()
	{
		using (TimeWarning.New("RustNavMeshPath.GetPathLength"))
		{
			float num = 0f;
			if (corners.Count < 2)
			{
				return num;
			}
			for (int i = 0; i < corners.Count - 1; i++)
			{
				num += Vector3.Distance(corners[i], corners[i + 1]);
			}
			return num;
		}
	}

	public Vector3 GetOrigin()
	{
		if (corners.Count < 1)
		{
			return Vector3.zero;
		}
		return corners[0];
	}

	public Vector3 GetDestinationNS()
	{
		if (corners.Count < 1)
		{
			return Vector3.zero;
		}
		List<Vector3> list = corners;
		return list[list.Count - 1];
	}

	public void Reset()
	{
		corners.Clear();
		status = NavMeshPathStatus.PathInvalid;
		unityPath = null;
	}

	public void CopyFrom(RustNavMeshPath other)
	{
		corners.Clear();
		corners.AddRange(other.corners);
		status = other.status;
		unityPath = other.unityPath;
	}
}
