using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

namespace WaterLevelJobs;

[BurstCompile(FloatMode = FloatMode.Fast)]
public struct GatherWavesIndicesJobIndirect : IJob
{
	[WriteOnly]
	public NativeArray<int> WaveIndices;

	[WriteOnly]
	public NativeReference<int> WaveIndexCount;

	[WriteOnly]
	public NativeArray<int> DeepWaveIndices;

	[WriteOnly]
	public NativeReference<int> DeepWaveIndexCount;

	public NativeArray<Vector3>.ReadOnly Positions;

	[Unity.Collections.ReadOnly]
	public NativeArray<int>.ReadOnly Topologies;

	[Unity.Collections.ReadOnly]
	public NativeArray<float>.ReadOnly Heights;

	[Unity.Collections.ReadOnly]
	public NativeArray<int>.ReadOnly Indices;

	[Unity.Collections.ReadOnly]
	public NativeArray<float>.ReadOnly WaterLevels;

	public Bounds deepSeaBounds;

	public void Execute()
	{
		int value = 0;
		int value2 = 0;
		for (int i = 0; i < Indices.Length; i++)
		{
			int num = Indices[i];
			bool num2 = Heights[num] < WaterLevels[num];
			bool flag = (Topologies[num] & 0x180) != 0;
			if (num2 && flag)
			{
				if (deepSeaBounds.Contains(Positions[num]))
				{
					DeepWaveIndices[value2++] = num;
				}
				else
				{
					WaveIndices[value++] = num;
				}
			}
		}
		WaveIndexCount.Value = value;
		DeepWaveIndexCount.Value = value2;
	}
}
