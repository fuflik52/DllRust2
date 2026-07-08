using System.Collections.Generic;
using Facepunch;
using UnityEngine;

public class SocketMod_AreaCheck : SocketMod
{
	public Bounds bounds = new Bounds(Vector3.zero, Vector3.one * 0.1f);

	public LayerMask layerMask;

	public bool wantsInside = true;

	public bool ignoreAntiLargeVehicleCheck;

	private Translate.Phrase lastError = new Translate.Phrase();

	protected override Translate.Phrase ErrorPhrase => lastError;

	public static bool IsInArea(Vector3 position, OBB obb, LayerMask layerMask, bool wantsInside = true, bool shouldParent = false, BaseEntity parentEntity = null, BaseEntity ignoredEntity = null)
	{
		List<Collider> obj = Pool.Get<List<Collider>>();
		GamePhysics.OverlapOBB(obb, obj, layerMask.value, QueryTriggerInteraction.UseGlobal);
		if (ignoredEntity != null)
		{
			for (int num = obj.Count - 1; num >= 0; num--)
			{
				BaseEntity baseEntity = GameObjectEx.ToBaseEntity(obj[num]);
				if (!(baseEntity == null))
				{
					if (baseEntity.isServer != ignoredEntity.isServer)
					{
						obj.RemoveAt(num);
					}
					else if (baseEntity == ignoredEntity)
					{
						obj.RemoveAt(num);
					}
				}
			}
		}
		if (shouldParent && wantsInside)
		{
			bool flag = false;
			for (int i = 0; i < obj.Count; i++)
			{
				if (GameObjectEx.ToBaseEntity(obj[i]) == parentEntity)
				{
					flag = true;
					break;
				}
				if (parentEntity is PlayerBoat playerBoat)
				{
					if (playerBoat.WorldSpaceBounds().Contains(position))
					{
						flag = true;
					}
					break;
				}
			}
			if (!flag)
			{
				Pool.FreeUnmanaged(ref obj);
				return false;
			}
		}
		bool result = obj.Count > 0;
		Pool.FreeUnmanaged(ref obj);
		return result;
	}

	public bool DoCheck(Vector3 position, Quaternion rotation, BaseEntity entity = null)
	{
		Vector3 position2 = position + rotation * worldPosition;
		Quaternion rotation2 = rotation * worldRotation;
		return IsInArea(position, new OBB(position2, rotation2, bounds), layerMask, wantsInside, shouldParent: false, null, entity) == wantsInside;
	}

	public override bool DoCheck(Construction.Placement place)
	{
		Vector3 position = place.position + place.rotation * worldPosition;
		Quaternion rotation = place.rotation * worldRotation;
		bool flag = IsInArea(position, new OBB(position, rotation, bounds), layerMask, wantsInside, place.shouldParent, (place.transform != null) ? GameObjectEx.ToBaseEntity(place.transform) : null, place.ignoredEntity) == wantsInside;
		if (!flag)
		{
			lastError = ConstructionErrors.NotStableEnough;
			if ((int)layerMask == 2097152 || (int)layerMask == 136314880)
			{
				lastError = (wantsInside ? ConstructionErrors.MustPlaceOnConstruction : ConstructionErrors.CantPlaceOnConstruction);
			}
		}
		else if (!ignoreAntiLargeVehicleCheck && wantsInside && ((int)layerMask & 0x8000000) == 0)
		{
			flag = !GamePhysics.CheckSphere(place.position, 5f, 134217728);
			if (!flag)
			{
				lastError = ConstructionErrors.InvalidAreaVehicleLarge;
			}
		}
		if (flag)
		{
			return true;
		}
		return false;
	}
}
