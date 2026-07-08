using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;

namespace Rust.RenderPipeline.Runtime;

public abstract class RustRenderPass : IRustRenderGraphRecorder
{
	public RenderPassEvent renderPassEvent { get; set; }

	public int sort { get; set; }

	public virtual void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData, CameraFeatureContexts featureContexts)
	{
		Debug.LogWarning("Rust Render pass (" + ToString() + " is missing an implementation of the RecordRenderGraph method!)");
	}

	public int CompareTo(RustRenderPass other)
	{
		if (renderPassEvent != other.renderPassEvent)
		{
			if (renderPassEvent >= other.renderPassEvent)
			{
				return 1;
			}
			return -1;
		}
		if (sort != other.sort)
		{
			if (sort >= other.sort)
			{
				return 1;
			}
			return -1;
		}
		return 0;
	}

	public static bool operator <(RustRenderPass lhs, RustRenderPass rhs)
	{
		return lhs.CompareTo(rhs) < 0;
	}

	public static bool operator >(RustRenderPass lhs, RustRenderPass rhs)
	{
		return lhs.CompareTo(rhs) > 0;
	}
}
