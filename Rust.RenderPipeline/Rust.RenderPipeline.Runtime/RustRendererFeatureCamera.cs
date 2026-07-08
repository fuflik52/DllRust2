namespace Rust.RenderPipeline.Runtime;

public class RustRendererFeatureCamera<CameraContextType> : RustRendererFeatureCameraBase where CameraContextType : RustRendererFeatureCameraContext, new()
{
	public CameraContextType cameraContext;

	public override void Initialize()
	{
		base.Initialize();
		if (featureData == null)
		{
			featureData = new CameraContextType();
		}
		cameraContext = featureData as CameraContextType;
	}

	public CameraContextType GetFeatureContext()
	{
		return cameraContext;
	}
}
