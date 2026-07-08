using Unity.Jobs;

public static class JobHandleExtension
{
	public static bool IsValid(this JobHandle handle)
	{
		return !handle.Equals(default(JobHandle));
	}
}
