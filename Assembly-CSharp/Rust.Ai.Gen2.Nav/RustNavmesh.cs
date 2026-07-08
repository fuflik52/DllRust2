using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using ConVar;
using Facepunch;
using ProtoBuf;
using UnityEngine;
using UnityEngine.AI;

namespace Rust.Ai.Gen2.Nav;

public class RustNavmesh : IDisposable
{
	private static Vector3[] TilePolysBuffer = new Vector3[12288];

	private static Vector3[] PathBuffer = new Vector3[256];

	public NavMeshBuildParams BuildParams = new NavMeshBuildParams(true);

	public NavMeshBuildParams BuildParamsHiRes = new NavMeshBuildParams(true);

	public int PathfindingMaxIterations = 1000;

	public Bounds CurrentNavmeshBounds;

	public Tile[] tiles;

	private IntPtr NavMeshHandle = IntPtr.Zero;

	private Vector2Int tileNum;

	private BackgroundTileBuilder tileBuilder;

	public bool IsValid()
	{
		return NavMeshHandle != IntPtr.Zero;
	}

	public RustNavmesh(BackgroundTileBuilder tileBuilder, NavMeshBuildParams? buildParamsOverride = null, NavMeshBuildParams? buildParamsHiResOverride = null, Bounds? boundsOverride = null, bool shouldBuild = true, bool synchronous = false)
	{
		if (AI.useUnityNavmesh)
		{
			return;
		}
		RustNavigation.Log("Creating new navmesh...");
		if (tileBuilder == null)
		{
			RustNavigation.LogError("BackgroundTileBuilder is required to create a RustNavmesh");
			return;
		}
		this.tileBuilder = tileBuilder;
		if (boundsOverride.HasValue)
		{
			CurrentNavmeshBounds = boundsOverride.Value;
		}
		else
		{
			CurrentNavmeshBounds = new Bounds(TerrainMeta.Center, TerrainMeta.Size);
		}
		if (buildParamsOverride.HasValue)
		{
			BuildParams = buildParamsOverride.Value;
		}
		if (buildParamsHiResOverride.HasValue)
		{
			BuildParamsHiRes = buildParamsHiResOverride.Value;
		}
		NavMeshHandle = RecastWrapper.CreateEmptyNavMesh(ref BuildParams, CurrentNavmeshBounds.min, CurrentNavmeshBounds.max);
		if (NavMeshHandle == IntPtr.Zero)
		{
			RustNavigation.LogError("Failed to create empty navmesh");
			Dispose();
			return;
		}
		tileNum = rcCalcTileNum();
		tiles = new Tile[tileNum.x * tileNum.y];
		for (int i = 0; i < tileNum.y; i++)
		{
			for (int j = 0; j < tileNum.x; j++)
			{
				Tile tile = new Tile(j, i);
				tiles[Mathx.FlattenArrayCoord(j, i, tileNum.x)] = tile;
			}
		}
		if (!shouldBuild)
		{
			return;
		}
		RustNavigation.Log($"Queueing {tileNum.x * tileNum.y} tiles for building...");
		for (int k = 0; k < tileNum.y; k++)
		{
			for (int l = 0; l < tileNum.x; l++)
			{
				tileBuilder.EnqueueOnMainThread(this, l, k, synchronous);
			}
		}
	}

	public bool AddTile(int tx, int ty, IntPtr tileData, int dataSize)
	{
		if (!RecastWrapper.AddPrebuiltTileToNavMesh(NavMeshHandle, tx, ty, tileData, dataSize))
		{
			tileData = IntPtr.Zero;
			return false;
		}
		Tile obj = tiles[Mathx.FlattenArrayCoord(tx, ty, tileNum.x)];
		obj.tileBytes = tileData;
		obj.dataSize = dataSize;
		return true;
	}

	public Tile GetTile(int tx, int ty)
	{
		if (tx < 0 || ty < 0 || tx >= tileNum.x || ty >= tileNum.y)
		{
			return null;
		}
		return tiles[Mathx.FlattenArrayCoord(tx, ty, tileNum.x)];
	}

	public void GetTilesInBounds(Bounds bounds, List<Vector2Int> tiles)
	{
		tiles.Clear();
		Vector2Int vector2Int = rcCalcTileCoordFromPos(bounds.min);
		Vector2Int vector2Int2 = rcCalcTileCoordFromPos(bounds.max);
		for (int i = vector2Int.x; i <= vector2Int2.x; i++)
		{
			for (int j = vector2Int.y; j <= vector2Int2.y; j++)
			{
				tiles.Add(new Vector2Int(i, j));
			}
		}
	}

	public void RebuildTilesInBounds(Bounds rebuildBounds, bool synchronous)
	{
		using (TimeWarning.New("RustNavmesh.RebuildTilesInBounds"))
		{
			if (!IsValid())
			{
				return;
			}
			rebuildBounds = rcExpandTileBounds(rebuildBounds);
			if (!CurrentNavmeshBounds.Intersects(rebuildBounds))
			{
				return;
			}
			Vector2Int vector2Int = rcCalcTileCoordFromPos(rebuildBounds.min);
			Vector2Int vector2Int2 = rcCalcTileCoordFromPos(rebuildBounds.max);
			for (int i = vector2Int.x; i <= vector2Int2.x; i++)
			{
				for (int j = vector2Int.y; j <= vector2Int2.y; j++)
				{
					tileBuilder.EnqueueOnMainThread(this, i, j, synchronous);
				}
			}
		}
	}

	public NavMeshBuildParams GetBuildParamsForTile(int tx, int ty)
	{
		Bounds bounds = rcCalcTileBounds(new Vector2Int(tx, ty));
		using PooledList<Collider> pooledList = Facepunch.Pool.Get<PooledList<Collider>>();
		GamePhysics.OverlapBounds(bounds, pooledList, 538968064, QueryTriggerInteraction.Collide);
		foreach (Collider item in pooledList)
		{
			if (BaseNetworkableEx.Is<BuildingBlock>(GameObjectEx.ToBaseEntity(item), out var castedUnityObject) && castedUnityObject.isServer)
			{
				return BuildParamsHiRes;
			}
			if (ConstructionErrors.GetPreventBuildingMonumentTag(item) != null)
			{
				return BuildParamsHiRes;
			}
		}
		return BuildParams;
	}

	public Vector2Int rcCalcTileCoordFromPos(Vector3 pos)
	{
		float num = BuildParams.tileSize * BuildParams.cellSize;
		int value = Mathf.FloorToInt((pos.x - CurrentNavmeshBounds.min.x) / num);
		int value2 = Mathf.FloorToInt((pos.z - CurrentNavmeshBounds.min.z) / num);
		int x = Mathf.Clamp(value, 0, tileNum.x - 1);
		value2 = Mathf.Clamp(value2, 0, tileNum.y - 1);
		return new Vector2Int(x, value2);
	}

	private Vector2Int rcCalcTileNum()
	{
		int num = (int)((CurrentNavmeshBounds.max.x - CurrentNavmeshBounds.min.x) / BuildParams.cellSize + 0.5f);
		int num2 = (int)((CurrentNavmeshBounds.max.z - CurrentNavmeshBounds.min.z) / BuildParams.cellSize + 0.5f);
		int x = (int)(((float)num + BuildParams.tileSize - 1f) / BuildParams.tileSize);
		int y = (int)(((float)num2 + BuildParams.tileSize - 1f) / BuildParams.tileSize);
		return new Vector2Int(x, y);
	}

	public Bounds rcCalcTileBounds(Vector2Int tileCoord)
	{
		float num = BuildParams.tileSize * BuildParams.cellSize;
		Vector3 vector = new Vector3(CurrentNavmeshBounds.min.x + (float)tileCoord.x * num, CurrentNavmeshBounds.min.y, CurrentNavmeshBounds.min.z + (float)tileCoord.y * num);
		Vector3 vector2 = new Vector3(CurrentNavmeshBounds.min.x + (float)(tileCoord.x + 1) * num, CurrentNavmeshBounds.max.y, CurrentNavmeshBounds.min.z + (float)(tileCoord.y + 1) * num);
		return new Bounds((vector + vector2) * 0.5f, vector2 - vector);
	}

	public Bounds rcExpandTileBounds(Bounds tileBounds)
	{
		int num = Mathf.CeilToInt(BuildParams.agentRadius / BuildParams.cellSize) + 3;
		tileBounds.min -= new Vector3(BuildParams.cellSize, 0f, BuildParams.cellSize) * num;
		tileBounds.max += new Vector3(BuildParams.cellSize, 0f, BuildParams.cellSize) * num;
		return tileBounds;
	}

	public bool GetTilePolysInternal(int tx, int ty, List<Vector3> polys)
	{
		using (TimeWarning.New("RustNavmesh.GetTilePolysInternal"))
		{
			for (int i = 0; i < TilePolysBuffer.Length; i++)
			{
				TilePolysBuffer[i] = Vector3.zero;
			}
			if (!IsValid())
			{
				return false;
			}
			if (!RecastWrapper.GetTilePolys(NavMeshHandle, tx, ty, TilePolysBuffer, 2048, out var outPolyCount))
			{
				return false;
			}
			for (int j = 0; j < outPolyCount * 6; j++)
			{
				polys.Add(TilePolysBuffer[j]);
			}
			return true;
		}
	}

	private bool FillPathFromPathBuffer(List<Vector3> path, int pathCount)
	{
		if (!IsValid())
		{
			RustNavigation.LogError("NavMesh has not been built yet.");
			return false;
		}
		path.Clear();
		path.Capacity = Mathf.Max(path.Capacity, pathCount);
		for (int i = 0; i < pathCount; i++)
		{
			path.Add(PathBuffer[i]);
		}
		return true;
	}

	public bool SamplePosition(Vector3 position, out NavMeshHit hit, Vector3 extents)
	{
		using (TimeWarning.New("RustNavmesh.SamplePosition"))
		{
			hit = default(NavMeshHit);
			if (!IsValid())
			{
				RustNavigation.LogError("NavMesh has not been built yet.");
				return false;
			}
			if (!RecastWrapper.SamplePosition(NavMeshHandle, position, extents, out var nearestPosition))
			{
				return false;
			}
			if (nearestPosition == Vector3.zero)
			{
				return false;
			}
			hit = new NavMeshHit
			{
				position = nearestPosition
			};
			return true;
		}
	}

	public bool Raycast(Vector3 startPos, Vector3 endPos, out NavMeshHit hit)
	{
		using (TimeWarning.New("RustNavmesh.Raycast"))
		{
			hit = default(NavMeshHit);
			if (!IsValid())
			{
				RustNavigation.LogError("NavMesh has not been built yet.");
				return false;
			}
			if (!RecastWrapper.Raycast(NavMeshHandle, startPos, endPos, out var hitLocation, out var hitNormal))
			{
				return false;
			}
			hit = new NavMeshHit
			{
				position = hitLocation,
				normal = hitNormal
			};
			return true;
		}
	}

	public bool Move(Vector3 startPos, Vector3 endPos, out Vector3 movedPos)
	{
		using (TimeWarning.New("RustNavmesh.Move"))
		{
			movedPos = startPos;
			if (!RustNavigation.EnsureNewNavmesh())
			{
				return false;
			}
			if (!IsValid())
			{
				RustNavigation.LogError("NavMesh has not been built yet.");
				return false;
			}
			return RecastWrapper.Move(NavMeshHandle, startPos, endPos, out movedPos);
		}
	}

	public bool CalculatePath(Vector3 start, Vector3 end, RustNavMeshPath path)
	{
		path.Reset();
		if (!RustNavigation.EnsureNewNavmesh())
		{
			return false;
		}
		int pathLength;
		DtStatus dtStatus = RecastWrapper.FindPath(NavMeshHandle, start, end, PathBuffer, out pathLength, PathfindingMaxIterations);
		if (((uint)dtStatus & 0x80000000u) == 2147483648u)
		{
			return false;
		}
		if (pathLength <= 0)
		{
			return false;
		}
		if (!FillPathFromPathBuffer(path.corners, pathLength))
		{
			return false;
		}
		path.status = (((dtStatus & DtStatus.PartialResult) == DtStatus.PartialResult) ? NavMeshPathStatus.PathPartial : NavMeshPathStatus.PathComplete);
		return true;
	}

	public bool Save(BinaryWriter writer)
	{
		using (TimeWarning.New("RustNavmesh.Save"))
		{
			if (!RustNavigation.EnsureNewNavmesh())
			{
				return false;
			}
			Stopwatch stopwatch = Stopwatch.StartNew();
			if (!IsValid())
			{
				RustNavigation.Log("Navmesh not built, nothing to save.");
				return false;
			}
			try
			{
				int num = 0;
				Tile[] array = tiles;
				foreach (Tile tile in array)
				{
					if (tile?.tileBytes != IntPtr.Zero && tile != null && tile.dataSize > 0)
					{
						num++;
					}
				}
				NavMeshSetHeader value = new NavMeshSetHeader
				{
					magic = 1297302868,
					version = 1,
					numTiles = num,
					buildParams = BuildParams,
					buildParamsHiRes = BuildParamsHiRes,
					currentNavmeshBounds = CurrentNavmeshBounds,
					tileNum = tileNum
				};
				byte[] array2 = new byte[Marshal.SizeOf<NavMeshSetHeader>()];
				MemoryMarshal.Write(array2, ref value);
				writer.Write(array2);
				int num2 = 0;
				array = tiles;
				foreach (Tile tile2 in array)
				{
					if (!(tile2.tileBytes == IntPtr.Zero) && tile2.dataSize > 0)
					{
						try
						{
							NavMeshTileHeader value2 = new NavMeshTileHeader
							{
								tx = tile2.tx,
								ty = tile2.ty,
								dataSize = tile2.dataSize
							};
							byte[] array3 = new byte[Marshal.SizeOf<NavMeshTileHeader>()];
							MemoryMarshal.Write(array3, ref value2);
							writer.Write(array3);
							byte[] array4 = new byte[tile2.dataSize];
							Marshal.Copy(tile2.tileBytes, array4, 0, tile2.dataSize);
							writer.Write(array4);
							num2++;
						}
						catch (Exception ex)
						{
							RustNavigation.LogError($"Failed to write tile {tile2.tx},{tile2.ty}: {ex.Message}");
							return false;
						}
					}
				}
				if (num2 != num)
				{
					RustNavigation.LogError($"Expected to write {num} tiles but wrote {num2}");
					return false;
				}
				using PooledList<(int, int)> pooledList = Facepunch.Pool.Get<PooledList<(int, int)>>();
				tileBuilder.GetPendingTilesForNavmeshOnMainThread(this, pooledList);
				writer.Write(pooledList.Count);
				foreach (var (value3, value4) in pooledList)
				{
					writer.Write(value3);
					writer.Write(value4);
				}
				stopwatch.Stop();
				RustNavigation.Log($"Successfully saved navmesh with {num2} tiles in {stopwatch.Elapsed.TotalMilliseconds} ms");
				return true;
			}
			catch (Exception ex2)
			{
				RustNavigation.LogError("Failed to save navmesh: " + ex2.Message);
				return false;
			}
		}
	}

	public static RustNavmesh Load(BinaryReader reader, BackgroundTileBuilder tileBuilder, bool synchronous = false)
	{
		using (TimeWarning.New("RustNavmesh.Load"))
		{
			if (!RustNavigation.EnsureNewNavmesh())
			{
				return null;
			}
			Stopwatch stopwatch = Stopwatch.StartNew();
			RustNavmesh rustNavmesh = null;
			try
			{
				if (reader.BaseStream.Length < Marshal.SizeOf<NavMeshSetHeader>())
				{
					RustNavigation.LogError("File too small to contain valid header");
					return null;
				}
				NavMeshSetHeader navMeshSetHeader = MemoryMarshal.Read<NavMeshSetHeader>(reader.ReadBytes(Marshal.SizeOf<NavMeshSetHeader>()));
				if (navMeshSetHeader.magic != 1297302868)
				{
					RustNavigation.LogError($"Invalid file format. Expected magic: {1297302868:X8}, got: {navMeshSetHeader.magic:X8}");
					return null;
				}
				if (navMeshSetHeader.version != 1)
				{
					RustNavigation.LogError($"Unsupported file version. Expected: {1}, got: {navMeshSetHeader.version}");
					return null;
				}
				if (navMeshSetHeader.numTiles < 0 || navMeshSetHeader.numTiles > 10000)
				{
					RustNavigation.LogError($"Invalid tile count: {navMeshSetHeader.numTiles}");
					return null;
				}
				Vector2Int vector2Int = navMeshSetHeader.tileNum;
				if (vector2Int.x <= 0 || vector2Int.y <= 0)
				{
					RustNavigation.LogError($"Invalid tile dimensions: {vector2Int.x}x{vector2Int.y}");
					return null;
				}
				rustNavmesh = new RustNavmesh(tileBuilder, navMeshSetHeader.buildParams, navMeshSetHeader.buildParamsHiRes, navMeshSetHeader.currentNavmeshBounds, shouldBuild: false);
				if (!rustNavmesh.IsValid())
				{
					RustNavigation.LogError("Failed to initialize navmesh");
					return null;
				}
				int num = 0;
				int numTiles = navMeshSetHeader.numTiles;
				for (int i = 0; i < navMeshSetHeader.numTiles; i++)
				{
					if (reader.BaseStream.Position + Marshal.SizeOf<NavMeshTileHeader>() > reader.BaseStream.Length)
					{
						RustNavigation.LogError($"Unexpected end of file while reading tile {i} header");
						rustNavmesh.Dispose();
						return null;
					}
					NavMeshTileHeader navMeshTileHeader = MemoryMarshal.Read<NavMeshTileHeader>(reader.ReadBytes(Marshal.SizeOf<NavMeshTileHeader>()));
					if (navMeshTileHeader.dataSize <= 0)
					{
						RustNavigation.LogError($"Invalid tile data size: {navMeshTileHeader.dataSize} for tile {navMeshTileHeader.tx},{navMeshTileHeader.ty}");
						rustNavmesh.Dispose();
						return null;
					}
					if (navMeshTileHeader.tx < 0 || navMeshTileHeader.ty < 0 || navMeshTileHeader.tx >= vector2Int.x || navMeshTileHeader.ty >= vector2Int.y)
					{
						RustNavigation.LogError($"Invalid tile coordinates: {navMeshTileHeader.tx},{navMeshTileHeader.ty} (max: {vector2Int.x - 1},{vector2Int.y - 1})");
						rustNavmesh.Dispose();
						return null;
					}
					if (reader.BaseStream.Position + navMeshTileHeader.dataSize > reader.BaseStream.Length)
					{
						RustNavigation.LogError($"Unexpected end of file while reading tile {navMeshTileHeader.tx},{navMeshTileHeader.ty} data");
						rustNavmesh.Dispose();
						return null;
					}
					byte[] array = reader.ReadBytes(navMeshTileHeader.dataSize);
					if (array.Length != navMeshTileHeader.dataSize)
					{
						RustNavigation.LogError($"Failed to read complete tile data for {navMeshTileHeader.tx},{navMeshTileHeader.ty}");
						rustNavmesh.Dispose();
						return null;
					}
					IntPtr intPtr = IntPtr.Zero;
					try
					{
						intPtr = RecastWrapper.AllocateTileData(navMeshTileHeader.dataSize);
						if (intPtr == IntPtr.Zero)
						{
							RustNavigation.LogError($"Failed to allocate memory for tile {navMeshTileHeader.tx},{navMeshTileHeader.ty}");
							rustNavmesh.Dispose();
							return null;
						}
						Marshal.Copy(array, 0, intPtr, navMeshTileHeader.dataSize);
						if (!rustNavmesh.AddTile(navMeshTileHeader.tx, navMeshTileHeader.ty, intPtr, navMeshTileHeader.dataSize))
						{
							RustNavigation.LogError($"Failed to add tile {navMeshTileHeader.tx},{navMeshTileHeader.ty} to navmesh");
							rustNavmesh.Dispose();
							return null;
						}
						num++;
					}
					catch (Exception ex)
					{
						if (intPtr != IntPtr.Zero)
						{
							RecastWrapper.FreeTileData(intPtr);
						}
						RustNavigation.LogError($"Exception loading tile {navMeshTileHeader.tx},{navMeshTileHeader.ty}: {ex.Message}");
						rustNavmesh.Dispose();
						return null;
					}
				}
				if (num != numTiles)
				{
					RustNavigation.LogWarning($"Expected {numTiles} tiles but loaded {num}");
					rustNavmesh.Dispose();
					return null;
				}
				int num2 = reader.ReadInt32();
				if (num2 > 0)
				{
					RustNavigation.Log($"Queueing {num2} pending tiles for building...");
				}
				for (int j = 0; j < num2; j++)
				{
					int tx = reader.ReadInt32();
					int ty = reader.ReadInt32();
					tileBuilder.EnqueueOnMainThread(rustNavmesh, tx, ty, synchronous);
				}
				if (reader.BaseStream.Position != reader.BaseStream.Length)
				{
					RustNavigation.LogWarning($"File contains {reader.BaseStream.Length - reader.BaseStream.Position} bytes of trailing data");
					rustNavmesh.Dispose();
					return null;
				}
				stopwatch.Stop();
				RustNavigation.Log($"Successfully loaded navmesh with {num} tiles in {stopwatch.Elapsed.TotalMilliseconds} ms");
				return rustNavmesh;
			}
			catch (Exception ex2)
			{
				RustNavigation.LogError("Failed to load navmesh: " + ex2.Message);
				rustNavmesh?.Dispose();
				return null;
			}
		}
	}

	public bool FillDebugDrawProto(ProtoBuf.NavMeshData navMeshData, Bounds bounds, Matrix4x4? transform = null)
	{
		if (!RustNavigation.EnsureNewNavmesh())
		{
			return false;
		}
		if (!IsValid())
		{
			return false;
		}
		using PooledList<Vector2Int> pooledList = Facepunch.Pool.Get<PooledList<Vector2Int>>();
		GetTilesInBounds(bounds, pooledList);
		using PooledList<Vector3> pooledList2 = Facepunch.Pool.Get<PooledList<Vector3>>();
		foreach (Vector2Int item in pooledList)
		{
			using PooledList<Vector3> pooledList3 = Facepunch.Pool.Get<PooledList<Vector3>>();
			GetTilePolysInternal(item.x, item.y, pooledList3);
			pooledList2.AddRange(pooledList3);
		}
		for (int i = 0; i < pooledList2.Count; i += 6)
		{
			VectorList vectorList = Facepunch.Pool.Get<VectorList>();
			vectorList.vectorPoints = Facepunch.Pool.Get<List<Vector3>>();
			for (int j = 0; j < 6; j++)
			{
				Vector3 vector = pooledList2[i + j];
				if (vector == Vector3.zero)
				{
					break;
				}
				if (transform.HasValue)
				{
					vector = transform.Value.MultiplyPoint3x4(vector);
				}
				vectorList.vectorPoints.Add(vector);
			}
			navMeshData.polygons.Add(vectorList);
		}
		return true;
	}

	public void Dispose()
	{
		RustNavigation.Log("Disposing navmesh...");
		tileBuilder.CancelPendingTilesForOnMainThread(this);
		if (NavMeshHandle != IntPtr.Zero)
		{
			RecastWrapper.DestroyNavMesh(NavMeshHandle);
			NavMeshHandle = IntPtr.Zero;
		}
		tiles = null;
	}
}
