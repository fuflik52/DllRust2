using Facepunch.Rust;
using UnityEngine;

public class ItemModCookable : ItemMod
{
	[ItemSelector]
	public ItemDefinition becomeOnCooked;

	public float cookTime = 30f;

	public int amountOfBecome = 1;

	public int lowTemp;

	public int highTemp;

	public bool setCookingFlag;

	public void OnValidate()
	{
		if (amountOfBecome < 1)
		{
			amountOfBecome = 1;
		}
		if (becomeOnCooked == null)
		{
			Debug.LogWarning("[ItemModCookable] becomeOnCooked is unset! [" + base.name + "]", base.gameObject);
		}
	}

	public bool CanBeCookedByAtTemperature(float temperature)
	{
		if (temperature > (float)lowTemp)
		{
			return temperature < (float)highTemp;
		}
		return false;
	}

	private void CycleCooking(Item item, float delta)
	{
		using (TimeWarning.New("ItemModCookable:CycleCooking"))
		{
			if (!CanBeCookedByAtTemperature(item.temperature) || item.cookTimeLeft < 0f)
			{
				if (setCookingFlag && item.HasFlag(Item.Flag.Cooking))
				{
					item.SetFlag(Item.Flag.Cooking, b: false);
					item.MarkDirty();
				}
				return;
			}
			if (setCookingFlag && !item.HasFlag(Item.Flag.Cooking))
			{
				item.SetFlag(Item.Flag.Cooking, b: true);
				item.MarkDirty();
			}
			int num = Mathf.FloorToInt(item.cookTimeLeft / 5f);
			item.cookTimeLeft -= delta;
			if (item.cookTimeLeft > 0f)
			{
				int num2 = Mathf.FloorToInt(item.cookTimeLeft / 5f);
				if (num != num2)
				{
					item.MarkDirty();
				}
				return;
			}
			float num3 = item.cookTimeLeft * -1f;
			int a = 1 + Mathf.FloorToInt(num3 / cookTime);
			item.cookTimeLeft = cookTime - num3 % cookTime;
			BaseOven baseOven = item.GetEntityOwner() as BaseOven;
			a = Mathf.Min(a, item.amount);
			if (item.amount > a)
			{
				item.amount -= a;
				item.MarkDirty();
			}
			else
			{
				item.Remove();
			}
			Analytics.Azure.AddPendingItems(baseOven, item.info.shortname, a, "smelt");
			if (!(becomeOnCooked != null))
			{
				return;
			}
			int num4 = amountOfBecome * a;
			bool flag = false;
			foreach (Item item3 in item.parent.itemList)
			{
				if (becomeOnCooked == item3.info && item3.amount + num4 < becomeOnCooked.stackable)
				{
					item3.amount += num4;
					item3.MarkDirty();
					flag = true;
					break;
				}
			}
			Analytics.Azure.AddPendingItems(baseOven, becomeOnCooked.shortname, num4, "smelt", consumed: false);
			if (item.parent.entityOwner != null && item.parent.entityOwner.net.group.restricted)
			{
				TutorialIsland closestTutorialIsland = TutorialIsland.GetClosestTutorialIsland(item.parent.entityOwner.transform.position, 50f);
				if (closestTutorialIsland != null)
				{
					BasePlayer basePlayer = closestTutorialIsland.ForPlayer.Get(serverside: true);
					if (basePlayer != null)
					{
						basePlayer.ProcessMissionEvent(BaseMission.MissionEventType.COOK, new BaseMission.MissionEventPayload
						{
							IntIdentifier = becomeOnCooked.itemid,
							WorldPosition = item.parent.entityOwner.transform.position,
							NetworkIdentifier = item.parent.entityOwner.net.ID
						}, num4);
					}
				}
			}
			if (flag)
			{
				return;
			}
			Item item2 = ItemManager.Create(becomeOnCooked, num4, 0uL);
			if (item2 != null && !item2.MoveToContainer(item.parent) && !item2.MoveToContainer(item.parent))
			{
				item2.Drop(item.parent.dropPosition, item.parent.dropVelocity);
				if ((bool)item.parent.entityOwner && baseOven != null)
				{
					baseOven.OvenFull();
				}
			}
		}
	}

	public override void OnItemCreated(Item itemcreated)
	{
		itemcreated.cookTimeLeft = cookTime;
		itemcreated.onCycle += CycleCooking;
	}
}
