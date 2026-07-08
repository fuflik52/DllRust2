using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rust.RenderPipeline.Runtime;

[CreateAssetMenu(menuName = "Rendering/Rust Render Pipeline Asset")]
public class RustRenderPipelineAsset : RenderPipelineAsset
{
	[SerializeField]
	private RustRendererData defaultRendererData;

	[SerializeField]
	private RustRenderPipelineSettings settings;

	public static RustRenderPipelineAsset Asset => GraphicsSettings.currentRenderPipeline as RustRenderPipelineAsset;

	public override Type pipelineType => typeof(RustRenderPipeline);

	public RustRenderPipelineSettings Settings => settings;

	public override string renderPipelineShaderTag => "RustRenderPipeline";

	protected override UnityEngine.Rendering.RenderPipeline CreatePipeline()
	{
		return new RustRenderPipeline(defaultRendererData, settings);
	}
}
