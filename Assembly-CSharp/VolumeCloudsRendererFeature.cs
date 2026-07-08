using Rust.RenderPipeline.Runtime;
using UnityEngine;

[RustRendererFeatureCameraComponent(typeof(VolumeCloudsCamera), typeof(VolumeCloudsCameraContext))]
[CreateAssetMenu(menuName = "Rendering/RustRendererFeatures/VolumeCloudsRendererFeature")]
public class VolumeCloudsRendererFeature : RustRendererFeature
{
	private VolumeCloudsShadowPass _shadowPass;

	private VolumeCloudsDrawPass _drawPass;

	private VolumeCloudsUpscalePass _upscalePass;

	private VolumeCloudsAtmosphericScatteringPass _scatteringPass;

	public override void AddRenderPasses(RustRenderer renderer)
	{
		renderer.FrameData.Create<VolumeCloudsFrameData>();
		renderer.EnqueuePass(_shadowPass);
		renderer.EnqueuePass(_drawPass);
		renderer.EnqueuePass(_upscalePass);
		renderer.EnqueuePass(_scatteringPass);
	}

	public override void Create()
	{
		if (_shadowPass == null)
		{
			_shadowPass = new VolumeCloudsShadowPass
			{
				renderPassEvent = RenderPassEvent.BeforeRenderingGBuffer
			};
		}
		if (_drawPass == null)
		{
			_drawPass = new VolumeCloudsDrawPass
			{
				renderPassEvent = RenderPassEvent.BeforeRenderingDeferredLights,
				sort = 2
			};
		}
		if (_upscalePass == null)
		{
			_upscalePass = new VolumeCloudsUpscalePass
			{
				renderPassEvent = RenderPassEvent.BeforeRenderingDeferredLights,
				sort = 3
			};
		}
		if (_scatteringPass == null)
		{
			_scatteringPass = new VolumeCloudsAtmosphericScatteringPass
			{
				renderPassEvent = RenderPassEvent.BeforeRenderingDeferredLights,
				sort = 4
			};
		}
	}

	protected override void Dispose(bool disposing)
	{
		base.Dispose(disposing);
		if (disposing)
		{
			_shadowPass = null;
			_drawPass = null;
			_upscalePass = null;
			_scatteringPass = null;
		}
	}
}
