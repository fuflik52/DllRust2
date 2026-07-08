using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace CompanionServer.Cameras;

public struct RaycastRaySetupJob : IJobParallelFor
{
	public float2 res;

	public float2 halfRes;

	public float aspectRatio;

	public float worldHeight;

	public float3 cameraPos;

	public quaternion cameraRot;

	public float nearPlane;

	public float farPlane;

	public int layerMask;

	public int sampleOffset;

	[Unity.Collections.ReadOnly]
	public NativeArray<int2> samplePositions;

	[WriteOnly]
	[NativeMatchesParallelForLength]
	public NativeArray<RaycastCommand> raycastCommands;

	public void Execute(int index)
	{
		int num;
		for (num = sampleOffset + index; num >= samplePositions.Length; num -= samplePositions.Length)
		{
		}
		float2 float5 = (samplePositions[num] - halfRes) / res;
		float3 float6 = math.mul(v: new float3(float5.x * worldHeight * aspectRatio, float5.y * worldHeight, 1f), q: cameraRot);
		float3 float7 = cameraPos + float6 * nearPlane;
		raycastCommands[index] = new RaycastCommand(float7, float6, farPlane, layerMask);
	}
}
