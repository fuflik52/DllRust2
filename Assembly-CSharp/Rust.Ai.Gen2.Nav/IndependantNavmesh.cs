using System.Collections.Generic;
using ConVar;
using Facepunch;
using ProtoBuf;
using UnityEngine;

namespace Rust.Ai.Gen2.Nav;

public class IndependantNavmesh : MonoBehaviour, IServerComponent
{
	public Vector3 size = Vector3.one * 50f;

	public bool canMove;

	public bool buildOnEnable = true;

	private static SparseGridWithBounds<IndependantNavmesh> navmeshLookup = new SparseGridWithBounds<IndependantNavmesh>();

	private Matrix4x4 buildTimeTransform;

	private Bounds lastBounds;

	public RustNavmesh Navmesh { get; private set; }

	public Matrix4x4 WorldToNavMatrix
	{
		get
		{
			if (!RustNavigation.EnsureNewNavmesh())
			{
				return Matrix4x4.identity;
			}
			if (!canMove)
			{
				return Matrix4x4.identity;
			}
			return buildTimeTransform * base.transform.worldToLocalMatrix;
		}
	}

	public Matrix4x4 NavToWorldMatrix
	{
		get
		{
			if (!RustNavigation.EnsureNewNavmesh())
			{
				return Matrix4x4.identity;
			}
			if (!canMove)
			{
				return Matrix4x4.identity;
			}
			return WorldToNavMatrix.inverse;
		}
	}

	private void OnEnable()
	{
		if (!AI.useUnityNavmesh)
		{
			lastBounds = GetBounds();
			navmeshLookup.Add(lastBounds, this);
			if (buildOnEnable)
			{
				RustNavigation.Instance.AddNavmesh(this);
			}
		}
	}

	private void OnDisable()
	{
		if (!AI.useUnityNavmesh)
		{
			navmeshLookup.Remove(this);
			RustNavigation.Instance.RemoveNavmesh(this);
			if (Navmesh != null)
			{
				Navmesh.Dispose();
				Navmesh = null;
			}
		}
	}

	private void LateUpdate()
	{
		if (!AI.useUnityNavmesh && canMove)
		{
			Bounds bounds = GetBounds();
			if (bounds != lastBounds)
			{
				navmeshLookup.Remove(this);
				lastBounds = bounds;
				navmeshLookup.Add(lastBounds, this);
			}
		}
	}

	public void Rebuild(BackgroundTileBuilder tileBuilder, bool synchronous = false)
	{
		if (!RustNavigation.EnsureNewNavmesh())
		{
			return;
		}
		buildTimeTransform = base.transform.localToWorldMatrix;
		RustNavmesh rustNavmesh = new RustNavmesh(tileBuilder, null, null, GetBounds(), shouldBuild: true, canMove || synchronous);
		if (rustNavmesh == null || !rustNavmesh.IsValid())
		{
			RustNavigation.LogError("Failed to build independent navmesh for object " + base.name);
			return;
		}
		if (Navmesh != null)
		{
			Navmesh.Dispose();
		}
		Navmesh = rustNavmesh;
	}

	public void RebuildTilesInBounds(Bounds bounds, bool synchronous = false)
	{
		if (!RustNavigation.EnsureNewNavmesh() || Navmesh == null || !Navmesh.IsValid())
		{
			return;
		}
		if (canMove)
		{
			if (AI.logIssues)
			{
				RustNavigation.LogError("Rebuilding single tiles of moving navmesh is not supported.");
			}
		}
		else
		{
			Navmesh.RebuildTilesInBounds(bounds, canMove || synchronous);
		}
	}

	public Vector3 TransformPointFromWorldSpaceToNavSpace(Vector3 worldPoint)
	{
		if (!RustNavigation.EnsureNewNavmesh() || !canMove)
		{
			return worldPoint;
		}
		Vector3 point = base.transform.worldToLocalMatrix.MultiplyPoint3x4(worldPoint);
		return buildTimeTransform.MultiplyPoint3x4(point);
	}

	public Vector3 TransformPointFromNavSpaceToWorldSpace(Vector3 navSpacePoint)
	{
		if (!RustNavigation.EnsureNewNavmesh() || !canMove)
		{
			return navSpacePoint;
		}
		Vector3 point = buildTimeTransform.inverse.MultiplyPoint3x4(navSpacePoint);
		return base.transform.localToWorldMatrix.MultiplyPoint3x4(point);
	}

	public Vector3 TransformDirectionFromNavSpaceToWorldSpace(Vector3 navSpaceDirection)
	{
		if (!RustNavigation.EnsureNewNavmesh() || !canMove)
		{
			return navSpaceDirection;
		}
		Vector3 vector = buildTimeTransform.inverse.MultiplyVector(navSpaceDirection);
		return base.transform.localToWorldMatrix.MultiplyVector(vector);
	}

	public Vector3 TransformDirectionFromWorldSpaceToNavSpace(Vector3 worldSpaceDirection)
	{
		if (!RustNavigation.EnsureNewNavmesh() || !canMove)
		{
			return worldSpaceDirection;
		}
		Vector3 vector = base.transform.worldToLocalMatrix.MultiplyVector(worldSpaceDirection);
		return buildTimeTransform.MultiplyVector(vector);
	}

	public bool FillDebugDrawProto(NavMeshData navMeshData, Bounds bounds)
	{
		if (!RustNavigation.EnsureNewNavmesh() || Navmesh == null || !Navmesh.IsValid())
		{
			return false;
		}
		OBB oBB = new OBB(bounds);
		if (!canMove)
		{
			Navmesh.FillDebugDrawProto(navMeshData, oBB.ToBounds());
			return true;
		}
		Matrix4x4 worldToNavMatrix = WorldToNavMatrix;
		oBB.Transform(worldToNavMatrix.GetPosition(), worldToNavMatrix.lossyScale, worldToNavMatrix.rotation);
		Navmesh.FillDebugDrawProto(navMeshData, oBB.ToBounds(), worldToNavMatrix.inverse);
		return true;
	}

	public static IndependantNavmesh FindNavmeshAtPosition(Vector3 worldPosition)
	{
		if (!RustNavigation.EnsureNewNavmesh())
		{
			return null;
		}
		using PooledHashSet<IndependantNavmesh> pooledHashSet = Facepunch.Pool.Get<PooledHashSet<IndependantNavmesh>>();
		navmeshLookup.FindAll(new Bounds(worldPosition, Vector3.one), pooledHashSet);
		foreach (IndependantNavmesh item in pooledHashSet)
		{
			if (item.Navmesh != null && item.Navmesh.IsValid() && item.GetBounds().Contains(worldPosition))
			{
				return item;
			}
		}
		return null;
	}

	public static void FindNavmeshesInBounds(Bounds bounds, List<IndependantNavmesh> results)
	{
		if (!RustNavigation.EnsureNewNavmesh())
		{
			return;
		}
		using PooledHashSet<IndependantNavmesh> pooledHashSet = Facepunch.Pool.Get<PooledHashSet<IndependantNavmesh>>();
		navmeshLookup.FindAll(bounds, pooledHashSet);
		foreach (IndependantNavmesh item in pooledHashSet)
		{
			results.Add(item);
		}
	}

	private Bounds GetBounds()
	{
		return new OBB(base.transform.position, size, base.transform.rotation).ToBounds();
	}
}
