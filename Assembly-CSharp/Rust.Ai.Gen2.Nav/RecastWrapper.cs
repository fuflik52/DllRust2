using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Rust.Ai.Gen2.Nav;

public static class RecastWrapper
{
	public delegate void LogCallback(string message);

	public const int MAX_PATH_SIZE = 256;

	public const int DT_VERTS_PER_POLYGON = 6;

	public const int MAX_POLYS_PER_TILE = 2048;

	private const string DLLName = "RustNative";

	[DllImport("RustNative")]
	public static extern bool GetTilePolys(IntPtr navWrapper, int tx, int ty, [In][Out] Vector3[] outVertices, int maxPolys, out int outPolyCount);

	[DllImport("RustNative")]
	public static extern void DestroyNavMesh(IntPtr navMesh);

	[DllImport("RustNative")]
	public static extern bool SamplePosition(IntPtr navMesh, Vector3 position, Vector3 extents, out Vector3 nearestPosition);

	[DllImport("RustNative")]
	public static extern bool Raycast(IntPtr navMesh, Vector3 startPos, Vector3 endPos, out Vector3 hitLocation, out Vector3 hitNormal);

	[DllImport("RustNative")]
	public static extern bool Move(IntPtr navMesh, Vector3 startPos, Vector3 endPos, out Vector3 movedPos);

	[DllImport("RustNative")]
	public static extern DtStatus FindPath(IntPtr navMesh, Vector3 start, Vector3 end, [Out] Vector3[] path, out int pathLength, int maxIterations);

	[DllImport("RustNative")]
	public static extern void SetLogCallback(LogCallback callback);

	[DllImport("RustNative")]
	public static extern IntPtr CreateEmptyNavMesh([In] ref NavMeshBuildParams buildParams, Vector3 bmin, Vector3 bmax);

	[DllImport("RustNative")]
	public static extern bool AddTileToNavMesh(IntPtr navMeshWrapper, [In] ref NavMeshBuildParams buildParams, IntPtr verts, int vertCount, IntPtr tris, int triCount, int tx, int ty);

	[DllImport("RustNative")]
	public static extern bool RemoveTileFromNavMesh(IntPtr navMeshWrapper, int tx, int ty);

	[DllImport("RustNative")]
	public static extern IntPtr AllocateTileData(int dataSize);

	[DllImport("RustNative")]
	public static extern bool FreeTileData(IntPtr tileData);

	[DllImport("RustNative")]
	public static extern bool SaveAll(string path, IntPtr navMeshWrapper);

	[DllImport("RustNative")]
	public static extern IntPtr LoadAll([In] ref NavMeshBuildParams buildParams, string path);

	[DllImport("RustNative")]
	public static extern IntPtr PrebuildTile(IntPtr navMeshWrapper, [In] ref NavMeshBuildParams buildParams, IntPtr verts, int vertCount, IntPtr tris, int triCount, int tx, int ty, out int dataSize);

	[DllImport("RustNative")]
	public static extern bool AddPrebuiltTileToNavMesh(IntPtr navMeshWrapper, int tx, int ty, IntPtr tileData, int dataSize);

	[DllImport("RustNative")]
	public static extern void PrebuildAndAddAllTiles(IntPtr navMeshWrapper, [In] ref NavMeshBuildParams buildParams, IntPtr verts, int vertCount, IntPtr tris, int triCount, int txChunk, int tyChunk, int tileNumX, int tileNumZ, int parallelBuildTileChunkSize);

	[DllImport("RustNative")]
	public static extern IntPtr CreateChunkyMesh(IntPtr verts, IntPtr tris, int triCount, int trisPerChunk);

	[DllImport("RustNative")]
	public static extern bool FreeChunkyMesh(IntPtr chunkyMesh);

	[DllImport("RustNative")]
	public static extern IntPtr CreateHeightField([In] ref NavMeshBuildParams buildParams, IntPtr chunkyMesh, IntPtr verts, int nverts, Vector3 bmin, Vector3 bmax);

	[DllImport("RustNative")]
	public static extern IntPtr CreateHeightFieldRaw([In] ref NavMeshBuildParams buildParams, IntPtr verts, int nverts, IntPtr tris, int triCount, Vector3 bmin, Vector3 bmax);

	[DllImport("RustNative")]
	public static extern bool FreeHeightField(IntPtr heightfield);

	[DllImport("RustNative")]
	public static extern IntPtr CreateCompactHeightField([In] ref NavMeshBuildParams buildParams, IntPtr heightField);

	[DllImport("RustNative")]
	public static extern bool FreeCompactHeightField(IntPtr compactHeightfield);

	[DllImport("RustNative")]
	public static extern IntPtr CreatePolymesh([In] ref NavMeshBuildParams buildParams, IntPtr compactHeightField);

	[DllImport("RustNative")]
	public static extern bool FreePolymesh(IntPtr polymesh);

	[DllImport("RustNative")]
	public static extern IntPtr CreateDetailPolymesh([In] ref NavMeshBuildParams buildParams, IntPtr polyMesh, IntPtr compactHeightField);

	[DllImport("RustNative")]
	public static extern bool FreeDetailPolymesh(IntPtr detailPolyMesh);

	[DllImport("RustNative")]
	public static extern IntPtr CreateNavData([In] ref NavMeshBuildParams buildParams, int tx, int ty, IntPtr polyMesh, IntPtr detailMesh, out int dataSize);

	[DllImport("RustNative")]
	public static extern IntPtr CreatePathCorridor(IntPtr navWrapper, Vector3 position, Vector3 extents);

	[DllImport("RustNative")]
	public static extern bool ResetPathCorridor(IntPtr navWrapper, IntPtr corridor, Vector3 position, Vector3 extents);

	[DllImport("RustNative")]
	public static extern void DestroyPathCorridor(IntPtr corridor);

	[DllImport("RustNative")]
	public static extern bool CorridorFindPath(IntPtr navWrapper, IntPtr corridor, Vector3 destination, Vector3 extents, bool tryMoveExistingDestination, float localMoveThreshold);

	[DllImport("RustNative")]
	public static extern int CorridorFindStraightPath(IntPtr navWrapper, IntPtr corridor, [Out] Vector3[] pathCorners);

	[DllImport("RustNative")]
	public static extern bool CorridorMove(IntPtr navWrapper, IntPtr corridor, Vector3 desiredPosition, out Vector3 movedPosition);

	[DllImport("RustNative")]
	public static extern bool CorridorGetPosition(IntPtr corridor, out Vector3 outPosition);

	[DllImport("RustNative")]
	public static extern bool CorridorGetTarget(IntPtr corridor, out Vector3 outTarget);
}
