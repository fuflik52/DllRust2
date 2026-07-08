using Rust.RenderPipeline.Runtime;
using Rust.RenderPipeline.Runtime.RenderingContext;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;

public class WaterRendererPreFogPass : RustRenderPass
{
	public class PassData
	{
		public TextureHandle srcHandle;

		public TextureHandle dstHandle;

		public RenderTargetIdentifier src;

		public RenderTargetIdentifier dst;

		public Material multiCopyMat;
	}

	private Material _multiCopyMat;

	public static TextureDesc BackgroundTextureDesc = new TextureDesc(0, 0)
	{
		name = "Water Pre Fog Background Texture",
		colorFormat = GraphicsFormat.R8G8B8A8_SRGB,
		filterMode = FilterMode.Bilinear,
		wrapMode = TextureWrapMode.Clamp
	};

	public WaterRendererPreFogPass(Material multiCopyMat)
	{
		_multiCopyMat = multiCopyMat;
	}

	public static void Draw(CommandBuffer cmd, PassData data)
	{
		cmd.Blit(data.src, data.dst, data.multiCopyMat, 1);
		cmd.SetGlobalTexture(WaterRendererShaderProps.WaterPreFogBackgroundTexture, data.dst);
	}

	public static void ExecutePass(PassData data, RenderGraphContext ctx)
	{
		data.src = data.srcHandle;
		data.dst = data.dstHandle;
		Draw(ctx.cmd, data);
	}

	public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData, CameraFeatureContexts featureContexts)
	{
		RustResourceDataContext rustResourceDataContext = frameData.Get<RustResourceDataContext>();
		RustCameraContext rustCameraContext = frameData.Get<RustCameraContext>();
		WaterRendererFrameData waterRendererFrameData = frameData.Get<WaterRendererFrameData>();
		PassData passData;
		using RenderGraphBuilder renderGraphBuilder = renderGraph.AddRenderPass<PassData>("Water Pre Fog", out passData, "D:\\ws\\workspace\\Rust-Server-release\\Assets\\Scripts\\Rendering\\RendererFeatures\\Water\\WaterRendererPreFogPass.cs", 68);
		passData.multiCopyMat = _multiCopyMat;
		passData.srcHandle = renderGraphBuilder.ReadTexture(rustResourceDataContext.ActiveColorTexture);
		passData.dstHandle = (waterRendererFrameData.preFogBackgroundTex = renderGraphBuilder.WriteTexture(renderGraph.CreateTexture(RustRenderPipelineUtils.TextureDescSetSize(BackgroundTextureDesc, rustCameraContext.CameraBufferSize.x / 2, rustCameraContext.CameraBufferSize.y / 2))));
		renderGraphBuilder.SetRenderFunc<PassData>(ExecutePass);
	}
}
