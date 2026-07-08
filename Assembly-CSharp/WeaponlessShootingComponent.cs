using ConVar;
using Facepunch;
using Network;
using Rust;
using Rust.Ai.Gen2;
using UnityEngine;

[SoftRequireComponent(typeof(SenseComponent))]
public class WeaponlessShootingComponent : EntityComponent<BaseEntity>
{
	[SerializeField]
	private float bulletSpeed = 200f;

	public Transform muzzleTransform;

	[SerializeField]
	private bool onlyDamageTargetableEntities = true;

	private const float maxRange = 300f;

	public GameObjectRef gunFireEffect;

	[SerializeField]
	private GameObjectRef bulletEffect;

	public BaseEntity LastDamagedEntity { get; private set; }

	public double? LastDamagedTime { get; private set; }

	public override bool OnRpcMessage(BasePlayer player, uint rpc, Message msg)
	{
		using (TimeWarning.New("WeaponlessShootingComponent.OnRpcMessage"))
		{
		}
		return base.OnRpcMessage(player, rpc, msg);
	}

	public bool Shoot(Vector3 origin, Vector3 location, float bulletDamage)
	{
		Vector3 normalized = (location - origin).normalized;
		using PooledList<RaycastHit> pooledList = Facepunch.Pool.Get<PooledList<RaycastHit>>();
		GamePhysics.TraceAll(new Ray(origin, normalized), 0f, pooledList, 300f, 1220225809);
		Vector3? vector = null;
		if (pooledList.Count > 0 && pooledList[0].distance < (location - origin).magnitude - 1f)
		{
			return false;
		}
		for (int i = 0; i < pooledList.Count; i++)
		{
			RaycastHit hit = pooledList[i];
			BaseEntity entity = RaycastHitEx.GetEntity(hit);
			if (entity == null)
			{
				break;
			}
			if (!entity.isServer || entity is Shield || entity == base.baseEntity || entity.EqualNetID(base.baseEntity))
			{
				continue;
			}
			if (BaseNetworkableEx.Is<BaseCombatEntity>(entity, out var castedUnityObject))
			{
				if (onlyDamageTargetableEntities && base.baseEntity.TryGetComponent<SenseComponent>(out var component) && !component.CanTarget(castedUnityObject))
				{
					continue;
				}
				ApplyDamage(castedUnityObject, hit.point, normalized, bulletDamage);
			}
			vector = hit.point;
			if (entity.ShouldBlockProjectiles())
			{
				break;
			}
		}
		Vector3 vector2 = origin + normalized * 300f;
		base.baseEntity.ClientRPC(RpcTarget.NetworkGroup("CL_WeaponlessShot"), vector.HasValue ? vector.Value : vector2);
		return true;
	}

	private void ApplyDamage(BaseCombatEntity entity, Vector3 point, Vector3 normal, float bulletDamage)
	{
		LastDamagedEntity = entity;
		LastDamagedTime = UnityEngine.Time.timeAsDouble;
		if (ConVar.Server.pveBulletDamageMultiplier > 0f)
		{
			HitInfo info = new HitInfo(base.baseEntity, entity, DamageType.Bullet, bulletDamage * ConVar.Server.pveBulletDamageMultiplier, point);
			entity.OnAttacked(info, ignoreShield: false);
		}
		if (BaseNetworkableEx.Is<BasePlayer>(entity, out var _) || BaseNetworkableEx.Is<BaseNpc>(entity, out var _) || BaseNetworkableEx.Is<BaseNPC2>(entity, out var _))
		{
			Effect.server.ImpactEffect(new HitInfo
			{
				HitPositionWorld = point,
				HitNormalWorld = -normal,
				HitMaterial = StringPool.Get("Flesh")
			});
		}
	}
}
