using System;
using ConVar;
using Oxide.Core;
using UnityEngine;

public class LootFill : BaseMonoBehaviour, IServerComponent
{
	[Header("Loot")]
	public StorageContainer StorageContainer;

	public LootSpawn LootDefinition;

	public int MaxDefinitionsToSpawn;

	public LootContainer.LootSpawnSlot[] LootSpawnSlots;

	public void FillLoot()
	{
		Invoke(DelayFill, 5f);
	}

	private void DelayFill()
	{
		if (StorageContainer == null || Interface.CallHook("OnLootSpawn", this) != null)
		{
			return;
		}
		if (LootSpawnSlots.Length != 0)
		{
			LootContainer.LootSpawnSlot[] lootSpawnSlots = LootSpawnSlots;
			for (int i = 0; i < lootSpawnSlots.Length; i++)
			{
				LootContainer.LootSpawnSlot lootSpawnSlot = lootSpawnSlots[i];
				if (lootSpawnSlot.eras != null && lootSpawnSlot.eras.Length != 0 && Array.IndexOf(lootSpawnSlot.eras, Server.Era) == -1)
				{
					continue;
				}
				for (int j = 0; j < lootSpawnSlot.numberToSpawn; j++)
				{
					if (UnityEngine.Random.Range(0f, 1f) <= lootSpawnSlot.probability)
					{
						lootSpawnSlot.definition.SpawnIntoContainer(StorageContainer.inventory);
					}
				}
			}
		}
		else if (LootDefinition != null)
		{
			for (int k = 0; k < MaxDefinitionsToSpawn; k++)
			{
				LootDefinition.SpawnIntoContainer(StorageContainer.inventory);
			}
		}
	}
}
