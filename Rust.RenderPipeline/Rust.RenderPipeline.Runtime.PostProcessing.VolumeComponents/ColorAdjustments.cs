using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rust.RenderPipeline.Runtime.PostProcessing.VolumeComponents;

[Serializable]
[VolumeComponentMenu("RRP/Color Adjustments")]
[SupportedOnRenderPipeline(typeof(RustRenderPipeline))]
public class ColorAdjustments : VolumeComponent, IPostProcessComponent
{
	public FloatParameter postExposure = new FloatParameter(0f);

	public ClampedFloatParameter contrast = new ClampedFloatParameter(0f, -100f, 100f);

	public ColorParameter colorFilter = new ColorParameter(Color.white, hdr: true, showAlpha: false, showEyeDropper: true);

	public ClampedFloatParameter hueShift = new ClampedFloatParameter(0f, -180f, 180f);

	public ClampedFloatParameter saturation = new ClampedFloatParameter(0f, -100f, 100f);

	public bool IsActive()
	{
		return active;
	}
}
