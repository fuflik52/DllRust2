using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Facepunch;
using Rust.Water5;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;
using UtilityJobs;
using WaterLevelJobs;

public static class WaterLevel
{
	public struct WaterInfo
	{
		[MarshalAs(UnmanagedType.U1)]
		public bool isValid;

		public float currentDepth;

		public float overallDepth;

		public float surfaceLevel;

		public float terrainHeight;

		[MarshalAs(UnmanagedType.U1)]
		public bool artificalWater;

		public int topology;

		public static bool ApproxEquals(in WaterInfo left, in WaterInfo right, float epsilon = 1E-05f)
		{
			float num = left.currentDepth - right.currentDepth;
			float num2 = left.overallDepth - right.overallDepth;
			float num3 = left.surfaceLevel - right.surfaceLevel;
			float num4 = left.terrainHeight - right.terrainHeight;
			float num5 = epsilon * epsilon;
			if (left.isValid == right.isValid && num * num < num5 && num2 * num2 < num5 && num3 * num3 < num5 && num4 * num4 < num5 && left.artificalWater == right.artificalWater)
			{
				return left.topology == right.topology;
			}
			return false;
		}
	}

	public const float InvalidWaterHeight = -1000f;

	private static NativeReference<int> CounterRef;

	private static NativeReference<int> DeepCounterRef;

	private static NativeArray<Vector3> Centers;

	private static NativeArray<float> WaterHeights;

	private static NativeArray<float> TerrainHeights;

	private static NativeArray<int> Indices;

	private static NativeArray<int> DeepIndices;

	private static NativeArray<bool> GetIgnoreResults;

	private static NativeArray<Vector3> GetIgnoreHeadStarts;

	private static NativeArray<float> GetIgnoreHeadRadii;

	private static NativeArray<Vector2> UVs;

	private static NativeArray<int> Topologies;

	private static NativeArray<float> ShoreDists;

	private static NativeArray<float> WaveHeights;

	private static NativeArray<float> WaterLevels;

	public static float Factor(Vector3 start, Vector3 end, float radius, bool waves, bool volumes, BaseEntity forEntity = null)
	{
		using (TimeWarning.New("WaterLevel.Factor"))
		{
			return Factor(GetWaterInfo(start, end, radius, waves, volumes, forEntity), start, end, radius);
		}
	}

	public static float Factor(in WaterInfo info, Vector3 start, Vector3 end, float radius)
	{
		if (!info.isValid)
		{
			return 0f;
		}
		return Mathf.InverseLerp(Mathf.Min(start.y, end.y) - radius, Mathf.Max(start.y, end.y) + radius, info.surfaceLevel);
	}

	public static float Factor(Bounds bounds, bool waves, bool volumes, BaseEntity forEntity = null)
	{
		using (TimeWarning.New("WaterLevel.Factor"))
		{
			if (bounds.size == Vector3.zero)
			{
				bounds.size = new Vector3(0.1f, 0.1f, 0.1f);
			}
			WaterInfo waterInfo = GetWaterInfo(bounds, waves, volumes, forEntity);
			return waterInfo.isValid ? Mathf.InverseLerp(bounds.min.y, bounds.max.y, waterInfo.surfaceLevel) : 0f;
		}
	}

	public static float Factor(in WaterInfo info, Bounds bounds)
	{
		if (bounds.size == Vector3.zero)
		{
			bounds.size = new Vector3(0.1f, 0.1f, 0.1f);
		}
		if (!info.isValid)
		{
			return 0f;
		}
		return Mathf.InverseLerp(bounds.min.y, bounds.max.y, info.surfaceLevel);
	}

	public static bool Test(Vector3 pos, bool waves, bool volumes, BaseEntity forEntity = null)
	{
		using (TimeWarning.New("WaterLevel.Test"))
		{
			return GetWaterInfo(pos, waves, volumes, forEntity).isValid;
		}
	}

	public static bool Test(in WaterInfo info, bool volumes, Vector3 pos, BaseEntity forEntity = null)
	{
		bool flag = pos.y >= info.terrainHeight - 1f && pos.y <= info.surfaceLevel;
		if (!flag && volumes)
		{
			flag = GetWaterInfoFromVolumes(pos, forEntity).isValid;
		}
		return flag;
	}

	public static (float, float) GetWaterAndTerrainSurface(Vector3 pos, bool waves, bool volumes, BaseEntity forEntity = null)
	{
		using (TimeWarning.New("WaterLevel.GetWaterDepth"))
		{
			WaterInfo waterInfo = GetWaterInfo(pos, waves, volumes, forEntity);
			return (waterInfo.surfaceLevel, waterInfo.terrainHeight);
		}
	}

	public static float GetWaterOrTerrainSurface(Vector3 pos, bool waves, bool volumes, BaseEntity forEntity = null)
	{
		using (TimeWarning.New("WaterLevel.GetWaterDepth"))
		{
			WaterInfo waterInfo = GetWaterInfo(pos, waves, volumes, forEntity);
			return Mathf.Max(waterInfo.surfaceLevel, waterInfo.terrainHeight);
		}
	}

	public static float GetWaterSurface(Vector3 pos, bool waves, bool volumes, BaseEntity forEntity = null)
	{
		using (TimeWarning.New("WaterLevel.GetWaterDepth"))
		{
			return GetWaterInfo(pos, waves, volumes, forEntity).surfaceLevel;
		}
	}

	public static float GetWaterDepth(Vector3 pos, bool waves, bool volumes, BaseEntity forEntity = null)
	{
		using (TimeWarning.New("WaterLevel.GetWaterDepth"))
		{
			return GetWaterInfo(pos, waves, volumes, forEntity).currentDepth;
		}
	}

	public static float GetOverallWaterDepth(Vector3 pos, bool waves, bool volumes, BaseEntity forEntity = null)
	{
		using (TimeWarning.New("WaterLevel.GetOverallWaterDepth"))
		{
			return GetWaterInfo(pos, waves, volumes, forEntity).overallDepth;
		}
	}

	public static Vector3 GetWaterFlowDirection(Vector3 worldPosition)
	{
		if (TerrainMeta.WaterFlowMap == null)
		{
			return Vector3.zero;
		}
		return TerrainMeta.WaterFlowMap.GetFlowDirection(worldPosition);
	}

	public static Vector3 GetWaterNormal(Vector3 pos)
	{
		return Vector3.up;
	}

	public static WaterInfo GetBuoyancyWaterInfo(Vector3 pos, Vector2 posUV, float terrainHeight, float waterHeight, bool doDeepwaterChecks, BaseEntity forEntity)
	{
		using (TimeWarning.New("WaterLevel.GetWaterInfo"))
		{
			WaterInfo result = default(WaterInfo);
			if (pos.y > waterHeight)
			{
				return GetWaterInfoFromVolumes(pos, forEntity);
			}
			bool flag = pos.y < terrainHeight - 1f;
			if (flag)
			{
				return GetWaterInfoFromVolumes(pos, forEntity);
			}
			bool flag2 = doDeepwaterChecks && (pos.y < waterHeight - 10f || (TerrainMeta.OutOfBounds(pos) && !DeepSeaManager.IsInsideDeepSea(pos)));
			int num = (TerrainMeta.TopologyMap ? TerrainMeta.TopologyMap.GetTopologyFast(posUV) : 0);
			if ((flag || flag2 || (num & 0x3C180) == 0) && (bool)WaterSystem.Collision && WaterSystem.Collision.GetIgnore(pos))
			{
				return result;
			}
			if (flag2 && Physics.Raycast(pos, Vector3.up, out var hitInfo, 5f, 16, QueryTriggerInteraction.Collide))
			{
				waterHeight = Mathf.Min(waterHeight, hitInfo.collider.bounds.max.y);
			}
			result.isValid = true;
			result.currentDepth = Mathf.Max(0f, waterHeight - pos.y);
			result.overallDepth = Mathf.Max(0f, waterHeight - terrainHeight);
			result.surfaceLevel = waterHeight;
			result.terrainHeight = terrainHeight;
			result.topology = num;
			return result;
		}
	}

	public static WaterInfo GetWaterInfo(Vector3 pos, bool waves, bool volumes, BaseEntity forEntity = null)
	{
		using (TimeWarning.New("WaterLevel.GetWaterInfo"))
		{
			WaterInfo result = default(WaterInfo);
			float num = GetWaterLevel(pos, waves);
			float num2 = (((bool)TerrainMeta.HeightMap && TerrainMeta.HeightMap.isInitialized) ? TerrainMeta.HeightMap.GetHeight(pos) : 0f);
			result.isValid = true;
			if (pos.y > num)
			{
				result.isValid = false;
			}
			else if (pos.y < num2 - 1f)
			{
				result.isValid = false;
			}
			bool flag = false;
			if (!result.isValid && volumes)
			{
				result = GetWaterInfoFromVolumes(pos, forEntity);
				if (result.isValid)
				{
					flag = true;
					num = result.surfaceLevel;
				}
			}
			if (result.isValid && (bool)WaterSystem.Collision && WaterSystem.Collision.GetIgnore(pos))
			{
				result.isValid = false;
				num = -1000f;
			}
			result.currentDepth = Mathf.Max(0f, num - pos.y);
			if (!flag)
			{
				result.overallDepth = Mathf.Max(0f, num - num2);
			}
			result.surfaceLevel = num;
			result.terrainHeight = num2;
			return result;
		}
	}

	public static WaterInfo GetWaterInfo(Bounds bounds, bool waves, bool volumes, BaseEntity forEntity = null)
	{
		using (TimeWarning.New("WaterLevel.GetWaterInfo"))
		{
			WaterInfo result = default(WaterInfo);
			float num = GetWaterLevel(bounds.center, waves);
			float num2 = (TerrainMeta.HeightMap ? TerrainMeta.HeightMap.GetHeight(bounds.center) : 0f);
			result.isValid = true;
			if (bounds.min.y > num)
			{
				result.isValid = false;
			}
			else if (bounds.max.y < num2 - 1f)
			{
				result.isValid = false;
			}
			if (!result.isValid && volumes)
			{
				result = GetWaterInfoFromVolumes(bounds, forEntity);
				if (result.isValid)
				{
					num = result.surfaceLevel;
				}
			}
			if (result.isValid && (bool)WaterSystem.Collision && WaterSystem.Collision.GetIgnore(bounds))
			{
				result.isValid = false;
				num = -1000f;
			}
			result.currentDepth = Mathf.Max(0f, num - bounds.min.y);
			result.overallDepth = Mathf.Max(0f, num - num2);
			result.surfaceLevel = num;
			result.terrainHeight = num2;
			return result;
		}
	}

	public static void InitInternalState(int initCap)
	{
		DisposeInternalState();
		CounterRef = new NativeReference<int>(Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
		DeepCounterRef = new NativeReference<int>(Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
		Centers = new NativeArray<Vector3>(initCap, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
		WaterHeights = new NativeArray<float>(initCap, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
		TerrainHeights = new NativeArray<float>(initCap, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
		Indices = new NativeArray<int>(initCap, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
		DeepIndices = new NativeArray<int>(initCap, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
		GetIgnoreResults = new NativeArray<bool>(initCap, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
		GetIgnoreHeadStarts = new NativeArray<Vector3>(initCap, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
		GetIgnoreHeadRadii = new NativeArray<float>(initCap, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
		UVs = new NativeArray<Vector2>(initCap, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
		Topologies = new NativeArray<int>(initCap, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
		ShoreDists = new NativeArray<float>(initCap, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
		WaveHeights = new NativeArray<float>(initCap, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
		WaterLevels = new NativeArray<float>(initCap, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
	}

	public static void DisposeInternalState()
	{
		NativeReferenceEx.SafeDispose(ref CounterRef);
		NativeReferenceEx.SafeDispose(ref DeepCounterRef);
		NativeArrayEx.SafeDispose(ref Centers);
		NativeArrayEx.SafeDispose(ref WaterHeights);
		NativeArrayEx.SafeDispose(ref TerrainHeights);
		NativeArrayEx.SafeDispose(ref Indices);
		NativeArrayEx.SafeDispose(ref DeepIndices);
		NativeArrayEx.SafeDispose(ref GetIgnoreResults);
		NativeArrayEx.SafeDispose(ref GetIgnoreHeadStarts);
		NativeArrayEx.SafeDispose(ref GetIgnoreHeadRadii);
		NativeArrayEx.SafeDispose(ref UVs);
		NativeArrayEx.SafeDispose(ref Topologies);
		NativeArrayEx.SafeDispose(ref ShoreDists);
		NativeArrayEx.SafeDispose(ref WaveHeights);
		NativeArrayEx.SafeDispose(ref WaterLevels);
	}

	public static void GetWaterInfos(NativeArray<Vector3>.ReadOnly poses, bool waves, bool volumes, ReadOnlySpan<BaseEntity> entities, NativeArray<WaterInfo> results)
	{
		using (TimeWarning.New("GetWaterInfos"))
		{
			using NativeList<int> values = new NativeList<int>(poses.Length, Allocator.TempJob);
			GenerateAscSeqListJob jobData = new GenerateAscSeqListJob
			{
				Values = values,
				Start = 0,
				Step = 1,
				Count = poses.Length
			};
			IJobExtensions.RunByRef(ref jobData);
			FillJob<WaterInfo> jobData2 = new FillJob<WaterInfo>
			{
				Values = results,
				Value = new WaterInfo
				{
					isValid = true
				}
			};
			IJobExtensions.RunByRef(ref jobData2);
			using NativeArray<bool> useVolumeDepths = new NativeArray<bool>(poses.Length, Allocator.TempJob);
			NativeArrayEx.Expand(ref WaterHeights, poses.Length, NativeArrayOptions.UninitializedMemory, copyContents: false);
			GetWaterLevels(poses, values.AsReadOnly(), waves, WaterHeights);
			NativeArrayEx.Expand(ref TerrainHeights, poses.Length, NativeArrayOptions.UninitializedMemory, copyContents: false);
			TerrainMeta.HeightMap?.GetHeightsIndirect(poses, values.AsReadOnly(), TerrainHeights);
			InitialValidateSimpleInfoJobIndirect jobData3 = new InitialValidateSimpleInfoJobIndirect
			{
				Results = results,
				Poses = poses,
				WaterHeights = WaterHeights.AsReadOnly(),
				TerrainHeights = TerrainHeights.AsReadOnly(),
				Indices = values.AsReadOnly()
			};
			IJobExtensions.RunByRef(ref jobData3);
			if (volumes)
			{
				using (TimeWarning.New("WaterTestFromVolumes"))
				{
					GatherInvalidInfosJobIndirect jobData4 = new GatherInvalidInfosJobIndirect
					{
						InvalidIndices = Indices,
						InvalidIndexCount = CounterRef,
						Infos = results.AsReadOnly(),
						Indices = values.AsReadOnly()
					};
					IJobExtensions.RunByRef(ref jobData4);
					int value = CounterRef.Value;
					if (value > 0)
					{
						NativeArray<int> source = Indices.GetSubArray(0, value);
						BaseEntity.WaterTestFromVolumesIndirect(entities, poses, source, results);
						UpdateWaterHeightsWithVolumesJobIndirect jobData5 = new UpdateWaterHeightsWithVolumesJobIndirect
						{
							WaterHeights = WaterHeights,
							UseVolumeDepths = useVolumeDepths,
							Infos = results,
							Indices = source
						};
						IJobExtensions.RunByRef(ref jobData5);
					}
				}
			}
			if ((bool)WaterSystem.Collision)
			{
				GatherValidInfosJobIndirect jobData6 = new GatherValidInfosJobIndirect
				{
					ValidIndices = Indices,
					ValidIndexCount = CounterRef,
					Infos = results.AsReadOnly(),
					Indices = values.AsReadOnly()
				};
				IJobExtensions.RunByRef(ref jobData6);
				int value2 = CounterRef.Value;
				if (value2 > 0)
				{
					using (TimeWarning.New("WaterSystem.Collision.Entity"))
					{
						using NativeArray<float> values2 = new NativeArray<float>(poses.Length, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);
						FillJob<float> jobData7 = new FillJob<float>
						{
							Values = values2,
							Value = 0.01f
						};
						IJobExtensions.RunByRef(ref jobData7);
						NativeArray<int> subArray = Indices.GetSubArray(0, value2);
						NativeArrayEx.Expand(ref GetIgnoreResults, poses.Length, NativeArrayOptions.UninitializedMemory, copyContents: false);
						WaterSystem.Collision.GetIgnoreIndirect(poses, values2.AsReadOnly(), subArray.AsReadOnly(), GetIgnoreResults);
						ResolveIgnoreWaterInfosJob jobData8 = new ResolveIgnoreWaterInfosJob
						{
							Infos = results,
							WaterHeights = WaterHeights,
							Indices = values.AsReadOnly(),
							Results = GetIgnoreResults.AsReadOnly()
						};
						IJobExtensions.RunByRef(ref jobData8);
					}
				}
			}
			ResolveWaterInfosSimpleJobIndirect jobData9 = new ResolveWaterInfosSimpleJobIndirect
			{
				Infos = results,
				Poses = poses,
				WaterHeights = WaterHeights.AsReadOnly(),
				TerrainHeights = TerrainHeights.AsReadOnly(),
				UseVolumeDepths = useVolumeDepths.AsReadOnly(),
				Indices = values.AsReadOnly()
			};
			IJobExtensions.RunByRef(ref jobData9);
		}
	}

	public static void GetWaterInfos(NativeArray<Vector3>.ReadOnly starts, NativeArray<Vector3>.ReadOnly ends, NativeArray<float>.ReadOnly radii, ReadOnlySpan<BaseEntity> entities, NativeArray<int>.ReadOnly indices, bool waves, bool volumes, NativeArray<WaterInfo> results)
	{
		using (TimeWarning.New("GetWaterInfos"))
		{
			NativeArrayEx.Expand(ref Centers, starts.Length, NativeArrayOptions.UninitializedMemory, copyContents: false);
			CalcCenterJobIndirect jobData = new CalcCenterJobIndirect
			{
				Results = Centers,
				Starts = starts,
				Ends = ends,
				Indices = indices
			};
			IJobExtensions.RunByRef(ref jobData);
			NativeArrayEx.Expand(ref WaterHeights, starts.Length, NativeArrayOptions.UninitializedMemory, copyContents: false);
			GetWaterLevels(Centers.AsReadOnly(), indices, waves, WaterHeights);
			NativeArrayEx.Expand(ref TerrainHeights, starts.Length, NativeArrayOptions.UninitializedMemory, copyContents: false);
			TerrainMeta.HeightMap?.GetHeightsIndirect(Centers.AsReadOnly(), indices, TerrainHeights);
			NativeArrayEx.Expand(ref Indices, starts.Length, NativeArrayOptions.UninitializedMemory, copyContents: false);
			InitialValidateInfoJobIndirect jobData2 = new InitialValidateInfoJobIndirect
			{
				Results = results,
				Starts = starts,
				Ends = ends,
				Radii = radii,
				WaterHeights = WaterHeights.AsReadOnly(),
				TerrainHeights = TerrainHeights.AsReadOnly(),
				Indices = indices
			};
			IJobExtensions.RunByRef(ref jobData2);
			if (volumes)
			{
				using (TimeWarning.New("WaterTestFromVolumes"))
				{
					GatherInvalidInfosJobIndirect jobData3 = new GatherInvalidInfosJobIndirect
					{
						InvalidIndices = Indices,
						InvalidIndexCount = CounterRef,
						Infos = results.AsReadOnly(),
						Indices = indices
					};
					IJobExtensions.RunByRef(ref jobData3);
					int value = CounterRef.Value;
					if (value > 0)
					{
						NativeArray<int> source = Indices.GetSubArray(0, value);
						BaseEntity.WaterTestFromVolumesIndirect(entities, starts, ends, radii, source, results);
						UpdateWaterHeightsJobIndirect jobData4 = new UpdateWaterHeightsJobIndirect
						{
							WaterHeights = WaterHeights,
							Infos = results,
							Indices = source
						};
						IJobExtensions.RunByRef(ref jobData4);
					}
				}
			}
			if ((bool)WaterSystem.Collision)
			{
				using (TimeWarning.New("WaterSystem.Collision"))
				{
					GatherValidInfosJobIndirect jobData5 = new GatherValidInfosJobIndirect
					{
						ValidIndices = Indices,
						ValidIndexCount = CounterRef,
						Infos = results.AsReadOnly(),
						Indices = indices
					};
					IJobExtensions.RunByRef(ref jobData5);
					int value2 = CounterRef.Value;
					if (value2 > 0)
					{
						using (TimeWarning.New("WaterSystem.Collision.Entity"))
						{
							NativeArray<int> subArray = Indices.GetSubArray(0, value2);
							NativeArrayEx.Expand(ref GetIgnoreResults, starts.Length, NativeArrayOptions.UninitializedMemory, copyContents: false);
							WaterSystem.Collision.GetIgnoreIndirect(starts, ends, radii, subArray.AsReadOnly(), GetIgnoreResults);
							NativeArrayEx.Expand(ref GetIgnoreHeadStarts, starts.Length, NativeArrayOptions.UninitializedMemory, copyContents: false);
							NativeArrayEx.Expand(ref GetIgnoreHeadRadii, starts.Length, NativeArrayOptions.UninitializedMemory, copyContents: false);
							SetupHeadQueryJobIndirect jobData6 = new SetupHeadQueryJobIndirect
							{
								Indices = subArray,
								QueryIndexCount = CounterRef,
								QueryStarts = GetIgnoreHeadStarts,
								QueryRadii = GetIgnoreHeadRadii,
								ValidInfos = GetIgnoreResults.AsReadOnly(),
								Starts = starts,
								Ends = ends,
								Radii = radii
							};
							IJobExtensions.RunByRef(ref jobData6);
							int value3 = CounterRef.Value;
							if (value3 > 0)
							{
								using (TimeWarning.New("WaterSystem.Collision.Head"))
								{
									NativeArray<int> subArray2 = Indices.GetSubArray(0, value3);
									WaterSystem.Collision.GetIgnoreIndirect(GetIgnoreHeadStarts.AsReadOnly(), GetIgnoreHeadRadii.AsReadOnly(), subArray2.AsReadOnly(), GetIgnoreResults);
									ApplyHeadQueryResultsJobIndirect jobData7 = new ApplyHeadQueryResultsJobIndirect
									{
										WaterHeights = WaterHeights,
										Infos = results,
										Indices = subArray2.AsReadOnly(),
										ValidInfos = GetIgnoreResults.AsReadOnly(),
										Starts = GetIgnoreHeadStarts.AsReadOnly()
									};
									IJobExtensions.RunByRef(ref jobData7);
								}
							}
						}
					}
				}
			}
			ResolveWaterInfosJobIndirect jobData8 = new ResolveWaterInfosJobIndirect
			{
				Infos = results,
				Starts = starts,
				Ends = ends,
				Radii = radii,
				WaterHeights = WaterHeights.AsReadOnly(),
				TerrainHeights = TerrainHeights.AsReadOnly(),
				Indices = indices
			};
			IJobExtensions.RunByRef(ref jobData8);
		}
	}

	public static WaterInfo GetWaterInfo(Vector3 start, Vector3 end, float radius, bool waves, bool volumes, BaseEntity forEntity = null)
	{
		using (TimeWarning.New("WaterLevel.GetWaterInfo"))
		{
			Vector3 vector = (start + end) * 0.5f;
			float num = Mathf.Min(start.y, end.y) - radius;
			float num2 = Mathf.Max(start.y, end.y) + radius;
			float num3 = GetWaterLevel(vector, waves);
			float num4 = (TerrainMeta.HeightMap ? TerrainMeta.HeightMap.GetHeight(vector) : 0f);
			WaterInfo result = InitialValidate(num, num2, num3, num4);
			if (!result.isValid && volumes)
			{
				result = GetWaterInfoFromVolumes(start, end, radius, forEntity);
				if (result.isValid)
				{
					num3 = result.surfaceLevel;
				}
			}
			if (result.isValid && (bool)WaterSystem.Collision && WaterSystem.Collision.GetIgnore(start, end, radius))
			{
				Vector3 pos = vector.WithY(Mathf.Lerp(num, num2, 0.75f));
				if (!WaterSystem.Collision.GetIgnore(pos))
				{
					num3 = Mathf.Min(num3, pos.y);
				}
				else
				{
					result.isValid = false;
					num3 = -1000f;
				}
			}
			result.currentDepth = Mathf.Max(0f, num3 - num);
			result.overallDepth = Mathf.Max(0f, num3 - num4);
			result.surfaceLevel = num3;
			result.terrainHeight = num4;
			return result;
		}
	}

	public static WaterInfo GetWaterInfo(Camera cam, bool waves, bool volumes, BaseEntity forEntity = null)
	{
		using (TimeWarning.New("WaterLevel.GetWaterInfo"))
		{
			waves = waves && WaterSystem.Instance != null;
			float num = WaterSystem.OceanLevel;
			if (waves)
			{
				num += WaterSystem.Instance.GetOceanSimulation(cam.transform.position).MinLevel();
			}
			if (cam.transform.position.y < num - 1f)
			{
				return GetWaterInfo(cam.transform.position, waves, volumes, forEntity);
			}
			return GetWaterInfo(cam.transform.position - Vector3.up, waves, volumes, forEntity);
		}
	}

	public static float GetWaterLevel(Vector3 pos, bool waves)
	{
		waves = waves && WaterSystem.Instance != null;
		float normX = TerrainMeta.NormalizeX(pos.x);
		float normZ = TerrainMeta.NormalizeZ(pos.z);
		float num = (TerrainMeta.WaterMap ? TerrainMeta.WaterMap.GetHeight(pos) : TerrainMeta.Position.y);
		float num2 = WaterSystem.OceanLevel;
		OceanSimulation oceanSimulation = (waves ? WaterSystem.Instance.GetOceanSimulation(pos) : null);
		if (waves)
		{
			num2 += oceanSimulation.MaxLevel();
		}
		if (num < num2 && (!TerrainMeta.TopologyMap || TerrainMeta.TopologyMap.GetTopology(normX, normZ, 384)))
		{
			float num3 = WaterSystem.OceanLevel;
			if (waves)
			{
				num3 += oceanSimulation.GetHeight(pos);
			}
			return Mathf.Max(num, num3);
		}
		return num;
	}

	public static float RaycastWaterColliders(Vector3 pos)
	{
		if (!Physics.Raycast(pos.WithY(TerrainMeta.Max.y), Vector3.down, out var hitInfo, TerrainMeta.Size.y, 16, QueryTriggerInteraction.Collide))
		{
			return WaterSystem.OceanLevel;
		}
		return hitInfo.point.y;
	}

	public static void GetWaterLevels(NativeArray<Vector3>.ReadOnly positions, NativeArray<int>.ReadOnly indices, bool waves, NativeArray<float> heights)
	{
		using (TimeWarning.New("WaterLevels"))
		{
			waves = waves && WaterSystem.Instance != null;
			NativeArrayEx.Expand(ref WaterLevels, positions.Length, NativeArrayOptions.UninitializedMemory, copyContents: false);
			if (waves)
			{
				GatherMaxWaterLevelsJob jobData = new GatherMaxWaterLevelsJob
				{
					WaterLevels = WaterLevels,
					Positions = positions,
					DeepSeaBounds = DeepSeaManager.DeepSeaBounds,
					waterLevelMain = WaterSystem.Instance.GetOceanSimulation(isDeep: false).MaxLevel() + WaterSystem.OceanLevel,
					waterLevelDeep = WaterSystem.Instance.GetOceanSimulation(isDeep: true).MaxLevel() + WaterSystem.OceanLevel
				};
				IJobExtensions.RunByRef(ref jobData);
			}
			else
			{
				FillJob<float> jobData2 = new FillJob<float>
				{
					Value = WaterSystem.OceanLevel,
					Values = WaterLevels
				};
				IJobExtensions.RunByRef(ref jobData2);
			}
			NativeArrayEx.Expand(ref UVs, positions.Length, NativeArrayOptions.UninitializedMemory, copyContents: false);
			NativeArray<Vector2> subArray = UVs.GetSubArray(0, positions.Length);
			ToUVJobIndirect jobData3 = new ToUVJobIndirect
			{
				UV = subArray,
				Pos = positions,
				Indices = indices,
				TerrainPos = TerrainMeta.Position.XZ2D(),
				TerrainOneOverSize = TerrainMeta.OneOverSize.XZ2D()
			};
			IJobExtensions.RunByRef(ref jobData3);
			if ((bool)TerrainMeta.WaterMap)
			{
				TerrainMeta.WaterMap.GetHeightsIndirect(subArray.AsReadOnly(), indices, heights);
			}
			else
			{
				FillJob<float> jobData4 = new FillJob<float>
				{
					Values = heights,
					Value = TerrainMeta.Position.y
				};
				IJobExtensions.RunByRef(ref jobData4);
			}
			NativeArrayEx.Expand(ref Topologies, positions.Length, NativeArrayOptions.UninitializedMemory, copyContents: false);
			NativeArray<int> subArray2 = Topologies.GetSubArray(0, positions.Length);
			if ((bool)TerrainMeta.TopologyMap)
			{
				TerrainMeta.TopologyMap.GetTopologiesIndirect(subArray.AsReadOnly(), indices, subArray2);
			}
			else
			{
				FillJob<int> jobData5 = new FillJob<int>
				{
					Values = subArray2,
					Value = 384
				};
				IJobExtensions.RunByRef(ref jobData5);
			}
			if (!waves)
			{
				ApplyMaxHeightsJobIndirect jobData6 = new ApplyMaxHeightsJobIndirect
				{
					Heights = heights,
					Topologies = subArray2.AsReadOnly(),
					Indices = indices,
					WaterLevels = WaterLevels.AsReadOnly(),
					OceanLevel = WaterSystem.OceanLevel
				};
				IJobExtensions.RunByRef(ref jobData6);
				return;
			}
			NativeArrayEx.Expand(ref Indices, positions.Length, NativeArrayOptions.UninitializedMemory, copyContents: false);
			NativeArrayEx.Expand(ref DeepIndices, positions.Length, NativeArrayOptions.UninitializedMemory, copyContents: false);
			GatherWavesIndicesJobIndirect jobData7 = new GatherWavesIndicesJobIndirect
			{
				WaveIndices = Indices,
				WaveIndexCount = CounterRef,
				DeepWaveIndices = DeepIndices,
				DeepWaveIndexCount = DeepCounterRef,
				Positions = positions,
				Topologies = subArray2.AsReadOnly(),
				Heights = heights.AsReadOnly(),
				Indices = indices,
				WaterLevels = WaterLevels.AsReadOnly(),
				deepSeaBounds = DeepSeaManager.DeepSeaBounds
			};
			IJobExtensions.RunByRef(ref jobData7);
			int value = CounterRef.Value;
			int value2 = DeepCounterRef.Value;
			if (value == 0 && value2 == 0)
			{
				return;
			}
			using (TimeWarning.New("Waves"))
			{
				NativeArrayEx.Expand(ref TerrainHeights, positions.Length, NativeArrayOptions.UninitializedMemory, copyContents: false);
				NativeArrayEx.Expand(ref ShoreDists, positions.Length, NativeArrayOptions.UninitializedMemory, copyContents: false);
				NativeArrayEx.Expand(ref WaveHeights, positions.Length, NativeArrayOptions.UninitializedMemory, copyContents: false);
				NativeArray<int>.ReadOnly indices2 = Indices.GetSubArray(0, value).AsReadOnly();
				NativeArray<int>.ReadOnly indices3 = DeepIndices.GetSubArray(0, value2).AsReadOnly();
				if ((bool)TerrainMeta.HeightMap)
				{
					if (value > 0)
					{
						TerrainMeta.HeightMap.GetHeightsFastIndirect(subArray.AsReadOnly(), indices2, TerrainHeights);
					}
					if (value2 > 0)
					{
						TerrainMeta.HeightMap.GetHeightsFastIndirect(subArray.AsReadOnly(), indices3, TerrainHeights);
					}
				}
				else
				{
					FillJob<float> jobData8 = new FillJob<float>
					{
						Values = TerrainHeights,
						Value = 0f
					};
					IJobExtensions.RunByRef(ref jobData8);
				}
				if ((bool)TerrainTexturing.Instance)
				{
					if (value > 0)
					{
						TerrainTexturing.Instance.GetCoarseDistancesToShoreIndirect(positions, indices2, ShoreDists);
					}
					if (value2 > 0)
					{
						TerrainTexturing.Instance.GetCoarseDistancesToShoreIndirect(positions, indices3, ShoreDists);
					}
				}
				else
				{
					FillJob<float> jobData9 = new FillJob<float>
					{
						Values = ShoreDists,
						Value = 0f
					};
					IJobExtensions.RunByRef(ref jobData9);
				}
				if (value > 0)
				{
					WaterSystem.Instance.GetOceanSimulation(isDeep: false).GetHeightsIndirect(positions, ShoreDists.AsReadOnly(), TerrainHeights.AsReadOnly(), indices2, WaveHeights);
					SelectMaxWaterLevelJobIndirect jobData10 = new SelectMaxWaterLevelJobIndirect
					{
						Heights = heights,
						DynamicHeights = WaveHeights.AsReadOnly(),
						Indices = indices2,
						OceanLevel = WaterSystem.OceanLevel
					};
					IJobExtensions.RunByRef(ref jobData10);
				}
				if (value2 > 0)
				{
					WaterSystem.Instance.GetOceanSimulation(isDeep: true).GetHeightsIndirect(positions, ShoreDists.AsReadOnly(), TerrainHeights.AsReadOnly(), indices3, WaveHeights);
					SelectMaxWaterLevelJobIndirect jobData11 = new SelectMaxWaterLevelJobIndirect
					{
						Heights = heights,
						DynamicHeights = WaveHeights.AsReadOnly(),
						Indices = indices3,
						OceanLevel = WaterSystem.OceanLevel
					};
					IJobExtensions.RunByRef(ref jobData11);
				}
			}
		}
	}

	private static WaterInfo GetWaterInfoFromVolumes(Bounds bounds, BaseEntity forEntity)
	{
		WaterInfo info = default(WaterInfo);
		if (forEntity == null)
		{
			List<WaterVolume> obj = Pool.Get<List<WaterVolume>>();
			Vis.Components(new OBB(bounds), obj, 262144);
			using (List<WaterVolume>.Enumerator enumerator = obj.GetEnumerator())
			{
				while (enumerator.MoveNext() && !enumerator.Current.Test(bounds, out info))
				{
				}
			}
			Pool.FreeUnmanaged(ref obj);
			return info;
		}
		forEntity.WaterTestFromVolumes(bounds, out info);
		return info;
	}

	private static WaterInfo GetWaterInfoFromVolumes(Vector3 pos, BaseEntity forEntity)
	{
		WaterInfo info = default(WaterInfo);
		if (forEntity == null)
		{
			List<WaterVolume> obj = Pool.Get<List<WaterVolume>>();
			Vis.Components(pos, 0.1f, obj, 262144);
			foreach (WaterVolume item in obj)
			{
				if (item.Test(pos, out info))
				{
					info.artificalWater = !item.naturalSource;
					break;
				}
			}
			Pool.FreeUnmanaged(ref obj);
			return info;
		}
		forEntity.WaterTestFromVolumes(pos, out info);
		return info;
	}

	private static WaterInfo GetWaterInfoFromVolumes(Vector3 start, Vector3 end, float radius, BaseEntity forEntity)
	{
		WaterInfo info = default(WaterInfo);
		if (forEntity == null)
		{
			List<WaterVolume> obj = Pool.Get<List<WaterVolume>>();
			Vis.Components(start, end, radius, obj, 262144);
			using (List<WaterVolume>.Enumerator enumerator = obj.GetEnumerator())
			{
				while (enumerator.MoveNext() && !enumerator.Current.Test(start, end, radius, out info))
				{
				}
			}
			Pool.FreeUnmanaged(ref obj);
			return info;
		}
		forEntity.WaterTestFromVolumes(start, end, radius, out info);
		return info;
	}

	public static WaterInfo InitialValidate(float minY, float maxY, float waterHeight, float terrainHeight)
	{
		WaterInfo result = new WaterInfo
		{
			isValid = true
		};
		if (minY > waterHeight)
		{
			result.isValid = false;
		}
		else if (maxY < terrainHeight - 1f)
		{
			result.isValid = false;
		}
		if (result.isValid && terrainHeight >= waterHeight + 0.015f)
		{
			result.isValid = false;
		}
		return result;
	}
}
