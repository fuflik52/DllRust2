using System.Collections.Generic;
using Facepunch;
using UnityEngine;

public interface IItemContainerEntity : IIdealSlotEntity, ILootableEntity, IInventoryProvider
{
	public struct ContainerSet
	{
		public int ContainerIndex;

		public uint PrefabId;
	}

	public struct ContainerPreserveInfo
	{
		public Dictionary<ContainerSet, List<Item>> storageDict;
	}

	ItemContainer inventory { get; }

	Transform Transform { get; }

	bool DropsLoot { get; }

	float DestroyLootPercent { get; }

	bool DropFloats { get; }

	void DropItems(BaseEntity initiator = null);

	bool PlayerOpenLoot(BasePlayer player, string panelToOpen = "", bool doPositionChecks = true);

	bool ShouldDropItemsIndividually();

	void DropBonusItems(BaseEntity initiator, ItemContainer container);

	Vector3 GetDropPosition();

	void Reskin_Preserve_Container(ref ContainerPreserveInfo preserve, BaseEntity entity, int index)
	{
		if (preserve.storageDict == null)
		{
			preserve.storageDict = Pool.Get<Dictionary<ContainerSet, List<Item>>>();
		}
		ContainerSet key = new ContainerSet
		{
			ContainerIndex = index,
			PrefabId = ((index != -1) ? entity.prefabID : 0u)
		};
		if (preserve.storageDict.ContainsKey(key))
		{
			Debug.LogError("Multiple containers with the same prefab id being added during reskin");
			return;
		}
		preserve.storageDict.Add(key, Pool.Get<List<Item>>());
		foreach (Item item in inventory.itemList)
		{
			preserve.storageDict[key].Add(item);
		}
		foreach (Item item2 in preserve.storageDict[key])
		{
			item2.RemoveFromContainer();
		}
	}

	void Reskin_Restore_Container(ref ContainerPreserveInfo preserve, BaseEntity entity, int index)
	{
		ContainerSet key = new ContainerSet
		{
			ContainerIndex = index,
			PrefabId = ((index != -1) ? entity.prefabID : 0u)
		};
		if (!preserve.storageDict.ContainsKey(key))
		{
			Debug.LogError("Inventory not found in reskin preserve");
		}
		foreach (Item item in preserve.storageDict[key])
		{
			item.MoveToContainer(inventory);
		}
		List<Item> obj = preserve.storageDict[key];
		Pool.FreeUnmanaged(ref obj);
		preserve.storageDict.Remove(key);
		if (CollectionEx.IsEmpty(preserve.storageDict))
		{
			Pool.FreeUnmanaged(ref preserve.storageDict);
		}
	}
}
