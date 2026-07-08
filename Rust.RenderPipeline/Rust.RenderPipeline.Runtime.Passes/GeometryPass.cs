using Rust.RenderPipeline.Runtime.RenderingContext;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RendererUtils;

namespace Rust.RenderPipeline.Runtime.Passes;

public class GeometryPass
{
	private static readonly ProfilingSampler profilingSamplerOpaque = new ProfilingSampler("Opaque Geometry");

	private static readonly ProfilingSampler profilingSamplerTransparent = new ProfilingSampler("Transparent Geometry");

	private static readonly ShaderTagId[] shaderTagIdsOpaque = new ShaderTagId[1]
	{
		new ShaderTagId("SRPDefaultUnlit")
	};

	private static readonly ShaderTagId[] shaderTagIdsTransparent = new ShaderTagId[4]
	{
		new ShaderTagId("SRPDefaultUnlit"),
		new ShaderTagId("RustLit"),
		new ShaderTagId("ForwardBase"),
		new ShaderTagId("Vertex")
	};

	private RendererListHandle renderListHandle;

	private TextureHandle colorHandle;

	private TextureHandle depthHandle;

	private void Render(RenderGraphContext context)
	{
		CommandBuffer cmd = context.cmd;
		cmd.SetRenderTarget(colorHandle, depthHandle);
		cmd.DrawRendererList(renderListHandle);
		context.renderContext.ExecuteCommandBuffer(cmd);
		cmd.Clear();
	}

	public static void Record(RenderGraph renderGraph, ContextContainer frameData, bool opaque)
	{
		RustRenderingContext rustRenderingContext = frameData.Get<RustRenderingContext>();
		RustResourceDataContext rustResourceDataContext = frameData.Get<RustResourceDataContext>();
		RustCameraContext rustCameraContext = frameData.Get<RustCameraContext>();
		int renderingLayerMask = rustCameraContext.CameraSettings.renderingLayerMask;
		ProfilingSampler profilingSampler = (opaque ? profilingSamplerOpaque : profilingSamplerTransparent);
		GeometryPass passData;
		using RenderGraphBuilder renderGraphBuilder = renderGraph.AddRenderPass<GeometryPass>(profilingSampler.name, out passData, profilingSampler, ".\\Packages\\Rust.RenderPipeline\\Runtime\\Passes\\GeometryPass.cs", 57);
		rustRenderingContext.perObjectData = PerObjectData.LightProbe | PerObjectData.ReflectionProbes;
		passData.renderListHandle = renderGraphBuilder.UseRendererList(renderGraph.CreateRendererList(new RendererListDesc(opaque ? shaderTagIdsOpaque : shaderTagIdsTransparent, rustRenderingContext.cullResults, rustCameraContext.Camera)
		{
			sortingCriteria = (opaque ? SortingCriteria.CommonOpaque : SortingCriteria.CommonTransparent),
			rendererConfiguration = rustRenderingContext.perObjectData,
			renderQueueRange = (opaque ? RenderQueueRange.opaque : RenderQueueRange.transparent),
			renderingLayerMask = (uint)renderingLayerMask
		}));
		passData.colorHandle = renderGraphBuilder.ReadWriteTexture(rustResourceDataContext.CameraColor);
		passData.depthHandle = renderGraphBuilder.ReadWriteTexture(rustResourceDataContext.CameraDepth);
		if (!opaque)
		{
			if (rustResourceDataContext.CameraOpaqueTexture.IsValid())
			{
				renderGraphBuilder.ReadTexture(rustResourceDataContext.CameraOpaqueTexture);
			}
			if (rustResourceDataContext.CameraDepthTexture.IsValid())
			{
				renderGraphBuilder.ReadTexture(rustResourceDataContext.CameraDepthTexture);
			}
		}
		renderGraphBuilder.ReadBuffer(rustResourceDataContext.DirectionalLightDataBuffer);
		renderGraphBuilder.ReadBuffer(rustResourceDataContext.AdditionalLightDataBuffer);
		if (rustResourceDataContext.LightTilesBuffer.IsValid())
		{
			renderGraphBuilder.ReadBuffer(rustResourceDataContext.LightTilesBuffer);
		}
		renderGraphBuilder.ReadBuffer(rustResourceDataContext.ShadowCascadesBuffer);
		renderGraphBuilder.ReadBuffer(rustResourceDataContext.ShadowMatricesBuffer);
		renderGraphBuilder.ReadBuffer(rustResourceDataContext.AdditionalShadowDataBuffer);
		renderGraphBuilder.ReadTexture(rustResourceDataContext.MainShadowsTexture);
		renderGraphBuilder.ReadTexture(rustResourceDataContext.AdditionalShadowsTexture);
		renderGraphBuilder.SetRenderFunc(delegate(GeometryPass pass, RenderGraphContext context)
		{
			pass.Render(context);
		});
	}
}
