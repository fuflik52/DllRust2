using System;
using UnityEngine.Rendering;

namespace Rust.RenderPipeline.Runtime.PostProcessing.VolumeComponents;

[Serializable]
[VolumeComponentMenu("RRP/White Balance")]
[SupportedOnRenderPipeline(typeof(RustRenderPipeline))]
public class WhiteBalance : VolumeComponent, IPostProcessComponent
{
	public ClampedFloatParameter temperature = new ClampedFloatParameter(0f, -100f, 100f);

	public ClampedFloatParameter tint = new ClampedFloatParameter(0f, -100f, 100f);

	public bool IsActive()
	{
		return active;
	}
}
