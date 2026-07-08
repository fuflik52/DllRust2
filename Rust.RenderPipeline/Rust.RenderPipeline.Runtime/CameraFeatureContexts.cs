using System;
using System.Collections.Generic;
using UnityEngine;

namespace Rust.RenderPipeline.Runtime;

public class CameraFeatureContexts
{
	public readonly Dictionary<Type, RustRendererFeatureCameraContext> featureContexts = new Dictionary<Type, RustRendererFeatureCameraContext>();

	public void Add(RustRendererFeatureCameraContext ctx)
	{
		featureContexts.Add(ctx.GetType(), ctx);
	}

	public T Get<T>() where T : RustRendererFeatureCameraContext
	{
		if (!featureContexts.TryGetValue(typeof(T), out var value))
		{
			Debug.LogError($"{typeof(T)} does not exist for camera");
			return null;
		}
		return value as T;
	}

	public void Clear()
	{
		featureContexts.Clear();
	}
}
