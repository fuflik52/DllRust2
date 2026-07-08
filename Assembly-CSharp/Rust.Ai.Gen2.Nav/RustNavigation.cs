using System.Collections;
using System.Collections.Generic;
using System.IO;
using AOT;
using ConVar;
using Facepunch;
using UnityEngine;

namespace Rust.Ai.Gen2.Nav;

public class RustNavigation : MonoBehaviour, IServerComponent
{
	private const string LOG_PREFIX = "[RustNav] ";

	private BackgroundTileBuilder tileBuilder;

	private RustNavmesh _defaultNavmesh;

	private HashSet<IndependantNavmesh> _navmeshes = new HashSet<IndependantNavmesh>();

	public static RustNavigation Instance { get; private set; }

	public RustNavmesh DefaultNavmesh
	{
		get
		{
			if (!EnsureNewNavmesh())
			{
				return null;
			}
			return _defaultNavmesh;
		}
		private set
		{
			if (EnsureNewNavmesh())
			{
				_defaultNavmesh = value;
			}
		}
	}

	private HashSet<IndependantNavmesh> Navmeshes
	{
		get
		{
			if (!EnsureNewNavmesh())
			{
				return null;
			}
			return _navmeshes;
		}
		set
		{
			if (EnsureNewNavmesh())
			{
				_navmeshes = value;
			}
		}
	}

	[MonoPInvokeCallback(typeof(RecastWrapper.LogCallback))]
	public static void LogMessage(string message)
	{
		if (EnsureNewNavmesh())
		{
			Debug.Log("[RustNav] DLL Log: " + message);
		}
	}

	public static bool EnsureNewNavmesh()
	{
		if (AI.useUnityNavmesh)
		{
			LogError("Trying to use new navmesh despite -useNewNavmesh not being set on server boot.");
		}
		return !AI.useUnityNavmesh;
	}

	private void Awake()
	{
		if (Instance == null)
		{
			Instance = this;
			if (!AI.useUnityNavmesh && RustNav.enableVerboseLogs)
			{
				RecastWrapper.SetLogCallback(LogMessage);
			}
		}
		else
		{
			LogWarning("Multiple RustNavigation instances detected. Destroying...");
			Object.Destroy(base.gameObject);
		}
	}

	public IEnumerator BootstrapBuildNavMesh()
	{
		if (!AI.useUnityNavmesh)
		{
			yield return new WaitUntil(() => !AiManager.nav_disable && AI.move);
			if (DefaultNavmesh == null)
			{
				RebuildDefaultNavmesh();
			}
		}
	}

	public void RebuildDefaultNavmesh(bool synchronous = false)
	{
		if (!EnsureNewNavmesh())
		{
			return;
		}
		if (tileBuilder == null)
		{
			tileBuilder = new BackgroundTileBuilder();
		}
		BackgroundTileBuilder backgroundTileBuilder = tileBuilder;
		bool synchronous2 = synchronous;
		RustNavmesh rustNavmesh = new RustNavmesh(backgroundTileBuilder, null, null, null, shouldBuild: true, synchronous2);
		if (rustNavmesh == null || !rustNavmesh.IsValid())
		{
			LogError("Failed to build default navmesh");
			return;
		}
		if (DefaultNavmesh != null)
		{
			DefaultNavmesh.Dispose();
		}
		DefaultNavmesh = rustNavmesh;
	}

	public void AddNavmesh(IndependantNavmesh navmesh)
	{
		if (EnsureNewNavmesh())
		{
			if (tileBuilder == null)
			{
				tileBuilder = new BackgroundTileBuilder();
			}
			Navmeshes.Add(navmesh);
			navmesh.Rebuild(tileBuilder);
		}
	}

	public void RemoveNavmesh(IndependantNavmesh navmesh)
	{
		if (EnsureNewNavmesh())
		{
			Navmeshes.Remove(navmesh);
		}
	}

	public void Tick()
	{
		if (!AI.useUnityNavmesh && tileBuilder != null)
		{
			tileBuilder.TickOnMainThread();
		}
	}

	private void OnDestroy()
	{
		if (!AI.useUnityNavmesh)
		{
			if (DefaultNavmesh != null)
			{
				DefaultNavmesh.Dispose();
				DefaultNavmesh = null;
			}
			if (tileBuilder != null)
			{
				tileBuilder.Dispose();
				tileBuilder = null;
			}
		}
	}

	public static void Log(string message)
	{
		DebugEx.Log("[RustNav] " + message);
	}

	public static void LogError(string message)
	{
		Debug.LogError("[RustNav] " + message);
	}

	public static void LogWarning(string message)
	{
		DebugEx.LogWarning("[RustNav] " + message);
	}

	public static string GetNavMeshSavePath()
	{
		return Path.ChangeExtension(Path.Combine(ConVar.Server.rootFolder, World.SaveFileName), ".navmesh");
	}

	public bool Save(string path)
	{
		using (TimeWarning.New("RustNavigation.Save"))
		{
			if (!EnsureNewNavmesh())
			{
				return false;
			}
			Log("Saving navmesh to path: " + path + "...");
			string directoryName = Path.GetDirectoryName(path);
			if (!string.IsNullOrEmpty(directoryName) && !Directory.Exists(directoryName))
			{
				Directory.CreateDirectory(directoryName);
			}
			using (BinaryWriter writer = new BinaryWriter(File.Open(path, FileMode.Create)))
			{
				if (!DefaultNavmesh.Save(writer))
				{
					return false;
				}
			}
			return true;
		}
	}

	public bool Load(string path, bool synchronous = false)
	{
		using (TimeWarning.New("RustNavigation.Load"))
		{
			if (!EnsureNewNavmesh())
			{
				return false;
			}
			Log($"Loading navmesh from path: {path} (synchronous: {synchronous})...");
			if (!File.Exists(path))
			{
				LogError("Navmesh file not found at path: " + path);
				return false;
			}
			using (BinaryReader reader = new BinaryReader(File.Open(path, FileMode.Open)))
			{
				if (tileBuilder == null)
				{
					tileBuilder = new BackgroundTileBuilder();
				}
				RustNavmesh rustNavmesh = RustNavmesh.Load(reader, tileBuilder, synchronous);
				if (rustNavmesh == null || !rustNavmesh.IsValid())
				{
					return false;
				}
				if (DefaultNavmesh != null)
				{
					DefaultNavmesh.Dispose();
				}
				DefaultNavmesh = rustNavmesh;
			}
			return true;
		}
	}

	public void ResetTileBuilder()
	{
		if (!EnsureNewNavmesh())
		{
			return;
		}
		using PooledList<(RustNavmesh, int, int)> pooledList = Facepunch.Pool.Get<PooledList<(RustNavmesh, int, int)>>();
		if (tileBuilder != null)
		{
			tileBuilder.GetPendingTilesOnMainThread(pooledList);
			tileBuilder.Dispose();
		}
		tileBuilder = new BackgroundTileBuilder();
		foreach (var item in pooledList)
		{
			tileBuilder.EnqueueOnMainThread(item.Item1, item.Item2, item.Item3);
		}
	}

	public bool IsDefaultNavmeshBuilt()
	{
		using (TimeWarning.New("RustNavigation.IsDefaultNavmeshBuilt"))
		{
			if (!EnsureNewNavmesh())
			{
				return false;
			}
			return DefaultNavmesh != null && DefaultNavmesh.IsValid();
		}
	}

	public void RebuildTilesInBounds(Bounds rebuildBounds, bool synchronous = false)
	{
		using (TimeWarning.New("RustNavigation.RebuildTilesInBounds"))
		{
			if (!EnsureNewNavmesh())
			{
				return;
			}
			using PooledList<IndependantNavmesh> pooledList = Facepunch.Pool.Get<PooledList<IndependantNavmesh>>();
			IndependantNavmesh.FindNavmeshesInBounds(rebuildBounds, pooledList);
			foreach (IndependantNavmesh item in pooledList)
			{
				item.RebuildTilesInBounds(rebuildBounds, synchronous);
			}
			if (IsDefaultNavmeshBuilt())
			{
				DefaultNavmesh.RebuildTilesInBounds(rebuildBounds, synchronous);
			}
		}
	}
}
