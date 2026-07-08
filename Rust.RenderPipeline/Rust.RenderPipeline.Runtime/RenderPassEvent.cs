namespace Rust.RenderPipeline.Runtime;

public enum RenderPassEvent
{
	BeforeRendering,
	BeforeRenderingShadows,
	AfterRenderingShadows,
	BeforeRenderingPrePasses,
	AfterRenderingPrePasses,
	BeforeRenderingGBuffer,
	AfterRenderingGBuffer,
	BeforeRenderingDeferredLights,
	BeforeRenderingDeferredIndirectLighting,
	AfterRenderingDeferredIndirectLighting,
	BeforeRenderingCombinedIndirectLighting,
	AfterRenderingCombinedIndirectLighting,
	AfterRenderingDeferredLights,
	BeforeRenderingOpaques,
	AfterRenderingOpaques,
	BeforeRenderingSkybox,
	AfterRenderingSkybox,
	BeforeRenderingTransparents,
	AfterRenderingTransparents,
	BeforeRenderingPostProcessing,
	AfterRenderingPostProcessing,
	AfterRendering
}
