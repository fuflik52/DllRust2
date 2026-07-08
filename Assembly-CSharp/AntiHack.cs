#define UNITY_ASSERTIONS
using System;
using System.Collections.Generic;
using AntiHackJobs;
using BasePlayerJobs;
using ConVar;
using Epic.OnlineServices.Reports;
using Facepunch;
using Facepunch.Rust;
using Oxide.Core;
using Rust;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;
using UtilityJobs;

public static class AntiHack
{
	public struct Batch
	{
		public int PlayerIndex;

		public int Count;

		public bool Force;

		public bool CastVehicleLayer;

		public bool SkipVehicleLayer;
	}

	public struct FlyingBatch
	{
		public int PlayerIndex;

		public int Count;
	}

	private class GroupedLog : Facepunch.Pool.IPooled
	{
		public float firstLogTime;

		public string playerName;

		public AntiHackType antiHackType;

		public string message;

		public Vector3 averagePos;

		public int num;

		public GroupedLog()
		{
		}

		public GroupedLog(string playerName, AntiHackType antiHackType, string message, Vector3 pos)
		{
			SetInitial(playerName, antiHackType, message, pos);
		}

		public void EnterPool()
		{
			firstLogTime = 0f;
			playerName = string.Empty;
			antiHackType = AntiHackType.None;
			averagePos = Vector3.zero;
			num = 0;
		}

		public void LeavePool()
		{
		}

		public void SetInitial(string playerName, AntiHackType antiHackType, string message, Vector3 pos)
		{
			firstLogTime = UnityEngine.Time.unscaledTime;
			this.playerName = playerName;
			this.antiHackType = antiHackType;
			this.message = message;
			averagePos = pos;
			num = 1;
		}

		public bool TryGroup(string playerName, AntiHackType antiHackType, string message, Vector3 pos, float maxDistance)
		{
			if (antiHackType != this.antiHackType || playerName != this.playerName || message != this.message)
			{
				return false;
			}
			if (Vector3.SqrMagnitude(averagePos - pos) > maxDistance * maxDistance)
			{
				return false;
			}
			Vector3 vector = averagePos * num;
			averagePos = (vector + pos) / (num + 1);
			num++;
			return true;
		}
	}

	public struct PlayerSpeedhackState
	{
		public float PauseTime;

		public float ExtraSpeedTime;

		public float Distance;

		public float ExtraSpeed;
	}

	public struct PlayerFlyhackState
	{
		public Vector3 LastGroundedPosition;

		public float PauseTime;

		public float VerticalDistance;

		public float HorizontalDistance;

		public float LastInAirTime;

		public bool IsInAir;

		public bool IsOnPlayer;
	}

	private const int movement_mask = 1503731969;

	private const int vehicle_mask = 134225920;

	private const int grounded_mask = 1503764737;

	private const int player_mask = 131072;

	private static Collider[] buffer = new Collider[4];

	private static Dictionary<ulong, int> kicks = new Dictionary<ulong, int>();

	private static Dictionary<ulong, int> bans = new Dictionary<ulong, int>();

	private const float LOG_GROUP_SECONDS = 60f;

	private static Queue<GroupedLog> groupedLogs = new Queue<GroupedLog>();

	private static NativeArray<float> DeltaTimes;

	private static NativeArray<bool> FindIndexWorkBuffer;

	private static NativeList<int> ValidIndexAccum1;

	private static NativeList<int> ValidIndexAccum2;

	private static NativeList<int> InvalidIndices;

	private static NativeList<Vector3> From;

	private static NativeList<Vector3> To;

	private static NativeList<Batch> Batches;

	private static NativeList<int> LayerMasks;

	private static NativeArray<float> PlayerRadii;

	private static NativeList<int> ToOverlapIndices;

	private static NativeList<Matrix4x4> Matrices;

	private static NativeList<Vector3> ToOverlapFrom;

	private static NativeList<Vector3> ToOverlapTo;

	private static NativeList<int> ToOverlapLayerMasks;

	private static NativeList<int> RaycastIndices;

	private static NativeList<RaycastCommand> RaycastRays;

	private static NativeList<SpherecastCommand> RaycastSpheres;

	private static NativeList<int> TraceIndices;

	private static NativeList<RaycastCommand> TraceRays;

	private static NativeList<SpherecastCommand> TraceSpheres;

	private static NativeArray<RaycastHit> RaycastHits;

	private static NativeArray<ColliderHit> ColliderHits;

	private static NativeArray<bool> TerrainIgnoreVolumeHits;

	private static NativeArray<int> QueryToBatchMap;

	private static BufferList<Collider> Colliders;

	public static NativeArray<PlayerSpeedhackState> PlayerSpeedhackStates;

	public static NativeArray<PlayerFlyhackState> PlayerFlyhackStates;

	public static RaycastHit isInsideRayHit;

	private static RaycastHit[] isInsideMeshRaycastHits = new RaycastHit[64];

	public static bool TestNoClipping(BasePlayer ply, Vector3 oldPos, Vector3 newPos, float radius, float backtracking, out Collider col, bool overlapVehicleLayer = false, BaseEntity ignoreEntity = null, bool forceCast = false, bool ignoreChildrenOfIgnoreEntity = false, bool skipVehicles = false)
	{
		int num = 1503731969;
		if (skipVehicles)
		{
			num &= -134225921;
		}
		Vector3 normalized = (newPos - oldPos).normalized;
		Vector3 vector = oldPos - normalized * backtracking;
		float magnitude = (newPos - vector).magnitude;
		Ray ray = new Ray(vector, normalized);
		if (GamePhysics.CheckCapsule(oldPos, newPos, radius, num, QueryTriggerInteraction.Ignore))
		{
			List<Collider> obj = Facepunch.Pool.Get<List<Collider>>();
			GamePhysics.OverlapCapsule(oldPos, newPos, radius, obj, num);
			bool recheck = false;
			bool recheckTerrain = false;
			for (int i = 0; i < obj.Count; i++)
			{
				Collider collider = obj[i];
				if (IsColliderBlocking(collider, ply, forceCast, !overlapVehicleLayer, ignoreEntity, ignoreChildrenOfIgnoreEntity, ref recheck, ref recheckTerrain))
				{
					col = collider;
					Facepunch.Pool.FreeUnmanaged(ref obj);
					return true;
				}
			}
			Facepunch.Pool.FreeUnmanaged(ref obj);
			if (recheck || recheckTerrain)
			{
				if (!recheckTerrain && ignoreEntity == null)
				{
					RaycastHit hitInfo;
					bool result = UnityEngine.Physics.Raycast(ray, out hitInfo, magnitude + radius, num, QueryTriggerInteraction.Ignore) || UnityEngine.Physics.SphereCast(ray, radius, out hitInfo, magnitude, num, QueryTriggerInteraction.Ignore);
					col = hitInfo.collider;
					return result;
				}
				RaycastHit hitInfo2;
				bool result2 = GamePhysics.Trace(ray, 0f, out hitInfo2, magnitude + radius, num, QueryTriggerInteraction.Ignore, ignoreEntity) || GamePhysics.Trace(ray, radius, out hitInfo2, magnitude, num, QueryTriggerInteraction.Ignore, ignoreEntity);
				col = hitInfo2.collider;
				return result2;
			}
		}
		col = null;
		return false;
	}

	private static bool IsColliderBlocking(Collider collider, BasePlayer ply, bool forceCast, bool forceCastVehicles, BaseEntity ignoreEntity, bool ignoreChildrenOfIgnoreEntity, ref bool recheck, ref bool recheckTerrain)
	{
		if (collider is TerrainCollider)
		{
			recheckTerrain = true;
			return false;
		}
		if (((int)collider.excludeLayers & 0x1000) == 4096)
		{
			return false;
		}
		if (forceCastVehicles && ((1 << collider.gameObject.layer) & 0x8002000) > 0)
		{
			recheck = true;
			return false;
		}
		BaseEntity baseEntity = GameObjectEx.ToBaseEntity(collider);
		if (((1 << collider.gameObject.layer) & 0x2000) > 0)
		{
			if (baseEntity is HotAirBalloon && UnityEngine.Time.time - ply.unparentTime <= 5f)
			{
				return false;
			}
			recheck = true;
			return false;
		}
		if (GamePhysics.CompareEntity(baseEntity, ignoreEntity))
		{
			return false;
		}
		if (ignoreChildrenOfIgnoreEntity && (bool)baseEntity && !baseEntity.ShouldAlwaysBlockNoClipChecks() && GamePhysics.CompareEntity(baseEntity.GetRootParentEntity(), ignoreEntity))
		{
			return false;
		}
		if (forceCast)
		{
			recheck = true;
			return false;
		}
		if (baseEntity != null && baseEntity.ShouldUseCastNoClipChecks())
		{
			recheck = true;
			return false;
		}
		if (ply.GetParentEntity() is ElevatorLift)
		{
			recheck = true;
			return false;
		}
		return true;
	}

	public static void TestAreNoClipping(ReadOnlySpan<BasePlayer> players, NativeArray<Vector3>.ReadOnly fromPos, NativeArray<Vector3>.ReadOnly toPos, NativeArray<Batch>.ReadOnly batches, NativeList<int> foundIndices, Span<Collider> foundColls)
	{
		using (TimeWarning.New("TestAreNoClipping"))
		{
			float noclip_backtracking = ConVar.AntiHack.noclip_backtracking;
			float num = BasePlayer.NoClipRadius(ConVar.AntiHack.noclip_margin);
			NativeListEx.Expand(ref LayerMasks, fromPos.Length, copyContents: false);
			BuildLayerMasksJob jobData = new BuildLayerMasksJob
			{
				LayerMasks = LayerMasks,
				Batches = batches,
				DefaultMask = 1503731969,
				NoVehicleMask = 1369506049
			};
			IJobExtensions.RunByRef(ref jobData);
			NativeArrayEx.Expand(ref PlayerRadii, fromPos.Length, NativeArrayOptions.UninitializedMemory, copyContents: false);
			FillJob<float> jobData2 = new FillJob<float>
			{
				Values = PlayerRadii,
				Value = num
			};
			IJobExtensions.RunByRef(ref jobData2);
			NativeArrayEx.Expand(ref TerrainIgnoreVolumeHits, fromPos.Length, NativeArrayOptions.UninitializedMemory, copyContents: false);
			GamePhysics.CheckCapsules(fromPos, toPos, PlayerRadii.AsReadOnly(), LayerMasks.AsReadOnly(), TerrainIgnoreVolumeHits, QueryTriggerInteraction.Ignore, GamePhysics.MasksToValidate.Terrain).Complete();
			NativeListEx.Expand(ref ToOverlapIndices, fromPos.Length, copyContents: false);
			GatherHitIndicesJob jobData3 = new GatherHitIndicesJob
			{
				Results = ToOverlapIndices,
				Hits = TerrainIgnoreVolumeHits.GetSubArray(0, fromPos.Length).AsReadOnly()
			};
			IJobExtensions.RunByRef(ref jobData3);
			if (ToOverlapIndices.IsEmpty)
			{
				return;
			}
			NativeArrayEx.Expand(ref QueryToBatchMap, fromPos.Length, NativeArrayOptions.UninitializedMemory, copyContents: false);
			BuildBatchLookupMapJob jobData4 = new BuildBatchLookupMapJob
			{
				Lookup = QueryToBatchMap,
				Batches = batches
			};
			IJobExtensions.RunByRef(ref jobData4);
			ToOverlapFrom.Resize(ToOverlapIndices.Length, NativeArrayOptions.UninitializedMemory);
			GatherJob<Vector3> jobData5 = new GatherJob<Vector3>
			{
				Results = ToOverlapFrom.AsArray(),
				Source = fromPos,
				Indices = ToOverlapIndices.AsReadOnly()
			};
			IJobExtensions.RunByRef(ref jobData5);
			ToOverlapTo.Resize(ToOverlapIndices.Length, NativeArrayOptions.UninitializedMemory);
			GatherJob<Vector3> jobData6 = new GatherJob<Vector3>
			{
				Results = ToOverlapTo.AsArray(),
				Source = toPos,
				Indices = ToOverlapIndices.AsReadOnly()
			};
			IJobExtensions.RunByRef(ref jobData6);
			ToOverlapLayerMasks.Resize(ToOverlapIndices.Length, NativeArrayOptions.UninitializedMemory);
			GatherJob<int> jobData7 = new GatherJob<int>
			{
				Results = ToOverlapLayerMasks.AsArray(),
				Source = LayerMasks.AsReadOnly(),
				Indices = ToOverlapIndices.AsReadOnly()
			};
			IJobExtensions.RunByRef(ref jobData7);
			int defaultMaxResultsPerQuery = GamePhysics.DefaultMaxResultsPerQuery;
			NativeArrayEx.Expand(ref ColliderHits, ToOverlapLayerMasks.Length * defaultMaxResultsPerQuery, NativeArrayOptions.UninitializedMemory, copyContents: false);
			GamePhysics.OverlapCapsules(ToOverlapFrom.AsReadOnly(), ToOverlapTo.AsReadOnly(), PlayerRadii.GetSubArray(0, ToOverlapLayerMasks.Length).AsReadOnly(), ToOverlapLayerMasks.AsReadOnly(), ColliderHits, defaultMaxResultsPerQuery, QueryTriggerInteraction.Ignore, GamePhysics.MasksToValidate.Terrain).Complete();
			NativeListEx.Expand(ref TraceIndices, ToOverlapIndices.Length, copyContents: false);
			NativeListEx.Expand(ref TraceRays, ToOverlapIndices.Length, copyContents: false);
			NativeListEx.Expand(ref RaycastIndices, ToOverlapIndices.Length, copyContents: false);
			NativeListEx.Expand(ref RaycastRays, ToOverlapIndices.Length, copyContents: false);
			using (TimeWarning.New("FilterOverlapResults"))
			{
				bool flag = false;
				for (int i = 0; i < ToOverlapIndices.Length; i++)
				{
					int num2 = ToOverlapIndices[i];
					int index = QueryToBatchMap[num2];
					Batch batch = batches[index];
					if (flag)
					{
						if ((object)foundColls[batch.PlayerIndex] != null)
						{
							continue;
						}
						flag = false;
					}
					BasePlayer ply = players[batch.PlayerIndex];
					bool force = batch.Force;
					bool castVehicleLayer = batch.CastVehicleLayer;
					bool recheck = false;
					bool recheckTerrain = false;
					Collider collider = null;
					for (int j = 0; j < defaultMaxResultsPerQuery; j++)
					{
						int index2 = i * defaultMaxResultsPerQuery + j;
						ColliderHit colliderHit = ColliderHits[index2];
						if (colliderHit.instanceID == 0)
						{
							break;
						}
						Collider collider2 = colliderHit.collider;
						if (IsColliderBlocking(collider2, ply, force, castVehicleLayer, null, ignoreChildrenOfIgnoreEntity: false, ref recheck, ref recheckTerrain))
						{
							flag = true;
							collider = collider2;
							break;
						}
					}
					int value = batch.PlayerIndex;
					if (flag)
					{
						foundIndices.Add(in value);
						foundColls[value] = collider;
					}
					else if (recheck || recheckTerrain)
					{
						Vector3 vector = ToOverlapFrom[i];
						Vector3 vector2 = ToOverlapTo[i];
						Vector3 normalized = (vector2 - vector).normalized;
						Vector3 vector3 = vector - normalized * noclip_backtracking;
						float magnitude = (vector2 - vector3).magnitude;
						new Ray(vector3, normalized);
						int layerMask = ToOverlapLayerMasks[i];
						QueryParameters queryParameters = new QueryParameters(layerMask, hitMultipleFaces: false, QueryTriggerInteraction.Ignore);
						RaycastCommand value2 = new RaycastCommand(vector3, normalized, queryParameters, magnitude + num);
						if (recheckTerrain)
						{
							TraceIndices.AddNoResize(num2);
							TraceRays.AddNoResize(value2);
						}
						else
						{
							RaycastIndices.AddNoResize(num2);
							RaycastRays.AddNoResize(value2);
						}
					}
				}
			}
			if (!TraceIndices.IsEmpty)
			{
				NativeArrayEx.Expand(ref RaycastHits, TraceIndices.Length * defaultMaxResultsPerQuery, NativeArrayOptions.UninitializedMemory, copyContents: false);
				GamePhysics.TraceRays(TraceRays.AsArray(), RaycastHits, defaultMaxResultsPerQuery, traceWater: false);
				using (TimeWarning.New("GatherRays"))
				{
					int length = 0;
					NativeListEx.Expand(ref TraceSpheres, TraceIndices.Length, copyContents: false);
					for (int k = 0; k < TraceIndices.Length; k++)
					{
						if (!RecordNoclip(RaycastHits[k * defaultMaxResultsPerQuery], TraceIndices[k], batches, foundIndices, foundColls))
						{
							TraceIndices[length++] = TraceIndices[k];
							RaycastCommand raycastCommand = TraceRays[k];
							TraceSpheres.Add(new SpherecastCommand(raycastCommand.from, num, raycastCommand.direction, raycastCommand.queryParameters, raycastCommand.distance - num));
						}
					}
					TraceIndices.Resize(length, NativeArrayOptions.UninitializedMemory);
				}
				if (!TraceIndices.IsEmpty)
				{
					GamePhysics.TraceSpheres(TraceSpheres.AsArray(), RaycastHits, defaultMaxResultsPerQuery, traceWater: false);
					using (TimeWarning.New("GatherSpheres"))
					{
						for (int l = 0; l < TraceIndices.Length; l++)
						{
							RecordNoclip(RaycastHits[l * defaultMaxResultsPerQuery], TraceIndices[l], batches, foundIndices, foundColls);
						}
					}
				}
			}
			if (RaycastIndices.IsEmpty)
			{
				return;
			}
			if (!TraceIndices.IsEmpty)
			{
				using (TimeWarning.New("SkipDupeRaycasts"))
				{
					int length2 = 0;
					for (int m = 0; m < RaycastIndices.Length; m++)
					{
						int num3 = RaycastIndices[m];
						int index3 = QueryToBatchMap[num3];
						if ((object)foundColls[batches[index3].PlayerIndex] == null)
						{
							int index4 = length2++;
							RaycastIndices[index4] = num3;
							RaycastRays[index4] = RaycastRays[m];
						}
					}
					RaycastIndices.Resize(length2, NativeArrayOptions.UninitializedMemory);
					RaycastRays.Resize(length2, NativeArrayOptions.UninitializedMemory);
				}
			}
			if (!RaycastIndices.IsEmpty)
			{
				using (TimeWarning.New("RayCasts"))
				{
					NativeArrayEx.Expand(ref RaycastHits, RaycastIndices.Length, NativeArrayOptions.UninitializedMemory, copyContents: false);
					RaycastCommand.ScheduleBatch(RaycastRays.AsArray(), RaycastHits, 1).Complete();
					int length3 = 0;
					NativeListEx.Expand(ref RaycastSpheres, RaycastIndices.Length, copyContents: false);
					for (int n = 0; n < RaycastIndices.Length; n++)
					{
						if (!RecordNoclip(RaycastHits[n], RaycastIndices[n], batches, foundIndices, foundColls))
						{
							RaycastIndices[length3++] = RaycastIndices[n];
							RaycastCommand raycastCommand2 = RaycastRays[n];
							SpherecastCommand value3 = new SpherecastCommand(raycastCommand2.from, num, raycastCommand2.direction, raycastCommand2.queryParameters, raycastCommand2.distance - num);
							RaycastSpheres.AddNoResize(value3);
						}
					}
					RaycastIndices.Resize(length3, NativeArrayOptions.UninitializedMemory);
				}
			}
			if (RaycastIndices.IsEmpty)
			{
				return;
			}
			using (TimeWarning.New("SphereCasts"))
			{
				SpherecastCommand.ScheduleBatch(RaycastSpheres.AsArray(), RaycastHits, 1).Complete();
				for (int num4 = 0; num4 < RaycastIndices.Length; num4++)
				{
					RecordNoclip(RaycastHits[num4], RaycastIndices[num4], batches, foundIndices, foundColls);
				}
			}
		}
		static bool RecordNoclip(RaycastHit hit, int queryIndex, NativeArray<Batch>.ReadOnly readOnly, NativeList<int> nativeList, Span<Collider> span)
		{
			bool num5 = hit.colliderInstanceID != 0;
			if (num5)
			{
				int index5 = QueryToBatchMap[queryIndex];
				int value4 = readOnly[index5].PlayerIndex;
				if ((object)span[value4] == null)
				{
					nativeList.Add(in value4);
					span[value4] = hit.collider;
				}
			}
			return num5;
		}
	}

	public static void Cycle()
	{
		float num = UnityEngine.Time.unscaledTime - 60f;
		if (groupedLogs.Count <= 0)
		{
			return;
		}
		GroupedLog groupedLog = groupedLogs.Peek();
		while (groupedLog.firstLogTime <= num)
		{
			GroupedLog obj = groupedLogs.Dequeue();
			LogToConsole(obj.playerName, obj.antiHackType, $"{obj.message} (x{obj.num})", obj.averagePos);
			Facepunch.Pool.Free(ref obj);
			if (groupedLogs.Count != 0)
			{
				groupedLog = groupedLogs.Peek();
				continue;
			}
			break;
		}
	}

	public static void ResetTimer(BasePlayer ply)
	{
		ply.lastViolationTime = UnityEngine.Time.realtimeSinceStartup;
		ply.lastMovementViolationTime = UnityEngine.Time.realtimeSinceStartup;
	}

	public static bool ShouldIgnore(BasePlayer ply)
	{
		using (TimeWarning.New("AntiHack.ShouldIgnore"))
		{
			if (ply.IsFlying)
			{
				ply.lastAdminCheatTime = UnityEngine.Time.realtimeSinceStartup;
			}
			else if ((ply.IsAdmin || ply.IsDeveloper) && ply.lastAdminCheatTime == 0f)
			{
				ply.lastAdminCheatTime = UnityEngine.Time.realtimeSinceStartup;
			}
			if (ply.IsAdmin)
			{
				if (ConVar.AntiHack.userlevel < 1)
				{
					return true;
				}
				if (ConVar.AntiHack.admincheat && ply.UsedAdminCheat())
				{
					return true;
				}
			}
			if (ply.IsDeveloper)
			{
				if (ConVar.AntiHack.userlevel < 2)
				{
					return true;
				}
				if (ConVar.AntiHack.admincheat && ply.UsedAdminCheat())
				{
					return true;
				}
			}
			if (ply.IsSpectating())
			{
				return true;
			}
			if (ply.isInvisible)
			{
				return true;
			}
			return false;
		}
	}

	public static void InitInternalState(int initCap)
	{
		DisposeInternalState();
		DeltaTimes = new NativeArray<float>(initCap, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
		FindIndexWorkBuffer = new NativeArray<bool>(initCap, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
		ValidIndexAccum1 = new NativeList<int>(initCap, Allocator.Persistent);
		ValidIndexAccum2 = new NativeList<int>(initCap, Allocator.Persistent);
		InvalidIndices = new NativeList<int>(initCap, Allocator.Persistent);
		From = new NativeList<Vector3>(initCap, Allocator.Persistent);
		To = new NativeList<Vector3>(initCap, Allocator.Persistent);
		Batches = new NativeList<Batch>(initCap, Allocator.Persistent);
		LayerMasks = new NativeList<int>(initCap, Allocator.Persistent);
		PlayerRadii = new NativeArray<float>(initCap, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
		ToOverlapIndices = new NativeList<int>(initCap, Allocator.Persistent);
		Matrices = new NativeList<Matrix4x4>(initCap, Allocator.Persistent);
		ToOverlapFrom = new NativeList<Vector3>(initCap, Allocator.Persistent);
		ToOverlapTo = new NativeList<Vector3>(initCap, Allocator.Persistent);
		ToOverlapLayerMasks = new NativeList<int>(initCap, Allocator.Persistent);
		RaycastIndices = new NativeList<int>(initCap, Allocator.Persistent);
		RaycastRays = new NativeList<RaycastCommand>(initCap, Allocator.Persistent);
		RaycastSpheres = new NativeList<SpherecastCommand>(initCap, Allocator.Persistent);
		TraceIndices = new NativeList<int>(initCap, Allocator.Persistent);
		TraceRays = new NativeList<RaycastCommand>(initCap, Allocator.Persistent);
		TraceSpheres = new NativeList<SpherecastCommand>(initCap, Allocator.Persistent);
		RaycastHits = new NativeArray<RaycastHit>(initCap, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
		ColliderHits = new NativeArray<ColliderHit>(initCap, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
		TerrainIgnoreVolumeHits = new NativeArray<bool>(initCap, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
		QueryToBatchMap = new NativeArray<int>(initCap, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
		Colliders = new BufferList<Collider>(initCap);
		PlayerSpeedhackStates = new NativeArray<PlayerSpeedhackState>(initCap, Allocator.Persistent);
		PlayerFlyhackStates = new NativeArray<PlayerFlyhackState>(initCap, Allocator.Persistent);
	}

	public static void DisposeInternalState()
	{
		NativeArrayEx.SafeDispose(ref DeltaTimes);
		NativeArrayEx.SafeDispose(ref FindIndexWorkBuffer);
		NativeListEx.SafeDispose(ref ValidIndexAccum1);
		NativeListEx.SafeDispose(ref ValidIndexAccum2);
		NativeListEx.SafeDispose(ref InvalidIndices);
		NativeListEx.SafeDispose(ref From);
		NativeListEx.SafeDispose(ref To);
		NativeListEx.SafeDispose(ref Batches);
		NativeListEx.SafeDispose(ref LayerMasks);
		NativeArrayEx.SafeDispose(ref PlayerRadii);
		NativeListEx.SafeDispose(ref ToOverlapIndices);
		NativeListEx.SafeDispose(ref Matrices);
		NativeListEx.SafeDispose(ref ToOverlapFrom);
		NativeListEx.SafeDispose(ref ToOverlapTo);
		NativeListEx.SafeDispose(ref ToOverlapLayerMasks);
		NativeListEx.SafeDispose(ref RaycastIndices);
		NativeListEx.SafeDispose(ref RaycastRays);
		NativeListEx.SafeDispose(ref RaycastSpheres);
		NativeListEx.SafeDispose(ref TraceIndices);
		NativeListEx.SafeDispose(ref TraceRays);
		NativeListEx.SafeDispose(ref TraceSpheres);
		NativeArrayEx.SafeDispose(ref RaycastHits);
		NativeArrayEx.SafeDispose(ref ColliderHits);
		NativeArrayEx.SafeDispose(ref TerrainIgnoreVolumeHits);
		NativeArrayEx.SafeDispose(ref QueryToBatchMap);
		Colliders = null;
		NativeArrayEx.SafeDispose(ref PlayerSpeedhackStates);
		NativeArrayEx.SafeDispose(ref PlayerFlyhackStates);
	}

	public static void OnPlayerAddedToCache(BasePlayer player, StableObjectArray<BasePlayer> cache, int index)
	{
		if (ConVar.Server.UsePlayerUpdateJobs >= 3)
		{
			NativeArrayEx.Expand(ref PlayerSpeedhackStates, cache.Capacity);
			ref PlayerSpeedhackState reference = ref ((Span<PlayerSpeedhackState>)PlayerSpeedhackStates)[index];
			reference.PauseTime = player.speedhackPauseTime;
			reference.Distance = player.speedhackDistance;
			reference.ExtraSpeed = player.speedhackExtraSpeed;
			reference.ExtraSpeedTime = player.speedhackExtraSpeedTime;
			NativeArrayEx.Expand(ref PlayerFlyhackStates, cache.Capacity);
			ref PlayerFlyhackState reference2 = ref ((Span<PlayerFlyhackState>)PlayerFlyhackStates)[index];
			reference2.PauseTime = player.flyhackPauseTime;
			reference2.VerticalDistance = player.flyhackDistanceVertical;
			reference2.HorizontalDistance = player.flyhackDistanceHorizontal;
			reference2.IsInAir = player.isInAir;
			reference2.LastInAirTime = player.lastInAirTime;
			reference2.LastGroundedPosition = player.lastGroundedPosition;
		}
	}

	public static void OnPlayerRemovedFromCache(BasePlayer player, int movedFrom, int movedTo)
	{
		if (ConVar.Server.UsePlayerUpdateJobs >= 3 && movedTo != movedFrom)
		{
			Debug.Assert(movedTo < movedFrom, "Unexpected swap indices, expecting to swap from end to earlier in range!");
			PlayerSpeedhackStates[movedTo] = PlayerSpeedhackStates[movedFrom];
			PlayerFlyhackStates[movedTo] = PlayerFlyhackStates[movedFrom];
		}
		player.ResetAntiHack(movedFrom, PlayerSpeedhackStates, PlayerFlyhackStates);
	}

	internal static void ValidateMoves(ReadOnlySpan<BasePlayer> players, TickInterpolatorCache.ReadOnlyState tickCache, NativeArray<BasePlayer.CachedState> stateCache, NativeArray<int>.ReadOnly indices, NativeArray<BasePlayer.PositionChange> results)
	{
		using (TimeWarning.New("AntiHack.ValidateMoves"))
		{
			NativeArrayEx.Expand(ref DeltaTimes, players.Length, NativeArrayOptions.UninitializedMemory, copyContents: false);
			if (ConVar.Server.UsePlayerUpdateJobs >= 3)
			{
				NativeArrayEx.Expand(ref PlayerSpeedhackStates, players.Length);
				NativeArrayEx.Expand(ref PlayerFlyhackStates, players.Length);
			}
			NativeListEx.Expand(ref ValidIndexAccum1, indices.Length, copyContents: false);
			NativeListEx.Expand(ref ValidIndexAccum2, indices.Length, copyContents: false);
			ValidIndexAccum1.Clear();
			ValidIndexAccum2.Clear();
			using (TimeWarning.New("ShouldIgnore"))
			{
				foreach (int item in indices)
				{
					int value = item;
					BasePlayer basePlayer = players[value];
					if (ShouldIgnore(basePlayer))
					{
						results[value] = BasePlayer.PositionChange.Valid;
						continue;
					}
					ValidIndexAccum1.Add(in value);
					DeltaTimes[value] = basePlayer.TickDeltaTime;
				}
			}
			NativeListEx.Expand(ref InvalidIndices, ValidIndexAccum1.Length, copyContents: false);
			InvalidIndices.Clear();
			if (Colliders.Capacity < players.Length)
			{
				Colliders.Resize(players.Length);
			}
			AreNoClipping(players, tickCache, DeltaTimes.AsReadOnly(), ValidIndexAccum1.AsReadOnly(), InvalidIndices, Colliders.Buffer);
			NativeArrayEx.Expand(ref FindIndexWorkBuffer, players.Length, NativeArrayOptions.UninitializedMemory, copyContents: false);
			FindValidIndicesJob jobData = new FindValidIndicesJob
			{
				ValidIndices = ValidIndexAccum2,
				WorkBuffer = FindIndexWorkBuffer,
				InvalidIndices = InvalidIndices.AsReadOnly(),
				AllIndices = ValidIndexAccum1.AsReadOnly()
			};
			IJobExtensions.RunByRef(ref jobData);
			using (TimeWarning.New("NoClipRejections"))
			{
				foreach (int invalidIndex in InvalidIndices)
				{
					if (DeltaTimes[invalidIndex] > ConVar.AntiHack.maxdeltatime)
					{
						results[invalidIndex] = BasePlayer.PositionChange.Invalid;
						continue;
					}
					BasePlayer obj = players[invalidIndex];
					Vector3 startPoint = TickInterpolatorCache.GetStartPoint(tickCache, invalidIndex);
					Vector3 endPoint = TickInterpolatorCache.GetEndPoint(tickCache, invalidIndex);
					TickInterpolatorCache.PlayerInfo playerInfo = tickCache.Infos[invalidIndex];
					Facepunch.Rust.Analytics.Azure.OnNoclipViolation(obj, startPoint, endPoint, playerInfo.Count, Colliders[invalidIndex]);
					AddViolation(obj, AntiHackType.NoClip, ConVar.AntiHack.noclip_penalty * playerInfo.Length, Colliders[invalidIndex].gameObject);
					if (ConVar.AntiHack.noclip_reject)
					{
						results[invalidIndex] = BasePlayer.PositionChange.Invalid;
					}
				}
			}
			Array.Clear(Colliders.Buffer, 0, Colliders.Capacity);
			NativeList<int> validIndexAccum = ValidIndexAccum2;
			NativeList<int> validIndexAccum2 = ValidIndexAccum1;
			ValidIndexAccum1 = validIndexAccum;
			ValidIndexAccum2 = validIndexAccum2;
			ValidIndexAccum2.Clear();
			InvalidIndices.Clear();
			if (ConVar.Server.UsePlayerUpdateJobs >= 3)
			{
				if (ValidIndexAccum1.Length > 0)
				{
					using NativeArray<bool> results2 = new NativeArray<bool>(ValidIndexAccum1.Length, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);
					AreSpeeding(players, tickCache, stateCache.AsReadOnly(), PlayerSpeedhackStates, DeltaTimes.AsReadOnly(), ValidIndexAccum1.AsReadOnly(), results2);
					for (int i = 0; i < ValidIndexAccum1.Length; i++)
					{
						bool num = results2[i];
						int value2 = ValidIndexAccum1[i];
						if (num)
						{
							InvalidIndices.Add(in value2);
						}
						else
						{
							ValidIndexAccum2.Add(in value2);
						}
					}
				}
			}
			else
			{
				foreach (int item2 in ValidIndexAccum1)
				{
					int value3 = item2;
					BasePlayer ply = players[value3];
					float deltaTime = DeltaTimes[value3];
					BasePlayer.CachedState initialState = stateCache[value3];
					if (IsSpeeding(ply, tickCache, deltaTime, in initialState))
					{
						InvalidIndices.Add(in value3);
					}
					else
					{
						ValidIndexAccum2.Add(in value3);
					}
				}
			}
			using (TimeWarning.New("IsSpeedingRejections"))
			{
				foreach (int invalidIndex2 in InvalidIndices)
				{
					if (DeltaTimes[invalidIndex2] > ConVar.AntiHack.maxdeltatime)
					{
						results[invalidIndex2] = BasePlayer.PositionChange.Invalid;
						continue;
					}
					BasePlayer obj2 = players[invalidIndex2];
					Vector3 startPoint2 = TickInterpolatorCache.GetStartPoint(tickCache, invalidIndex2);
					Vector3 endPoint2 = TickInterpolatorCache.GetEndPoint(tickCache, invalidIndex2);
					TickInterpolatorCache.PlayerInfo playerInfo2 = tickCache.Infos[invalidIndex2];
					Facepunch.Rust.Analytics.Azure.OnSpeedhackViolation(obj2, startPoint2, endPoint2, playerInfo2.Count);
					AddViolation(obj2, AntiHackType.SpeedHack, ConVar.AntiHack.speedhack_penalty * playerInfo2.Length);
					if (ConVar.AntiHack.speedhack_reject)
					{
						results[invalidIndex2] = BasePlayer.PositionChange.Invalid;
					}
				}
			}
			NativeList<int> validIndexAccum3 = ValidIndexAccum2;
			validIndexAccum2 = ValidIndexAccum1;
			ValidIndexAccum1 = validIndexAccum3;
			ValidIndexAccum2 = validIndexAccum2;
			ValidIndexAccum2.Clear();
			InvalidIndices.Clear();
			if (ConVar.Server.UsePlayerUpdateJobs >= 3)
			{
				if (ValidIndexAccum1.Length > 0)
				{
					using NativeArray<bool> results3 = new NativeArray<bool>(ValidIndexAccum1.Length, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);
					AreFlying(players, tickCache, stateCache.AsReadOnly(), PlayerFlyhackStates, DeltaTimes.AsReadOnly(), ValidIndexAccum1.AsReadOnly(), results3);
					for (int j = 0; j < ValidIndexAccum1.Length; j++)
					{
						bool num2 = results3[j];
						int value4 = ValidIndexAccum1[j];
						if (num2)
						{
							InvalidIndices.Add(in value4);
						}
						else
						{
							ValidIndexAccum2.Add(in value4);
						}
					}
				}
			}
			else
			{
				foreach (int item3 in ValidIndexAccum1)
				{
					int value5 = item3;
					BasePlayer ply2 = players[value5];
					float deltaTime2 = DeltaTimes[value5];
					BasePlayer.CachedState initialState2 = stateCache[value5];
					if (IsFlying(ply2, tickCache, deltaTime2, in initialState2))
					{
						InvalidIndices.Add(in value5);
					}
					else
					{
						ValidIndexAccum2.Add(in value5);
					}
				}
			}
			using (TimeWarning.New("IsFlyingRejections"))
			{
				foreach (int invalidIndex3 in InvalidIndices)
				{
					int value6 = invalidIndex3;
					if (DeltaTimes[value6] > ConVar.AntiHack.maxdeltatime)
					{
						results[value6] = BasePlayer.PositionChange.Invalid;
						continue;
					}
					BasePlayer basePlayer2 = players[value6];
					Vector3 startPoint3 = TickInterpolatorCache.GetStartPoint(tickCache, value6);
					Vector3 endPoint3 = TickInterpolatorCache.GetEndPoint(tickCache, value6);
					TickInterpolatorCache.PlayerInfo playerInfo3 = tickCache.Infos[value6];
					Facepunch.Rust.Analytics.Azure.OnFlyhackViolation(basePlayer2, startPoint3, endPoint3, playerInfo3.Count);
					AddViolation(basePlayer2, AntiHackType.FlyHack, ConVar.AntiHack.flyhack_penalty * playerInfo3.Length);
					if (!ConVar.AntiHack.flyhack_reject)
					{
						continue;
					}
					results[value6] = BasePlayer.PositionChange.Invalid;
					Vector3 vector = default(Vector3);
					vector = ((ConVar.Server.UsePlayerUpdateJobs < 3 || basePlayer2.ActivePlayerInd == -1) ? basePlayer2.lastGroundedPosition : PlayerFlyhackStates[basePlayer2.ActivePlayerInd].LastGroundedPosition);
					if (vector == default(Vector3) && basePlayer2.IsConnected)
					{
						ValidIndexAccum2.Add(in value6);
					}
					else if (Vector3.Distance(vector, basePlayer2.transform.position) <= 10f)
					{
						Collider col;
						bool num3 = TestNoClipping(basePlayer2, basePlayer2.transform.position, vector, BasePlayer.NoClipRadius(ConVar.AntiHack.noclip_margin), ConVar.AntiHack.noclip_backtracking, out col);
						Vector3 start = vector + new Vector3(0f, BasePlayer.GetRadius(), 0f);
						Vector3 end = vector + new Vector3(0f, basePlayer2.GetHeight() - BasePlayer.GetRadius(), 0f);
						if (!num3 && !UnityEngine.Physics.CheckCapsule(start, end, BasePlayer.GetRadius(), 1537286401))
						{
							basePlayer2.MovePosition(vector);
							basePlayer2.ClientRPC(RpcTarget.Player("ForcePositionTo", basePlayer2), basePlayer2.transform.position);
							basePlayer2.violationLevel = 0f;
						}
					}
				}
			}
			NativeList<int> validIndexAccum4 = ValidIndexAccum2;
			validIndexAccum2 = ValidIndexAccum1;
			ValidIndexAccum1 = validIndexAccum4;
			ValidIndexAccum2 = validIndexAccum2;
			ValidIndexAccum2.Clear();
			InvalidIndices.Clear();
			using (TimeWarning.New("TickOverflowValidation"))
			{
				foreach (int item4 in ValidIndexAccum1)
				{
					int value7 = item4;
					BasePlayer basePlayer3 = players[value7];
					if (DeltaTimes[value7] < ConVar.AntiHack.tick_buffer_server_lag_threshold && ConVar.AntiHack.tick_buffer_preventions && (float)basePlayer3.rawTickCount >= ConVar.AntiHack.tick_buffer_reject_threshold * (float)Player.tickrate_cl)
					{
						Log(basePlayer3, AntiHackType.Ticks, $"Player had too many ticks buffered ({basePlayer3.rawTickCount})", logToAnalytics: false);
						Vector3 startPoint4 = TickInterpolatorCache.GetStartPoint(tickCache, value7);
						Vector3 endPoint4 = TickInterpolatorCache.GetEndPoint(tickCache, value7);
						Facepunch.Rust.Analytics.Azure.OnTickViolation(basePlayer3, startPoint4, endPoint4, tickCache.Infos[value7].Count);
						results[value7] = BasePlayer.PositionChange.Invalid;
					}
					else
					{
						ValidIndexAccum2.Add(in value7);
					}
				}
			}
			NativeList<int> validIndexAccum5 = ValidIndexAccum2;
			validIndexAccum2 = ValidIndexAccum1;
			ValidIndexAccum1 = validIndexAccum5;
			ValidIndexAccum2 = validIndexAccum2;
			ValidIndexAccum2.Clear();
			using (TimeWarning.New("MarkPositionsValid"))
			{
				foreach (int item5 in ValidIndexAccum1)
				{
					results[item5] = BasePlayer.PositionChange.Valid;
				}
			}
		}
	}

	public static void ValidateAgainstTerrain(StableObjectArray<BasePlayer> playerCache)
	{
		using (TimeWarning.New("ValidateAgainstTerrain"))
		{
			int num = UnityEngine.Time.frameCount % ConVar.AntiHack.terrain_timeslice;
			ReadOnlySpan<BasePlayer> objects = playerCache.Objects;
			for (int i = 0; i < objects.Length; i++)
			{
				BasePlayer basePlayer = objects[i];
				int num2 = (int)(basePlayer.net.ID.Value % (ulong)ConVar.AntiHack.terrain_timeslice);
				if (num == num2 && !ShouldIgnore(basePlayer))
				{
					bool flag = false;
					if (IsInsideTerrain(basePlayer))
					{
						flag = true;
						AddViolation(basePlayer, AntiHackType.InsideTerrain, ConVar.AntiHack.terrain_penalty);
					}
					else if (ConVar.AntiHack.terrain_check_geometry && IsInsideMesh(basePlayer.eyes.position))
					{
						flag = true;
						AddViolation(basePlayer, AntiHackType.InsideGeometry, ConVar.AntiHack.terrain_penalty);
						Log(basePlayer, AntiHackType.InsideGeometry, "Seems to be clipped inside " + isInsideRayHit.collider.name);
					}
					if (flag && ConVar.AntiHack.terrain_kill)
					{
						Facepunch.Rust.Analytics.Azure.OnTerrainHackViolation(basePlayer);
						basePlayer.Hurt(1000f, DamageType.Suicide, basePlayer, useProtection: false);
					}
				}
			}
		}
	}

	public static void ValidateEyeHistory(BasePlayer ply)
	{
		using (TimeWarning.New("AntiHack.ValidateEyeHistory"))
		{
			for (int i = 0; i < ply.eyeHistory.Count; i++)
			{
				Vector3 vector = ply.eyeHistory[i];
				if (ply.tickHistory.Distance(ply, vector) > ConVar.AntiHack.eye_history_forgiveness)
				{
					AddViolation(ply, AntiHackType.EyeHack, ConVar.AntiHack.eye_history_penalty);
					Facepunch.Rust.Analytics.Azure.OnEyehackViolation(ply, vector);
				}
			}
			ply.eyeHistory.Clear();
		}
	}

	public static bool IsInsideTerrain(BasePlayer ply)
	{
		if (ply.IsInTutorial || DeepSeaManager.IsInsideDeepSea(ply))
		{
			return false;
		}
		return TestInsideTerrain(ply.transform.position);
	}

	public static bool TestInsideTerrain(Vector3 pos)
	{
		using (TimeWarning.New("AntiHack.TestInsideTerrain"))
		{
			if (!TerrainMeta.TerrainRenderer)
			{
				return false;
			}
			if (!TerrainMeta.HeightMap)
			{
				return false;
			}
			if (!TerrainMeta.Collision)
			{
				return false;
			}
			float terrain_padding = ConVar.AntiHack.terrain_padding;
			float height = TerrainMeta.HeightMap.GetHeight(pos);
			if (pos.y > height - terrain_padding)
			{
				return false;
			}
			float num = TerrainMeta.SampleTerrainMeshHeight(pos);
			if (pos.y > num - terrain_padding)
			{
				return false;
			}
			if (TerrainMeta.Collision.GetIgnore(pos))
			{
				return false;
			}
			return true;
		}
	}

	public static void TestInsideTerrain(NativeArray<Vector3>.ReadOnly posi, NativeArray<bool> results)
	{
		using (TimeWarning.New("AntiHack.TestInsideTerrain"))
		{
			if (!TerrainMeta.TerrainRenderer || !TerrainMeta.HeightMap || !TerrainMeta.Collision)
			{
				for (int i = 0; i < results.Length; i++)
				{
					results[i] = false;
				}
				return;
			}
			NativeArray<float> results2 = new NativeArray<float>(posi.Length, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);
			JobHandle heights = TerrainMeta.HeightMap.GetHeights(posi, results2);
			JobHandle.ScheduleBatchedJobs();
			NativeArray<float> nativeArray = new NativeArray<float>(posi.Length, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);
			for (int j = 0; j < posi.Length; j++)
			{
				nativeArray[j] = TerrainMeta.SampleTerrainMeshHeight(posi[j]);
			}
			heights.Complete();
			NativeList<int> indicesToCheck = new NativeList<int>(posi.Length, Allocator.TempJob);
			NativeArray<Vector3> posiToCheck = new NativeArray<Vector3>(posi.Length, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);
			NativeArray<float> radiiToCheck = new NativeArray<float>(posi.Length, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);
			InsideTerrainHeightsChecksJob jobData = new InsideTerrainHeightsChecksJob
			{
				Results = results,
				IndicesToCheck = indicesToCheck,
				PosiToCheck = posiToCheck,
				RadiiToCheck = radiiToCheck,
				Posi = posi,
				HeightMapHeights = results2.AsReadOnly(),
				TerrainHeights = nativeArray.AsReadOnly(),
				TerrainPadding = ConVar.AntiHack.terrain_padding,
				RadiusToCheck = 0.01f
			};
			IJobExtensions.RunByRef(ref jobData);
			results2.Dispose();
			nativeArray.Dispose();
			if (!indicesToCheck.IsEmpty)
			{
				NativeArray<Vector3> subArray = posiToCheck.GetSubArray(0, indicesToCheck.Length);
				NativeArray<float> subArray2 = radiiToCheck.GetSubArray(0, indicesToCheck.Length);
				NativeArray<bool> results3 = new NativeArray<bool>(indicesToCheck.Length, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);
				TerrainMeta.Collision.GetIgnore(subArray.AsReadOnly(), subArray2.AsReadOnly(), results3);
				ScatterInvertedBool jobData2 = new ScatterInvertedBool
				{
					To = results,
					From = results3.AsReadOnly(),
					Indices = indicesToCheck.AsReadOnly()
				};
				IJobExtensions.RunByRef(ref jobData2);
				results3.Dispose();
			}
			radiiToCheck.Dispose();
			posiToCheck.Dispose();
			indicesToCheck.Dispose();
		}
	}

	public static bool IsInsideMesh(Vector3 pos)
	{
		if (ConVar.AntiHack.mesh_inside_check_distance <= 0f)
		{
			return false;
		}
		bool queriesHitBackfaces = UnityEngine.Physics.queriesHitBackfaces;
		if (ConVar.AntiHack.use_legacy_mesh_inside_check)
		{
			UnityEngine.Physics.queriesHitBackfaces = true;
			if (UnityEngine.Physics.Raycast(pos, Vector3.up, out isInsideRayHit, ConVar.AntiHack.mesh_inside_check_distance, 65536))
			{
				UnityEngine.Physics.queriesHitBackfaces = queriesHitBackfaces;
				return Vector3.Dot(Vector3.up, isInsideRayHit.normal) > 0f;
			}
			UnityEngine.Physics.queriesHitBackfaces = queriesHitBackfaces;
			return false;
		}
		UnityEngine.Physics.queriesHitBackfaces = true;
		int num = UnityEngine.Physics.RaycastNonAlloc(pos, Vector3.up, isInsideMeshRaycastHits, ConVar.AntiHack.mesh_inside_check_distance, 65536);
		UnityEngine.Physics.queriesHitBackfaces = queriesHitBackfaces;
		SortHitsByDistance(isInsideMeshRaycastHits, num);
		Collider collider = null;
		for (int i = 0; i < num; i++)
		{
			RaycastHit raycastHit = isInsideMeshRaycastHits[i];
			if (raycastHit.collider.TryGetComponent<ColliderInfo>(out var component) && component.HasFlag(ColliderInfo.Flags.AllowBuildInsideMesh))
			{
				continue;
			}
			if (Vector3.Dot(Vector3.up, raycastHit.normal) > 0f)
			{
				if (collider != raycastHit.collider)
				{
					isInsideRayHit = raycastHit;
					return true;
				}
			}
			else
			{
				collider = raycastHit.collider;
			}
		}
		return false;
	}

	public static void AreInsideMesh(NativeArray<Vector3>.ReadOnly posi, NativeArray<bool> results)
	{
		if (ConVar.AntiHack.mesh_inside_check_distance <= 0f)
		{
			for (int i = 0; i < results.Length; i++)
			{
				results[i] = false;
			}
			return;
		}
		NativeArray<RaycastCommand> commands = new NativeArray<RaycastCommand>(posi.Length, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);
		GenerateInsideMeshCommandsJob jobData = new GenerateInsideMeshCommandsJob
		{
			Commands = commands,
			Posi = posi,
			Distance = ConVar.AntiHack.mesh_inside_check_distance
		};
		int batchSize = GamePhysics.GetBatchSize(posi.Length);
		IJobForExtensions.ScheduleParallel(jobData, posi.Length, batchSize, default(JobHandle)).Complete();
		NativeArray<RaycastHit> results2 = new NativeArray<RaycastHit>(posi.Length, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);
		int batchSize2 = GamePhysics.GetBatchSize(commands.Length);
		RaycastCommand.ScheduleBatch(commands, results2, batchSize2).Complete();
		commands.Dispose();
		IJobForExtensions.ScheduleParallel(new CheckInsideMeshHitsJob
		{
			Results = results,
			Hits = results2.AsReadOnly()
		}, posi.Length, batchSize, default(JobHandle)).Complete();
		results2.Dispose();
	}

	public static void AreInsideMesh(NativeArray<Vector3>.ReadOnly posi, NativeArray<RaycastHit> hits)
	{
		if (ConVar.AntiHack.mesh_inside_check_distance <= 0f)
		{
			for (int i = 0; i < hits.Length; i++)
			{
				hits[i] = default(RaycastHit);
			}
			return;
		}
		NativeArray<RaycastCommand> commands = new NativeArray<RaycastCommand>(posi.Length, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);
		GenerateInsideMeshCommandsJob jobData = new GenerateInsideMeshCommandsJob
		{
			Commands = commands,
			Posi = posi,
			Distance = ConVar.AntiHack.mesh_inside_check_distance
		};
		int batchSize = GamePhysics.GetBatchSize(posi.Length);
		IJobForExtensions.ScheduleParallel(jobData, posi.Length, batchSize, default(JobHandle)).Complete();
		int batchSize2 = GamePhysics.GetBatchSize(commands.Length);
		RaycastCommand.ScheduleBatch(commands, hits, batchSize2).Complete();
		commands.Dispose();
		IJobForExtensions.ScheduleParallel(new FilterInsideMeshHitsJob
		{
			Hits = hits
		}, posi.Length, batchSize, default(JobHandle)).Complete();
	}

	private static void SortHitsByDistance(RaycastHit[] hits, int maxLength)
	{
		for (int i = 0; i < maxLength - 1; i++)
		{
			int num = i;
			for (int j = i + 1; j < maxLength; j++)
			{
				if (hits[j].distance < hits[num].distance)
				{
					num = j;
				}
			}
			if (num != i)
			{
				RaycastHit raycastHit = hits[i];
				hits[i] = hits[num];
				hits[num] = raycastHit;
			}
		}
	}

	public static bool IsNoClipping(BasePlayer ply, TickInterpolatorCache.ReadOnlyState ticks, float deltaTime, out Collider collider)
	{
		collider = null;
		using (TimeWarning.New("AntiHack.IsNoClipping"))
		{
			ply.vehiclePauseTime = Mathf.Max(0f, ply.vehiclePauseTime - deltaTime);
			ply.forceCastTime = Mathf.Max(0f, ply.forceCastTime - deltaTime);
			if (ConVar.AntiHack.noclip_protection <= 0)
			{
				return false;
			}
			if (ticks.Infos[ply.ActivePlayerInd].Count == 0)
			{
				return false;
			}
			bool flag = ply.transform.parent == null;
			Matrix4x4 matrix4x = (flag ? Matrix4x4.identity : ply.transform.parent.localToWorldMatrix);
			Vector3 startPoint = TickInterpolatorCache.GetStartPoint(ticks, ply.ActivePlayerInd);
			Vector3 endPoint = TickInterpolatorCache.GetEndPoint(ticks, ply.ActivePlayerInd);
			Vector3 vector = (flag ? startPoint : matrix4x.MultiplyPoint3x4(startPoint));
			Vector3 vector2 = (flag ? endPoint : matrix4x.MultiplyPoint3x4(endPoint));
			Vector3 vector3 = BasePlayer.NoClipOffset();
			float radius = BasePlayer.NoClipRadius(ConVar.AntiHack.noclip_margin);
			float noclip_backtracking = ConVar.AntiHack.noclip_backtracking;
			bool overlapVehicleLayer = ply.vehiclePauseTime <= 0f && !ply.isMounted;
			bool forceCast = ply.forceCastTime > 0f;
			int num = ConVar.AntiHack.noclip_protection;
			if (deltaTime < ConVar.AntiHack.tick_buffer_server_lag_threshold && ConVar.AntiHack.tick_buffer_preventions && (float)ply.rawTickCount >= ConVar.AntiHack.tick_buffer_noclip_threshold * (float)Player.tickrate_cl)
			{
				num = Mathf.Min(2, ConVar.AntiHack.noclip_protection);
			}
			if (num >= 3)
			{
				float b = Mathf.Max(ConVar.AntiHack.noclip_stepsize, 0.1f);
				int num2 = Mathf.Max(ConVar.AntiHack.noclip_maxsteps, 1);
				TickInterpolatorCache.PlayerTickIterator playerTickIterator = TickInterpolatorCache.GetPlayerTickIterator(ticks, ply.ActivePlayerInd);
				b = Mathf.Max(playerTickIterator.Length / (float)num2, b);
				while (playerTickIterator.MoveNext(b))
				{
					vector2 = (flag ? playerTickIterator.CurrentPoint : matrix4x.MultiplyPoint3x4(playerTickIterator.CurrentPoint));
					if (TestNoClipping(ply, vector + vector3, vector2 + vector3, radius, noclip_backtracking, out collider, overlapVehicleLayer, null, forceCast))
					{
						return true;
					}
					vector = vector2;
				}
			}
			else if (TestNoClipping(ply, vector + vector3, vector2 + vector3, radius, noclip_backtracking, out collider, overlapVehicleLayer, null, forceCast))
			{
				return true;
			}
			return false;
		}
	}

	public static void AreNoClipping(ReadOnlySpan<BasePlayer> players, TickInterpolatorCache.ReadOnlyState tickCache, NativeArray<float>.ReadOnly deltaTimes, NativeArray<int>.ReadOnly indices, NativeList<int> foundIndices, Span<Collider> colliders)
	{
		using (TimeWarning.New("AntiHack.AreNoClipping"))
		{
			foreach (int item in indices)
			{
				BasePlayer basePlayer = players[item];
				float num = deltaTimes[item];
				basePlayer.vehiclePauseTime = Mathf.Max(0f, basePlayer.vehiclePauseTime - num);
				basePlayer.forceCastTime = Mathf.Max(0f, basePlayer.forceCastTime - num);
			}
			if (ConVar.AntiHack.noclip_protection <= 0)
			{
				return;
			}
			int num2 = Mathf.Max(ConVar.AntiHack.noclip_maxsteps, 1);
			using (TimeWarning.New("GatherBatches"))
			{
				NativeListEx.Expand(ref ToOverlapIndices, indices.Length, copyContents: false);
				GatherPlayersWithTicksJob jobData = new GatherPlayersWithTicksJob
				{
					ValidIndices = ToOverlapIndices,
					TickCache = tickCache,
					Indices = indices
				};
				IJobExtensions.RunByRef(ref jobData);
				using (TimeWarning.New("GatherPlayerInfo"))
				{
					NativeListEx.Expand(ref Batches, ToOverlapIndices.Length, copyContents: false);
					NativeListEx.Expand(ref Matrices, ToOverlapIndices.Length, copyContents: false);
					foreach (int toOverlapIndex in ToOverlapIndices)
					{
						BasePlayer basePlayer2 = players[toOverlapIndex];
						Transform parent = basePlayer2.transform.parent;
						Matrix4x4 value = ((parent == null) ? Matrix4x4.zero : parent.localToWorldMatrix);
						Matrices.AddNoResize(value);
						bool flag = basePlayer2.vehiclePauseTime <= 0f && !basePlayer2.isMounted;
						bool force = basePlayer2.forceCastTime > 0f;
						bool skipVehicleLayer = false;
						Batches.AddNoResize(new Batch
						{
							PlayerIndex = toOverlapIndex,
							Count = (int)basePlayer2.rawTickCount,
							Force = force,
							CastVehicleLayer = !flag,
							SkipVehicleLayer = skipVehicleLayer
						});
					}
				}
				NativeListEx.Expand(ref From, ToOverlapIndices.Length * num2, copyContents: false);
				NativeListEx.Expand(ref To, ToOverlapIndices.Length * num2, copyContents: false);
				GatherNoClipBatchesJob jobData2 = new GatherNoClipBatchesJob
				{
					From = From,
					To = To,
					Batches = Batches.AsArray(),
					TickCache = tickCache,
					Indices = ToOverlapIndices.AsReadOnly(),
					Matrices = Matrices.AsReadOnly(),
					DeltaTimes = deltaTimes,
					MaxSteps = num2,
					DefaultStepSize = Mathf.Max(ConVar.AntiHack.noclip_stepsize, 0.1f),
					DefaultProtection = ConVar.AntiHack.noclip_protection,
					MaxTickCount = ConVar.AntiHack.tick_buffer_noclip_threshold * (float)Player.tickrate_cl,
					LagThreshold = ConVar.AntiHack.tick_buffer_server_lag_threshold,
					TickBufferPrevention = ConVar.AntiHack.tick_buffer_preventions
				};
				IJobExtensions.RunByRef(ref jobData2);
			}
			foundIndices.Clear();
			if (!Batches.IsEmpty)
			{
				TestAreNoClipping(players, From.AsReadOnly(), To.AsReadOnly(), Batches.AsReadOnly(), foundIndices, colliders);
			}
		}
	}

	public static bool IsSpeeding(BasePlayer ply, TickInterpolatorCache.ReadOnlyState ticks, float deltaTime, in BasePlayer.CachedState initialState)
	{
		using (TimeWarning.New("AntiHack.IsSpeeding"))
		{
			ply.speedhackPauseTime = Mathf.Max(0f, ply.speedhackPauseTime - deltaTime);
			ply.speedhackExtraSpeedTime = Mathf.Max(0f, ply.speedhackExtraSpeedTime - deltaTime);
			if (ConVar.AntiHack.speedhack_protection <= 0)
			{
				return false;
			}
			bool num = ply.transform.parent == null;
			Matrix4x4 matrix4x = (num ? Matrix4x4.identity : ply.transform.parent.localToWorldMatrix);
			Vector3 startPoint = TickInterpolatorCache.GetStartPoint(ticks, ply.ActivePlayerInd);
			Vector3 endPoint = TickInterpolatorCache.GetEndPoint(ticks, ply.ActivePlayerInd);
			Vector3 vector = (num ? startPoint : matrix4x.MultiplyPoint3x4(startPoint));
			Vector3 obj = (num ? endPoint : matrix4x.MultiplyPoint3x4(endPoint));
			float running = 1f;
			float ducking = 0f;
			float crawling = 0f;
			bool flag = false;
			if (ConVar.AntiHack.speedhack_protection >= 2)
			{
				bool isRunning = initialState.IsRunning;
				bool isDucking = initialState.IsDucking;
				flag = initialState.IsSwimming;
				bool isCrawling = initialState.IsCrawling;
				running = (isRunning ? 1f : 0f);
				ducking = ((isDucking || flag) ? 1f : 0f);
				crawling = (isCrawling ? 1f : 0f);
			}
			float num2 = (initialState.IsSwimming ? ply.GetSpeed(running, ducking, crawling, initialState.IsSwimming) : ((!(initialState.WaterFactor >= ConVar.AntiHack.speedhack_water_threshold)) ? ply.GetSpeed(running, ducking, crawling, initialState.IsSwimming) : Mathf.Max(ply.GetSpeed(running, 1f, crawling, isSwimming: true), ply.GetSpeed(running, ducking, crawling, isSwimming: false))));
			Vector3 v = obj - vector;
			float num3 = ((flag && ConVar.AntiHack.speedhack_protection >= 3) ? v.magnitude : v.Magnitude2D());
			float num4 = deltaTime * num2;
			if (!flag && num3 > num4)
			{
				Vector3 v2 = (TerrainMeta.HeightMap ? TerrainMeta.HeightMap.GetNormal(vector) : Vector3.up);
				float num5 = Mathf.Max(0f, Vector3.Dot(v2.XZ3D(), v.XZ3D())) * ConVar.AntiHack.speedhack_slopespeed * deltaTime;
				num3 = Mathf.Max(0f, num3 - num5);
			}
			float num6 = Mathf.Max((ply.speedhackPauseTime > 0f) ? ConVar.AntiHack.speedhack_forgiveness_inertia : ConVar.AntiHack.speedhack_forgiveness, 0.1f);
			float num7 = num6 + Mathf.Max(ConVar.AntiHack.speedhack_forgiveness, 0.1f);
			ply.speedhackDistance = Mathf.Clamp(ply.speedhackDistance, 0f - num7, num7);
			float num8 = ((ply.speedhackExtraSpeedTime > 0f) ? (ply.speedhackExtraSpeed * deltaTime) : 0f);
			ply.speedhackDistance = Mathf.Clamp(ply.speedhackDistance - num4 - num8, 0f - num7, num7);
			if (ply.speedhackDistance > num6)
			{
				return true;
			}
			ply.speedhackDistance = Mathf.Clamp(ply.speedhackDistance + num3, 0f - num7, num7);
			if (ply.speedhackDistance > num6)
			{
				return true;
			}
			return false;
		}
	}

	public static void AreSpeeding(ReadOnlySpan<BasePlayer> players, TickInterpolatorCache.ReadOnlyState tickCache, NativeArray<BasePlayer.CachedState>.ReadOnly stateCache, NativeArray<PlayerSpeedhackState> speedStateCache, NativeArray<float>.ReadOnly deltaTimes, NativeArray<int>.ReadOnly indices, NativeArray<bool> results)
	{
		using (TimeWarning.New("AntiHack.AreSpeeding"))
		{
			ProgressSpeedingStatesJob jobData = new ProgressSpeedingStatesJob
			{
				SpeedStates = speedStateCache,
				DeltaTime = deltaTimes,
				Indices = indices
			};
			JobHandle jobHandle = IJobForExtensions.ScheduleByRef(ref jobData, indices.Length, default(JobHandle));
			if (ConVar.AntiHack.speedhack_protection == 0)
			{
				FillJob<bool> jobData2 = new FillJob<bool>
				{
					Value = false,
					Values = results
				};
				IJobExtensions.ScheduleByRef(ref jobData2, jobHandle).Complete();
				return;
			}
			NativeArray<Matrix4x4> nativeArray = new NativeArray<Matrix4x4>(indices.Length, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);
			for (int i = 0; i < indices.Length; i++)
			{
				int index = indices[i];
				BasePlayer basePlayer = players[index];
				bool flag = basePlayer.transform.parent == null;
				nativeArray[i] = (flag ? Matrix4x4.zero : basePlayer.transform.parent.localToWorldMatrix);
			}
			NativeArray<Vector3> starts = new NativeArray<Vector3>(players.Length, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);
			NativeArray<Vector3> ends = new NativeArray<Vector3>(players.Length, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);
			TransformStartEndTicksJob jobData3 = new TransformStartEndTicksJob
			{
				Starts = starts,
				Ends = ends,
				Matrices = nativeArray.AsReadOnly(),
				TickCache = tickCache,
				Indices = indices
			};
			JobHandle jobHandle2 = IJobForExtensions.ScheduleByRef(ref jobData3, indices.Length, default(JobHandle));
			nativeArray.Dispose(jobHandle2);
			NativeArray<RDC> nativeArray2 = new NativeArray<RDC>(players.Length, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);
			JobHandle dependency;
			if (ConVar.AntiHack.speedhack_protection >= 2)
			{
				CalculateRDCsJob jobData4 = new CalculateRDCsJob
				{
					RDCs = nativeArray2,
					States = stateCache,
					Indices = indices
				};
				dependency = IJobForExtensions.ScheduleByRef(ref jobData4, indices.Length, default(JobHandle));
			}
			else
			{
				FillJob<RDC> jobData5 = new FillJob<RDC>
				{
					Values = nativeArray2,
					Value = new RDC
					{
						Running = 1f,
						Ducking = 0f,
						Crawling = 0f
					}
				};
				dependency = IJobExtensions.ScheduleByRef(ref jobData5);
			}
			NativeArray<float> speed = new NativeArray<float>(indices.Length, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);
			CalcSpeedHackSpeedJob jobData6 = new CalcSpeedHackSpeedJob
			{
				Speed = speed,
				States = stateCache,
				RDCs = nativeArray2.AsReadOnly(),
				Indices = indices,
				WaterThreshold = ConVar.AntiHack.speedhack_water_threshold
			};
			JobHandle jobHandle3 = IJobForExtensions.ScheduleByRef(ref jobData6, indices.Length, dependency);
			nativeArray2.Dispose(jobHandle3);
			NativeArray<(float, float)> distAndBudget = new NativeArray<(float, float)>(players.Length, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);
			NativeList<int> indicesForNormalSample = new NativeList<int>(indices.Length, Allocator.TempJob);
			CalcDistAndBudgetJob jobData7 = new CalcDistAndBudgetJob
			{
				DistAndBudget = distAndBudget,
				IndicesForNormalSample = indicesForNormalSample,
				Start = starts.AsReadOnly(),
				End = ends.AsReadOnly(),
				Speed = speed.AsReadOnly(),
				DeltaTime = deltaTimes,
				States = stateCache,
				Indices = indices,
				Use3DMagnitude = (ConVar.AntiHack.speedhack_protection >= 3)
			};
			JobHandle dependency2 = JobHandle.CombineDependencies(jobHandle2, jobHandle3);
			JobHandle jobHandle4 = IJobForExtensions.ScheduleByRef(ref jobData7, indices.Length, dependency2);
			speed.Dispose(jobHandle4);
			NativeArray<Vector3> results2 = new NativeArray<Vector3>(players.Length, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);
			JobHandle dependsOn;
			if (TerrainMeta.HeightMap != null)
			{
				dependsOn = TerrainMeta.HeightMap.GetNormalsIndirect(starts.AsReadOnly(), results2, indicesForNormalSample.AsDeferredJobArray(), jobHandle4);
			}
			else
			{
				ScatterValueToJobDeferred<Vector3> jobData8 = new ScatterValueToJobDeferred<Vector3>
				{
					Results = results2,
					Value = Vector3.up,
					Indices = indicesForNormalSample.AsDeferredJobArray()
				};
				dependsOn = IJobExtensions.ScheduleByRef(ref jobData8, jobHandle4);
			}
			AdjustDistBasedOnNormalsJob jobData9 = new AdjustDistBasedOnNormalsJob
			{
				DistAndBudget = distAndBudget,
				Start = starts.AsReadOnly(),
				End = ends.AsReadOnly(),
				Normals = results2.AsReadOnly(),
				DeltaTime = deltaTimes,
				Indices = indicesForNormalSample.AsDeferredJobArray().AsReadOnly(),
				SlopeSpeed = ConVar.AntiHack.speedhack_slopespeed
			};
			JobHandle jobHandle5 = IJobExtensions.ScheduleByRef(ref jobData9, dependsOn);
			results2.Dispose(jobHandle5);
			indicesForNormalSample.Dispose(jobHandle5);
			starts.Dispose(jobHandle5);
			ends.Dispose(jobHandle5);
			TestAreSpeedingJob jobData10 = new TestAreSpeedingJob
			{
				Results = results,
				PlayerStates = speedStateCache,
				DistAndBudget = distAndBudget.AsReadOnly(),
				DeltaTime = deltaTimes,
				Indices = indices,
				ForgivenessInertia = ConVar.AntiHack.speedhack_forgiveness_inertia,
				Forgiveness = ConVar.AntiHack.speedhack_forgiveness
			};
			JobHandle dependency3 = JobHandle.CombineDependencies(jobHandle, jobHandle5);
			JobHandle inputDeps = IJobForExtensions.ScheduleByRef(ref jobData10, indices.Length, dependency3);
			distAndBudget.Dispose(inputDeps);
			inputDeps.Complete();
		}
	}

	public static bool IsFlying(BasePlayer ply, TickInterpolatorCache.ReadOnlyState ticks, float deltaTime, in BasePlayer.CachedState initialState)
	{
		using (TimeWarning.New("AntiHack.IsFlying"))
		{
			ply.flyhackPauseTime = Mathf.Max(0f, ply.flyhackPauseTime - deltaTime);
			if (ConVar.AntiHack.flyhack_protection <= 0)
			{
				return false;
			}
			TickInterpolatorCache.PlayerInfo playerInfo = ticks.Infos[ply.ActivePlayerInd];
			if (playerInfo.Count == 0)
			{
				return false;
			}
			bool flag = ply.transform.parent == null;
			Vector3 startPoint = TickInterpolatorCache.GetStartPoint(ticks, ply.ActivePlayerInd);
			Vector3 endPoint = TickInterpolatorCache.GetEndPoint(ticks, ply.ActivePlayerInd);
			Matrix4x4 matrix4x = (flag ? Matrix4x4.identity : ply.transform.parent.localToWorldMatrix);
			Vector3 oldPos = (flag ? startPoint : matrix4x.MultiplyPoint3x4(startPoint));
			Vector3 newPos = (flag ? endPoint : matrix4x.MultiplyPoint3x4(endPoint));
			if (ConVar.AntiHack.flyhack_protection >= 3)
			{
				float b = Mathf.Max(ConVar.AntiHack.flyhack_stepsize, 0.1f);
				int num = Mathf.Max(ConVar.AntiHack.flyhack_maxsteps, 1);
				b = Mathf.Max(playerInfo.Length / (float)num, b);
				TickInterpolatorCache.PlayerTickIterator playerTickIterator = TickInterpolatorCache.GetPlayerTickIterator(ticks, ply.ActivePlayerInd);
				while (playerTickIterator.MoveNext(b))
				{
					newPos = (flag ? playerTickIterator.CurrentPoint : matrix4x.MultiplyPoint3x4(playerTickIterator.CurrentPoint));
					if (TestFlying(ply, oldPos, newPos, verifyGrounded: true, in initialState))
					{
						return true;
					}
					oldPos = newPos;
				}
			}
			else if (ConVar.AntiHack.flyhack_protection >= 2)
			{
				if (TestFlying(ply, oldPos, newPos, verifyGrounded: true, in initialState))
				{
					return true;
				}
			}
			else if (TestFlying(ply, oldPos, newPos, verifyGrounded: false, in initialState))
			{
				return true;
			}
			return false;
		}
	}

	internal static bool TestFlying(BasePlayer ply, Vector3 oldPos, Vector3 newPos, bool verifyGrounded, in BasePlayer.CachedState playerState)
	{
		bool isInAir = ply.isInAir;
		if (!ply.isInAir)
		{
			ply.lastGroundedPosition = oldPos;
		}
		ply.isInAir = false;
		ply.isOnPlayer = false;
		if (verifyGrounded)
		{
			float flyhack_extrusion = ConVar.AntiHack.flyhack_extrusion;
			Vector3 vector = (oldPos + newPos) * 0.5f;
			if (!playerState.IsOnLadder && !WaterLevel.Test(vector - new Vector3(0f, flyhack_extrusion, 0f), waves: true, volumes: false, ply) && (EnvironmentManager.Get(vector) & EnvironmentType.Elevator) == 0)
			{
				float flyhack_margin = ConVar.AntiHack.flyhack_margin;
				float radius = BasePlayer.GetRadius();
				float height = BasePlayer.GetHeight(ducked: false);
				Vector3 vector2 = vector + new Vector3(0f, radius - flyhack_extrusion, 0f);
				Vector3 vector3 = vector + new Vector3(0f, height - radius, 0f);
				float radius2 = radius - flyhack_margin;
				ply.isInAir = !UnityEngine.Physics.CheckCapsule(vector2, vector3, radius2, 1503764737, QueryTriggerInteraction.Ignore);
				if (ply.isInAir)
				{
					int num = UnityEngine.Physics.OverlapCapsuleNonAlloc(vector2, vector3, radius2, buffer, 131072, QueryTriggerInteraction.Ignore);
					for (int i = 0; i < num; i++)
					{
						BasePlayer basePlayer = GameObjectEx.ToBaseEntity(buffer[i].gameObject) as BasePlayer;
						if (!(basePlayer == null) && !(basePlayer == ply) && !basePlayer.isInAir && !basePlayer.isOnPlayer && !basePlayer.TriggeredAntiHack() && !basePlayer.IsSleeping())
						{
							ply.isOnPlayer = true;
							ply.isInAir = false;
							break;
						}
					}
					for (int j = 0; j < buffer.Length; j++)
					{
						buffer[j] = null;
					}
				}
			}
		}
		else
		{
			ply.isInAir = !playerState.IsOnLadder && !playerState.IsSwimming && !playerState.IsOnGround;
		}
		if (ply.isInAir)
		{
			bool flag = false;
			Vector3 v = newPos - oldPos;
			float num2 = Mathf.Abs(v.y);
			float num3 = v.Magnitude2D();
			if (v.y >= 0f)
			{
				ply.flyhackDistanceVertical += v.y;
				flag = true;
			}
			if (num2 < num3)
			{
				ply.flyhackDistanceHorizontal += num3;
				flag = true;
			}
			if (flag)
			{
				float num4 = Mathf.Max((ply.flyhackPauseTime > 0f) ? ConVar.AntiHack.flyhack_forgiveness_vertical_inertia : ConVar.AntiHack.flyhack_forgiveness_vertical, 0f);
				float num5 = BasePlayer.GetJumpHeight() + num4;
				if (ply.flyhackDistanceVertical > num5)
				{
					return true;
				}
				float num6 = Mathf.Max((ply.flyhackPauseTime > 0f) ? ConVar.AntiHack.flyhack_forgiveness_horizontal_inertia : ConVar.AntiHack.flyhack_forgiveness_horizontal, 0f);
				float num7 = 5f + num6;
				if (ply.flyhackDistanceHorizontal > num7)
				{
					return true;
				}
			}
		}
		else
		{
			if (isInAir)
			{
				ply.lastInAirTime = UnityEngine.Time.realtimeSinceStartup;
			}
			ply.flyhackDistanceVertical = 0f;
			ply.flyhackDistanceHorizontal = 0f;
		}
		return false;
	}

	public static void AreFlying(ReadOnlySpan<BasePlayer> players, TickInterpolatorCache.ReadOnlyState tickCache, NativeArray<BasePlayer.CachedState>.ReadOnly stateCache, NativeArray<PlayerFlyhackState> playerFlyStates, NativeArray<float>.ReadOnly deltaTimes, NativeArray<int>.ReadOnly indices, NativeArray<bool> results)
	{
		FillJob<bool> jobData = new FillJob<bool>
		{
			Value = false,
			Values = results
		};
		IJobExtensions.RunByRef(ref jobData);
		ProcessFlyhackPauseTimeJob jobData2 = new ProcessFlyhackPauseTimeJob
		{
			PlayerStates = playerFlyStates,
			Indices = indices,
			DeltaTimes = deltaTimes
		};
		IJobExtensions.RunByRef(ref jobData2);
		if (ConVar.AntiHack.flyhack_protection <= 0)
		{
			return;
		}
		NativeArray<Matrix4x4> nativeArray = new NativeArray<Matrix4x4>(indices.Length, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);
		for (int i = 0; i < indices.Length; i++)
		{
			int index = indices[i];
			BasePlayer basePlayer = players[index];
			bool flag = basePlayer.transform.parent == null;
			nativeArray[i] = (flag ? Matrix4x4.zero : basePlayer.transform.parent.localToWorldMatrix);
		}
		using NativeArray<FlyingBatch> batches = new NativeArray<FlyingBatch>(indices.Length, Allocator.TempJob);
		using NativeList<Vector3> nativeList = new NativeList<Vector3>(indices.Length * ConVar.AntiHack.flyhack_maxsteps, Allocator.TempJob);
		using NativeList<Vector3> to = new NativeList<Vector3>(indices.Length * ConVar.AntiHack.flyhack_maxsteps, Allocator.TempJob);
		using NativeList<Vector3> checkPoses = new NativeList<Vector3>(indices.Length * ConVar.AntiHack.flyhack_maxsteps, Allocator.TempJob);
		GatherFlyingBatchesJob jobData3 = new GatherFlyingBatchesJob
		{
			From = nativeList,
			To = to,
			CheckPoses = checkPoses,
			Batches = batches,
			TickCache = tickCache,
			Indices = indices,
			Matrices = nativeArray.AsReadOnly(),
			MaxSteps = ConVar.AntiHack.flyhack_maxsteps,
			DefaultStepSize = Mathf.Max(ConVar.AntiHack.flyhack_stepsize, 0.1f),
			Protection = ConVar.AntiHack.flyhack_protection
		};
		IJobExtensions.RunByRef(ref jobData3);
		nativeArray.Dispose();
		if (batches.Length > 0)
		{
			TestAreFlying(players, nativeList.AsReadOnly(), to.AsReadOnly(), checkPoses.AsReadOnly(), tickCache, stateCache, playerFlyStates, batches.AsReadOnly(), ConVar.AntiHack.flyhack_protection >= 2, indices, results);
		}
	}

	public static void TestAreFlying(ReadOnlySpan<BasePlayer> players, NativeArray<Vector3>.ReadOnly oldPoses, NativeArray<Vector3>.ReadOnly newPoses, NativeArray<Vector3>.ReadOnly checkPoses, TickInterpolatorCache.ReadOnlyState tickCache, NativeArray<BasePlayer.CachedState>.ReadOnly stateCache, NativeArray<PlayerFlyhackState> flyStates, NativeArray<FlyingBatch>.ReadOnly flyingBatches, bool verifyGrounded, NativeArray<int>.ReadOnly indices, NativeArray<bool> results)
	{
		int defaultMaxResultsPerQuery = GamePhysics.DefaultMaxResultsPerQuery;
		NativeArray<Vector3> results2 = new NativeArray<Vector3>(checkPoses.Length, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);
		NativeArray<Vector3> results3 = new NativeArray<Vector3>(checkPoses.Length, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);
		NativeArray<float> values = new NativeArray<float>(checkPoses.Length, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);
		NativeArray<int> values2 = new NativeArray<int>(checkPoses.Length, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);
		NativeArray<ColliderHit> hits = new NativeArray<ColliderHit>(checkPoses.Length * defaultMaxResultsPerQuery, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);
		AddVectorJob jobData = new AddVectorJob
		{
			Inputs = checkPoses,
			Results = results2,
			Modification = new Vector3(0f, 0.5f - ConVar.AntiHack.flyhack_extrusion, 0f)
		};
		IJobExtensions.RunByRef(ref jobData);
		AddVectorJob jobData2 = new AddVectorJob
		{
			Inputs = checkPoses,
			Results = results3,
			Modification = new Vector3(0f, 1.3f, 0f)
		};
		IJobExtensions.RunByRef(ref jobData2);
		FillJob<float> jobData3 = new FillJob<float>
		{
			Values = values,
			Value = 0.5f - ConVar.AntiHack.flyhack_margin
		};
		IJobExtensions.RunByRef(ref jobData3);
		FillJob<int> jobData4 = new FillJob<int>
		{
			Values = values2,
			Value = 1503895809
		};
		IJobExtensions.RunByRef(ref jobData4);
		JobHandle inputDeps = GamePhysics.OverlapCapsules(results2.AsReadOnly(), results3.AsReadOnly(), values.AsReadOnly(), values2.AsReadOnly(), hits, defaultMaxResultsPerQuery, QueryTriggerInteraction.Ignore, GamePhysics.MasksToValidate.None);
		using NativeArray<Vector3> results4 = new NativeArray<Vector3>(checkPoses.Length, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);
		AddVectorJob jobData5 = new AddVectorJob
		{
			Inputs = checkPoses,
			Results = results4,
			Modification = new Vector3(0f, 0f - ConVar.AntiHack.flyhack_extrusion, 0f)
		};
		IJobExtensions.RunByRef(ref jobData5);
		using NativeArray<WaterLevel.WaterInfo> results5 = new NativeArray<WaterLevel.WaterInfo>(checkPoses.Length, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);
		WaterLevel.GetWaterInfos(results4.AsReadOnly(), waves: true, volumes: false, null, results5);
		using NativeArray<bool> results6 = new NativeArray<bool>(checkPoses.Length, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);
		GatherValidWaterIndicesJob jobData6 = new GatherValidWaterIndicesJob
		{
			WaterInfos = results5.AsReadOnly(),
			Results = results6
		};
		IJobExtensions.RunByRef(ref jobData6);
		results2.Dispose(inputDeps);
		results3.Dispose(inputDeps);
		values.Dispose(inputDeps);
		values2.Dispose(inputDeps);
		using NativeArray<float> values3 = new NativeArray<float>(checkPoses.Length, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);
		FillJob<float> jobData7 = new FillJob<float>
		{
			Values = values3,
			Value = 0.01f
		};
		IJobExtensions.RunByRef(ref jobData7);
		using NativeArray<int> values4 = new NativeArray<int>(checkPoses.Length, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);
		FillJob<int> jobData8 = new FillJob<int>
		{
			Values = values4,
			Value = 262144
		};
		IJobExtensions.RunByRef(ref jobData8);
		using NativeArray<EnvironmentType> results7 = new NativeArray<EnvironmentType>(checkPoses.Length, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);
		EnvironmentManager.Get(checkPoses, values3.AsReadOnly(), values4.AsReadOnly(), results7, GamePhysics.DefaultMaxResultsPerQuery, QueryTriggerInteraction.Collide, GamePhysics.MasksToValidate.None);
		using NativeArray<bool> results8 = new NativeArray<bool>(checkPoses.Length, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);
		CheckAnyEnvironmentTypeInGroupJob jobData9 = new CheckAnyEnvironmentTypeInGroupJob
		{
			Hits = results7.AsReadOnly(),
			Results = results8,
			GroupSize = defaultMaxResultsPerQuery,
			TypeToTest = EnvironmentType.Elevator
		};
		IJobExtensions.RunByRef(ref jobData9);
		inputDeps.Complete();
		using NativeList<int> results9 = new NativeList<int>(results2.Length * defaultMaxResultsPerQuery, Allocator.TempJob);
		GatherHitColliderIndicesJob jobData10 = new GatherHitColliderIndicesJob
		{
			Hits = hits.AsReadOnly(),
			Results = results9,
			ResultsPerQuery = defaultMaxResultsPerQuery
		};
		IJobExtensions.RunByRef(ref jobData10);
		using NativeArray<int> lookup = new NativeArray<int>(checkPoses.Length, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);
		BuildFlyingBatchLookupMapJob jobData11 = new BuildFlyingBatchLookupMapJob
		{
			Lookup = lookup,
			Batches = flyingBatches
		};
		IJobExtensions.RunByRef(ref jobData11);
		NativeArray<bool> nativeArray = new NativeArray<bool>(checkPoses.Length, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);
		FillJob<bool> jobData12 = new FillJob<bool>
		{
			Values = nativeArray,
			Value = true
		};
		IJobExtensions.RunByRef(ref jobData12);
		Span<PlayerFlyhackState> span = flyStates;
		for (int i = 0; i < results9.Length; i++)
		{
			int index = results9[i] / defaultMaxResultsPerQuery;
			int index2 = lookup[index];
			FlyingBatch flyingBatch = flyingBatches[index2];
			if (!nativeArray[index])
			{
				continue;
			}
			BasePlayer basePlayer = players[flyingBatch.PlayerIndex];
			ref PlayerFlyhackState reference = ref span[flyingBatch.PlayerIndex];
			reference.IsOnPlayer = false;
			Collider collider = hits[results9[i]].collider;
			if ((0x20000 & (1 << collider.gameObject.layer)) != 0)
			{
				BasePlayer basePlayer2 = GameObjectEx.ToBaseEntity(collider) as BasePlayer;
				if (!(basePlayer2 == basePlayer) && !basePlayer2.isInAir && !basePlayer2.isOnPlayer && !basePlayer2.TriggeredAntiHack() && !basePlayer2.IsSleeping())
				{
					reference.IsOnPlayer = true;
					nativeArray[index] = false;
				}
			}
			else
			{
				nativeArray[index] = false;
			}
		}
		hits.Dispose();
		DetermineInAirJob jobData13 = new DetermineInAirJob
		{
			Results = nativeArray,
			PlayerFlyStates = flyStates,
			PlayerStates = stateCache,
			FlyingBatches = flyingBatches,
			OldPoses = oldPoses,
			WaterValidStates = results6.AsReadOnly(),
			ElevatorValidStates = results8.AsReadOnly(),
			Indices = indices,
			verifyGrounded = verifyGrounded
		};
		IJobExtensions.RunByRef(ref jobData13);
		using NativeArray<bool> results10 = new NativeArray<bool>(indices.Length, Allocator.TempJob);
		GatherWasInAirStatesJob jobData14 = new GatherWasInAirStatesJob
		{
			Results = results10,
			PlayerStates = flyStates.AsReadOnly(),
			Indices = indices
		};
		IJobExtensions.RunByRef(ref jobData14);
		CacheInAirStateJob jobData15 = new CacheInAirStateJob
		{
			PlayerStates = flyStates,
			Indices = indices,
			BatchMap = lookup.AsReadOnly(),
			PlayersInAir = nativeArray.AsReadOnly(),
			OldPoses = oldPoses
		};
		IJobExtensions.RunByRef(ref jobData15);
		TestAreFlyingJob jobData16 = new TestAreFlyingJob
		{
			Results = results,
			PlayerStates = flyStates,
			Indices = indices,
			BatchMap = lookup.AsReadOnly(),
			OldPoses = oldPoses,
			NewPoses = newPoses,
			PlayersInAir = nativeArray.AsReadOnly(),
			WasInAirStates = results10.AsReadOnly(),
			ForgivenessVerticalInertia = ConVar.AntiHack.flyhack_forgiveness_vertical_inertia,
			ForgivenessVertical = ConVar.AntiHack.flyhack_forgiveness_vertical,
			ForgivenessHorizontalInertia = ConVar.AntiHack.flyhack_forgiveness_horizontal_inertia,
			ForgivenessHorizontal = ConVar.AntiHack.flyhack_forgiveness_horizontal,
			TimeSinceStartup = UnityEngine.Time.realtimeSinceStartup
		};
		IJobExtensions.RunByRef(ref jobData16);
		for (int j = 0; j < indices.Length; j++)
		{
			int index3 = indices[j];
			PlayerFlyhackState playerFlyhackState = span[index3];
			BasePlayer obj = players[index3];
			obj.isInAir = playerFlyhackState.IsInAir;
			obj.lastInAirTime = playerFlyhackState.LastInAirTime;
			obj.isOnPlayer = playerFlyhackState.IsOnPlayer;
		}
		nativeArray.Dispose();
	}

	public static bool TestIsBuildingInsideSomething(Construction.Target target, Vector3 deployPos)
	{
		if (ConVar.AntiHack.build_inside_check <= 0)
		{
			return false;
		}
		foreach (MonumentInfo monument in TerrainMeta.Path.Monuments)
		{
			if (monument.IsInBounds(deployPos))
			{
				return false;
			}
		}
		if (IsInsideMesh(deployPos) && IsInsideMesh(target.ray.origin))
		{
			LogToConsoleBatched(target.player, AntiHackType.InsideGeometry, "Tried to build while clipped inside " + isInsideRayHit.collider.name, 25f);
			if (ConVar.AntiHack.build_inside_check > 1)
			{
				return true;
			}
		}
		return false;
	}

	public static void FadeViolations(BasePlayer ply, float deltaTime)
	{
		if (UnityEngine.Time.realtimeSinceStartup - ply.lastViolationTime > ConVar.AntiHack.relaxationpause)
		{
			ply.violationLevel = Mathf.Max(0f, ply.violationLevel - ConVar.AntiHack.relaxationrate * deltaTime);
		}
	}

	public static bool EnforceViolations(BasePlayer ply)
	{
		if (ply.violationLevel > ConVar.AntiHack.maxviolation)
		{
			if (ConVar.AntiHack.debuglevel >= 1)
			{
				LogToConsole(ply, ply.lastViolationType, "Enforcing (violation of " + ply.violationLevel + ")");
			}
			string reason = ply.lastViolationType.ToString() + " Violation Level " + ply.violationLevel;
			if (ConVar.AntiHack.enforcementlevel > 1)
			{
				Kick(ply, reason);
			}
			else
			{
				Kick(ply, reason);
			}
			return true;
		}
		return false;
	}

	public static void Log(BasePlayer ply, AntiHackType type, string message, bool logToAnalytics = true)
	{
		if (ConVar.AntiHack.debuglevel > 1)
		{
			LogToConsole(ply, type, message);
		}
		if (logToAnalytics)
		{
			Facepunch.Rust.Analytics.Azure.OnAntihackViolation(ply, type, message);
		}
		LogToEAC(ply, type, message);
	}

	public static void LogToConsoleBatched(BasePlayer ply, AntiHackType type, string message, float maxDistance)
	{
		string playerName = ply.ToString();
		Vector3 position = ply.transform.position;
		foreach (GroupedLog groupedLog2 in groupedLogs)
		{
			if (groupedLog2.TryGroup(playerName, type, message, position, maxDistance))
			{
				return;
			}
		}
		GroupedLog groupedLog = Facepunch.Pool.Get<GroupedLog>();
		groupedLog.SetInitial(playerName, type, message, position);
		groupedLogs.Enqueue(groupedLog);
	}

	private static void LogToConsole(BasePlayer ply, AntiHackType type, string message)
	{
		Debug.LogWarning(ply?.ToString() + " " + type.ToString() + ": " + message + " at " + ply.transform.position);
	}

	private static void LogToConsole(string plyName, AntiHackType type, string message, Vector3 pos)
	{
		Debug.LogWarning(plyName + " " + type.ToString() + ": " + message + " at " + pos);
	}

	private static void LogToEAC(BasePlayer ply, AntiHackType type, string message)
	{
		if (ConVar.AntiHack.reporting)
		{
			EACServer.SendPlayerBehaviorReport(PlayerReportsCategory.Exploiting, ply.UserIDString, type.ToString() + ": " + message);
		}
	}

	public static void AddViolation(BasePlayer ply, AntiHackType type, float amount, GameObject gameObject = null)
	{
		if (Interface.CallHook("OnPlayerViolation", ply, type, amount, gameObject) != null)
		{
			return;
		}
		using (TimeWarning.New("AntiHack.AddViolation"))
		{
			ply.lastViolationType = type;
			ply.lastViolationTime = UnityEngine.Time.realtimeSinceStartup;
			ply.violationLevel += amount;
			if (type == AntiHackType.NoClip || type == AntiHackType.FlyHack || type == AntiHackType.SpeedHack || type == AntiHackType.InsideGeometry || type == AntiHackType.InsideTerrain || type == AntiHackType.Ticks)
			{
				ply.lastMovementViolationTime = UnityEngine.Time.realtimeSinceStartup;
			}
			if ((ConVar.AntiHack.debuglevel < 2 || !(amount > 0f)) && (ConVar.AntiHack.debuglevel < 3 || type == AntiHackType.NoClip) && ConVar.AntiHack.debuglevel < 4)
			{
				return;
			}
			string text = "Added violation of " + amount + " in frame " + UnityEngine.Time.frameCount + " (now has " + ply.violationLevel + ")";
			if (gameObject != null)
			{
				text = text + " " + gameObject.name;
				BaseEntity baseEntity = GameObjectEx.ToBaseEntity(gameObject);
				if (baseEntity != null)
				{
					text = text + " (entity: " + baseEntity.ShortPrefabName + ")";
				}
			}
			LogToConsole(ply, type, text);
		}
	}

	public static void Kick(BasePlayer ply, string reason)
	{
		AddRecord(ply, kicks);
		ply.Kick(reason);
	}

	public static void Ban(BasePlayer ply, string reason)
	{
		AddRecord(ply, bans);
		ConsoleSystem.Run(ConsoleSystem.Option.Server, "ban", ply.userID.Get(), reason);
	}

	private static void AddRecord(BasePlayer ply, Dictionary<ulong, int> records)
	{
		if (records.ContainsKey(ply.userID))
		{
			records[ply.userID]++;
		}
		else
		{
			records.Add(ply.userID, 1);
		}
	}

	public static int GetKickRecord(BasePlayer ply)
	{
		return GetRecord(ply, kicks);
	}

	public static int GetBanRecord(BasePlayer ply)
	{
		return GetRecord(ply, bans);
	}

	private static int GetRecord(BasePlayer ply, Dictionary<ulong, int> records)
	{
		if (!records.ContainsKey(ply.userID))
		{
			return 0;
		}
		return records[ply.userID];
	}
}
