using System;
using ConVar;
using UnityEngine;

namespace Facepunch.Rust.Profiling;

public static class WorkQueueProfiler
{
	public static bool enabled;

	public static void Serialize(AzureAnalyticsUploader uploader, AnalyticsTable table, int frameIndex, DateTime timestamp)
	{
		if (!enabled)
		{
			return;
		}
		try
		{
			WorkQueueTelemStats workQueueTelemStats = default(WorkQueueTelemStats);
			foreach (ObjectWorkQueue item in ObjectWorkQueue.All)
			{
				workQueueTelemStats.Append(item.Stats);
				if (item.Stats.ProcessedCount != 0)
				{
					EventRecord eventRecord = EventRecord.CSV();
					eventRecord.AddField("", frameIndex).AddField("", timestamp).AddField("", item.Name)
						.AddField("", item.Stats.QueueCount)
						.AddField("", item.Stats.ExecutionTime)
						.AddField("", item.Stats.ProcessedCount)
						.AddField("", Server.server_id)
						.AddField("", item.Stats.BudgetTime);
					if (Analytics.UseV2)
					{
						table.Append(eventRecord);
					}
					else
					{
						uploader.Append(eventRecord);
					}
				}
			}
			foreach (PersistentObjectWorkQueue item2 in PersistentObjectWorkQueue.All)
			{
				workQueueTelemStats.Append(item2.Stats);
				if (item2.Stats.ProcessedCount != 0)
				{
					EventRecord eventRecord2 = EventRecord.CSV();
					eventRecord2.AddField("", frameIndex).AddField("", timestamp).AddField("", item2.Name)
						.AddField("", item2.Stats.QueueCount)
						.AddField("", item2.Stats.ExecutionTime)
						.AddField("", item2.Stats.ProcessedCount)
						.AddField("", Server.server_id)
						.AddField("", item2.Stats.BudgetTime);
					if (Analytics.UseV2)
					{
						table.Append(eventRecord2);
					}
					else
					{
						uploader.Append(eventRecord2);
					}
				}
			}
			EventRecord eventRecord3 = EventRecord.CSV();
			eventRecord3.AddField("", frameIndex).AddField("", timestamp).AddField("", "Aggregate")
				.AddField("", workQueueTelemStats.QueueCount)
				.AddField("", workQueueTelemStats.ExecutionTime)
				.AddField("", workQueueTelemStats.ProcessedCount)
				.AddField("", Server.server_id)
				.AddField("", workQueueTelemStats.BudgetTime);
			if (Analytics.UseV2)
			{
				table.Append(eventRecord3);
			}
			else
			{
				uploader.Append(eventRecord3);
			}
		}
		catch (Exception ex)
		{
			Debug.LogError("Failed to serialize work queues: " + ex.Message);
		}
	}

	public static void Reset()
	{
	}
}
