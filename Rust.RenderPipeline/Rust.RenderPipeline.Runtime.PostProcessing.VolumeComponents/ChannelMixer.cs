using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rust.RenderPipeline.Runtime.PostProcessing.VolumeComponents;

[Serializable]
[VolumeComponentMenu("RRP/Channel Mixer")]
[SupportedOnRenderPipeline(typeof(RustRenderPipeline))]
public class ChannelMixer : VolumeComponent, IPostProcessComponent
{
	public Vector3Parameter red = new Vector3Parameter(Vector3.right);

	public Vector3Parameter green = new Vector3Parameter(Vector3.up);

	public Vector3Parameter blue = new Vector3Parameter(Vector3.forward);

	public bool IsActive()
	{
		return active;
	}
}
