using System;
using System.Collections;
using System.Collections.Generic;
using Facepunch;
using UnityEngine;

namespace Rust.Ai.Gen2.Nav;

public static class GeoUtils
{
	public static void MergeByDistance(List<Vector3> vertices, List<int> triangles, float mergeDistance)
	{
		if (mergeDistance <= 0f)
		{
			return;
		}
		float num = mergeDistance * mergeDistance;
		int count = vertices.Count;
		using PooledList<int> pooledList = Pool.Get<PooledList<int>>();
		for (int i = 0; i < count; i++)
		{
			pooledList.Add(i);
		}
		for (int j = 0; j < count; j++)
		{
			if (pooledList[j] != j)
			{
				continue;
			}
			Vector3 vector = vertices[j];
			for (int k = j + 1; k < count; k++)
			{
				if (pooledList[k] == k)
				{
					Vector3 vector2 = vertices[k];
					if ((vector - vector2).sqrMagnitude <= num)
					{
						pooledList[k] = j;
					}
				}
			}
		}
		using PooledList<Vector3> pooledList2 = Pool.Get<PooledList<Vector3>>();
		using PooledList<int> pooledList3 = Pool.Get<PooledList<int>>();
		for (int l = 0; l < count; l++)
		{
			if (pooledList[l] == l)
			{
				pooledList3.Add(pooledList2.Count);
				pooledList2.Add(vertices[l]);
			}
			else
			{
				pooledList3.Add(pooledList3[pooledList[l]]);
			}
		}
		for (int m = 0; m < triangles.Count; m++)
		{
			triangles[m] = pooledList3[triangles[m]];
		}
		vertices.Clear();
		vertices.AddRange(pooledList2);
	}

	public static void DeleteTrianglesOutsideWorldAABB(Bounds worldAabb, List<Vector3> vertices, List<int> triangles)
	{
		using PooledList<int> pooledList = Pool.Get<PooledList<int>>();
		GetTriangleIndicesNotOverlappingBounds(worldAabb, vertices, triangles, pooledList);
		DeleteTrianglesAndCompact2(vertices, triangles, pooledList);
	}

	private static void GetTriangleIndicesNotOverlappingBounds(Bounds aaBB, List<Vector3> vertices, List<int> triangles, List<int> triangleIndices)
	{
		triangleIndices.Clear();
		int num = triangles.Count / 3;
		for (int i = 0; i < num; i++)
		{
			int index = triangles[i * 3];
			int index2 = triangles[i * 3 + 1];
			int index3 = triangles[i * 3 + 2];
			Vector3 point = vertices[index];
			Vector3 point2 = vertices[index2];
			Vector3 point3 = vertices[index3];
			if (!aaBB.Contains(point) && !aaBB.Contains(point2) && !aaBB.Contains(point3))
			{
				triangleIndices.Add(i);
			}
		}
	}

	private static void DeleteTrianglesAndCompact(List<Vector3> vertices, List<int> triangles, List<int> triangleIndicesToDelete)
	{
		if (triangles.Count == 0 || triangleIndicesToDelete == null || triangleIndicesToDelete.Count == 0)
		{
			return;
		}
		int num = triangles.Count / 3;
		BitArray bitArray = new BitArray(num);
		triangleIndicesToDelete.Sort();
		int num2 = -1;
		for (int i = 0; i < triangleIndicesToDelete.Count; i++)
		{
			int num3 = triangleIndicesToDelete[i];
			if ((uint)num3 >= (uint)num)
			{
				throw new ArgumentOutOfRangeException("triangleIndicesToDelete", $"Triangle {num3} is out of range 0..{num - 1}");
			}
			if (num3 != num2)
			{
				bitArray[num3] = true;
			}
			num2 = num3;
		}
		int num4 = 0;
		foreach (bool item in bitArray)
		{
			if (item)
			{
				num4++;
			}
		}
		if (num4 == num)
		{
			triangles.Clear();
			vertices.Clear();
			return;
		}
		using PooledList<bool> pooledList = Pool.Get<PooledList<bool>>();
		for (int j = 0; j < vertices.Count; j++)
		{
			pooledList.Add(item: false);
		}
		int num5 = 0;
		for (int k = 0; k < num; k++)
		{
			if (!bitArray[k])
			{
				int num6 = k * 3;
				int num7 = triangles[num6];
				int num8 = triangles[num6 + 1];
				int num9 = triangles[num6 + 2];
				if ((uint)num7 >= (uint)vertices.Count || (uint)num8 >= (uint)vertices.Count || (uint)num9 >= (uint)vertices.Count)
				{
					throw new IndexOutOfRangeException($"Triangle {k} has an index out of range for vertices.Count={vertices.Count}");
				}
				pooledList[num7] = true;
				pooledList[num8] = true;
				pooledList[num9] = true;
				int num10 = num5 * 3;
				if (num10 != num6)
				{
					triangles[num10] = num7;
					triangles[num10 + 1] = num8;
					triangles[num10 + 2] = num9;
				}
				num5++;
			}
		}
		int num11 = num5 * 3;
		if (num11 < triangles.Count)
		{
			triangles.RemoveRange(num11, triangles.Count - num11);
		}
		if (triangles.Count == 0)
		{
			vertices.Clear();
			return;
		}
		using PooledList<int> pooledList2 = Pool.Get<PooledList<int>>();
		for (int l = pooledList2.Count; l < vertices.Count; l++)
		{
			pooledList2.Add(-1);
		}
		using PooledList<Vector3> pooledList3 = Pool.Get<PooledList<Vector3>>();
		int num12 = 0;
		for (int m = 0; m < vertices.Count; m++)
		{
			if (pooledList[m])
			{
				pooledList2[m] = num12++;
				pooledList3.Add(vertices[m]);
			}
		}
		for (int n = 0; n < triangles.Count; n++)
		{
			int index = triangles[n];
			int num13 = pooledList2[index];
			if (num13 < 0)
			{
				throw new InvalidOperationException("Found a triangle referencing a removed vertex.");
			}
			triangles[n] = num13;
		}
		vertices.Clear();
		vertices.AddRange(pooledList3);
	}

	private static void DeleteTrianglesAndCompact2(List<Vector3> vertices, List<int> triangles, List<int> triangleIndicesToDelete)
	{
		triangleIndicesToDelete.Sort();
		using PooledList<int> pooledList = Pool.Get<PooledList<int>>();
		int num = 0;
		int num2 = triangles.Count / 3;
		for (int i = 0; i < num2; i++)
		{
			if (num < triangleIndicesToDelete.Count && triangleIndicesToDelete[num] == i)
			{
				num++;
				continue;
			}
			int num3 = i * 3;
			pooledList.Add(triangles[num3]);
			pooledList.Add(triangles[num3 + 1]);
			pooledList.Add(triangles[num3 + 2]);
		}
		triangles.Clear();
		triangles.AddRange(pooledList);
		if (triangles.Count == 0)
		{
			vertices.Clear();
			return;
		}
		using PooledList<bool> pooledList2 = Pool.Get<PooledList<bool>>();
		for (int j = 0; j < vertices.Count; j++)
		{
			pooledList2.Add(item: false);
		}
		for (int k = 0; k < triangles.Count; k++)
		{
			int num4 = triangles[k];
			if ((uint)num4 >= (uint)vertices.Count)
			{
				throw new IndexOutOfRangeException($"Triangle index {num4} out of range for vertices.Count={vertices.Count}");
			}
			pooledList2[num4] = true;
		}
		using PooledList<int> pooledList3 = Pool.Get<PooledList<int>>();
		for (int l = 0; l < vertices.Count; l++)
		{
			pooledList3.Add(-1);
		}
		using PooledList<Vector3> pooledList4 = Pool.Get<PooledList<Vector3>>();
		int m = 0;
		int num5 = 0;
		for (; m < vertices.Count; m++)
		{
			if (pooledList2[m])
			{
				pooledList3[m] = num5++;
				pooledList4.Add(vertices[m]);
			}
		}
		for (int n = 0; n < triangles.Count; n++)
		{
			int index = triangles[n];
			int num6 = pooledList3[index];
			if (num6 < 0)
			{
				throw new InvalidOperationException("Found a triangle referencing a removed vertex.");
			}
			triangles[n] = num6;
		}
		vertices.Clear();
		vertices.AddRange(pooledList4);
	}

	public static bool TriangleIntersectsAABB(Bounds box, Vector3 a, Vector3 b, Vector3 c)
	{
		Vector3 center = box.center;
		Vector3 extents = box.extents;
		Vector3 vector = a - center;
		Vector3 vector2 = b - center;
		Vector3 vector3 = c - center;
		if (!AabbOverlap(vector, vector2, vector3, extents))
		{
			return false;
		}
		Vector3 vector4 = vector2 - vector;
		Vector3 vector5 = vector3 - vector2;
		Vector3 edge = vector - vector3;
		if (!OverlapOnAxis(vector, vector2, vector3, new Vector3(1f, 0f, 0f), extents))
		{
			return false;
		}
		if (!OverlapOnAxis(vector, vector2, vector3, new Vector3(0f, 1f, 0f), extents))
		{
			return false;
		}
		if (!OverlapOnAxis(vector, vector2, vector3, new Vector3(0f, 0f, 1f), extents))
		{
			return false;
		}
		if (!PlaneBoxOverlap(Vector3.Cross(vector4, vector5), vector, extents))
		{
			return false;
		}
		if (!TestEdgeAxes(vector4, extents, vector, vector2, vector3))
		{
			return false;
		}
		if (!TestEdgeAxes(vector5, extents, vector, vector2, vector3))
		{
			return false;
		}
		if (!TestEdgeAxes(edge, extents, vector, vector2, vector3))
		{
			return false;
		}
		return true;
	}

	private static bool AabbOverlap(Vector3 v0, Vector3 v1, Vector3 v2, Vector3 ext)
	{
		float num = Mathf.Min(v0.x, Mathf.Min(v1.x, v2.x));
		float num2 = Mathf.Max(v0.x, Mathf.Max(v1.x, v2.x));
		float num3 = Mathf.Min(v0.y, Mathf.Min(v1.y, v2.y));
		float num4 = Mathf.Max(v0.y, Mathf.Max(v1.y, v2.y));
		float num5 = Mathf.Min(v0.z, Mathf.Min(v1.z, v2.z));
		float num6 = Mathf.Max(v0.z, Mathf.Max(v1.z, v2.z));
		if (num2 < 0f - ext.x || num > ext.x)
		{
			return false;
		}
		if (num4 < 0f - ext.y || num3 > ext.y)
		{
			return false;
		}
		if (num6 < 0f - ext.z || num5 > ext.z)
		{
			return false;
		}
		return true;
	}

	private static bool TestEdgeAxes(Vector3 edge, Vector3 ext, Vector3 v0, Vector3 v1, Vector3 v2)
	{
		Vector3[] array = new Vector3[3]
		{
			new Vector3(0f, 0f - edge.z, edge.y),
			new Vector3(edge.z, 0f, 0f - edge.x),
			new Vector3(0f - edge.y, edge.x, 0f)
		};
		for (int i = 0; i < 3; i++)
		{
			Vector3 axis = array[i];
			if (!(axis.sqrMagnitude < 1E-06f) && !OverlapOnAxis(v0, v1, v2, axis, ext))
			{
				return false;
			}
		}
		return true;
	}

	private static bool OverlapOnAxis(Vector3 v0, Vector3 v1, Vector3 v2, Vector3 axis, Vector3 ext)
	{
		float a = Vector3.Dot(v0, axis);
		float a2 = Vector3.Dot(v1, axis);
		float b = Vector3.Dot(v2, axis);
		float num = Mathf.Min(a, Mathf.Min(a2, b));
		float num2 = Mathf.Max(a, Mathf.Max(a2, b));
		Vector3 vector = new Vector3(Mathf.Abs(axis.x), Mathf.Abs(axis.y), Mathf.Abs(axis.z));
		float num3 = ext.x * vector.x + ext.y * vector.y + ext.z * vector.z;
		if (!(num > num3))
		{
			return !(num2 < 0f - num3);
		}
		return false;
	}

	private static bool PlaneBoxOverlap(Vector3 n, Vector3 v0, Vector3 ext)
	{
		Vector3 vector = new Vector3(Mathf.Abs(n.x), Mathf.Abs(n.y), Mathf.Abs(n.z));
		float num = ext.x * vector.x + ext.y * vector.y + ext.z * vector.z;
		return Mathf.Abs(Vector3.Dot(n, v0)) <= num;
	}
}
