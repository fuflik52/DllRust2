using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rust.RenderPipeline.Runtime.PostProcessing.VolumeComponents;

[Serializable]
[VolumeComponentMenu("RRP/Split Toning")]
[SupportedOnRenderPipeline(typeof(RustRenderPipeline))]
public class SplitToning : VolumeComponent, IPostProcessComponent
{
	public ColorParameter shadows = new ColorParameter(Color.gray, hdr: false, showAlpha: false, showEyeDropper: true);

	public ColorParameter highlights = new ColorParameter(Color.gray, hdr: false, showAlpha: false, showEyeDropper: true);

	public ClampedFloatParameter balance = new ClampedFloatParameter(0f, -100f, 100f);

	public bool IsActive()
	{
		return active;
	}
}
