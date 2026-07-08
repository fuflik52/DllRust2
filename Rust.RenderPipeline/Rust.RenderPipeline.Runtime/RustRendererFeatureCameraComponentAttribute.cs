using System;

namespace Rust.RenderPipeline.Runtime;

[AttributeUsage(AttributeTargets.Class)]
public class RustRendererFeatureCameraComponentAttribute : Attribute
{
	public Type ComponentType;

	public Type ContextType;

	public RustRendererFeatureCameraComponentAttribute(Type componentType, Type contextType)
	{
		ComponentType = componentType;
		ContextType = contextType;
	}
}
