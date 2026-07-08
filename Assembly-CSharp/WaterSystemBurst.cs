using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using AOT;
using TerrainWaterMapJobs;
using Unity.Burst;
using Unity.Collections;
using UnityEngine;

[BurstCompile]
public class WaterSystemBurst
{
	[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
	internal delegate void GetHeightArray_Burst_0000689A_0024PostfixBurstDelegate(in NativeArray<Vector2> pos, in NativeArray<Vector2> posUV, ref NativeArray<float> shore, ref NativeArray<float> terrainHeight, ref NativeArray<float> waterHeight, in TerrainTexturing.ShoreData shoreData, in TerrainHeightMap.HeightMapQueryStructure terrainHeightMapData, ref GetHeightByUVJob terrainWaterMap, in bool isDeepSea, in float deepSeaFloorDepth, in bool hasHeightMap, in bool hasTerrainTexturing, in bool hasWaterAndTopology, in TerrainTopologyMap.TopologyQueryStructure topologyQueryStructure, in float OceanLevel, in float MaxOceanLevel, in bool hasWaterSystem, in TerrainWaterMap.WaterMapQueryStructure waterMapQueryStruct);

	internal static class GetHeightArray_Burst_0000689A_0024BurstDirectCall
	{
		private static IntPtr Pointer;

		[BurstDiscard]
		private static void GetFunctionPointerDiscard(ref IntPtr P_0)
		{
			if (Pointer == (IntPtr)0)
			{
				Pointer = BurstCompiler.CompileFunctionPointer<GetHeightArray_Burst_0000689A_0024PostfixBurstDelegate>(GetHeightArray_Burst).Value;
			}
			P_0 = Pointer;
		}

		private static IntPtr GetFunctionPointer()
		{
			nint result = 0;
			GetFunctionPointerDiscard(ref result);
			return result;
		}

		public unsafe static void Invoke(in NativeArray<Vector2> pos, in NativeArray<Vector2> posUV, ref NativeArray<float> shore, ref NativeArray<float> terrainHeight, ref NativeArray<float> waterHeight, in TerrainTexturing.ShoreData shoreData, in TerrainHeightMap.HeightMapQueryStructure terrainHeightMapData, ref GetHeightByUVJob terrainWaterMap, in bool isDeepSea, in float deepSeaFloorDepth, in bool hasHeightMap, in bool hasTerrainTexturing, in bool hasWaterAndTopology, in TerrainTopologyMap.TopologyQueryStructure topologyQueryStructure, in float OceanLevel, in float MaxOceanLevel, in bool hasWaterSystem, in TerrainWaterMap.WaterMapQueryStructure waterMapQueryStruct)
		{
			if (BurstCompiler.IsEnabled)
			{
				IntPtr functionPointer = GetFunctionPointer();
				if (functionPointer != (IntPtr)0)
				{
					((delegate* unmanaged[Cdecl]<ref NativeArray<Vector2>, ref NativeArray<Vector2>, ref NativeArray<float>, ref NativeArray<float>, ref NativeArray<float>, ref TerrainTexturing.ShoreData, ref TerrainHeightMap.HeightMapQueryStructure, ref GetHeightByUVJob, ref bool, ref float, ref bool, ref bool, ref bool, ref TerrainTopologyMap.TopologyQueryStructure, ref float, ref float, ref bool, ref TerrainWaterMap.WaterMapQueryStructure, void>)functionPointer)(ref pos, ref posUV, ref shore, ref terrainHeight, ref waterHeight, ref shoreData, ref terrainHeightMapData, ref terrainWaterMap, ref isDeepSea, ref deepSeaFloorDepth, ref hasHeightMap, ref hasTerrainTexturing, ref hasWaterAndTopology, ref topologyQueryStructure, ref OceanLevel, ref MaxOceanLevel, ref hasWaterSystem, ref waterMapQueryStruct);
					return;
				}
			}
			GetHeightArray_Burst_0024BurstManaged(in pos, in posUV, ref shore, ref terrainHeight, ref waterHeight, in shoreData, in terrainHeightMapData, ref terrainWaterMap, in isDeepSea, in deepSeaFloorDepth, in hasHeightMap, in hasTerrainTexturing, in hasWaterAndTopology, in topologyQueryStructure, in OceanLevel, in MaxOceanLevel, in hasWaterSystem, in waterMapQueryStruct);
		}
	}

	[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
	internal delegate void ComputeOceanSimHeight_Burst_0000689B_0024PostfixBurstDelegate(in NativeArray<Vector2> pos, in NativeArray<Vector2> posUV, ref NativeArray<float> shore, ref NativeArray<float> waterHeight, in bool isDeepSea, in bool hasWaterAndTopology, in TerrainTopologyMap.TopologyQueryStructure topologyQueryStructure, in float OceanLevel, in float MaxOceanLevel, in bool hasWaterSystem, in TerrainWaterMap.WaterMapQueryStructure waterMapQueryStruct);

	internal static class ComputeOceanSimHeight_Burst_0000689B_0024BurstDirectCall
	{
		private static IntPtr Pointer;

		[BurstDiscard]
		private static void GetFunctionPointerDiscard(ref IntPtr P_0)
		{
			if (Pointer == (IntPtr)0)
			{
				Pointer = BurstCompiler.CompileFunctionPointer<ComputeOceanSimHeight_Burst_0000689B_0024PostfixBurstDelegate>(ComputeOceanSimHeight_Burst).Value;
			}
			P_0 = Pointer;
		}

		private static IntPtr GetFunctionPointer()
		{
			nint result = 0;
			GetFunctionPointerDiscard(ref result);
			return result;
		}

		public unsafe static void Invoke(in NativeArray<Vector2> pos, in NativeArray<Vector2> posUV, ref NativeArray<float> shore, ref NativeArray<float> waterHeight, in bool isDeepSea, in bool hasWaterAndTopology, in TerrainTopologyMap.TopologyQueryStructure topologyQueryStructure, in float OceanLevel, in float MaxOceanLevel, in bool hasWaterSystem, in TerrainWaterMap.WaterMapQueryStructure waterMapQueryStruct)
		{
			if (BurstCompiler.IsEnabled)
			{
				IntPtr functionPointer = GetFunctionPointer();
				if (functionPointer != (IntPtr)0)
				{
					((delegate* unmanaged[Cdecl]<ref NativeArray<Vector2>, ref NativeArray<Vector2>, ref NativeArray<float>, ref NativeArray<float>, ref bool, ref bool, ref TerrainTopologyMap.TopologyQueryStructure, ref float, ref float, ref bool, ref TerrainWaterMap.WaterMapQueryStructure, void>)functionPointer)(ref pos, ref posUV, ref shore, ref waterHeight, ref isDeepSea, ref hasWaterAndTopology, ref topologyQueryStructure, ref OceanLevel, ref MaxOceanLevel, ref hasWaterSystem, ref waterMapQueryStruct);
					return;
				}
			}
			ComputeOceanSimHeight_Burst_0024BurstManaged(in pos, in posUV, ref shore, ref waterHeight, in isDeepSea, in hasWaterAndTopology, in topologyQueryStructure, in OceanLevel, in MaxOceanLevel, in hasWaterSystem, in waterMapQueryStruct);
		}
	}

	[MonoPInvokeCallback(typeof(GetHeightArray_Burst_0000689A_0024PostfixBurstDelegate))]
	[BurstCompile]
	public static void GetHeightArray_Burst(in NativeArray<Vector2> pos, in NativeArray<Vector2> posUV, ref NativeArray<float> shore, ref NativeArray<float> terrainHeight, ref NativeArray<float> waterHeight, in TerrainTexturing.ShoreData shoreData, in TerrainHeightMap.HeightMapQueryStructure terrainHeightMapData, ref GetHeightByUVJob terrainWaterMap, in bool isDeepSea, in float deepSeaFloorDepth, in bool hasHeightMap, in bool hasTerrainTexturing, in bool hasWaterAndTopology, in TerrainTopologyMap.TopologyQueryStructure topologyQueryStructure, in float OceanLevel, in float MaxOceanLevel, in bool hasWaterSystem, in TerrainWaterMap.WaterMapQueryStructure waterMapQueryStruct)
	{
		GetHeightArray_Burst_0000689A_0024BurstDirectCall.Invoke(in pos, in posUV, ref shore, ref terrainHeight, ref waterHeight, in shoreData, in terrainHeightMapData, ref terrainWaterMap, in isDeepSea, in deepSeaFloorDepth, in hasHeightMap, in hasTerrainTexturing, in hasWaterAndTopology, in topologyQueryStructure, in OceanLevel, in MaxOceanLevel, in hasWaterSystem, in waterMapQueryStruct);
	}

	[MonoPInvokeCallback(typeof(ComputeOceanSimHeight_Burst_0000689B_0024PostfixBurstDelegate))]
	[BurstCompile]
	public static void ComputeOceanSimHeight_Burst(in NativeArray<Vector2> pos, in NativeArray<Vector2> posUV, ref NativeArray<float> shore, ref NativeArray<float> waterHeight, in bool isDeepSea, in bool hasWaterAndTopology, in TerrainTopologyMap.TopologyQueryStructure topologyQueryStructure, in float OceanLevel, in float MaxOceanLevel, in bool hasWaterSystem, in TerrainWaterMap.WaterMapQueryStructure waterMapQueryStruct)
	{
		ComputeOceanSimHeight_Burst_0000689B_0024BurstDirectCall.Invoke(in pos, in posUV, ref shore, ref waterHeight, in isDeepSea, in hasWaterAndTopology, in topologyQueryStructure, in OceanLevel, in MaxOceanLevel, in hasWaterSystem, in waterMapQueryStruct);
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	[BurstCompile]
	internal static void GetHeightArray_Burst_0024BurstManaged(in NativeArray<Vector2> pos, in NativeArray<Vector2> posUV, ref NativeArray<float> shore, ref NativeArray<float> terrainHeight, ref NativeArray<float> waterHeight, in TerrainTexturing.ShoreData shoreData, in TerrainHeightMap.HeightMapQueryStructure terrainHeightMapData, ref GetHeightByUVJob terrainWaterMap, in bool isDeepSea, in float deepSeaFloorDepth, in bool hasHeightMap, in bool hasTerrainTexturing, in bool hasWaterAndTopology, in TerrainTopologyMap.TopologyQueryStructure topologyQueryStructure, in float OceanLevel, in float MaxOceanLevel, in bool hasWaterSystem, in TerrainWaterMap.WaterMapQueryStructure waterMapQueryStruct)
	{
		if (hasTerrainTexturing)
		{
			for (int i = 0; i < posUV.Length; i++)
			{
				shore[i] = shoreData.GetCoarseDistanceToShore(posUV[i]);
			}
		}
		else
		{
			NativeArrayUtility.Fill(ref shore, 0f);
		}
		if (hasHeightMap)
		{
			if (isDeepSea)
			{
				NativeArrayUtility.Fill(ref terrainHeight, deepSeaFloorDepth);
				return;
			}
			for (int j = 0; j < posUV.Length; j++)
			{
				terrainHeight[j] = terrainHeightMapData.GetHeightFromUV(posUV[j]);
			}
		}
		else
		{
			NativeArrayUtility.Fill(ref terrainHeight, 0f);
		}
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	[BurstCompile]
	internal static void ComputeOceanSimHeight_Burst_0024BurstManaged(in NativeArray<Vector2> pos, in NativeArray<Vector2> posUV, ref NativeArray<float> shore, ref NativeArray<float> waterHeight, in bool isDeepSea, in bool hasWaterAndTopology, in TerrainTopologyMap.TopologyQueryStructure topologyQueryStructure, in float OceanLevel, in float MaxOceanLevel, in bool hasWaterSystem, in TerrainWaterMap.WaterMapQueryStructure waterMapQueryStruct)
	{
		if (hasWaterAndTopology)
		{
			for (int i = 0; i < posUV.Length; i++)
			{
				Vector2 uv = posUV[i];
				float num = waterMapQueryStruct.GetHeightFast(uv, isDeepSea);
				if (num < OceanLevel + MaxOceanLevel && (isDeepSea || topologyQueryStructure.GetTopology(uv.x, uv.y, 384)))
				{
					float b = waterHeight[i] + OceanLevel;
					num = Mathf.Max(num, b);
				}
				waterHeight[i] = num;
			}
		}
		else if (hasWaterSystem)
		{
			for (int j = 0; j < pos.Length; j++)
			{
				waterHeight[j] += OceanLevel;
			}
		}
		else
		{
			NativeArrayUtility.Fill(ref waterHeight, OceanLevel);
			NativeArrayUtility.Fill(ref shore, 0f);
		}
	}
}
