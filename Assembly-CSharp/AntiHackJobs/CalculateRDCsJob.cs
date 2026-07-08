using BasePlayerJobs;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;

namespace AntiHackJobs;

[BurstCompile]
public struct CalculateRDCsJob : IJobFor
{
	[NativeDisableParallelForRestriction]
	[WriteOnly]
	public NativeArray<RDC> RDCs;

	public NativeArray<BasePlayer.CachedState>.ReadOnly States;

	public NativeArray<int>.ReadOnly Indices;

	public void Execute(int jobInd)
	{
		int index = Indices[jobInd];
		BasePlayer.CachedState cachedState = States[index];
		float running = (cachedState.IsRunning ? 1 : 0);
		float ducking = ((cachedState.IsDucking || cachedState.IsSwimming) ? 1 : 0);
		float crawling = (cachedState.IsCrawling ? 1 : 0);
		RDCs[index] = new RDC
		{
			Running = running,
			Ducking = ducking,
			Crawling = crawling
		};
	}
}
