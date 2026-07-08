using Facepunch.MarchingCubes;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

[BurstCompile]
public struct CarveAndBlurCylinderJob : IJob
{
	public Point3DGrid Grid;

	public float3 P0;

	public float3 P1;

	public float R;

	public void Execute()
	{
		float3 float5 = math.float3(R);
		float3 float6 = math.min(P0, P1) - float5;
		float3 float7 = math.max(P0, P1) + float5;
		float3 float8 = P1 - P0;
		float v = math.dot(float8, float8);
		float num = R * R;
		NativeList<int3> nativeList = new NativeList<int3>((int)num, Allocator.Temp);
		for (float num2 = float6.x; num2 <= float7.x; num2 += 1f)
		{
			for (float num3 = float6.y; num3 <= float7.y; num3 += 1f)
			{
				for (float num4 = float6.z; num4 <= float7.z; num4 += 1f)
				{
					float3 float9 = math.float3(num2, num3, num4);
					int3 value = math.int3(float9);
					if (Grid.InBounds(value) && SculptMathUtil.InFlatEndedCapsule(P0, float8, v, num, float9))
					{
						Grid[value] = false;
						nativeList.Add(in value);
					}
				}
			}
		}
		NativeArray<int3> nativeArray = nativeList.AsArray();
		int length = nativeList.Length;
		for (int i = 0; i < length; i++)
		{
			int3 int5 = nativeArray[i];
			if (!Grid.InBoundsNotTouching(int5))
			{
				continue;
			}
			float num5 = 0f;
			int num6 = 0;
			for (int j = -1; j <= 1; j++)
			{
				for (int k = -1; k <= 1; k++)
				{
					for (int l = -1; l <= 1; l++)
					{
						if (j != 0 || k != 0 || l != 0)
						{
							int3 int6 = int5 + new int3(j, k, l);
							if (Grid.InBounds(int6))
							{
								num5 += Grid.Sample(int6);
								num6++;
							}
						}
					}
				}
			}
			Grid[int5] = num5 / (float)num6 > 0.5f;
		}
	}
}
