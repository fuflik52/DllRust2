using Rust.RenderPipeline.Runtime.PostProcessing.VolumeComponents;
using Rust.RenderPipeline.Runtime.RenderingContext;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;

namespace Rust.RenderPipeline.Runtime.Passes.PostProcessing;

public class ColorLutPass
{
	private static readonly ProfilingSampler sampler = new ProfilingSampler("Color LUT");

	private static readonly int colorGradingLutId = Shader.PropertyToID("_ColorGradingLUT");

	private static readonly int colorAdjustmentsId = Shader.PropertyToID("_ColorAdjustments");

	private static readonly int colorFilterId = Shader.PropertyToID("_ColorFilter");

	private static readonly int whiteBalanceId = Shader.PropertyToID("_WhiteBalance");

	private static readonly int splitToningShadowsId = Shader.PropertyToID("_SplitToningShadows");

	private static readonly int splitToningHighlightsId = Shader.PropertyToID("_SplitToningHighlights");

	private static readonly int channelMixerRedId = Shader.PropertyToID("_ChannelMixerRed");

	private static readonly int channelMixerGreenId = Shader.PropertyToID("_ChannelMixerGreen");

	private static readonly int channelMixerBlueId = Shader.PropertyToID("_ChannelMixerBlue");

	private static readonly int smhShadowsId = Shader.PropertyToID("_SMHShadows");

	private static readonly int smhMidtonesId = Shader.PropertyToID("_SMHMidtones");

	private static readonly int smhHighlightsId = Shader.PropertyToID("_SMHHighlights");

	private static readonly int smhRangeId = Shader.PropertyToID("_SMHRange");

	private static readonly int colorGradingLutParametersId = Shader.PropertyToID("_ColorGradingLUTParameters");

	private static readonly int colorGradingLutInLogCId = Shader.PropertyToID("_ColorGradingLUTInLogC");

	private static readonly GraphicsFormat colorFormat = SystemInfo.GetGraphicsFormat(DefaultFormat.HDR);

	private int colorLutResolution;

	private TextureHandle colorLut;

	private PostFXBlitter postFXBlitter;

	private bool allowHDR;

	private void ConfigureColorAdjustments(CommandBuffer commandBuffer)
	{
		ColorAdjustments component = VolumeManager.instance.stack.GetComponent<ColorAdjustments>();
		if (!(component == null) && component.IsActive())
		{
			commandBuffer.SetGlobalVector(colorAdjustmentsId, new Vector4(Mathf.Pow(2f, component.postExposure.value), component.contrast.value * 0.01f + 1f, component.hueShift.value * 0.0027777778f, component.saturation.value * 0.01f + 1f));
			commandBuffer.SetGlobalColor(colorFilterId, component.colorFilter.value.linear);
		}
	}

	private void ConfigureWhiteBalance(CommandBuffer commandBuffer)
	{
		WhiteBalance component = VolumeManager.instance.stack.GetComponent<WhiteBalance>();
		if (!(component == null) && component.IsActive())
		{
			commandBuffer.SetGlobalVector(whiteBalanceId, ColorUtils.ColorBalanceToLMSCoeffs(component.temperature.value, component.tint.value));
		}
	}

	private void ConfigureSplitToning(CommandBuffer commandBuffer)
	{
		SplitToning component = VolumeManager.instance.stack.GetComponent<SplitToning>();
		if (!(component == null) && component.IsActive())
		{
			Color value = component.shadows.value;
			value.a = component.balance.value * 0.01f;
			commandBuffer.SetGlobalColor(splitToningShadowsId, value);
			commandBuffer.SetGlobalColor(splitToningHighlightsId, component.highlights.value);
		}
	}

	private void ConfigureChannelMixer(CommandBuffer commandBuffer)
	{
		ChannelMixer component = VolumeManager.instance.stack.GetComponent<ChannelMixer>();
		if (!(component == null) && component.IsActive())
		{
			commandBuffer.SetGlobalVector(channelMixerRedId, component.red.value);
			commandBuffer.SetGlobalVector(channelMixerGreenId, component.green.value);
			commandBuffer.SetGlobalVector(channelMixerBlueId, component.blue.value);
		}
	}

	private void ConfigureShadowsMidtonesHighlights(CommandBuffer commandBuffer)
	{
		ShadowsMidtonesHighlights component = VolumeManager.instance.stack.GetComponent<ShadowsMidtonesHighlights>();
		if (!(component == null) && component.IsActive())
		{
			commandBuffer.SetGlobalColor(smhShadowsId, component.shadows.value.linear);
			commandBuffer.SetGlobalColor(smhMidtonesId, component.midtones.value.linear);
			commandBuffer.SetGlobalColor(smhHighlightsId, component.highlights.value.linear);
			commandBuffer.SetGlobalVector(smhRangeId, new Vector4(component.shadowsStart.value, component.shadowsEnd.value, component.highlightsStart.value, component.highlightsEnd.value));
		}
	}

	private void Render(RenderGraphContext context)
	{
		CommandBuffer cmd = context.cmd;
		ConfigureColorAdjustments(cmd);
		ConfigureWhiteBalance(cmd);
		ConfigureSplitToning(cmd);
		ConfigureChannelMixer(cmd);
		ConfigureShadowsMidtonesHighlights(cmd);
		int num = colorLutResolution;
		int num2 = num * num;
		cmd.SetGlobalVector(colorGradingLutParametersId, new Vector4(num, 0.5f / (float)num2, 0.5f / (float)num, (float)num / ((float)num - 1f)));
		ToneMapping component = VolumeManager.instance.stack.GetComponent<ToneMapping>();
		ToneMapping.Mode mode = ((component != null) ? component.mode.value : ToneMapping.Mode.None);
		PostFXPass.Pass pass = (PostFXPass.Pass)(7 + mode);
		cmd.SetGlobalFloat(colorGradingLutInLogCId, (allowHDR && pass != PostFXPass.Pass.ColorGradingNone) ? 1f : 0f);
		postFXBlitter.Draw(cmd, colorLut, pass);
		cmd.SetGlobalVector(colorGradingLutParametersId, new Vector4(1f / (float)num2, 1f / (float)num, (float)num - 1f));
		cmd.SetGlobalTexture(colorGradingLutId, colorLut);
	}

	public static TextureHandle Record(RenderGraph renderGraph, ContextContainer frameData, PostFXBlitter postFXBlitter)
	{
		RustCameraContext rustCameraContext = frameData.Get<RustCameraContext>();
		int num = (int)frameData.Get<RustRenderingContext>().pipelineSettings.colorLutResolution;
		ColorLutPass passData;
		using RenderGraphBuilder renderGraphBuilder = renderGraph.AddRenderPass<ColorLutPass>(sampler.name, out passData, sampler, ".\\Packages\\Rust.RenderPipeline\\Runtime\\Passes\\PostProcessing\\ColorLutPass.cs", 139);
		passData.colorLutResolution = num;
		passData.allowHDR = rustCameraContext.CameraBufferSettings.allowHDR;
		passData.postFXBlitter = postFXBlitter;
		int num2 = num;
		int width = num2 * num2;
		TextureDesc textureDesc = new TextureDesc(width, num2);
		textureDesc.colorFormat = colorFormat;
		textureDesc.name = "Color LUT";
		TextureDesc desc = textureDesc;
		passData.colorLut = renderGraphBuilder.WriteTexture(renderGraph.CreateTexture(in desc));
		renderGraphBuilder.SetRenderFunc(delegate(ColorLutPass pass, RenderGraphContext context)
		{
			pass.Render(context);
		});
		return passData.colorLut;
	}
}
