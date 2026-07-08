using GamePhysicsJobs;
using UnityEngine;
using WaterLevelJobs;

internal static class _0024BurstDirectCallInitializer
{
	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
	private static void Initialize()
	{
		BuoyancyBurstUtility.FillPointData_00004E96_0024BurstDirectCall.Initialize();
		BuoyancyForceAccumulationBurst.Compute_00004E98_0024BurstDirectCall.Initialize();
		EnvironmentVolumeMath.CalculateTransformationBoundsBurst_000054C7_0024BurstDirectCall.Initialize();
		EnvironmentVolumeMath.MultiplyPoint3X4_000054C8_0024BurstDirectCall.Initialize();
		EnvironmentVolumeMath.UpdateVolumeTransformationAndBoundsBurst_000054C9_0024BurstDirectCall.Initialize();
		WaterVolumeBurst.TestBurst_0000594A_0024BurstDirectCall.Initialize();
		TerrainWaterFlowMapBurst.GetFlowDirections_0000621F_0024BurstDirectCall.Initialize();
		WaterSystemBurst.GetHeightArray_Burst_0000651B_0024BurstDirectCall.Initialize();
		WaterSystemBurst.ComputeOceanSimHeight_Burst_0000651C_0024BurstDirectCall.Initialize();
		WaterLevelBurst.GetBuoyancyWaterInfoBatched_00007742_0024BurstDirectCall.Initialize();
		WaterLevelBurst.ConstructDeepWaterCommands_00007743_0024BurstDirectCall.Initialize();
		GamePhysicsJobs.Util.FindFreeSlot_00007B82_0024BurstDirectCall.Initialize();
		GamePhysicsJobs.Util.FindFreeSlot_00007B83_0024BurstDirectCall.Initialize();
	}
}
