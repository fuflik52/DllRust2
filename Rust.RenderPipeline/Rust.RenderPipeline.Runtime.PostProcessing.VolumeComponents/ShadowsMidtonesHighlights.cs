using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rust.RenderPipeline.Runtime.PostProcessing.VolumeComponents;

[Serializable]
[VolumeComponentMenu("RRP/Shadows Midtones Highlights")]
[SupportedOnRenderPipeline(typeof(RustRenderPipeline))]
public class ShadowsMidtonesHighlights : VolumeComponent, IPostProcessComponent
{
	public ColorParameter shadows = new ColorParameter(Color.white, hdr: true, showAlpha: false, showEyeDropper: true);

	public ColorParameter midtones = new ColorParameter(Color.white, hdr: true, showAlpha: false, showEyeDropper: true);

	public ColorParameter highlights = new ColorParameter(Color.white, hdr: true, showAlpha: false, showEyeDropper: true);

	public ClampedFloatParameter shadowsStart = new ClampedFloatParameter(0f, 0f, 2f);

	public ClampedFloatParameter shadowsEnd = new ClampedFloatParameter(0.3f, 0f, 2f);

	public ClampedFloatParameter highlightsStart = new ClampedFloatParameter(0.55f, 0f, 2f);

	public ClampedFloatParameter highlightsEnd = new ClampedFloatParameter(1f, 0f, 2f);

	public bool IsActive()
	{
		return active;
	}
}
