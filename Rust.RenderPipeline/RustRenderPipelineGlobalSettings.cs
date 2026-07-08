using System.Collections.Generic;
using Rust.RenderPipeline.Runtime;
using UnityEngine;
using UnityEngine.Rendering;

[SupportedOnRenderPipeline(typeof(RustRenderPipelineAsset))]
public class RustRenderPipelineGlobalSettings : RenderPipelineGlobalSettings<RustRenderPipelineGlobalSettings, RustRenderPipeline>
{
	[SerializeField]
	private RenderPipelineGraphicsSettingsContainer m_Settings = new RenderPipelineGraphicsSettingsContainer();

	private static RustRenderPipelineGlobalSettings cachedInstance;

	protected override List<IRenderPipelineGraphicsSettings> settingsList => m_Settings.settingsList;

	public static RustRenderPipelineGlobalSettings Instance
	{
		get
		{
			if (cachedInstance == null)
			{
				cachedInstance = GraphicsSettings.GetSettingsForRenderPipeline<RustRenderPipeline>() as RustRenderPipelineGlobalSettings;
			}
			return cachedInstance;
		}
	}
}
