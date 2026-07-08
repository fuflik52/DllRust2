using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rust.RenderPipeline.Runtime;

[Serializable]
public class CameraSettings
{
	public enum RenderScaleMode
	{
		Inherit,
		Multiply,
		Override
	}

	[Serializable]
	public struct FinalBlendMode
	{
		public BlendMode source;

		public BlendMode destination;
	}

	[Serializable]
	public struct VolumeSettings
	{
		public RustRenderPipelineSettings.VolumeFrameworkUpdateMode updateMode;

		public LayerMask layerMask;

		public Transform trigger;
	}

	[Serializable]
	public struct LightingOverrideSettings
	{
		public bool overrideAmbientLight;

		public AmbientMode ambientMode;

		public Color ambientGroundColor;

		public Color ambientEquatorColor;

		public Color ambientLight;

		public float ambientIntensity;

		public ReflectionProbe reflectionProbe;
	}

	public RustRendererData rustRendererData;

	public VolumeSettings volumeSettings = new VolumeSettings
	{
		updateMode = RustRenderPipelineSettings.VolumeFrameworkUpdateMode.EveryFrame,
		layerMask = 1,
		trigger = null
	};

	public bool copyColor = true;

	public bool copyDepth = true;

	[RenderingLayerMaskField]
	public int renderingLayerMask = -1;

	public bool maskLights;

	public RenderScaleMode renderScaleMode;

	[Range(0.1f, 2f)]
	public float renderScale = 1f;

	public bool postProcessingEnabled = true;

	public FinalBlendMode finalBlendMode = new FinalBlendMode
	{
		source = BlendMode.One,
		destination = BlendMode.Zero
	};

	public bool allowFXAA;

	[Tooltip("Alpha is used to store Luma by default, which makes FXAA look better. Ticking this maintains transparency in the alpha channel after color grading")]
	public bool keepAlpha;

	public LightingOverrideSettings lightingOverrides = new LightingOverrideSettings
	{
		overrideAmbientLight = false,
		reflectionProbe = null
	};

	public float aspect;

	[Tooltip("Should the main directional light be excluded from the scene this camera renders?")]
	public bool excludeMainLight;

	public float GetRenderScale(float scale)
	{
		return renderScaleMode switch
		{
			RenderScaleMode.Inherit => scale, 
			RenderScaleMode.Override => renderScale, 
			RenderScaleMode.Multiply => scale * renderScale, 
			_ => scale, 
		};
	}
}
