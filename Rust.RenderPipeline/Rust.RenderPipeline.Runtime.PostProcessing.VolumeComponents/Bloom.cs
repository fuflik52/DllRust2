using System;
using UnityEngine.Rendering;

namespace Rust.RenderPipeline.Runtime.PostProcessing.VolumeComponents;

[Serializable]
[VolumeComponentMenu("RRP/Bloom")]
[SupportedOnRenderPipeline(typeof(RustRenderPipeline))]
public class Bloom : VolumeComponent, IPostProcessComponent
{
	public enum Mode
	{
		Additive,
		Scattering
	}

	[Serializable]
	public class ModeParameter : VolumeParameter<Mode>
	{
		public ModeParameter(Mode value, bool overrideState = false)
			: base(value, overrideState)
		{
		}
	}

	public ClampedFloatParameter intensity = new ClampedFloatParameter(0f, 0f, 1f, overrideState: true);

	public NoInterpClampedIntParameter maxIterations = new NoInterpClampedIntParameter(16, 0, 16);

	public NoInterpMinIntParameter downscaleLimit = new NoInterpMinIntParameter(1, 1);

	public BoolParameter bicubicUpSampling = new BoolParameter(value: true);

	public NoInterpMinFloatParameter threshold = new NoInterpMinFloatParameter(1f, 0f);

	public NoInterpClampedFloatParameter thresholdKnee = new NoInterpClampedFloatParameter(0.5f, 0f, 1f);

	public BoolParameter fadeFireflies = new BoolParameter(value: true);

	public ModeParameter mode = new ModeParameter(Mode.Scattering);

	public ClampedFloatParameter scatter = new ClampedFloatParameter(0.7f, 0.05f, 0.95f);

	public BoolParameter ignoreRenderScale = new BoolParameter(value: true);

	public bool IsActive()
	{
		return intensity.value > 0f;
	}
}
