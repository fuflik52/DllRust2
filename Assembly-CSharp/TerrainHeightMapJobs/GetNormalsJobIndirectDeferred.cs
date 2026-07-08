using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

namespace TerrainHeightMapJobs;

[BurstCompile(FloatMode = FloatMode.Deterministic)]
public struct GetNormalsJobIndirectDeferred : IJob
{
	[WriteOnly]
	public NativeArray<Vector3> Normals;

	public NativeArray<Vector3>.ReadOnly Pos;

	[Unity.Collections.ReadOnly]
	public NativeArray<int> Indices;

	[Unity.Collections.ReadOnly]
	public TerrainHeightMap.HeightMapQueryStructure Source;

	[Unity.Collections.ReadOnly]
	public float NormY;

	public void Execute()
	{
		foreach (int index in Indices)
		{
			Vector3 pos = Pos[index];
			Vector2 uv = Source.ToUV(pos);
			Normals[index] = Source.GetNormalFromUV(uv);
		}
	}
}
