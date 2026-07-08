using Facepunch.Math;
using Network;
using Network.Visibility;
using UnityEngine;

public static class EffectNetwork
{
	public static void Send(Effect effect, EntityNetworkRange networkRange = EntityNetworkRange.Medium)
	{
		if (Net.sv == null || !Net.sv.IsConnected())
		{
			return;
		}
		using (TimeWarning.New("EffectNetwork.Send"))
		{
			Group obj = null;
			if (!string.IsNullOrEmpty(effect.pooledString))
			{
				effect.pooledstringid = StringPool.Get(effect.pooledString);
			}
			if (effect.pooledstringid == 0)
			{
				Debug.Log("String ID is 0 - unknown effect " + effect.pooledString);
				return;
			}
			if (effect.broadcast)
			{
				NetWrite netWrite = Net.sv.StartWrite();
				netWrite.PacketID(Message.Type.Effect);
				effect.WriteToStream(netWrite);
				netWrite.Send(new SendInfo(BaseNetworkable.GlobalNetworkGroup.subscribers));
			}
			else if (effect.targets != null)
			{
				NetWrite netWrite2 = Net.sv.StartWrite();
				netWrite2.PacketID(Message.Type.Effect);
				effect.WriteToStream(netWrite2);
				netWrite2.Send(new SendInfo(effect.targets));
			}
			else
			{
				if (effect.entity.IsValid)
				{
					BaseEntity baseEntity = BaseNetworkable.serverEntities.Find(effect.entity) as BaseEntity;
					if (!baseEntity.IsValid())
					{
						return;
					}
					obj = baseEntity.net.group;
				}
				else
				{
					obj = Net.sv.visibility.GetGroup(effect.worldPos, networkRange);
				}
				if (obj == null)
				{
					return;
				}
				NetWrite netWrite3 = Net.sv.StartWrite();
				netWrite3.PacketID(Message.Type.Effect);
				effect.WriteToStream(netWrite3);
				netWrite3.Send(new SendInfo(obj.subscribers));
			}
			if (PacketProfiler.shouldCaptureDetailedProfiling)
			{
				BaseEntity baseEntity2 = BaseNetworkable.serverEntities.Find(effect.entity) as BaseEntity;
				PacketProfiler.LogDetailedOutbound(Message.Type.Effect, effect.entity, (baseEntity2 != null) ? baseEntity2.PrefabName : null, -1, null, Epoch.Current, server: true);
			}
		}
	}

	public static void Send(Effect effect, Connection target)
	{
		effect.pooledstringid = StringPool.Get(effect.pooledString);
		if (effect.pooledstringid == 0)
		{
			Debug.LogWarning("EffectNetwork.Send - unpooled effect name: " + effect.pooledString);
			return;
		}
		NetWrite netWrite = Net.sv.StartWrite();
		netWrite.PacketID(Message.Type.Effect);
		effect.WriteToStream(netWrite);
		netWrite.Send(new SendInfo(target));
		if (PacketProfiler.shouldCaptureDetailedProfiling)
		{
			BaseEntity baseEntity = BaseNetworkable.serverEntities.Find(effect.entity) as BaseEntity;
			PacketProfiler.LogDetailedOutbound(Message.Type.Effect, effect.entity, (baseEntity != null) ? baseEntity.PrefabName : null, (int)netWrite.Length, null, Epoch.Current, server: true);
		}
	}
}
