using Rust.RenderPipeline.Runtime;
using UnityEngine;

[RustRendererFeatureCameraComponent(typeof(WaterRendererCamera), typeof(WaterRendererCameraContext))]
[CreateAssetMenu(menuName = "Rendering/RustRendererFeatures/WaterRendererFeature")]
public class WaterRendererFeature : RustRendererFeature
{
	[SerializeField]
	private ComputeShader oceanVFaceComputeShader;

	public override void Create()
	{
	}

	public override void AddRenderPasses(RustRenderer renderer)
	{
	}
}
