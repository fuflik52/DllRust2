using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using ConVar;
using Facepunch;
using Unity.Collections.LowLevel.Unsafe;
using UnityEngine;
using UnityEngine.AI;

namespace Rust.Ai.Gen2.Nav;

public class BackgroundTileBuilder : IDisposable
{
	private struct TileCollectRequest(int tx, int ty, RustNavmesh navmesh)
	{
		public readonly int tx = tx;

		public readonly int ty = ty;

		public RustNavmesh navmesh = navmesh;

		public CancellationTokenSource tokenSource = new CancellationTokenSource();

		public CancellationToken token = tokenSource.Token;
	}

	private struct TileBuildRequest(in TileCollectRequest collectRequest, List<ThreadSafeNavMeshBuildSource> sources)
	{
		public readonly int tx = collectRequest.tx;

		public readonly int ty = collectRequest.ty;

		public RustNavmesh navmesh = collectRequest.navmesh;

		public NavMeshBuildParams buildParams = navmesh.GetBuildParamsForTile(tx, ty);

		public List<ThreadSafeNavMeshBuildSource> sources = sources;

		public CancellationTokenSource tokenSource = collectRequest.tokenSource;

		public CancellationToken token = collectRequest.token;
	}

	private struct TileBuildResult
	{
		public enum ResultCode
		{
			Success,
			Cancelled,
			NoGeometry,
			UnknownError,
			ExtractGeometryError,
			CreateHeightFieldError,
			CreateCompactHeightFieldError,
			CreatePolymeshError,
			CreateDetailPolymeshError,
			CreateAndAddNavDataError
		}

		public readonly int tx;

		public readonly int ty;

		public RustNavmesh navmesh;

		public IntPtr tileBytes;

		public readonly int dataSize;

		public ResultCode resultCode;

		public CancellationTokenSource tokenSource;

		public TileBuildResult(in TileBuildRequest request, IntPtr tileBytes, int dataSize)
		{
			tx = request.tx;
			ty = request.ty;
			navmesh = request.navmesh;
			this.tileBytes = tileBytes;
			this.dataSize = dataSize;
			resultCode = ResultCode.Success;
			tokenSource = request.tokenSource;
		}

		public TileBuildResult(in TileBuildRequest request, ResultCode resultCode)
		{
			tx = request.tx;
			ty = request.ty;
			navmesh = request.navmesh;
			tileBytes = IntPtr.Zero;
			dataSize = 0;
			this.resultCode = resultCode;
			tokenSource = request.tokenSource;
		}
	}

	private struct ThreadSafeNavMeshBuildSource
	{
		public NavMeshBuildSourceShape shape;

		public int sourceObjectID;

		public Matrix4x4 transform;

		public Vector3 size;

		public int area;

		public static ThreadSafeNavMeshBuildSource FromNavMeshBuildSource(NavMeshBuildSource source)
		{
			int num = 0;
			if (source.sourceObject is UnityEngine.Mesh mesh)
			{
				using (TimeWarning.New("RustNav.ThreadSafeNavMeshBuildSource.MeshCacheGet"))
				{
					MeshCache.Get(mesh);
					num = mesh.GetInstanceID();
				}
			}
			return new ThreadSafeNavMeshBuildSource
			{
				shape = source.shape,
				sourceObjectID = num,
				transform = source.transform,
				size = source.size,
				area = source.area
			};
		}
	}

	private readonly int MAX_BUILD_QUEUE;

	private const double TIME_BUDGET_MS = 1.0;

	private Stopwatch stopwatch = new Stopwatch();

	private readonly Dictionary<(RustNavmesh navmesh, int tx, int ty), CancellationTokenSource> tileCancellations = new Dictionary<(RustNavmesh, int, int), CancellationTokenSource>();

	private readonly Queue<TileCollectRequest> collectMainThreadWorkQueue = new Queue<TileCollectRequest>();

	private readonly BlockingCollection<TileBuildRequest> backgroundWorkQueue = new BlockingCollection<TileBuildRequest>();

	private readonly ConcurrentBag<TileBuildResult> finalMainthreadWorkBag = new ConcurrentBag<TileBuildResult>();

	private Thread[] workers;

	private CancellationTokenSource globalInterrupt;

	public BackgroundTileBuilder()
	{
		int num = Mathf.Clamp(RustNav.numThreads, 1, SystemInfo.processorCount - 1);
		globalInterrupt = new CancellationTokenSource();
		workers = new Thread[num];
		for (int i = 0; i < num; i++)
		{
			workers[i] = new Thread(WorkerLoopFromBackgroundThread)
			{
				IsBackground = true,
				Name = $"RustNavTileBuilder-{i}"
			};
			workers[i].Start();
		}
	}

	public void GetPendingTilesOnMainThread(List<(RustNavmesh navmesh, int tx, int ty)> pendingTiles)
	{
		foreach (KeyValuePair<(RustNavmesh, int, int), CancellationTokenSource> tileCancellation in tileCancellations)
		{
			pendingTiles.Add(tileCancellation.Key);
		}
	}

	public void GetPendingTilesForNavmeshOnMainThread(RustNavmesh navmesh, List<(int tx, int ty)> pendingTiles)
	{
		foreach (KeyValuePair<(RustNavmesh, int, int), CancellationTokenSource> tileCancellation in tileCancellations)
		{
			if (tileCancellation.Key.Item1 == navmesh)
			{
				pendingTiles.Add((tileCancellation.Key.Item2, tileCancellation.Key.Item3));
			}
		}
	}

	public void CancelPendingTilesForOnMainThread(RustNavmesh navmesh)
	{
		foreach (KeyValuePair<(RustNavmesh, int, int), CancellationTokenSource> tileCancellation in tileCancellations)
		{
			if (tileCancellation.Key.Item1 == navmesh)
			{
				tileCancellation.Value.Cancel();
			}
		}
	}

	public void Dispose()
	{
		if (globalInterrupt == null)
		{
			return;
		}
		backgroundWorkQueue.CompleteAdding();
		try
		{
			globalInterrupt.Cancel();
		}
		catch (Exception exception)
		{
			UnityEngine.Debug.LogException(exception);
		}
		Thread[] array = workers;
		foreach (Thread thread in array)
		{
			try
			{
				thread.Join(1000);
			}
			catch (Exception exception2)
			{
				UnityEngine.Debug.LogException(exception2);
			}
		}
		CleanupRemainingWorkItemsOnMainThread();
		globalInterrupt.Dispose();
		globalInterrupt = null;
	}

	private TileBuildRequest DoInitialWorkOnMainThread(in TileCollectRequest collectRequest)
	{
		using (TimeWarning.New("RustNavigation.DoInitialWorkOnMainThread"))
		{
			Bounds tileBounds = collectRequest.navmesh.rcCalcTileBounds(new Vector2Int(collectRequest.tx, collectRequest.ty));
			tileBounds = collectRequest.navmesh.rcExpandTileBounds(tileBounds);
			int layerMask = 2195713;
			int areaFromName = NavMesh.GetAreaFromName("Walkable");
			List<ThreadSafeNavMeshBuildSource> list = Facepunch.Pool.Get<List<ThreadSafeNavMeshBuildSource>>();
			using PooledList<Collider> pooledList = Facepunch.Pool.Get<PooledList<Collider>>();
			GamePhysics.OverlapBounds(tileBounds, pooledList, layerMask);
			foreach (Collider item2 in pooledList)
			{
				BaseEntity baseEntity = GameObjectEx.ToBaseEntity(item2, allowDestroyed: true);
				if (baseEntity != null && (baseEntity.isClient || baseEntity.IsDestroyed))
				{
					continue;
				}
				ThreadSafeNavMeshBuildSource item = new ThreadSafeNavMeshBuildSource
				{
					shape = NavMeshBuildSourceShape.Mesh,
					sourceObjectID = 0,
					transform = item2.transform.localToWorldMatrix,
					size = Vector3.zero,
					area = areaFromName
				};
				BoxCollider castedUnityObject2;
				SphereCollider castedUnityObject3;
				if (BaseNetworkableEx.Is<MeshCollider>(item2, out var castedUnityObject))
				{
					item.shape = NavMeshBuildSourceShape.Mesh;
					item.sourceObjectID = castedUnityObject.sharedMesh.GetInstanceID();
					MeshCache.Get(castedUnityObject.sharedMesh);
				}
				else if (BaseNetworkableEx.Is<BoxCollider>(item2, out castedUnityObject2))
				{
					item.shape = NavMeshBuildSourceShape.Box;
					item.size = castedUnityObject2.size;
					item.transform = item2.transform.localToWorldMatrix * Matrix4x4.Translate(castedUnityObject2.center);
				}
				else if (BaseNetworkableEx.Is<SphereCollider>(item2, out castedUnityObject3))
				{
					item.shape = NavMeshBuildSourceShape.Box;
					item.size = Vector3.one * castedUnityObject3.radius * 2f;
					item.transform = item2.transform.localToWorldMatrix * Matrix4x4.Translate(castedUnityObject3.center);
				}
				else
				{
					if (!BaseNetworkableEx.Is<CapsuleCollider>(item2, out var castedUnityObject4))
					{
						continue;
					}
					item.shape = NavMeshBuildSourceShape.Box;
					float num = castedUnityObject4.radius * 2f;
					if (castedUnityObject4.direction == 0)
					{
						item.size = new Vector3(castedUnityObject4.height, num, num);
					}
					else if (castedUnityObject4.direction == 1)
					{
						item.size = new Vector3(num, castedUnityObject4.height, num);
					}
					else if (castedUnityObject4.direction == 2)
					{
						item.size = new Vector3(num, num, castedUnityObject4.height);
					}
					else
					{
						item.size = new Vector3(num, castedUnityObject4.height, num);
					}
					item.transform = item2.transform.localToWorldMatrix * Matrix4x4.Translate(castedUnityObject4.center);
				}
				list.Add(item);
			}
			return new TileBuildRequest(in collectRequest, list);
		}
	}

	private unsafe TileBuildResult DoWorkFromBackgroundThread(ref TileBuildRequest buildRequest, CancellationToken globalInterruptToken)
	{
		if (globalInterruptToken.IsCancellationRequested || buildRequest.token.IsCancellationRequested)
		{
			return new TileBuildResult(in buildRequest, TileBuildResult.ResultCode.Cancelled);
		}
		FPNativeList<Vector3> obj = Facepunch.Pool.Get<FPNativeList<Vector3>>();
		FPNativeList<int> obj2 = Facepunch.Pool.Get<FPNativeList<int>>();
		IntPtr intPtr = IntPtr.Zero;
		IntPtr intPtr2 = IntPtr.Zero;
		IntPtr intPtr3 = IntPtr.Zero;
		IntPtr intPtr4 = IntPtr.Zero;
		try
		{
			if (TerrainMeta.HeightMap != null)
			{
				Bounds tileBounds = buildRequest.navmesh.rcCalcTileBounds(new Vector2Int(buildRequest.tx, buildRequest.ty));
				tileBounds = buildRequest.navmesh.rcExpandTileBounds(tileBounds);
				using PooledList<Vector3> pooledList = Facepunch.Pool.Get<PooledList<Vector3>>();
				using PooledList<int> pooledList2 = Facepunch.Pool.Get<PooledList<int>>();
				TileExtractor.ExtractTerrainGeometry2((tileBounds.center - tileBounds.extents).WithY(0f), Mathf.CeilToInt(tileBounds.size.x), pooledList, pooledList2);
				foreach (int item in pooledList2)
				{
					obj2.Add(obj.Count + item);
				}
				foreach (Vector3 item2 in pooledList)
				{
					obj.Add(item2);
				}
			}
			if (globalInterruptToken.IsCancellationRequested || buildRequest.token.IsCancellationRequested)
			{
				return new TileBuildResult(in buildRequest, TileBuildResult.ResultCode.Cancelled);
			}
			foreach (ThreadSafeNavMeshBuildSource source in buildRequest.sources)
			{
				if (globalInterruptToken.IsCancellationRequested || buildRequest.token.IsCancellationRequested)
				{
					break;
				}
				if (source.shape == NavMeshBuildSourceShape.Terrain)
				{
					continue;
				}
				if (source.shape == NavMeshBuildSourceShape.Box)
				{
					using PooledList<Vector3> pooledList3 = Facepunch.Pool.Get<PooledList<Vector3>>();
					using PooledList<int> pooledList4 = Facepunch.Pool.Get<PooledList<int>>();
					TileExtractor.CreateBoxMesh(pooledList3, pooledList4, Vector3.zero, source.size);
					Matrix4x4 transform = source.transform;
					for (int i = 0; i < pooledList3.Count; i++)
					{
						pooledList3[i] = transform.MultiplyPoint3x4(pooledList3[i]);
					}
					foreach (int item3 in pooledList4)
					{
						obj2.Add(obj.Count + item3);
					}
					foreach (Vector3 item4 in pooledList3)
					{
						obj.Add(item4);
					}
				}
				else
				{
					if (source.sourceObjectID == 0 || !MeshCache.TryGet(source.sourceObjectID, out var data))
					{
						continue;
					}
					using PooledList<Vector3> pooledList5 = Facepunch.Pool.Get<PooledList<Vector3>>();
					using PooledList<int> pooledList6 = Facepunch.Pool.Get<PooledList<int>>();
					pooledList5.AddRange(data.vertices);
					pooledList6.AddRange(data.triangles);
					Matrix4x4 transform2 = source.transform;
					for (int j = 0; j < pooledList5.Count; j++)
					{
						pooledList5[j] = transform2.MultiplyPoint3x4(pooledList5[j]);
					}
					foreach (int item5 in pooledList6)
					{
						obj2.Add(obj.Count + item5);
					}
					foreach (Vector3 item6 in pooledList5)
					{
						obj.Add(item6);
					}
				}
			}
			if (obj.Count == 0 || obj2.Count == 0)
			{
				return new TileBuildResult(in buildRequest, TileBuildResult.ResultCode.NoGeometry);
			}
			if (globalInterruptToken.IsCancellationRequested || buildRequest.token.IsCancellationRequested)
			{
				return new TileBuildResult(in buildRequest, TileBuildResult.ResultCode.Cancelled);
			}
			Bounds bounds = buildRequest.navmesh.rcCalcTileBounds(new Vector2Int(buildRequest.tx, buildRequest.ty));
			intPtr = RecastWrapper.CreateHeightFieldRaw(ref buildRequest.buildParams, (IntPtr)obj.Array.GetUnsafePtr(), obj.Count, (IntPtr)obj2.Array.GetUnsafePtr(), obj2.Count / 3, bounds.min, bounds.max);
			if (intPtr == IntPtr.Zero)
			{
				return new TileBuildResult(in buildRequest, TileBuildResult.ResultCode.CreateHeightFieldError);
			}
			if (globalInterruptToken.IsCancellationRequested || buildRequest.token.IsCancellationRequested)
			{
				return new TileBuildResult(in buildRequest, TileBuildResult.ResultCode.Cancelled);
			}
			intPtr2 = RecastWrapper.CreateCompactHeightField(ref buildRequest.buildParams, intPtr);
			if (intPtr2 == IntPtr.Zero)
			{
				return new TileBuildResult(in buildRequest, TileBuildResult.ResultCode.CreateCompactHeightFieldError);
			}
			if (globalInterruptToken.IsCancellationRequested || buildRequest.token.IsCancellationRequested)
			{
				return new TileBuildResult(in buildRequest, TileBuildResult.ResultCode.Cancelled);
			}
			intPtr3 = RecastWrapper.CreatePolymesh(ref buildRequest.buildParams, intPtr2);
			if (intPtr3 == IntPtr.Zero)
			{
				return new TileBuildResult(in buildRequest, TileBuildResult.ResultCode.CreatePolymeshError);
			}
			if (globalInterruptToken.IsCancellationRequested || buildRequest.token.IsCancellationRequested)
			{
				return new TileBuildResult(in buildRequest, TileBuildResult.ResultCode.Cancelled);
			}
			if (buildRequest.buildParams.buildDetailMesh)
			{
				intPtr4 = RecastWrapper.CreateDetailPolymesh(ref buildRequest.buildParams, intPtr3, intPtr2);
				if (intPtr4 == IntPtr.Zero)
				{
					return new TileBuildResult(in buildRequest, TileBuildResult.ResultCode.CreateDetailPolymeshError);
				}
			}
			if (globalInterruptToken.IsCancellationRequested || buildRequest.token.IsCancellationRequested)
			{
				return new TileBuildResult(in buildRequest, TileBuildResult.ResultCode.Cancelled);
			}
			int dataSize;
			IntPtr intPtr5 = RecastWrapper.CreateNavData(ref buildRequest.buildParams, buildRequest.tx, buildRequest.ty, intPtr3, intPtr4, out dataSize);
			if (intPtr5 == IntPtr.Zero)
			{
				return new TileBuildResult(in buildRequest, TileBuildResult.ResultCode.CreateAndAddNavDataError);
			}
			return new TileBuildResult(in buildRequest, intPtr5, dataSize);
		}
		finally
		{
			Facepunch.Pool.Free(ref obj);
			Facepunch.Pool.Free(ref obj2);
			if (intPtr != IntPtr.Zero)
			{
				RecastWrapper.FreeHeightField(intPtr);
			}
			if (intPtr2 != IntPtr.Zero)
			{
				RecastWrapper.FreeCompactHeightField(intPtr2);
			}
			if (intPtr3 != IntPtr.Zero)
			{
				RecastWrapper.FreePolymesh(intPtr3);
			}
			if (intPtr4 != IntPtr.Zero)
			{
				RecastWrapper.FreeDetailPolymesh(intPtr4);
			}
			Facepunch.Pool.FreeUnmanaged(ref buildRequest.sources);
		}
	}

	public void TickOnMainThread()
	{
		int num = 0;
		TileBuildResult result;
		while (finalMainthreadWorkBag.TryTake(out result))
		{
			AddSingleBuiltTileOnMainThread(ref result);
			num++;
		}
		stopwatch.Restart();
		int num2 = 0;
		TileCollectRequest collectRequest;
		while ((MAX_BUILD_QUEUE <= 0 || backgroundWorkQueue.Count < MAX_BUILD_QUEUE) && collectMainThreadWorkQueue.TryDequeue(out collectRequest))
		{
			(RustNavmesh, int, int) key = (collectRequest.navmesh, collectRequest.tx, collectRequest.ty);
			CancellationTokenSource value;
			bool flag = tileCancellations.TryGetValue(key, out value) && value == collectRequest.tokenSource;
			bool isCancellationRequested = collectRequest.tokenSource.IsCancellationRequested;
			if (!flag || isCancellationRequested)
			{
				if (flag)
				{
					tileCancellations.Remove(key);
				}
				collectRequest.tokenSource.Dispose();
				collectRequest.tokenSource = null;
				continue;
			}
			TileBuildRequest item = DoInitialWorkOnMainThread(in collectRequest);
			backgroundWorkQueue.Add(item);
			num2++;
			if (!(stopwatch.Elapsed.TotalMilliseconds >= 1.0))
			{
				continue;
			}
			break;
		}
	}

	private bool AddSingleBuiltTileOnMainThread(ref TileBuildResult buildResult)
	{
		(RustNavmesh, int, int) key = (buildResult.navmesh, buildResult.tx, buildResult.ty);
		CancellationTokenSource value;
		bool num = tileCancellations.TryGetValue(key, out value) && value == buildResult.tokenSource;
		bool isCancellationRequested = buildResult.tokenSource.IsCancellationRequested;
		buildResult.tokenSource.Dispose();
		buildResult.tokenSource = null;
		if (num)
		{
			tileCancellations.Remove(key);
		}
		if (!num || isCancellationRequested || buildResult.resultCode != TileBuildResult.ResultCode.Success)
		{
			if (buildResult.tileBytes != IntPtr.Zero)
			{
				RecastWrapper.FreeTileData(buildResult.tileBytes);
				buildResult.tileBytes = IntPtr.Zero;
			}
			if (buildResult.resultCode != TileBuildResult.ResultCode.Success && buildResult.resultCode != TileBuildResult.ResultCode.CreatePolymeshError && buildResult.resultCode != TileBuildResult.ResultCode.NoGeometry && buildResult.resultCode != TileBuildResult.ResultCode.Cancelled)
			{
				RustNavigation.LogError($"Failed to build navmesh tile {buildResult.tx},{buildResult.ty}, error code {buildResult.resultCode}");
			}
			return false;
		}
		buildResult.navmesh.AddTile(buildResult.tx, buildResult.ty, buildResult.tileBytes, buildResult.dataSize);
		buildResult.tileBytes = IntPtr.Zero;
		return true;
	}

	private void CleanupRemainingWorkItemsOnMainThread()
	{
		TileBuildRequest item;
		while (backgroundWorkQueue.TryTake(out item))
		{
			Facepunch.Pool.FreeUnmanaged(ref item.sources);
			item.tokenSource.Dispose();
		}
		TileBuildResult result;
		while (finalMainthreadWorkBag.TryTake(out result))
		{
			if (result.tileBytes != IntPtr.Zero)
			{
				RecastWrapper.FreeTileData(result.tileBytes);
				result.tileBytes = IntPtr.Zero;
			}
			result.tokenSource.Dispose();
		}
	}

	private void WorkerLoopFromBackgroundThread()
	{
		CancellationToken token = globalInterrupt.Token;
		while (true)
		{
			try
			{
				TileBuildRequest buildRequest = backgroundWorkQueue.Take(token);
				TileBuildResult item = DoWorkFromBackgroundThread(ref buildRequest, token);
				finalMainthreadWorkBag.Add(item);
			}
			catch (OperationCanceledException)
			{
				break;
			}
			catch (InvalidOperationException)
			{
				break;
			}
			catch (Exception exception)
			{
				UnityEngine.Debug.LogException(exception);
			}
		}
	}

	public void EnqueueOnMainThread(RustNavmesh navmesh, int tx, int ty, bool synchronous = false)
	{
		using (TimeWarning.New("RustNav.BackgroundTileBuilders.Enqueue"))
		{
			(RustNavmesh, int, int) key = (navmesh, tx, ty);
			if (tileCancellations.TryGetValue(key, out var value))
			{
				value.Cancel();
			}
			TileCollectRequest collectRequest = new TileCollectRequest(tx, ty, navmesh);
			tileCancellations[key] = collectRequest.tokenSource;
			if (synchronous)
			{
				TileBuildRequest buildRequest = DoInitialWorkOnMainThread(in collectRequest);
				TileBuildResult buildResult = DoWorkFromBackgroundThread(ref buildRequest, CancellationToken.None);
				AddSingleBuiltTileOnMainThread(ref buildResult);
			}
			else
			{
				collectMainThreadWorkQueue.Enqueue(collectRequest);
			}
		}
	}
}
