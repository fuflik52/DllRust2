using Facepunch.MarchingCubes;
using Unity.Burst;
using Unity.Jobs;
using Unity.Mathematics;

[BurstCompile]
internal struct AddAndBlurSphereJob : IJob
{
	public Point3DGrid Grid;

	public int3 Origin;

	public int R;

	public void Execute()
	{
		int num = R * R;
		for (int i = -R; i <= R; i++)
		{
			for (int j = -R; j <= R; j++)
			{
				for (int k = -R; k <= R; k++)
				{
					int3 int5 = new int3(i, j, k);
					int3 int6 = Origin + int5;
					if (!(math.distancesq(int6, Origin) > (float)num) && Grid.InBoundsNotTouching(int6))
					{
						Grid[int6] = true;
					}
				}
			}
		}
		for (int l = -R; l <= R; l++)
		{
			for (int m = -R; m <= R; m++)
			{
				for (int n = -R; n <= R; n++)
				{
					int3 int7 = new int3(l, m, n);
					int3 int8 = Origin + int7;
					if (math.distancesq(int8, Origin) > (float)num || !Grid.InBoundsNotTouching(int8))
					{
						continue;
					}
					float num2 = 0f;
					int num3 = 0;
					for (int num4 = -1; num4 <= 1; num4++)
					{
						for (int num5 = -1; num5 <= 1; num5++)
						{
							for (int num6 = -1; num6 <= 1; num6++)
							{
								if (num4 != 0 || num5 != 0 || num6 != 0)
								{
									int3 int9 = int8 + new int3(num4, num5, num6);
									if (Grid.InBounds(int9))
									{
										num2 += Grid.Sample(int9);
										num3++;
									}
								}
							}
						}
					}
					Grid[int8] = num2 / (float)num3 > 0.5f;
				}
			}
		}
	}
}
