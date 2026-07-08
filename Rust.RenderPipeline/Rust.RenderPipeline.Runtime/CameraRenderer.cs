using System;
using Rust.RenderPipeline.Runtime.Passes;
using Rust.RenderPipeline.Runtime.Passes.Lighting;
using Rust.RenderPipeline.Runtime.Passes.PostProcessing;
using Rust.RenderPipeline.Runtime.RenderingContext;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;

namespace Rust.RenderPipeline.Runtime;

public class CameraRenderer
{
	public const float RENDERSCALE_MIN = 0.1f;

	public const float RENDERSCALE_MAX = 2f;

	private static readonly CameraSettings defaultCameraSettings = new CameraSettings();

	private readonly RustRenderPipeline.PipelineMaterials pipelineMaterials;

	private readonly LightCookieManager lightCookieManager;

	private RustRenderer rustRenderer;

	private bool ambientOverride;

	private Color saved_ambientLight;

	private Color saved_ambientGroundColor;

	private Color saved_ambientEquatorColor;

	private float saved_ambientIntensity;

	private AmbientMode saved_ambientMode;

	private Light saved_sunLight;

	private bool saved_sunOn;

	private bool aspectOverride;

	private float saved_aspect;

	public CameraRenderer(RustRenderPipeline.PipelineMaterials pipelineMaterials)
	{
		this.pipelineMaterials = pipelineMaterials;
		LightCookieManager.Settings settings = LightCookieManager.Settings.Create();
		lightCookieManager = new LightCookieManager(ref settings);
	}

	private void ApplyCameraOverrides(Camera camera, CameraSettings cameraSettings, CameraSettings.LightingOverrideSettings settings)
	{
		if (settings.overrideAmbientLight)
		{
			ambientOverride = true;
			saved_ambientLight = RenderSettings.ambientLight;
			saved_ambientIntensity = RenderSettings.ambientIntensity;
			saved_ambientMode = RenderSettings.ambientMode;
			saved_ambientGroundColor = RenderSettings.ambientGroundColor;
			saved_ambientEquatorColor = RenderSettings.ambientEquatorColor;
			RenderSettings.ambientMode = settings.ambientMode;
			RenderSettings.ambientLight = settings.ambientLight;
			RenderSettings.ambientIntensity = settings.ambientIntensity;
			RenderSettings.ambientGroundColor = settings.ambientGroundColor;
			RenderSettings.ambientEquatorColor = settings.ambientEquatorColor;
			IndirectLighting.UpdateAmbientProbe(camera);
		}
		else
		{
			ambientOverride = false;
		}
		if (cameraSettings.excludeMainLight)
		{
			if (RenderSettings.sun != null)
			{
				saved_sunOn = RenderSettings.sun.enabled;
				saved_sunLight = RenderSettings.sun;
				RenderSettings.sun.enabled = false;
			}
			else
			{
				saved_sunLight = null;
				saved_sunOn = false;
			}
		}
		if (settings.reflectionProbe != null)
		{
			ReflectionProbe reflectionProbe = settings.reflectionProbe;
			Shader.SetGlobalTexture("global_SkyReflection", reflectionProbe.texture);
			Shader.SetGlobalVector("global_SkyReflection_HDR", new Vector2(Mathf.GammaToLinearSpace(reflectionProbe.intensity), 1f));
		}
		if (cameraSettings.aspect > 0f)
		{
			aspectOverride = true;
			saved_aspect = camera.aspect;
			camera.aspect = cameraSettings.aspect;
		}
		else
		{
			aspectOverride = false;
		}
	}

	private void RestoreCameraOverrides(Camera camera)
	{
		if (ambientOverride)
		{
			RenderSettings.ambientLight = saved_ambientLight;
			RenderSettings.ambientIntensity = saved_ambientIntensity;
			RenderSettings.ambientGroundColor = saved_ambientGroundColor;
			RenderSettings.ambientMode = saved_ambientMode;
			RenderSettings.ambientEquatorColor = saved_ambientEquatorColor;
			ambientOverride = false;
		}
		if (saved_sunLight != null)
		{
			RenderSettings.sun = saved_sunLight;
			RenderSettings.sun.enabled = saved_sunOn;
			saved_sunLight = null;
		}
		if (aspectOverride)
		{
			camera.aspect = saved_aspect;
			aspectOverride = false;
		}
	}

	public void Render(RenderGraph renderGraph, ScriptableRenderContext context, Camera camera, RustRenderPipelineSettings settings, RustRendererData rustRendererData, CameraFeatureContexts cameraFeatureContexts)
	{
		CameraBufferSettings cameraBuffer = settings.cameraBuffer;
		ShadowSettings shadows = settings.shadows;
		if (rustRenderer == null)
		{
			rustRenderer = new RustRenderer();
		}
		rustRenderer.Initialize(rustRendererData, cameraFeatureContexts);
		ProfilingSampler sampler;
		CameraSettings settings2;
		if (camera.TryGetComponent<RustRenderPipelineCamera>(out var component))
		{
			sampler = component.Sampler;
			settings2 = component.Settings;
		}
		else
		{
			sampler = ProfilingSampler.Get(camera.cameraType);
			settings2 = defaultCameraSettings;
		}
		ApplyCameraOverrides(camera, settings2, settings2.lightingOverrides);
		bool postProcessingActive = IsPostProcessingEnabledForCamera(camera, settings2, settings);
		bool useOpaqueColorTexture;
		bool useDepthTexture;
		if (camera.cameraType == CameraType.Reflection)
		{
			useOpaqueColorTexture = cameraBuffer.copyColorReflection;
			useDepthTexture = cameraBuffer.copyDepthReflection || settings.renderPath == RustRenderPipelineSettings.RenderPath.Deferred;
		}
		else
		{
			useOpaqueColorTexture = cameraBuffer.copyColor && settings2.copyColor;
			useDepthTexture = (cameraBuffer.copyDepth && settings2.copyDepth) || settings.renderPath == RustRenderPipelineSettings.RenderPath.Deferred;
		}
		float renderScale = settings2.GetRenderScale(cameraBuffer.renderScale);
		bool flag = !Mathf.Approximately(renderScale, 1f);
		if (!camera.TryGetCullingParameters(out var cullingParameters))
		{
			RestoreCameraOverrides(camera);
			return;
		}
		cullingParameters.shadowDistance = Mathf.Min(shadows.maxDistance, camera.farClipPlane);
		CullingResults cullResults = context.Cull(ref cullingParameters);
		cameraBuffer.allowHDR &= camera.allowHDR;
		Vector2Int cameraBufferSize = default(Vector2Int);
		if (flag)
		{
			renderScale = Mathf.Clamp(renderScale, 0.1f, 2f);
			cameraBufferSize.x = (int)((float)camera.pixelWidth * renderScale);
			cameraBufferSize.y = (int)((float)camera.pixelHeight * renderScale);
		}
		else
		{
			cameraBufferSize.x = camera.pixelWidth;
			cameraBufferSize.y = camera.pixelHeight;
		}
		cameraBuffer.fxaaSettings.enabled &= settings2.allowFXAA;
		using ContextContainer contextContainer = rustRenderer.FrameData;
		RustRenderingContext rustRenderingContext = contextContainer.Create<RustRenderingContext>();
		rustRenderingContext.cullResults = cullResults;
		rustRenderingContext.pipelineSettings = settings;
		RustCameraContext rustCameraContext = contextContainer.Create<RustCameraContext>();
		rustCameraContext.Camera = camera;
		rustCameraContext.CameraSettings = settings2;
		rustCameraContext.CameraBufferSettings = cameraBuffer;
		rustCameraContext.CameraBufferSize = cameraBufferSize;
		rustCameraContext.UseOpaqueColorTexture = useOpaqueColorTexture;
		rustCameraContext.UseDepthTexture = useDepthTexture;
		rustCameraContext.PostProcessingActive = postProcessingActive;
		rustCameraContext.ViewMatrix = camera.worldToCameraMatrix;
		rustCameraContext.ProjectionMatrix = camera.projectionMatrix;
		RustResourceDataContext rustResourceDataContext = contextContainer.Create<RustResourceDataContext>();
		rustRenderer.AddRenderPasses();
		rustRenderer.SortActivePasses();
		RenderGraphParameters parameters = new RenderGraphParameters
		{
			commandBuffer = CommandBufferPool.Get(),
			currentFrameIndex = Time.frameCount,
			executionId = camera.GetEntityId(),
			generateDebugData = (camera.cameraType != CameraType.Preview && !camera.isProcessingRenderRequest),
			rendererListCulling = true,
			scriptableRenderContext = context
		};
		renderGraph.nativeRenderPassesEnabled = false;
		renderGraph.BeginRecording(in parameters);
		using (new RenderGraphProfilingScope(renderGraph, sampler))
		{
			rustResourceDataContext.InitFrame();
			switch (settings.renderPath)
			{
			case RustRenderPipelineSettings.RenderPath.ForwardPlus:
				ForwardPlusRenderPath(renderGraph);
				break;
			case RustRenderPipelineSettings.RenderPath.Deferred:
				DeferredRenderPath(renderGraph);
				break;
			default:
				throw new ArgumentOutOfRangeException();
			}
			rustResourceDataContext.EndFrame();
		}
		renderGraph.EndRecordingAndExecute();
		context.ExecuteCommandBuffer(parameters.commandBuffer);
		context.Submit();
		CommandBufferPool.Release(parameters.commandBuffer);
		RestoreCameraOverrides(camera);
	}

	private void ForwardPlusRenderPath(RenderGraph renderGraph)
	{
		ContextContainer frameData = rustRenderer.FrameData;
		RustCameraContext rustCameraContext = frameData.Get<RustCameraContext>();
		CameraRendererCopier copier = new CameraRendererCopier(pipelineMaterials.cameraRendererMaterial, rustCameraContext.Camera, rustCameraContext.CameraSettings.finalBlendMode);
		LightingPass.Record(renderGraph, frameData, lightCookieManager);
		SetupPass.Record(renderGraph, frameData);
		GeometryPass.Record(renderGraph, frameData, opaque: true);
		SkyboxPass.Record(renderGraph, frameData);
		CopyAttachmentsPass.Record(renderGraph, frameData, rustCameraContext.UseOpaqueColorTexture, rustCameraContext.UseDepthTexture, copier);
		GeometryPass.Record(renderGraph, frameData, opaque: false);
		if (rustCameraContext.PostProcessingActive)
		{
			PostFXPass.Record(renderGraph, frameData, pipelineMaterials);
		}
		else
		{
			FinalPass.Record(renderGraph, frameData, copier);
		}
	}

	private void DeferredRenderPath(RenderGraph renderGraph)
	{
		ContextContainer frameData = rustRenderer.FrameData;
		RustCameraContext rustCameraContext = frameData.Get<RustCameraContext>();
		CameraRendererCopier copier = new CameraRendererCopier(pipelineMaterials.cameraRendererMaterial, rustCameraContext.Camera, rustCameraContext.CameraSettings.finalBlendMode);
		rustRenderer.RecordCustomRenderGraphPasses(renderGraph, RenderPassEvent.BeforeRendering, RenderPassEvent.BeforeRenderingShadows);
		LightingPass.Record(renderGraph, frameData, lightCookieManager);
		rustRenderer.RecordCustomRenderGraphPasses(renderGraph, RenderPassEvent.AfterRenderingShadows);
		SetupPass.Record(renderGraph, frameData);
		rustRenderer.RecordCustomRenderGraphPasses(renderGraph, RenderPassEvent.BeforeRenderingPrePasses, RenderPassEvent.AfterRenderingPrePasses);
		rustRenderer.RecordCustomRenderGraphPasses(renderGraph, RenderPassEvent.BeforeRenderingGBuffer);
		GBufferPass.Record(renderGraph, frameData);
		CopyAttachmentsPass.Record(renderGraph, frameData, copyColor: false, rustCameraContext.UseDepthTexture, copier);
		rustRenderer.RecordCustomRenderGraphPasses(renderGraph, RenderPassEvent.AfterRenderingGBuffer, RenderPassEvent.BeforeRenderingDeferredIndirectLighting);
		DeferredIndirectLightingPass.Record_DrawIndirectLighting(renderGraph, frameData, pipelineMaterials.deferredIndirectLightingMaterial);
		rustRenderer.RecordCustomRenderGraphPasses(renderGraph, RenderPassEvent.AfterRenderingDeferredIndirectLighting, RenderPassEvent.BeforeRenderingCombinedIndirectLighting);
		DeferredIndirectLightingPass.Record_CombineIndirectLighting(renderGraph, frameData, pipelineMaterials.deferredIndirectLightingMaterial);
		rustRenderer.RecordCustomRenderGraphPasses(renderGraph, RenderPassEvent.AfterRenderingCombinedIndirectLighting, RenderPassEvent.BeforeRenderingDeferredLights);
		DeferredLightingPass.Record(renderGraph, frameData, pipelineMaterials.deferredLightingMaterial);
		rustRenderer.RecordCustomRenderGraphPasses(renderGraph, RenderPassEvent.AfterRenderingDeferredLights);
		rustRenderer.RecordCustomRenderGraphPasses(renderGraph, RenderPassEvent.BeforeRenderingSkybox);
		SkyboxPass.Record(renderGraph, frameData);
		rustRenderer.RecordCustomRenderGraphPasses(renderGraph, RenderPassEvent.AfterRenderingSkybox);
		GeometryPass.Record(renderGraph, frameData, opaque: true);
		rustRenderer.RecordCustomRenderGraphPasses(renderGraph, RenderPassEvent.BeforeRenderingTransparents);
		CopyAttachmentsPass.Record(renderGraph, frameData, rustCameraContext.UseOpaqueColorTexture, copyDepth: false, copier);
		GeometryPass.Record(renderGraph, frameData, opaque: false);
		rustRenderer.RecordCustomRenderGraphPasses(renderGraph, RenderPassEvent.AfterRenderingTransparents);
		rustRenderer.RecordCustomRenderGraphPasses(renderGraph, RenderPassEvent.BeforeRenderingPostProcessing);
		if (rustCameraContext.PostProcessingActive)
		{
			PostFXPass.Record(renderGraph, frameData, pipelineMaterials);
		}
		else
		{
			FinalPass.Record(renderGraph, frameData, copier);
		}
		RustResourceDataContext rustResourceDataContext = frameData.Get<RustResourceDataContext>();
		rustResourceDataContext.ActiveColorID = RustResourceDataContext.ActiveID.BackBuffer;
		rustResourceDataContext.ActiveDepthID = RustResourceDataContext.ActiveID.BackBuffer;
		rustRenderer.RecordCustomRenderGraphPasses(renderGraph, RenderPassEvent.AfterRenderingPostProcessing, RenderPassEvent.AfterRendering);
	}

	private bool IsPostProcessingEnabledForCamera(Camera camera, CameraSettings cameraSettings, RustRenderPipelineSettings settings)
	{
		if (camera.cameraType <= CameraType.SceneView && settings.postProcessingEnabled)
		{
			return cameraSettings.postProcessingEnabled;
		}
		return false;
	}

	public void Dispose()
	{
		rustRenderer?.Dispose();
		lightCookieManager?.Dispose();
	}
}
