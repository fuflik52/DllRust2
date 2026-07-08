using Development.Attributes;
using Spatial;
using UnityEngine;

[ResetStaticFields]
public static class SplashableStaticGrid
{
	private static Grid<BaseEntity> grid = new Grid<BaseEntity>();

	private static ListDictionary<BaseEntity, Vector3> mobilePositions = new ListDictionary<BaseEntity, Vector3>();

	private static TimeSince lastMobileUpdate;

	public static Grid<BaseEntity> Grid => grid;

	public static void UpdateMobileSplashables()
	{
		if ((float)lastMobileUpdate < 1f)
		{
			return;
		}
		using (TimeWarning.New("UpdateMobileSplashables"))
		{
			lastMobileUpdate = 0f;
			float num = 1f;
			for (int i = 0; i < mobilePositions.Keys.Count; i++)
			{
				BaseEntity baseEntity = mobilePositions.Keys[i];
				Vector3 position = baseEntity.transform.position;
				Vector3 v = mobilePositions.Values[i];
				if ((position - v.WithY(position.y)).sqrMagnitude > num)
				{
					grid.Remove(baseEntity);
					grid.Add(baseEntity, position.x, position.z);
				}
			}
		}
	}

	public static void RegisterSplashable(BaseEntity entity)
	{
		Vector3 position = entity.transform.position;
		grid.Add(entity, position.x, position.z);
		bool flag = false;
		BaseEntity rootParentEntity = entity.GetRootParentEntity();
		if (rootParentEntity != null && rootParentEntity.syncPosition)
		{
			flag = true;
		}
		if (flag)
		{
			mobilePositions.Add(entity, position);
		}
	}

	public static void DeregisterSplashable(BaseEntity entity)
	{
		grid.Remove(entity);
		mobilePositions.Remove(entity);
	}
}
