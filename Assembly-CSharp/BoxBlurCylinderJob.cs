using Facepunch.MarchingCubes;
using Unity.Burst;
using Unity.Jobs;
using Unity.Mathematics;

[BurstCompile]
public struct BoxBlurCylinderJob : IJob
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
		float r = R * R;
		for (float num = float6.x; num <= float7.x; num += 1f)
		{
			for (float num2 = float6.y; num2 <= float7.y; num2 += 1f)
			{
				for (float num3 = float6.z; num3 <= float7.z; num3 += 1f)
				{
					float3 float9 = math.float3(num, num2, num3);
					int3 int5 = math.int3(float9);
					if (!Grid.InBoundsNotTouching(int5) || !SculptMathUtil.InFlatEndedCapsule(P0, float8, v, r, float9))
					{
						continue;
					}
					float num4 = 0f;
					int num5 = 0;
					for (int i = -1; i <= 1; i++)
					{
						for (int j = -1; j <= 1; j++)
						{
							for (int k = -1; k <= 1; k++)
							{
								if (i != 0 || j != 0 || k != 0)
								{
									int3 int6 = int5 + new int3(i, j, k);
									if (Grid.InBounds(int6))
									{
										num4 += Grid.Sample(int6);
										num5++;
									}
								}
							}
						}
					}
					Grid[int5] = num4 / (float)num5 > 0.5f;
				}
			}
		}
	}
}
