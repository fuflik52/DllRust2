using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

namespace TerrainHeightMapJobs;

[BurstCompile(FloatMode = FloatMode.Deterministic)]
public struct GetHeightsJob : IJobParallelFor
{
	[WriteOnly]
	public NativeArray<float> Heights;

	public NativeArray<Vector3>.ReadOnly Pos;

	public Bounds DeepSeaBounds;

	public NativeArray<short>.ReadOnly Data;

	public NativeArray<short>.ReadOnly DeepSeaData;

	public Vector3 TerrainPos;

	public float TerrainScale;

	public Vector2 TerrainOneOverSize;

	public int Res;

	public void Execute(int index)
	{
		int num = Res - 1;
		Vector3 min = DeepSeaBounds.min;
		Vector2 vector = new Vector2(1f / DeepSeaBounds.size.x, 1f / DeepSeaBounds.size.z);
		bool num2 = DeepSeaBounds.Contains(Pos[index]);
		Vector3 vector2 = (num2 ? min : TerrainPos);
		Vector2 vector3 = (num2 ? vector : TerrainOneOverSize);
		NativeArray<short>.ReadOnly readOnly = (num2 ? DeepSeaData : Data);
		float num3 = (Pos[index].x - vector2.x) * vector3.x;
		float num4 = (Pos[index].z - vector2.z) * vector3.y;
		float num5 = num3 * (float)num;
		float num6 = num4 * (float)num;
		int num7 = (int)num5;
		int num8 = (int)num6;
		float num9 = num5 - (float)num7;
		float num10 = num6 - (float)num8;
		num7 = ((num7 >= 0) ? num7 : 0);
		num8 = ((num8 >= 0) ? num8 : 0);
		num7 = ((num7 <= num) ? num7 : num);
		num8 = ((num8 <= num) ? num8 : num);
		int num11 = ((num5 < (float)num) ? 1 : 0);
		int num12 = ((num6 < (float)num) ? Res : 0);
		int num13 = num8 * Res + num7;
		int index2 = num13 + num11;
		int num14 = num13 + num12;
		int index3 = num14 + num11;
		float num15 = BitUtility.Short2Float(readOnly[num13]);
		float num16 = BitUtility.Short2Float(readOnly[index2]);
		float num17 = BitUtility.Short2Float(readOnly[num14]);
		float num18 = BitUtility.Short2Float(readOnly[index3]);
		float num19 = (num16 - num15) * num9 + num15;
		float num20 = ((num18 - num17) * num9 + num17 - num19) * num10 + num19;
		Heights[index] = TerrainPos.y + num20 * TerrainScale;
	}
}
