using UnityEngine;

public class RadialSpawnPoint : BaseSpawnPoint
{
	[Header("Position Settings")]
	[Tooltip("Circle to spawn within")]
	[SerializeField]
	public float radius = 10f;

	[SerializeField]
	private bool randomYAxisOffsetEnabled;

	[SerializeField]
	private float yAxisOffsetMin;

	[SerializeField]
	private float yAxisOffsetMax;

	[Header("Random Rotation Settings")]
	[SerializeField]
	private bool xRotationEnabled;

	[Range(-180f, 180f)]
	[SerializeField]
	private float xRotationMin = -180f;

	[SerializeField]
	[Range(-180f, 180f)]
	private float xRotationMax = 180f;

	[SerializeField]
	private bool yRotationEnabled = true;

	[Range(-180f, 180f)]
	[SerializeField]
	private float yRotationMin = -180f;

	[SerializeField]
	[Range(-180f, 180f)]
	private float yRotationMax = 180f;

	[SerializeField]
	private bool zRotationEnabled;

	[SerializeField]
	[Range(-180f, 180f)]
	private float zRotationMin = -180f;

	[SerializeField]
	[Range(-180f, 180f)]
	private float zRotationMax = 180f;

	public Quaternion GetRandomRotation()
	{
		return Quaternion.Euler(xRotationEnabled ? Random.Range(xRotationMin, xRotationMax) : 0f, yRotationEnabled ? Random.Range(yRotationMin, yRotationMax) : 0f, zRotationEnabled ? Random.Range(zRotationMin, zRotationMax) : 0f);
	}

	public override void GetLocation(out Vector3 pos, out Quaternion rot)
	{
		Vector2 vector = Random.insideUnitCircle * radius;
		pos = base.transform.position + new Vector3(vector.x, 0f, vector.y);
		rot = GetRandomRotation();
		DropToGround(ref pos, ref rot);
		if (randomYAxisOffsetEnabled)
		{
			pos.y += Random.Range(yAxisOffsetMin, yAxisOffsetMax);
		}
	}

	public override bool HasPlayersIntersecting()
	{
		return BaseNetworkable.HasCloseConnections(base.transform.position, radius + playerCheckMargin);
	}

	public override void ObjectSpawned(SpawnPointInstance instance)
	{
	}

	public override void ObjectRetired(SpawnPointInstance instance)
	{
	}
}
