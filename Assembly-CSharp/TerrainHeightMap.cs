#define UNITY_ASSERTIONS
using System;
using System.Threading.Tasks;
using TerrainHeightMapJobs;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Jobs;

public class TerrainHeightMap : TerrainMap<short>
{
	public struct RG16(ushort r, ushort g)
	{
		public ushort r = r;

		public ushort g = g;
	}

	public struct HeightMapQueryStructure
	{
		public NativeArray<short>.ReadOnly Data;

		public Vector3 TerrainPosition;

		public Vector3 TerrainSize;

		public Vector3 TerrainOneOverSize;

		public int Res;

		public float NormY;

		public readonly float GetHeightFromUV(Vector2 uv)
		{
			int num = Res - 1;
			float num2 = uv.x * (float)num;
			float num3 = uv.y * (float)num;
			int num4 = (int)num2;
			int num5 = (int)num3;
			float num6 = num2 - (float)num4;
			float num7 = num3 - (float)num5;
			num4 = ((num4 >= 0) ? num4 : 0);
			num5 = ((num5 >= 0) ? num5 : 0);
			num4 = ((num4 <= num) ? num4 : num);
			num5 = ((num5 <= num) ? num5 : num);
			int num8 = ((num2 < (float)num) ? 1 : 0);
			int num9 = ((num3 < (float)num) ? Res : 0);
			int num10 = num5 * Res + num4;
			int index = num10 + num8;
			int num11 = num10 + num9;
			int index2 = num11 + num8;
			float num12 = (float)Data[num10] * 3.051944E-05f;
			float num13 = (float)Data[index] * 3.051944E-05f;
			float num14 = (float)Data[num11] * 3.051944E-05f;
			float num15 = (float)Data[index2] * 3.051944E-05f;
			float num16 = (num13 - num12) * num6 + num12;
			float num17 = ((num15 - num14) * num6 + num14 - num16) * num7 + num16;
			return TerrainPosition.y + num17 * TerrainSize.y;
		}

		public readonly Vector3 GetNormalFromUV(Vector2 uv)
		{
			int num = Res - 1;
			float num2 = uv.x * (float)num;
			float num3 = uv.y * (float)num;
			int num4 = Mathf.Clamp((int)num2, 0, num);
			int num5 = Mathf.Clamp((int)num3, 0, num);
			int x = Mathf.Min(num4 + 1, num);
			int z = Mathf.Min(num5 + 1, num);
			Vector3 normalAtPixel = GetNormalAtPixel(num4, num5);
			Vector3 normalAtPixel2 = GetNormalAtPixel(x, num5);
			Vector3 normalAtPixel3 = GetNormalAtPixel(num4, z);
			Vector3 normalAtPixel4 = GetNormalAtPixel(x, z);
			float t = num2 - (float)num4;
			float t2 = num3 - (float)num5;
			Vector3 a = Vector3.Slerp(normalAtPixel, normalAtPixel2, t);
			Vector3 b = Vector3.Slerp(normalAtPixel3, normalAtPixel4, t);
			return Vector3.Slerp(a, b, t2).normalized;
		}

		public readonly Vector2 ToUV(Vector3 pos)
		{
			float x = (pos.x - TerrainPosition.x) * TerrainOneOverSize.x;
			float y = (pos.z - TerrainPosition.z) * TerrainOneOverSize.z;
			return new Vector2(x, y);
		}

		private readonly Vector3 GetNormalAtPixel(int x, int z)
		{
			int max = Res - 1;
			int x2 = Mathf.Clamp(x - 1, 0, max);
			int z2 = Mathf.Clamp(z - 1, 0, max);
			int x3 = Mathf.Clamp(x + 1, 0, max);
			int z3 = Mathf.Clamp(z + 1, 0, max);
			float num = (GetHeight01(x3, z2) - GetHeight01(x2, z2)) * 0.5f;
			return new Vector3(z: 0f - (GetHeight01(x2, z3) - GetHeight01(x2, z2)) * 0.5f, x: 0f - num, y: NormY).normalized;
		}

		private readonly float GetHeight01(int x, int z)
		{
			return BitUtility.Short2Float(Data[z * Res + x]);
		}
	}

	public Texture2D HeightTexture;

	public Texture2D NormalTexture;

	[Min(1f)]
	[Header("Collider Sampling")]
	public int ColliderSamplesPerAxis = 1;

	[Range(0f, 1f)]
	public float ColliderSampleSpread = 1f;

	public float normY;

	private bool _generatedHeightTexture;

	private bool _generatedNormalTexture;

	public NativeArray<short> deepSeaHeights;

	public override void Setup()
	{
		res = terrainData.heightmapResolution;
		InitArrays(res * res);
		deepSeaHeights = new NativeArray<short>(res * res, Allocator.Persistent);
		ResetDeepSeaToFloor();
		normY = TerrainMeta.Size.x / TerrainMeta.Size.y / (float)res;
		if (!(HeightTexture != null))
		{
			return;
		}
		if (HeightTexture.width == HeightTexture.height && HeightTexture.width == res)
		{
			if (HeightTexture.graphicsFormat != GraphicsFormat.R16G16_UNorm)
			{
				Color32[] pixels = HeightTexture.GetPixels32();
				int i = 0;
				int num = 0;
				for (; i < res; i++)
				{
					int num2 = 0;
					while (num2 < res)
					{
						Color32 c = pixels[num];
						dst[i * res + num2] = BitUtility.DecodeShort(c);
						num2++;
						num++;
					}
				}
			}
			else
			{
				NativeArray<RG16> pixelData = HeightTexture.GetPixelData<RG16>(0);
				int j = 0;
				int num3 = 0;
				for (; j < res; j++)
				{
					int num4 = 0;
					while (num4 < res)
					{
						RG16 rG = pixelData[num3];
						dst[j * res + num4] = BitUtility.Float2Short(BitUtility.UShort2Float(rG.r));
						num4++;
						num3++;
					}
				}
			}
			if (HeightTexture.graphicsFormat != GraphicsFormat.R16G16_UNorm)
			{
				ConvertHeightMapTexture();
			}
		}
		else
		{
			Debug.LogError("Invalid height texture: " + HeightTexture.name);
		}
	}

	public void SetupEmpty(int newRes)
	{
		res = newRes;
		InitArrays(res * res);
		deepSeaHeights = new NativeArray<short>(res * res, Allocator.Persistent);
		ResetDeepSeaToFloor();
		normY = TerrainMeta.Size.x / TerrainMeta.Size.y / (float)res;
	}

	public override void Dispose()
	{
		base.Dispose();
		NativeArrayEx.SafeDispose(ref deepSeaHeights);
		if (_generatedHeightTexture && HeightTexture != null)
		{
			UnityEngine.Object.Destroy(HeightTexture);
			HeightTexture = null;
		}
		if (_generatedNormalTexture && NormalTexture != null)
		{
			UnityEngine.Object.Destroy(NormalTexture);
			NormalTexture = null;
		}
	}

	public void ResetDeepSeaToFloor()
	{
		short value = BitUtility.Float2Short(TerrainMeta.NormalizeY(DeepSeaManager.SeaFloorDepth));
		for (int i = 0; i < res * res; i++)
		{
			deepSeaHeights[i] = value;
		}
	}

	public void ApplyToTerrain()
	{
		float[,] heights = terrainData.GetHeights(0, 0, res, res);
		Parallel.For(0, res, delegate(int z)
		{
			for (int i = 0; i < res; i++)
			{
				heights[z, i] = GetHeight01(i, z);
			}
		});
		terrainData.SetHeights(0, 0, heights);
		TerrainCollider component = terrainRenderer.gameObject.GetComponent<TerrainCollider>();
		if ((bool)component)
		{
			component.enabled = false;
			component.enabled = true;
		}
	}

	public void ApplyToTerrainDelay()
	{
		float[,] heights = terrainData.GetHeights(0, 0, res, res);
		Parallel.For(0, res, delegate(int z)
		{
			for (int i = 0; i < res; i++)
			{
				heights[z, i] = GetHeight01(i, z);
			}
		});
		terrainData.SetHeightsDelayLOD(0, 0, heights);
		TerrainCollider component = terrainRenderer.gameObject.GetComponent<TerrainCollider>();
		terrainData.SyncHeightmap();
		if ((bool)component)
		{
			component.enabled = false;
			component.enabled = true;
		}
	}

	public void ConvertHeightMapTexture()
	{
		res = terrainData.heightmapResolution;
		GenerateTextures(heightTexture: true, normalTexture: false);
		HeightTexture.Apply(updateMipmaps: false, makeNoLongerReadable: false);
		HeightTexture.Apply(updateMipmaps: false, makeNoLongerReadable: true);
	}

	public bool TrySampleColliderHeight01(int layerMask, Vector3 terrainPos, Vector3 terrainSize, float normX, float normZ, out float height01)
	{
		int num = Mathf.Max(1, ColliderSamplesPerAxis);
		float num2 = ((num > 1) ? (ColliderSampleSpread / (float)(res - 1) / (float)num) : 0f);
		float num3 = 0.5f * (float)(num - 1) * num2;
		bool flag = false;
		float num4 = 1f;
		for (int i = 0; i < num; i++)
		{
			float num5 = (float)i * num2 - num3;
			for (int j = 0; j < num; j++)
			{
				float num6 = (float)j * num2 - num3;
				float num7 = Mathf.Clamp01(normX + num6);
				float num8 = Mathf.Clamp01(normZ + num5);
				if (Physics.Raycast(new Vector3(terrainPos.x + terrainSize.x * num7, terrainPos.y + terrainSize.y + 1f, terrainPos.z + terrainSize.z * num8), Vector3.down, out var hitInfo, terrainSize.y + 2f, layerMask))
				{
					float num9 = Mathf.Clamp01((hitInfo.point.y - terrainPos.y) / terrainSize.y);
					if (!flag || num9 < num4)
					{
						num4 = num9;
					}
					flag = true;
				}
			}
		}
		height01 = num4;
		return flag;
	}

	public void GenerateTextures(bool heightTexture = true, bool normalTexture = true, bool useRGBA32 = false)
	{
		if (heightTexture)
		{
			if (useRGBA32)
			{
				HeightTexture = new Texture2D(res, res, TextureFormat.RGBA32, mipChain: false, linear: true);
				HeightTexture.name = "HeightTexture";
				HeightTexture.wrapMode = TextureWrapMode.Clamp;
				NativeArray<Color32> heights = HeightTexture.GetPixelData<Color32>(0);
				Parallel.For(0, res, delegate(int z)
				{
					for (int i = 0; i < res; i++)
					{
						heights[z * res + i] = BitUtility.EncodeShort(src[z * res + i]);
					}
				});
				HeightTexture.ignoreMipmapLimit = true;
				_generatedHeightTexture = Application.isPlaying;
			}
			else
			{
				HeightTexture = new Texture2D(res, res, GraphicsFormat.R16G16_UNorm, 0, TextureCreationFlags.None);
				HeightTexture.name = "HeightTexture";
				HeightTexture.wrapMode = TextureWrapMode.Clamp;
				NativeArray<RG16> heights2 = HeightTexture.GetPixelData<RG16>(0);
				float[,] terrainHeights = terrainData.GetHeights(0, 0, res, res);
				Parallel.For(0, res, delegate(int z)
				{
					for (int i = 0; i < res; i++)
					{
						heights2[z * res + i] = new RG16(BitUtility.Float2UShort(BitUtility.Short2Float(src[z * res + i])), (ushort)(terrainHeights[z, i] * 65535f + 0.5f));
					}
				});
				HeightTexture.ignoreMipmapLimit = true;
				_generatedHeightTexture = Application.isPlaying;
			}
		}
		if (!normalTexture)
		{
			return;
		}
		int normalres = (res - 1) / 2;
		NormalTexture = new Texture2D(normalres, normalres, TextureFormat.RGBA32, mipChain: false, linear: true);
		NormalTexture.name = "NormalTexture";
		NormalTexture.wrapMode = TextureWrapMode.Clamp;
		NativeArray<Color32> normals = NormalTexture.GetPixelData<Color32>(0);
		Parallel.For(0, normalres, delegate(int z)
		{
			float normZ = ((float)z + 0.5f) / (float)normalres;
			for (int i = 0; i < normalres; i++)
			{
				float normX = ((float)i + 0.5f) / (float)normalres;
				Vector3 normal = GetNormal(normX, normZ);
				float value = Vector3.Angle(Vector3.up, normal);
				float t = Mathf.InverseLerp(50f, 70f, value);
				normal = Vector3.Slerp(normal, Vector3.up, t);
				normals[z * normalres + i] = BitUtility.EncodeNormal(normal);
			}
		});
		_generatedNormalTexture = Application.isPlaying;
	}

	public void ApplyTextures()
	{
		HeightTexture.Apply(updateMipmaps: false, makeNoLongerReadable: false);
		NormalTexture.Apply(updateMipmaps: true, makeNoLongerReadable: false);
		NormalTexture.Compress(highQuality: false);
		HeightTexture.Apply(updateMipmaps: false, makeNoLongerReadable: true);
		NormalTexture.Apply(updateMipmaps: false, makeNoLongerReadable: true);
	}

	public float GetHeight(Vector3 worldPos)
	{
		float num;
		if (DeepSeaManager.IsInsideDeepSea(worldPos))
		{
			float normX = DeepSeaManager.NormalizeX(worldPos.x);
			float normZ = DeepSeaManager.NormalizeZ(worldPos.z);
			num = GetDeepSeaHeight01(normX, normZ);
		}
		else
		{
			float normX2 = TerrainMeta.NormalizeX(worldPos.x);
			float normZ2 = TerrainMeta.NormalizeZ(worldPos.z);
			num = GetHeight01(normX2, normZ2);
		}
		return TerrainMeta.Position.y + num * TerrainMeta.Size.y;
	}

	public JobHandle GetHeights(NativeArray<Vector3>.ReadOnly worldPos, NativeArray<float> results, JobHandle inputDeps = default(JobHandle))
	{
		GetHeightsJob jobData = new GetHeightsJob
		{
			Heights = results,
			Pos = worldPos,
			Data = src.AsReadOnly(),
			DeepSeaData = deepSeaHeights.AsReadOnly(),
			DeepSeaBounds = DeepSeaManager.DeepSeaBounds,
			Res = res,
			TerrainPos = TerrainMeta.Position,
			TerrainScale = TerrainMeta.Size.y,
			TerrainOneOverSize = TerrainMeta.OneOverSize.XZ2D()
		};
		return ParallelJobEx.ScheduleParallel(ref jobData, worldPos.Length, inputDeps);
	}

	public void GetHeightsIndirect(NativeArray<Vector3>.ReadOnly worldPos, NativeArray<int>.ReadOnly indices, NativeArray<float> results)
	{
		GetHeightsJobIndirect jobData = new GetHeightsJobIndirect
		{
			Heights = results,
			Pos = worldPos,
			Data = src.AsReadOnly(),
			Res = res,
			TerrainPos = TerrainMeta.Position,
			TerrainScale = TerrainMeta.Size.y,
			TerrainOneOverSize = TerrainMeta.OneOverSize.XZ2D(),
			Indices = indices
		};
		IJobExtensions.RunByRef(ref jobData);
	}

	public float GetHeight(float normX, float normZ)
	{
		return TerrainMeta.Position.y + GetHeight01(normX, normZ) * TerrainMeta.Size.y;
	}

	public HeightMapQueryStructure GetQueryStructure()
	{
		return new HeightMapQueryStructure
		{
			Data = src.AsReadOnly(),
			TerrainPosition = TerrainMeta.Position,
			TerrainSize = TerrainMeta.Size,
			TerrainOneOverSize = TerrainMeta.OneOverSize,
			Res = res,
			NormY = normY
		};
	}

	public float GetHeightFast(Vector2 uv)
	{
		int num = res - 1;
		float num2 = uv.x * (float)num;
		float num3 = uv.y * (float)num;
		int num4 = (int)num2;
		int num5 = (int)num3;
		float num6 = num2 - (float)num4;
		float num7 = num3 - (float)num5;
		num4 = ((num4 >= 0) ? num4 : 0);
		num5 = ((num5 >= 0) ? num5 : 0);
		num4 = ((num4 <= num) ? num4 : num);
		num5 = ((num5 <= num) ? num5 : num);
		int num8 = ((num2 < (float)num) ? 1 : 0);
		int num9 = ((num3 < (float)num) ? res : 0);
		int num10 = num5 * res + num4;
		int index = num10 + num8;
		int num11 = num10 + num9;
		int index2 = num11 + num8;
		float num12 = (float)src[num10] * 3.051944E-05f;
		float num13 = (float)src[index] * 3.051944E-05f;
		float num14 = (float)src[num11] * 3.051944E-05f;
		float num15 = (float)src[index2] * 3.051944E-05f;
		float num16 = (num13 - num12) * num6 + num12;
		float num17 = ((num15 - num14) * num6 + num14 - num16) * num7 + num16;
		return TerrainMeta.Position.y + num17 * TerrainMeta.Size.y;
	}

	public float GetHeight(int x, int z)
	{
		return TerrainMeta.Position.y + GetHeight01(x, z) * TerrainMeta.Size.y;
	}

	public void GetHeightsFastIndirect(NativeArray<Vector2>.ReadOnly uvs, NativeArray<int>.ReadOnly indices, NativeArray<float> results)
	{
		GetHeightsFastJobIndirect jobData = new GetHeightsFastJobIndirect
		{
			Heights = results,
			UVs = uvs,
			Indices = indices,
			Data = src.AsReadOnly(),
			Res = res,
			TerrainPos = TerrainMeta.Position.y,
			TerrainScale = TerrainMeta.Size.y
		};
		IJobExtensions.RunByRef(ref jobData);
	}

	public float GetDeepSeaHeight01(float normX, float normZ)
	{
		int num = res - 1;
		float num2 = normX * (float)num;
		float num3 = normZ * (float)num;
		int num4 = Mathf.Clamp((int)num2, 0, num);
		int num5 = Mathf.Clamp((int)num3, 0, num);
		int x = Mathf.Min(num4 + 1, num);
		int z = Mathf.Min(num5 + 1, num);
		float deepSeaHeight = GetDeepSeaHeight01(num4, num5);
		float deepSeaHeight2 = GetDeepSeaHeight01(x, num5);
		float deepSeaHeight3 = GetDeepSeaHeight01(num4, z);
		float deepSeaHeight4 = GetDeepSeaHeight01(x, z);
		float t = num2 - (float)num4;
		float t2 = num3 - (float)num5;
		float a = Mathf.Lerp(deepSeaHeight, deepSeaHeight2, t);
		float b = Mathf.Lerp(deepSeaHeight3, deepSeaHeight4, t);
		return Mathf.Lerp(a, b, t2);
	}

	public float GetHeight01(float normX, float normZ)
	{
		int num = res - 1;
		float num2 = normX * (float)num;
		float num3 = normZ * (float)num;
		int num4 = Mathf.Clamp((int)num2, 0, num);
		int num5 = Mathf.Clamp((int)num3, 0, num);
		int x = Mathf.Min(num4 + 1, num);
		int z = Mathf.Min(num5 + 1, num);
		float height = GetHeight01(num4, num5);
		float height2 = GetHeight01(x, num5);
		float height3 = GetHeight01(num4, z);
		float height4 = GetHeight01(x, z);
		float t = num2 - (float)num4;
		float t2 = num3 - (float)num5;
		float a = Mathf.Lerp(height, height2, t);
		float b = Mathf.Lerp(height3, height4, t);
		return Mathf.Lerp(a, b, t2);
	}

	public float GetHeight01(int x, int z)
	{
		return BitUtility.Short2Float(src[z * res + x]);
	}

	public float GetDeepSeaHeight01(int x, int z)
	{
		return BitUtility.Short2Float(deepSeaHeights[z * res + x]);
	}

	private float GetSrcHeight01(int x, int z)
	{
		return BitUtility.Short2Float(src[z * res + x]);
	}

	private float GetDstHeight01(int x, int z)
	{
		return BitUtility.Short2Float(dst[z * res + x]);
	}

	public Vector3 GetNormal(Vector3 worldPos)
	{
		float normX = TerrainMeta.NormalizeX(worldPos.x);
		float normZ = TerrainMeta.NormalizeZ(worldPos.z);
		return GetNormal(normX, normZ);
	}

	public JobHandle GetNormalsIndirect(NativeArray<Vector3>.ReadOnly worldPos, NativeArray<Vector3> results, NativeArray<int>.ReadOnly indices, JobHandle dependsOn = default(JobHandle))
	{
		GetNormalsJobIndirect jobData = new GetNormalsJobIndirect
		{
			Normals = results,
			Pos = worldPos,
			Indices = indices,
			Source = GetQueryStructure(),
			NormY = normY
		};
		return IJobExtensions.ScheduleByRef(ref jobData, dependsOn);
	}

	public JobHandle GetNormalsIndirect(NativeArray<Vector3>.ReadOnly worldPos, NativeArray<Vector3> results, NativeArray<int> deferredIndices, JobHandle dependsOn = default(JobHandle))
	{
		GetNormalsJobIndirectDeferred jobData = new GetNormalsJobIndirectDeferred
		{
			Normals = results,
			Pos = worldPos,
			Indices = deferredIndices,
			Source = GetQueryStructure(),
			NormY = normY
		};
		return IJobExtensions.ScheduleByRef(ref jobData, dependsOn);
	}

	public Vector3 GetNormal(float normX, float normZ)
	{
		int num = res - 1;
		float num2 = normX * (float)num;
		float num3 = normZ * (float)num;
		int num4 = Mathf.Clamp((int)num2, 0, num);
		int num5 = Mathf.Clamp((int)num3, 0, num);
		int x = Mathf.Min(num4 + 1, num);
		int z = Mathf.Min(num5 + 1, num);
		Vector3 normal = GetNormal(num4, num5);
		Vector3 normal2 = GetNormal(x, num5);
		Vector3 normal3 = GetNormal(num4, z);
		Vector3 normal4 = GetNormal(x, z);
		float t = num2 - (float)num4;
		float t2 = num3 - (float)num5;
		Vector3 a = Vector3.Slerp(normal, normal2, t);
		Vector3 b = Vector3.Slerp(normal3, normal4, t);
		return Vector3.Slerp(a, b, t2).normalized;
	}

	public Vector3 GetNormal(int x, int z)
	{
		int max = res - 1;
		int x2 = Mathf.Clamp(x - 1, 0, max);
		int z2 = Mathf.Clamp(z - 1, 0, max);
		int x3 = Mathf.Clamp(x + 1, 0, max);
		int z3 = Mathf.Clamp(z + 1, 0, max);
		float num = (GetHeight01(x3, z2) - GetHeight01(x2, z2)) * 0.5f;
		return new Vector3(z: 0f - (GetHeight01(x2, z3) - GetHeight01(x2, z2)) * 0.5f, x: 0f - num, y: normY).normalized;
	}

	public float GetSlope(Vector3 worldPos)
	{
		return Vector3.Angle(Vector3.up, GetNormal(worldPos));
	}

	public float GetSlope(float normX, float normZ)
	{
		return Vector3.Angle(Vector3.up, GetNormal(normX, normZ));
	}

	public float GetSlope(int x, int z)
	{
		return Vector3.Angle(Vector3.up, GetNormal(x, z));
	}

	public float GetSlope01(Vector3 worldPos)
	{
		return GetSlope(worldPos) * (1f / 90f);
	}

	public float GetSlope01(float normX, float normZ)
	{
		return GetSlope(normX, normZ) * (1f / 90f);
	}

	public float GetSlope01(int x, int z)
	{
		return GetSlope(x, z) * (1f / 90f);
	}

	public void SetHeight(Vector3 worldPos, float height)
	{
		float normX = TerrainMeta.NormalizeX(worldPos.x);
		float normZ = TerrainMeta.NormalizeZ(worldPos.z);
		SetHeight(normX, normZ, height);
	}

	public void SetHeight(float normX, float normZ, float height)
	{
		int x = Index(normX);
		int z = Index(normZ);
		SetHeight(x, z, height);
	}

	public void SetHeight(int x, int z, float height)
	{
		dst[z * res + x] = BitUtility.Float2Short(height);
	}

	public void SetHeight(Vector3 worldPos, float height, float opacity)
	{
		float normX = TerrainMeta.NormalizeX(worldPos.x);
		float normZ = TerrainMeta.NormalizeZ(worldPos.z);
		SetHeight(normX, normZ, height, opacity);
	}

	public void SetHeight(float normX, float normZ, float height, float opacity)
	{
		int x = Index(normX);
		int z = Index(normZ);
		SetHeight(x, z, height, opacity);
	}

	public void SetHeight(int x, int z, float height, float opacity)
	{
		float height2 = Mathf.SmoothStep(GetSrcHeight01(x, z), height, opacity);
		SetHeight(x, z, height2);
	}

	public void AddHeight(Vector3 worldPos, float delta)
	{
		float normX = TerrainMeta.NormalizeX(worldPos.x);
		float normZ = TerrainMeta.NormalizeZ(worldPos.z);
		AddHeight(normX, normZ, delta);
	}

	public void AddHeight(float normX, float normZ, float delta)
	{
		int x = Index(normX);
		int z = Index(normZ);
		AddHeight(x, z, delta);
	}

	public void AddHeight(int x, int z, float delta)
	{
		float height = Mathf.Clamp01(GetDstHeight01(x, z) + delta);
		SetHeight(x, z, height);
	}

	public float GetAddHeight(int x, int z, float delta)
	{
		float num = Mathf.Clamp01(GetDstHeight01(x, z) + delta);
		SetHeight(x, z, num);
		return num;
	}

	public void LowerHeight(Vector3 worldPos, float height, float opacity)
	{
		float normX = TerrainMeta.NormalizeX(worldPos.x);
		float normZ = TerrainMeta.NormalizeZ(worldPos.z);
		LowerHeight(normX, normZ, height, opacity);
	}

	public void LowerHeight(float normX, float normZ, float height, float opacity)
	{
		int x = Index(normX);
		int z = Index(normZ);
		LowerHeight(x, z, height, opacity);
	}

	public void LowerHeight(int x, int z, float height, float opacity)
	{
		float height2 = Mathf.Min(GetDstHeight01(x, z), Mathf.SmoothStep(GetSrcHeight01(x, z), height, opacity));
		SetHeight(x, z, height2);
	}

	public void RaiseHeight(Vector3 worldPos, float height, float opacity)
	{
		float normX = TerrainMeta.NormalizeX(worldPos.x);
		float normZ = TerrainMeta.NormalizeZ(worldPos.z);
		RaiseHeight(normX, normZ, height, opacity);
	}

	public void RaiseHeight(float normX, float normZ, float height, float opacity)
	{
		int x = Index(normX);
		int z = Index(normZ);
		RaiseHeight(x, z, height, opacity);
	}

	public void RaiseHeight(int x, int z, float height, float opacity)
	{
		float height2 = Mathf.Max(GetDstHeight01(x, z), Mathf.SmoothStep(GetSrcHeight01(x, z), height, opacity));
		SetHeight(x, z, height2);
	}

	public void SetHeight(Vector3 worldPos, float opacity, float radius, float fade = 0f)
	{
		float normX = TerrainMeta.NormalizeX(worldPos.x);
		float normZ = TerrainMeta.NormalizeZ(worldPos.z);
		float height = TerrainMeta.NormalizeY(worldPos.y);
		SetHeight(normX, normZ, height, opacity, radius, fade);
	}

	public void SetHeight(float normX, float normZ, float height, float opacity, float radius, float fade = 0f)
	{
		Action<int, int, float> action = delegate(int x, int z, float lerp)
		{
			if (lerp > 0f)
			{
				SetHeight(x, z, height, lerp * opacity);
			}
		};
		ApplyFilter(normX, normZ, radius, fade, action);
	}

	public void LowerHeight(Vector3 worldPos, float opacity, float radius, float fade = 0f)
	{
		float normX = TerrainMeta.NormalizeX(worldPos.x);
		float normZ = TerrainMeta.NormalizeZ(worldPos.z);
		float height = TerrainMeta.NormalizeY(worldPos.y);
		LowerHeight(normX, normZ, height, opacity, radius, fade);
	}

	public void LowerHeight(float normX, float normZ, float height, float opacity, float radius, float fade = 0f)
	{
		Action<int, int, float> action = delegate(int x, int z, float lerp)
		{
			if (lerp > 0f)
			{
				LowerHeight(x, z, height, lerp * opacity);
			}
		};
		ApplyFilter(normX, normZ, radius, fade, action);
	}

	public void RaiseHeight(Vector3 worldPos, float opacity, float radius, float fade = 0f)
	{
		float normX = TerrainMeta.NormalizeX(worldPos.x);
		float normZ = TerrainMeta.NormalizeZ(worldPos.z);
		float height = TerrainMeta.NormalizeY(worldPos.y);
		RaiseHeight(normX, normZ, height, opacity, radius, fade);
	}

	public void RaiseHeight(float normX, float normZ, float height, float opacity, float radius, float fade = 0f)
	{
		Action<int, int, float> action = delegate(int x, int z, float lerp)
		{
			if (lerp > 0f)
			{
				RaiseHeight(x, z, height, lerp * opacity);
			}
		};
		ApplyFilter(normX, normZ, radius, fade, action);
	}

	public void AddHeight(Vector3 worldPos, float delta, float radius, float fade = 0f)
	{
		float normX = TerrainMeta.NormalizeX(worldPos.x);
		float normZ = TerrainMeta.NormalizeZ(worldPos.z);
		AddHeight(normX, normZ, delta, radius, fade);
	}

	public void AddHeight(float normX, float normZ, float delta, float radius, float fade = 0f)
	{
		Action<int, int, float> action = delegate(int x, int z, float lerp)
		{
			if (lerp > 0f)
			{
				AddHeight(x, z, lerp * delta);
			}
		};
		ApplyFilter(normX, normZ, radius, fade, action);
	}

	public void AddHeightArea(float[,] subHeights, int subDimensions, Vector3 worldPos, float delta, float radius, float fade = 0f)
	{
		float normX = TerrainMeta.NormalizeX(worldPos.x);
		float normZ = TerrainMeta.NormalizeZ(worldPos.z);
		ApplyFilterSubHeights(subHeights, subDimensions, normX, normZ, radius, fade, delta);
	}

	public void ApplyFilterSubHeights(float[,] subHeights, int subDimensions, float normX, float normZ, float radius, float fade, float delta)
	{
		float num = TerrainMeta.OneOverSize.x * radius;
		float num2 = TerrainMeta.OneOverSize.x * fade;
		float num3 = (float)res * (num - num2);
		float num4 = (float)res * num;
		float num5 = normX * (float)res;
		float num6 = normZ * (float)res;
		int num7 = Index(normX - num);
		int num8 = Index(normX + num);
		int num9 = Index(normZ - num);
		int num10 = Index(normZ + num);
		Debug.Assert(num8 - num7 <= subDimensions);
		Debug.Assert(num10 - num9 <= subDimensions);
		int num11 = (num8 - num7) / 2 + num7;
		int num12 = (num10 - num9) / 2 + num9;
		int num13 = subDimensions / 2;
		for (int i = 0; i < subDimensions; i++)
		{
			for (int j = 0; j < subDimensions; j++)
			{
				subHeights[i, j] = GetHeight01(i + num7, j + num9);
				MonoBehaviour.print($"Sub Height {i},{j} = {subHeights[i, j]}");
			}
		}
		if (num3 != num4)
		{
			for (int k = num9; k <= num10; k++)
			{
				for (int l = num7; l <= num8; l++)
				{
					float magnitude = new Vector2((float)l + 0.5f - num5, (float)k + 0.5f - num6).magnitude;
					float num14 = Mathf.InverseLerp(num4, num3, magnitude);
					if (num14 > 0f)
					{
						subHeights[l - num11 + num13, k - num12 + num13] = GetAddHeight(l, k, num14 * delta);
					}
					else
					{
						subHeights[l - num11 + num13, k - num12 + num13] = GetHeight01(l, k);
					}
				}
			}
			return;
		}
		for (int m = num9; m <= num10; m++)
		{
			for (int n = num7; n <= num8; n++)
			{
				float num15 = ((new Vector2((float)n + 0.5f - num5, (float)m + 0.5f - num6).magnitude < num4) ? 1 : 0);
				if (num15 > 0f)
				{
					subHeights[n - num11 + num13, m - num12 + num13] = GetAddHeight(n, m, num15 * delta);
				}
				else
				{
					subHeights[n - num11 + num13, m - num12 + num13] = GetHeight(n, m);
				}
			}
		}
	}
}
