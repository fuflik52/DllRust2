using System;
using UnityEngine.Rendering;

namespace Rust.RenderPipeline.Runtime.PostProcessing.VolumeComponents;

[Serializable]
[VolumeComponentMenu("RRP/Tone Mapping")]
[SupportedOnRenderPipeline(typeof(RustRenderPipeline))]
public class ToneMapping : VolumeComponent, IPostProcessComponent
{
	public enum Mode
	{
		None,
		ACES,
		Neutral,
		Reinhard
	}

	[Serializable]
	public class ModeParameter : VolumeParameter<Mode>
	{
		public ModeParameter(Mode value, bool overrideState = false)
			: base(value, overrideState)
		{
		}
	}

	public ModeParameter mode = new ModeParameter(Mode.None);

	public bool IsActive()
	{
		return active;
	}
}
