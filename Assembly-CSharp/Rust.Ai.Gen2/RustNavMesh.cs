using ConVar;
using Rust.Ai.Gen2.Nav;
using UnityEngine;
using UnityEngine.AI;

namespace Rust.Ai.Gen2;

public static class RustNavMesh
{
	private static readonly Vector3[] cornerBuffer = new Vector3[256];

	public const int AllAreas = -1;

	public static int GetAreaFromName(string areaName)
	{
		return NavMesh.GetAreaFromName(areaName);
	}

	public static bool SamplePosition(Vector3 sourcePositionNS, out NavMeshHit hitNS, float maxDistance, int areaMask)
	{
		if (AI.useUnityNavmesh)
		{
			return NavMesh.SamplePosition(sourcePositionNS, out hitNS, maxDistance, areaMask);
		}
		IndependantNavmesh independantNavmesh = IndependantNavmesh.FindNavmeshAtPosition(sourcePositionNS);
		if (independantNavmesh != null && independantNavmesh.Navmesh != null && independantNavmesh.Navmesh.IsValid())
		{
			return independantNavmesh.Navmesh.SamplePosition(sourcePositionNS, out hitNS, Vector3.one * maxDistance);
		}
		if (!RustNavigation.Instance.IsDefaultNavmeshBuilt())
		{
			if (AI.logIssues)
			{
				RustNavigation.LogError("Trying to sample position on the navmesh before it's built. This will always fail. Make sure to check IsDefaultNavmeshBuilt() before sampling positions.");
			}
			hitNS = default(NavMeshHit);
			return false;
		}
		return RustNavigation.Instance.DefaultNavmesh.SamplePosition(sourcePositionNS, out hitNS, Vector3.one * maxDistance);
	}

	public static bool Raycast(Vector3 sourcePositionNS, Vector3 targetPositionNS, out NavMeshHit hitWS, int areaMask)
	{
		if (AI.useUnityNavmesh)
		{
			return NavMesh.Raycast(sourcePositionNS, targetPositionNS, out hitWS, areaMask);
		}
		IndependantNavmesh independantNavmesh = IndependantNavmesh.FindNavmeshAtPosition(sourcePositionNS);
		if (independantNavmesh != null && independantNavmesh.Navmesh != null && independantNavmesh.Navmesh.IsValid())
		{
			return independantNavmesh.Navmesh.Raycast(sourcePositionNS, targetPositionNS, out hitWS);
		}
		if (!RustNavigation.Instance.IsDefaultNavmeshBuilt())
		{
			if (AI.logIssues)
			{
				RustNavigation.LogError("Trying to raycast on the navmesh before it's built. This will always fail. Make sure to check IsDefaultNavmeshBuilt() before raycasting.");
			}
			hitWS = default(NavMeshHit);
			return false;
		}
		return RustNavigation.Instance.DefaultNavmesh.Raycast(sourcePositionNS, targetPositionNS, out hitWS);
	}

	public static bool CalculatePath(Vector3 sourcePositionNS, Vector3 targetPositionNS, NavMeshQueryFilter filter, RustNavMeshPath pathNS)
	{
		return CalculatePath(sourcePositionNS, targetPositionNS, filter.areaMask, pathNS);
	}

	public static bool CalculatePath(Vector3 sourcePositionNS, Vector3 targetPositionNS, int areaMask, RustNavMeshPath pathNS)
	{
		pathNS.corners.Clear();
		if (AI.useUnityNavmesh)
		{
			if (pathNS.unityPath == null)
			{
				pathNS.unityPath = new NavMeshPath();
			}
			bool result = NavMesh.CalculatePath(sourcePositionNS, targetPositionNS, areaMask, pathNS.unityPath);
			pathNS.status = pathNS.unityPath.status;
			int cornersNonAlloc = pathNS.unityPath.GetCornersNonAlloc(cornerBuffer);
			for (int i = 0; i < cornersNonAlloc; i++)
			{
				pathNS.corners.Add(cornerBuffer[i]);
			}
			return result;
		}
		IndependantNavmesh independantNavmesh = IndependantNavmesh.FindNavmeshAtPosition(sourcePositionNS);
		if (independantNavmesh != null && independantNavmesh.Navmesh != null && independantNavmesh.Navmesh.IsValid())
		{
			return independantNavmesh.Navmesh.CalculatePath(sourcePositionNS, targetPositionNS, pathNS);
		}
		if (!RustNavigation.Instance.IsDefaultNavmeshBuilt())
		{
			if (AI.logIssues)
			{
				RustNavigation.LogError("Trying to calculate a path on the navmesh before it's built. This will always fail. Make sure to check IsDefaultNavmeshBuilt() before calculating paths.");
			}
			pathNS.Reset();
			return false;
		}
		return RustNavigation.Instance.DefaultNavmesh.CalculatePath(sourcePositionNS, targetPositionNS, pathNS);
	}
}
