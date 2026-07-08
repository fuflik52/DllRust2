using System;
using System.Collections.Generic;
using System.Diagnostics;
using ConVar;
using Facepunch;
using UnityEngine;

namespace Rust.Ai.Gen2.Nav;

public class TileExtractor : MonoBehaviour
{
	public float CellSize = 50f;

	public float MaxBuildingHeight = 10f;

	private UnityEngine.Mesh extractedMesh;

	private static int[] boxVertices = new int[36]
	{
		7, 4, 3, 7, 6, 4, 4, 6, 5, 4,
		5, 0, 4, 5, 1, 4, 1, 0, 5, 6,
		2, 5, 2, 1, 6, 7, 3, 6, 3, 2,
		0, 1, 3, 0, 3, 7
	};

	private void OnDrawGizmos()
	{
		if (!UnityEngine.Application.isPlaying)
		{
			extractedMesh = Extract();
		}
		Gizmos.color = Color.yellow;
		Bounds bounds = GetBounds();
		Gizmos.DrawWireCube(bounds.center, bounds.size);
		if (extractedMesh != null && extractedMesh.vertexCount > 0)
		{
			Gizmos.color = Color.green;
			Gizmos.DrawWireMesh(extractedMesh);
		}
	}

	private Bounds GetBounds()
	{
		float y = TerrainMeta.LowestPoint.y;
		float y2 = TerrainMeta.HighestPoint.y;
		return new Bounds(new Vector3(base.transform.position.x, (y2 + y) * 0.5f, base.transform.position.z), new Vector3(CellSize, y2 - y + MaxBuildingHeight * 2f, CellSize));
	}

	public UnityEngine.Mesh Extract()
	{
		FPNativeList<Vector3> obj = Facepunch.Pool.Get<FPNativeList<Vector3>>();
		FPNativeList<int> obj2 = Facepunch.Pool.Get<FPNativeList<int>>();
		ExtractMeshDataWithinBounds(GetBounds(), obj, obj2);
		UnityEngine.Mesh mesh = new UnityEngine.Mesh();
		mesh.SetVertices(obj.Array);
		mesh.SetTriangles(obj2.Array.ToArray(), 0);
		mesh.RecalculateNormals();
		Facepunch.Pool.Free(ref obj);
		Facepunch.Pool.Free(ref obj2);
		return mesh;
	}

	public static bool ExtractMeshDataWithinBounds(Bounds bounds, FPNativeList<Vector3> vertices, FPNativeList<int> triangles)
	{
		using (TimeWarning.New("RustNavigation.ExtractMeshDataWithinBounds"))
		{
			if (RustNav.enableVerboseLogs)
			{
				RustNavigation.Log($"Starting mesh extraction within bounds: {bounds}");
			}
			Stopwatch stopwatch = Stopwatch.StartNew();
			using (PooledList<Collider> pooledList = Facepunch.Pool.Get<PooledList<Collider>>())
			{
				using (TimeWarning.New("RustNavigation.ExtractMeshDataWithinBounds.OverlapBounds"))
				{
					GamePhysics.OverlapBounds(bounds, pooledList, 1090584833);
				}
				stopwatch.Stop();
				if (RustNav.enableVerboseLogs)
				{
					RustNavigation.Log($"Physics query completed in {(double)stopwatch.ElapsedTicks / (double)Stopwatch.Frequency * 1000.0} ms");
				}
				stopwatch.Restart();
				if (RustNav.enableVerboseLogs)
				{
					RustNavigation.Log($"Found {pooledList.Count} colliders within the specified bounds");
				}
				foreach (Collider item in pooledList)
				{
					ExtractMesh(vertices, triangles, item, bounds);
				}
			}
			bool result = vertices.Count == 0;
			stopwatch.Stop();
			if (RustNav.enableVerboseLogs)
			{
				RustNavigation.Log($"Mesh extraction completed in {(double)stopwatch.ElapsedTicks / (double)Stopwatch.Frequency * 1000.0} ms");
			}
			stopwatch.Restart();
			Bounds bounds2 = new Bounds(TerrainMeta.Center, TerrainMeta.Size);
			if (bounds.Intersects(bounds2))
			{
				ExtractTerrainGeometry((bounds.center - bounds.extents).WithY(0f), Mathf.CeilToInt(bounds.size.x), vertices, triangles);
			}
			stopwatch.Stop();
			if (RustNav.enableVerboseLogs)
			{
				RustNavigation.Log($"Terrain mesh generated in {(double)stopwatch.ElapsedTicks / (double)Stopwatch.Frequency * 1000.0} ms");
			}
			stopwatch.Restart();
			if (RustNav.enableVerboseLogs)
			{
				RustNavigation.Log($"Total extracted triangles: {triangles.Count / 3}");
				RustNavigation.Log($"Total vertices in result: {vertices.Count}");
			}
			return result;
		}
	}

	public static void ExtractMesh(FPNativeList<Vector3> vertices, FPNativeList<int> triangles, Collider collider, Bounds bounds)
	{
		using (TimeWarning.New("ExtractMesh"))
		{
			if (collider == null)
			{
				if (RustNav.enableVerboseLogs)
				{
					RustNavigation.Log("Skipping object - no Collider component found");
				}
				return;
			}
			if (RustNav.enableVerboseLogs)
			{
				RustNavigation.Log("Processing object: " + collider.gameObject.name);
			}
			Transform transform = collider.transform;
			using PooledList<Vector3> pooledList = Facepunch.Pool.Get<PooledList<Vector3>>();
			using PooledList<int> pooledList2 = Facepunch.Pool.Get<PooledList<int>>();
			if (collider is MeshCollider meshCollider)
			{
				if (!meshCollider.sharedMesh.isReadable)
				{
					UnityEngine.Debug.LogWarning("Mesh is not readable: " + meshCollider.sharedMesh.name);
					return;
				}
				meshCollider.sharedMesh.GetVertices(pooledList);
				for (int i = 0; i < meshCollider.sharedMesh.subMeshCount; i++)
				{
					using PooledList<int> pooledList3 = Facepunch.Pool.Get<PooledList<int>>();
					meshCollider.sharedMesh.GetTriangles(pooledList3, i);
					pooledList2.AddRange(pooledList3);
				}
			}
			else if (collider is BoxCollider)
			{
				BoxCollider boxCollider = (BoxCollider)collider;
				CreateBoxMesh(pooledList, pooledList2, boxCollider.center, boxCollider.size);
			}
			else if (collider is SphereCollider)
			{
				SphereCollider sphereCollider = (SphereCollider)collider;
				CreateSphereMesh(pooledList, pooledList2, sphereCollider.center, sphereCollider.radius);
			}
			else
			{
				if (!(collider is CapsuleCollider))
				{
					if (RustNav.enableVerboseLogs)
					{
						RustNavigation.Log($"Unsupported collider type: {collider.GetType()}");
					}
					return;
				}
				CapsuleCollider capsuleCollider = (CapsuleCollider)collider;
				CreateCapsuleMesh(pooledList, pooledList2, capsuleCollider.center, capsuleCollider.radius, capsuleCollider.height, capsuleCollider.direction);
			}
			int num = 0;
			Matrix4x4 localToWorldMatrix = transform.localToWorldMatrix;
			for (int j = 0; j < pooledList.Count; j++)
			{
				pooledList[j] = localToWorldMatrix.MultiplyPoint3x4(pooledList[j]);
			}
			for (int k = 0; k < pooledList2.Count / 3; k++)
			{
				int num2 = k * 3;
				triangles.Add(vertices.Count);
				triangles.Add(vertices.Count + 1);
				triangles.Add(vertices.Count + 2);
				vertices.Add(pooledList[pooledList2[num2]]);
				vertices.Add(pooledList[pooledList2[num2 + 1]]);
				vertices.Add(pooledList[pooledList2[num2 + 2]]);
				num++;
			}
			if (RustNav.enableVerboseLogs)
			{
				RustNavigation.Log($"Extracted {num} triangles from mesh");
			}
		}
	}

	public static void CreateBoxMesh(List<Vector3> vertices, List<int> triangles, Vector3 center, Vector3 size)
	{
		vertices.Clear();
		triangles.Clear();
		vertices.Add(center + new Vector3(0f - size.x, 0f - size.y, 0f - size.z) * 0.5f);
		vertices.Add(center + new Vector3(size.x, 0f - size.y, 0f - size.z) * 0.5f);
		vertices.Add(center + new Vector3(size.x, 0f - size.y, size.z) * 0.5f);
		vertices.Add(center + new Vector3(0f - size.x, 0f - size.y, size.z) * 0.5f);
		vertices.Add(center + new Vector3(0f - size.x, size.y, 0f - size.z) * 0.5f);
		vertices.Add(center + new Vector3(size.x, size.y, 0f - size.z) * 0.5f);
		vertices.Add(center + new Vector3(size.x, size.y, size.z) * 0.5f);
		vertices.Add(center + new Vector3(0f - size.x, size.y, size.z) * 0.5f);
		for (int i = 0; i < boxVertices.Length; i++)
		{
			triangles.Add(boxVertices[i]);
		}
	}

	private static void CreateSphereMesh(List<Vector3> vertices, List<int> triangles, Vector3 center, float radius, int resolution = 16)
	{
		vertices.Clear();
		triangles.Clear();
		for (int i = 0; i <= resolution; i++)
		{
			float f = (float)i * MathF.PI / (float)resolution;
			float num = Mathf.Sin(f);
			float num2 = Mathf.Cos(f);
			for (int j = 0; j <= resolution; j++)
			{
				float f2 = (float)(j * 2) * MathF.PI / (float)resolution;
				float num3 = Mathf.Sin(f2);
				float num4 = Mathf.Cos(f2);
				float x = radius * num * num4;
				float y = radius * num2;
				float z = radius * num * num3;
				vertices.Add(center + new Vector3(x, y, z));
				if (i < resolution && j < resolution)
				{
					int num5 = i * (resolution + 1) + j;
					int num6 = num5 + resolution + 1;
					triangles.Add(num5 + 1);
					triangles.Add(num6);
					triangles.Add(num5);
					triangles.Add(num6 + 1);
					triangles.Add(num6);
					triangles.Add(num5 + 1);
				}
			}
		}
	}

	private static void CreateCapsuleMesh(List<Vector3> vertices, List<int> triangles, Vector3 center, float radius, float height, int direction, int resolution = 16)
	{
		vertices.Clear();
		triangles.Clear();
		if (height < 2f * radius)
		{
			CreateSphereMesh(vertices, triangles, center, radius);
		}
		int num = resolution / 2;
		float num2 = height - 2f * radius;
		for (int i = 0; i < 2; i++)
		{
			float num3 = (float)((i != 0) ? 1 : (-1)) * (num2 * 0.5f);
			for (int j = 0; j <= num; j++)
			{
				float f = MathF.PI / 2f * (float)((i != 0) ? 1 : (-1)) + (float)j * MathF.PI * 0.5f / (float)num * (float)((i == 0) ? 1 : (-1));
				float num4 = Mathf.Sin(f);
				float num5 = Mathf.Cos(f);
				for (int k = 0; k <= resolution; k++)
				{
					float f2 = (float)(k * 2) * MathF.PI / (float)resolution;
					float num6 = Mathf.Sin(f2);
					float num7 = Mathf.Cos(f2);
					float num8 = radius * num7 * num5;
					float num9 = radius * num4 + num3;
					float num10 = radius * num6 * num5;
					vertices.Add(center + direction switch
					{
						1 => new Vector3(num8, num9, num10), 
						0 => new Vector3(num9, num8, num10), 
						_ => new Vector3(num8, num10, num9), 
					});
					if (j < num && k < resolution)
					{
						int num11 = vertices.Count - 1;
						int num12 = num11 + resolution + 1;
						if (i == 0)
						{
							triangles.Add(num11);
							triangles.Add(num12);
							triangles.Add(num11 + 1);
							triangles.Add(num11 + 1);
							triangles.Add(num12);
							triangles.Add(num12 + 1);
						}
						else
						{
							triangles.Add(num11);
							triangles.Add(num11 + 1);
							triangles.Add(num12);
							triangles.Add(num11 + 1);
							triangles.Add(num12 + 1);
							triangles.Add(num12);
						}
					}
				}
			}
		}
		int count = vertices.Count;
		for (int l = 0; l <= resolution; l++)
		{
			float f3 = (float)(l * 2) * MathF.PI / (float)resolution;
			float num13 = Mathf.Sin(f3);
			float num14 = Mathf.Cos(f3);
			for (int m = 0; m <= 1; m++)
			{
				float num15 = ((float)m - 0.5f) * num2;
				float num16 = radius * num14;
				float num17 = radius * num13;
				vertices.Add(center + direction switch
				{
					1 => new Vector3(num16, num15, num17), 
					0 => new Vector3(num15, num16, num17), 
					_ => new Vector3(num16, num17, num15), 
				});
				if (l < resolution && m == 0)
				{
					int num18 = count + l * 2;
					int num19 = num18 + 2;
					triangles.Add(num18);
					triangles.Add(num18 + 1);
					triangles.Add(num19);
					triangles.Add(num18 + 1);
					triangles.Add(num19 + 1);
					triangles.Add(num19);
				}
			}
		}
	}

	public static void ExtractTerrainGeometry(Vector3 topLeftCorner, int tileSize, FPNativeList<Vector3> vertices, FPNativeList<int> triangles)
	{
		using PooledList<int> pooledList = Facepunch.Pool.Get<PooledList<int>>();
		Vector3 vector = new Vector3(topLeftCorner.x, 0f, topLeftCorner.z);
		TerrainHeightMap heightMap = TerrainMeta.HeightMap;
		TerrainAlphaMap alphaMap = TerrainMeta.AlphaMap;
		int num = 0;
		for (int i = 0; i <= tileSize; i++)
		{
			int num2 = 0;
			while (num2 <= tileSize)
			{
				Vector3 vector2 = vector + new Vector3(num2, 0f, i);
				float height = heightMap.GetHeight(vector2);
				if (height < -1f)
				{
					pooledList.Add(-1);
				}
				else if (alphaMap.GetAlpha(vector2) < 0.1f)
				{
					pooledList.Add(-1);
				}
				else
				{
					vector2.y = height;
					pooledList.Add(vertices.Count);
					vertices.Add(vector2);
				}
				num2++;
				num++;
			}
		}
		int num3 = 0;
		int num4 = 0;
		while (num4 < tileSize)
		{
			int num5 = 0;
			while (num5 < tileSize)
			{
				int num6 = pooledList[num3];
				int num7 = pooledList[num3 + tileSize + 1];
				int num8 = pooledList[num3 + 1];
				int num9 = pooledList[num3 + 1];
				int num10 = pooledList[num3 + tileSize + 1];
				int num11 = pooledList[num3 + tileSize + 2];
				if (num6 != -1 && num7 != -1 && num8 != -1)
				{
					triangles.Add(num6);
					triangles.Add(num7);
					triangles.Add(num8);
				}
				if (num9 != -1 && num10 != -1 && num11 != -1)
				{
					triangles.Add(num9);
					triangles.Add(num10);
					triangles.Add(num11);
				}
				num5++;
				num3++;
			}
			num4++;
			num3++;
		}
	}

	public static void ExtractTerrainGeometry2(Vector3 topLeftCorner, int tileSize, List<Vector3> vertices, List<int> triangles)
	{
		using PooledList<int> pooledList = Facepunch.Pool.Get<PooledList<int>>();
		Vector3 vector = new Vector3(topLeftCorner.x, 0f, topLeftCorner.z);
		TerrainHeightMap heightMap = TerrainMeta.HeightMap;
		TerrainAlphaMap alphaMap = TerrainMeta.AlphaMap;
		int num = 0;
		for (int i = 0; i <= tileSize; i++)
		{
			int num2 = 0;
			while (num2 <= tileSize)
			{
				Vector3 vector2 = vector + new Vector3(num2, 0f, i);
				float height = heightMap.GetHeight(vector2);
				if (height < -1f)
				{
					pooledList.Add(-1);
				}
				else if (alphaMap.GetAlpha(vector2) < 0.1f)
				{
					pooledList.Add(-1);
				}
				else
				{
					vector2.y = height;
					pooledList.Add(vertices.Count);
					vertices.Add(vector2);
				}
				num2++;
				num++;
			}
		}
		int num3 = 0;
		int num4 = 0;
		while (num4 < tileSize)
		{
			int num5 = 0;
			while (num5 < tileSize)
			{
				int num6 = pooledList[num3];
				int num7 = pooledList[num3 + tileSize + 1];
				int num8 = pooledList[num3 + 1];
				int num9 = pooledList[num3 + 1];
				int num10 = pooledList[num3 + tileSize + 1];
				int num11 = pooledList[num3 + tileSize + 2];
				if (num6 != -1 && num7 != -1 && num8 != -1)
				{
					triangles.Add(num6);
					triangles.Add(num7);
					triangles.Add(num8);
				}
				if (num9 != -1 && num10 != -1 && num11 != -1)
				{
					triangles.Add(num9);
					triangles.Add(num10);
					triangles.Add(num11);
				}
				num5++;
				num3++;
			}
			num4++;
			num3++;
		}
	}

	public static void ExtractTerrainGeometry3(FPNativeList<Vector3> vertices, FPNativeList<int> triangles, UnityEngine.Terrain terrain, Bounds bounds, int gridResolution = 4)
	{
		using (TimeWarning.New("ExtractTerrainGeometry3"))
		{
			if (RustNav.enableVerboseLogs)
			{
				RustNavigation.Log("Processing terrain: " + terrain.name);
			}
			TerrainData terrainData = terrain.terrainData;
			Vector3 position = terrain.transform.position;
			Bounds bounds2 = new Bounds(position + terrainData.size / 2f, terrainData.size);
			Bounds bounds3 = default(Bounds);
			bounds3.SetMinMax(Vector3.Max(bounds2.min + new Vector3(0.0001f, 0f, 0.0001f), bounds.min), Vector3.Min(bounds2.max, bounds.max));
			Vector3 vector = terrain.transform.InverseTransformPoint(bounds3.min);
			Vector3 vector2 = terrain.transform.InverseTransformPoint(bounds3.max);
			int num = Mathf.FloorToInt(vector.x / (float)gridResolution);
			int num2 = Mathf.FloorToInt(vector.z / (float)gridResolution);
			int num3 = Mathf.CeilToInt(vector2.x / (float)gridResolution);
			int num4 = Mathf.CeilToInt(vector2.z / (float)gridResolution);
			int num5 = 0;
			for (int i = num; i < num3; i++)
			{
				for (int j = num2; j < num4; j++)
				{
					Vector3 terrainVertex = GetTerrainVertex(i, j, terrain, gridResolution);
					Vector3 terrainVertex2 = GetTerrainVertex(i + 1, j, terrain, gridResolution);
					Vector3 terrainVertex3 = GetTerrainVertex(i, j + 1, terrain, gridResolution);
					Vector3 terrainVertex4 = GetTerrainVertex(i + 1, j + 1, terrain, gridResolution);
					if (bounds3.Contains(terrainVertex) || bounds3.Contains(terrainVertex2) || bounds3.Contains(terrainVertex3) || bounds3.Contains(terrainVertex4))
					{
						AddTriangle(vertices, triangles, terrainVertex, terrainVertex2, terrainVertex3);
						num5++;
						AddTriangle(vertices, triangles, terrainVertex2, terrainVertex4, terrainVertex3);
						num5++;
					}
				}
			}
			if (RustNav.enableVerboseLogs)
			{
				RustNavigation.Log($"Extracted {num5} triangles from terrain");
			}
		}
	}

	private static Vector3 GetTerrainVertex(int x, int z, UnityEngine.Terrain terrain, float gridResolution)
	{
		using (TimeWarning.New("GetTerrainVertex"))
		{
			Vector3 vector = terrain.transform.TransformPoint(new Vector3((float)x * gridResolution, 0f, (float)z * gridResolution));
			float value = terrain.SampleHeight(vector);
			value = Mathf.Clamp(value, 0.0001f, terrain.terrainData.size.y - 0.0001f);
			vector.y = value + terrain.transform.position.y;
			return vector;
		}
	}

	private static void AddTriangle(FPNativeList<Vector3> vertices, FPNativeList<int> triangles, Vector3 v1, Vector3 v2, Vector3 v3)
	{
		int count = vertices.Count;
		vertices.Add(v1);
		vertices.Add(v2);
		vertices.Add(v3);
		triangles.Add(count + 2);
		triangles.Add(count + 1);
		triangles.Add(count);
	}
}
