using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Facepunch;
using UnityEngine;

[CreateAssetMenu(menuName = "Rust/Missions/WorldPositionGenerator")]
public class WorldPositionGenerator : ScriptableObject
{
	private struct InputValuesIdentifierData(Vector3 origin, float minDist, float maxDist) : IEquatable<InputValuesIdentifierData>
	{
		public Vector3 origin = origin;

		public float minDist = minDist;

		public float maxDist = maxDist;

		public bool Equals(InputValuesIdentifierData other)
		{
			if (origin == other.origin && Mathf.Approximately(minDist, other.minDist))
			{
				return Mathf.Approximately(maxDist, other.maxDist);
			}
			return false;
		}

		public override bool Equals(object obj)
		{
			if (obj is InputValuesIdentifierData other)
			{
				return Equals(other);
			}
			return false;
		}

		public override int GetHashCode()
		{
			return HashCode.Combine(origin, minDist, maxDist);
		}
	}

	private class PreprocessedData
	{
		public ByteQuadtree.Element[] preprocessedPotentialElements;

		public int invalidIdx;
	}

	public SpawnFilter Filter = new SpawnFilter();

	public float FilterCutoff;

	public bool aboveWater;

	public float MaxSlopeRadius;

	public float MaxSlopeDegrees = 90f;

	public float CheckSphereRadius;

	public LayerMask CheckSphereMask;

	private Vector3 _origin;

	private Vector3 _area;

	private ByteQuadtree _quadtree;

	private ByteQuadtree.Element[] _potentialQuadtreeElements;

	private Dictionary<ByteQuadtree.Element, Rect> _quadtreeElementToRectMap = new Dictionary<ByteQuadtree.Element, Rect>();

	private Dictionary<InputValuesIdentifierData, PreprocessedData> _processedValuesCache = new Dictionary<InputValuesIdentifierData, PreprocessedData>();

	private bool isInitialized;

	public bool TrySample(Vector3 origin, float minDist, float maxDist, float minDist_2x, float maxDist_2x, out Vector3 position)
	{
		ByteQuadtree.Element[] potentialElementsToUse;
		Rect inclusion;
		Rect exclusion;
		BufferList<Rect> blockedRects;
		int elementsToCheckCount;
		int frontIdx;
		int endIdx;
		using (TimeWarning.New("WorldPositionGenerator.TrySample"))
		{
			position = Vector3.zero;
			if (!isInitialized)
			{
				PrecalculatePositions();
			}
			int num = _potentialQuadtreeElements.Length;
			bool flag = false;
			int num2 = num;
			if (_processedValuesCache.TryGetValue(new InputValuesIdentifierData(origin, minDist, maxDist), out var value))
			{
				potentialElementsToUse = value.preprocessedPotentialElements;
				num2 = value.invalidIdx;
			}
			else
			{
				potentialElementsToUse = new ByteQuadtree.Element[num];
				Array.Copy(_potentialQuadtreeElements, potentialElementsToUse, num);
				flag = true;
			}
			inclusion = new Rect(origin.x - maxDist, origin.z - maxDist, maxDist_2x, maxDist_2x);
			exclusion = new Rect(origin.x - minDist, origin.z - minDist, minDist_2x, minDist_2x);
			blockedRects = Pool.Get<BufferList<Rect>>();
			foreach (ListHashSet<Vector3> value3 in BaseMission.blockedPoints.Values)
			{
				for (int i = 0; i < value3.Count; i++)
				{
					Vector3 vector = value3[i];
					Rect element = new Rect(vector.x - 10f, vector.z - 10f, 20f, 20f);
					blockedRects.Add(element);
				}
			}
			bool result = false;
			elementsToCheckCount = num2;
			frontIdx = 0;
			endIdx = num2;
			while (elementsToCheckCount > 0)
			{
				int num3 = UnityEngine.Random.Range(frontIdx, endIdx);
				ByteQuadtree.Element element2 = potentialElementsToUse[num3];
				Rect rect = _quadtreeElementToRectMap[element2];
				if (!PassesBoundaryChecks(rect))
				{
					DiscardCandidate_End(element2, num3);
					continue;
				}
				if (IsCandidateValid(rect, out var foundPosition))
				{
					result = true;
					position = foundPosition;
					break;
				}
				DiscardCandidate_Front(element2, num3);
			}
			if (flag)
			{
				PreprocessedData value2 = new PreprocessedData
				{
					preprocessedPotentialElements = potentialElementsToUse,
					invalidIdx = endIdx
				};
				_processedValuesCache.Add(new InputValuesIdentifierData(origin, minDist, maxDist), value2);
				if (_processedValuesCache.Count > 16)
				{
					Debug.LogWarning(string.Format("{0} {1} added a new preprocessed values cache for input values origin: {2}, minDist: {3}, maxDist: {4} bringing total number of preprocessed value instances to {5}. ", "WorldPositionGenerator", base.name, origin, minDist, maxDist, _processedValuesCache.Count) + "This means that either this server either has many potential origin points for this WorldPositionGenerator, or the origin points are moving.");
				}
			}
			else
			{
				value.invalidIdx = endIdx;
			}
			Pool.FreeUnmanaged(ref blockedRects);
			return result;
		}
		void DiscardCandidate_End(ByteQuadtree.Element candidate, int candidateIdx)
		{
			endIdx--;
			ByteQuadtree.Element element3 = potentialElementsToUse[endIdx];
			potentialElementsToUse[candidateIdx] = element3;
			potentialElementsToUse[endIdx] = candidate;
			elementsToCheckCount--;
		}
		void DiscardCandidate_Front(ByteQuadtree.Element candidate, int candidateIdx)
		{
			ByteQuadtree.Element element3 = potentialElementsToUse[frontIdx];
			potentialElementsToUse[candidateIdx] = element3;
			potentialElementsToUse[frontIdx] = candidate;
			frontIdx++;
			elementsToCheckCount--;
		}
		bool IsCandidateValid(Rect rect3, out Vector3 reference)
		{
			using (TimeWarning.New("WorldPositionGenerator.IsCandidateValid"))
			{
				reference = Vector3.zero;
				if (blockedRects.Count > 0)
				{
					for (int j = 0; j < blockedRects.Count; j++)
					{
						Rect rect2 = blockedRects[j];
						if (rect2.Contains(rect3.min) && rect2.Contains(rect3.max))
						{
							return false;
						}
					}
				}
				if (CheckSphereRadius <= float.Epsilon)
				{
					reference = (rect3.min + rect3.size * new Vector2(UnityEngine.Random.value, UnityEngine.Random.value)).XZ3D();
				}
				else
				{
					Vector3 vector2 = rect3.center.XZ3D();
					vector2.y = TerrainMeta.HeightMap.GetHeight(vector2);
					if (Physics.CheckSphere(vector2, CheckSphereRadius, CheckSphereMask.value))
					{
						return false;
					}
					reference = vector2;
				}
				reference = reference.WithY(aboveWater ? WaterLevel.GetWaterOrTerrainSurface(reference, waves: false, volumes: false) : TerrainMeta.HeightMap.GetHeight(reference));
				return BaseMission.PositionGenerator.TryAlignToGround(reference, out reference);
			}
		}
		bool PassesBoundaryChecks(Rect elementRect)
		{
			using (TimeWarning.New("WorldPositionGenerator.PassesBoundaryChecks"))
			{
				if (!elementRect.Overlaps(inclusion))
				{
					return false;
				}
				if (exclusion.Contains(elementRect.min) && exclusion.Contains(elementRect.max))
				{
					return false;
				}
				return true;
			}
		}
	}

	public void PrecalculatePositions()
	{
		if (isInitialized)
		{
			return;
		}
		using (TimeWarning.New("WorldPositionGenerator.PrecalculatePositions"))
		{
			int res = Mathf.NextPowerOfTwo((int)((float)World.Size * 0.25f));
			byte[] map = new byte[res * res];
			Parallel.For(0, res, delegate(int z)
			{
				for (int i = 0; i < res; i++)
				{
					float normX = ((float)i + 0.5f) / (float)res;
					float normZ = ((float)z + 0.5f) / (float)res;
					float factor = Filter.GetFactor(normX, normZ);
					if (factor > 0f && MaxSlopeRadius > 0f)
					{
						TerrainMeta.HeightMap.ForEach(normX, normZ, MaxSlopeRadius / (float)res, delegate(int slopeX, int slopeZ)
						{
							if (TerrainMeta.HeightMap.GetSlope(slopeX, slopeZ) > MaxSlopeDegrees)
							{
								factor = 0f;
							}
						});
					}
					map[z * res + i] = (byte)((factor >= FilterCutoff) ? (255f * factor) : 0f);
				}
			});
			_origin = TerrainMeta.Position;
			_area = TerrainMeta.Size;
			_quadtree = new ByteQuadtree();
			_quadtree.UpdateValues(map);
			List<ByteQuadtree.Element> obj = Pool.Get<List<ByteQuadtree.Element>>();
			obj.Add(_quadtree.Root);
			List<ByteQuadtree.Element> obj2 = Pool.Get<List<ByteQuadtree.Element>>();
			for (int num = 0; num < obj.Count; num++)
			{
				ByteQuadtree.Element element = obj[num];
				if (element.IsLeaf)
				{
					if (element.Value != 0)
					{
						_quadtreeElementToRectMap.Add(element, GetElementRect(element));
						obj2.Add(element);
					}
					continue;
				}
				obj.RemoveUnordered(num);
				num--;
				if (element.Value != 0)
				{
					obj.Add(element.Child1);
					obj.Add(element.Child2);
					obj.Add(element.Child3);
					obj.Add(element.Child4);
				}
			}
			_potentialQuadtreeElements = obj2.ToArray();
			Pool.FreeUnmanaged(ref obj);
			Pool.FreeUnmanaged(ref obj2);
			isInitialized = true;
		}
	}

	private Rect GetElementRect(ByteQuadtree.Element element)
	{
		int num = 1 << element.Depth;
		float num2 = 1f / (float)num;
		Vector2 vector = element.Coords * num2;
		return new Rect(_origin.x + vector.x * _area.x, _origin.z + vector.y * _area.z, _area.x * num2, _area.z * num2);
	}
}
