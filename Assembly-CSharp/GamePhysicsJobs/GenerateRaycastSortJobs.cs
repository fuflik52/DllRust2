using System.Collections.Generic;
using Unity.Burst;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Jobs;

namespace GamePhysicsJobs;

[BurstCompile]
public struct GenerateRaycastSortJobs<T, U> : IJob where T : unmanaged where U : unmanaged, IComparer<T>
{
	[WriteOnly]
	public NativeList<SortJob<T, U>> Results;

	[Unity.Collections.ReadOnly]
	public NativeArray<T> Data;

	[Unity.Collections.ReadOnly]
	public NativeArray<int>.ReadOnly Counts;

	[Unity.Collections.ReadOnly]
	public U Comp;

	public unsafe void Execute()
	{
		if (Counts.Length == 0)
		{
			return;
		}
		int num = Data.Length / Counts.Length;
		for (int i = 0; i < Counts.Length; i++)
		{
			int num2 = Counts[i];
			if (num2 > 1)
			{
				NativeArray<T> subArray = Data.GetSubArray(i * num, num2);
				Results.AddNoResize(new SortJob<T, U>
				{
					Data = (T*)NativeArrayUnsafeUtility.GetUnsafeBufferPointerWithoutChecks(subArray),
					Length = subArray.Length,
					Comp = Comp
				});
			}
		}
	}
}
