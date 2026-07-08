#define UNITY_ASSERTIONS
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;

namespace Rust.RenderPipeline.Runtime;

public class RustRenderPipeline : UnityEngine.Rendering.RenderPipeline
{
	public readonly struct PipelineMaterials(RustRenderPipelineSettings.PipelineShaders pipelineShaders)
	{
		public readonly Material cameraRendererMaterial = CoreUtils.CreateEngineMaterial(pipelineShaders.cameraRendererShader);

		public readonly Material cameraDebuggerMaterial = CoreUtils.CreateEngineMaterial(pipelineShaders.cameraDebuggerShader);

		public readonly Material deferredLightingMaterial = CoreUtils.CreateEngineMaterial(pipelineShaders.deferredLightingShader);

		public readonly Material deferredIndirectLightingMaterial = CoreUtils.CreateEngineMaterial(pipelineShaders.deferredIndirectLightingShader);

		public readonly Material postFxStackMaterial = CoreUtils.CreateEngineMaterial(pipelineShaders.postFxStackShader);

		public void Dispose()
		{
			CoreUtils.Destroy(cameraRendererMaterial);
			CoreUtils.Destroy(cameraDebuggerMaterial);
			CoreUtils.Destroy(deferredLightingMaterial);
			CoreUtils.Destroy(deferredIndirectLightingMaterial);
			CoreUtils.Destroy(postFxStackMaterial);
		}
	}

	private static RustRenderPipeline s_instance = null;

	private static readonly int PID_UsingRRP = Shader.PropertyToID("_UsingRRP");

	private static readonly string RRPShaderKeyword = "_RRP";

	private HashSet<GameObject> _pipelineCameras = new HashSet<GameObject>();

	private bool _shuttingDownCameras;

	private readonly RenderGraph renderGraph = new RenderGraph("Rust SRP Render Graph");

	private readonly CameraRenderer cameraRenderer;

	private readonly RustRenderPipelineSettings settings;

	private readonly PipelineMaterials pipelineMaterials;

	private readonly RustRendererData defaultRendererData;

	public virtual RenderPipelineGlobalSettings globalSettings => RustRenderPipelineGlobalSettings.Instance;

	public static bool IsActive()
	{
		return RenderPipelineManager.currentPipeline is RustRenderPipeline;
	}

	public RustRenderPipeline(RustRendererData defaultRendererData, RustRenderPipelineSettings settings)
	{
		Debug.Assert(s_instance == null);
		s_instance = this;
		EnsureGlobalSettings();
		Shader.SetGlobalInt(PID_UsingRRP, 1);
		Shader.EnableKeyword(RRPShaderKeyword);
		this.settings = settings;
		this.defaultRendererData = defaultRendererData;
		GraphicsSettings.useScriptableRenderPipelineBatching = settings.useSrpBatching;
		GraphicsSettings.lightsUseLinearIntensity = true;
		pipelineMaterials = new PipelineMaterials(settings.pipelineShaders);
		Blitter.Initialize(settings.pipelineShaders.coreBlit, settings.pipelineShaders.coreBlitColorAndDepth);
		cameraRenderer = new CameraRenderer(pipelineMaterials);
	}

	private void EnsureGlobalSettings()
	{
	}

	private static void UpdateVolumeFramework(Camera camera, RustRenderPipelineCamera rrpCamera)
	{
		if (!((camera.cameraType == CameraType.SceneView) | (rrpCamera != null && rrpCamera.RequiresVolumeFrameworkUpdate)) && (bool)rrpCamera)
		{
			if (rrpCamera.VolumeStack == null)
			{
				camera.UpdateVolumeStack(rrpCamera);
			}
			VolumeManager.instance.stack = rrpCamera.VolumeStack;
			return;
		}
		if ((bool)rrpCamera && rrpCamera.VolumeStack != null)
		{
			camera.DestroyVolumeStack(rrpCamera);
		}
		camera.GetVolumeLayerMaskAndTrigger(rrpCamera, out var layerMask, out var trigger);
		VolumeManager.instance.ResetMainStack();
		VolumeManager.instance.Update(trigger, layerMask);
	}

	private void ShutdownPipelineCameras()
	{
		_shuttingDownCameras = true;
		foreach (GameObject pipelineCamera in _pipelineCameras)
		{
			RustRenderPipelineCamera component = pipelineCamera.GetComponent<RustRenderPipelineCamera>();
			if (component != null)
			{
				component.ShutdownPipelineCamera();
			}
		}
		_shuttingDownCameras = false;
	}

	internal void RegisterCamera(GameObject camObj)
	{
		_pipelineCameras.Add(camObj);
	}

	internal void UnregisterCamera(GameObject camObj)
	{
		if (!_shuttingDownCameras)
		{
			_pipelineCameras.Remove(camObj);
		}
	}

	private void SetupCamera(Camera camera, out RustRendererData rendererData, out RustRenderPipelineCamera rrpCamera)
	{
		rrpCamera = camera.GetComponent<RustRenderPipelineCamera>();
		if (rrpCamera == null)
		{
			rrpCamera = camera.gameObject.AddComponent<RustRenderPipelineCamera>();
		}
		rendererData = ((rrpCamera.Settings.rustRendererData != null) ? rrpCamera.Settings.rustRendererData : defaultRendererData);
		if (rrpCamera.PipelineCameraInitialized)
		{
			return;
		}
		Debug.Assert(rrpCamera.Pipeline == null);
		Debug.Assert(rrpCamera.FeatureComponents.Count == 0);
		foreach (RustRendererFeature rendererFeature in rendererData.rendererFeatures)
		{
			if (Attribute.GetCustomAttribute(rendererFeature.GetType(), typeof(RustRendererFeatureCameraComponentAttribute)) is RustRendererFeatureCameraComponentAttribute rustRendererFeatureCameraComponentAttribute)
			{
				RustRendererFeatureCameraBase rustRendererFeatureCameraBase = Activator.CreateInstance(rustRendererFeatureCameraComponentAttribute.ComponentType) as RustRendererFeatureCameraBase;
				rustRendererFeatureCameraBase.camera = camera;
				rustRendererFeatureCameraBase.featureData = Activator.CreateInstance(rustRendererFeatureCameraComponentAttribute.ContextType) as RustRendererFeatureCameraContext;
				rustRendererFeatureCameraBase.Initialize();
				rrpCamera.FeatureComponents.Add(rendererFeature, rustRendererFeatureCameraBase);
				rrpCamera.FeatureContexts.Add(rustRendererFeatureCameraBase.featureData);
			}
		}
		rrpCamera.PipelineCameraInitialized = true;
		rrpCamera.Pipeline = this;
		RegisterCamera(camera.gameObject);
	}

	protected override void Render(ScriptableRenderContext context, List<Camera> cameras)
	{
		EnsureGlobalSettings();
		UnityEngine.Rendering.RenderPipeline.BeginContextRendering(context, cameras);
		try
		{
			foreach (Camera camera in cameras)
			{
				SetupCamera(camera, out var rendererData, out var rrpCamera);
				UnityEngine.Rendering.RenderPipeline.BeginCameraRendering(context, camera);
				UpdateVolumeFramework(camera, camera.GetRustRendererPipelineCamera());
				foreach (RustRendererFeature rendererFeature in rendererData.rendererFeatures)
				{
					rendererFeature.shouldRenderForThisCamera = true;
				}
				foreach (KeyValuePair<RustRendererFeature, RustRendererFeatureCameraBase> featureComponent in rrpCamera.FeatureComponents)
				{
					RustRendererFeature key = featureComponent.Key;
					if (!featureComponent.Value.OnBeginRendering())
					{
						key.shouldRenderForThisCamera = false;
					}
				}
				cameraRenderer.Render(renderGraph, context, camera, settings, rendererData, rrpCamera.FeatureContexts);
				foreach (KeyValuePair<RustRendererFeature, RustRendererFeatureCameraBase> featureComponent2 in rrpCamera.FeatureComponents)
				{
					if (featureComponent2.Key.shouldRenderForThisCamera)
					{
						featureComponent2.Value.OnEndRendering();
					}
				}
				UnityEngine.Rendering.RenderPipeline.EndCameraRendering(context, camera);
			}
		}
		catch (Exception e)
		{
			if (renderGraph.ResetGraphAndLogException(e))
			{
				throw;
			}
		}
		renderGraph.EndFrame();
		UnityEngine.Rendering.RenderPipeline.EndContextRendering(context, cameras);
	}

	protected override void Dispose(bool disposing)
	{
		base.Dispose(disposing);
		GraphicsSettings.lightsUseLinearIntensity = false;
		Shader.SetGlobalInt(PID_UsingRRP, 0);
		Shader.DisableKeyword(RRPShaderKeyword);
		ShutdownPipelineCameras();
		cameraRenderer.Dispose();
		pipelineMaterials.Dispose();
		renderGraph.Cleanup();
		Blitter.Cleanup();
		Debug.Assert(s_instance == this);
		s_instance = null;
	}
}
