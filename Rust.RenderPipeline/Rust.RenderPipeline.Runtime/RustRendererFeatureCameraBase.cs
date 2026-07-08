using UnityEngine;

namespace Rust.RenderPipeline.Runtime;

public class RustRendererFeatureCameraBase
{
	public RustRendererFeatureCameraContext featureData;

	public Camera camera;

	public virtual bool OnBeginRendering()
	{
		return true;
	}

	public virtual void OnEndRendering()
	{
	}

	public virtual void Initialize()
	{
	}

	public virtual void Shutdown()
	{
	}
}
