#define UNITY_ASSERTIONS
using UnityEngine;
using UnityEngine.Assertions;
using UnityEngine.Rendering;

namespace Rust.RenderPipeline.Runtime;

public static class CameraExtensions
{
	public static RustRenderPipelineCamera GetRustRendererPipelineCamera(this Camera camera)
	{
		GameObject gameObject = camera.gameObject;
		if (!gameObject.TryGetComponent<RustRenderPipelineCamera>(out var component))
		{
			return gameObject.AddComponent<RustRenderPipelineCamera>();
		}
		return component;
	}

	public static RustRenderPipelineSettings.VolumeFrameworkUpdateMode GetVolumeFrameworkUpdateMode(this Camera camera)
	{
		return camera.GetRustRendererPipelineCamera().Settings.volumeSettings.updateMode;
	}

	public static void SetVolumeFrameworkUpdateMode(this Camera camera, RustRenderPipelineSettings.VolumeFrameworkUpdateMode mode)
	{
		RustRenderPipelineCamera rustRendererPipelineCamera = camera.GetRustRendererPipelineCamera();
		if (rustRendererPipelineCamera.Settings.volumeSettings.updateMode != mode)
		{
			bool requiresVolumeFrameworkUpdate = rustRendererPipelineCamera.RequiresVolumeFrameworkUpdate;
			rustRendererPipelineCamera.Settings.volumeSettings.updateMode = mode;
			if (requiresVolumeFrameworkUpdate && !rustRendererPipelineCamera.RequiresVolumeFrameworkUpdate)
			{
				camera.UpdateVolumeStack(rustRendererPipelineCamera);
			}
		}
	}

	public static void UpdateVolumeStack(this Camera camera)
	{
		RustRenderPipelineCamera rustRendererPipelineCamera = camera.GetRustRendererPipelineCamera();
		camera.UpdateVolumeStack(rustRendererPipelineCamera);
	}

	public static void UpdateVolumeStack(this Camera camera, RustRenderPipelineCamera rrpCamera)
	{
		Assert.IsNotNull(rrpCamera, "rrpCamera can not be null when updating the volume stack.");
		if (VolumeManager.instance == null)
		{
			Debug.LogError("Attempting to update the volume stack before the VolumeManager instance has been created!", rrpCamera);
		}
		else if (!rrpCamera.RequiresVolumeFrameworkUpdate)
		{
			if (rrpCamera.VolumeStack == null)
			{
				rrpCamera.GetOrCreateVolumeStack();
			}
			camera.GetVolumeLayerMaskAndTrigger(rrpCamera, out var layerMask, out var trigger);
			VolumeManager.instance.Update(rrpCamera.VolumeStack, trigger, layerMask);
		}
	}

	public static void DestroyVolumeStack(this Camera camera)
	{
		RustRenderPipelineCamera rustRendererPipelineCamera = camera.GetRustRendererPipelineCamera();
		camera.DestroyVolumeStack(rustRendererPipelineCamera);
	}

	public static void DestroyVolumeStack(this Camera camera, RustRenderPipelineCamera rrpCamera)
	{
		if (!(rrpCamera == null) && rrpCamera.VolumeStack != null)
		{
			rrpCamera.VolumeStack = null;
		}
	}

	internal static void GetVolumeLayerMaskAndTrigger(this Camera camera, RustRenderPipelineCamera rrpCamera, out LayerMask layerMask, out Transform trigger)
	{
		layerMask = 1;
		trigger = camera.transform;
		if (camera.cameraType == CameraType.SceneView)
		{
			Camera main = Camera.main;
			RustRenderPipelineCamera component = null;
			if (main != null && main.TryGetComponent<RustRenderPipelineCamera>(out component))
			{
				layerMask = component.Settings.volumeSettings.layerMask;
			}
			trigger = ((component != null && component.Settings.volumeSettings.trigger != null) ? component.Settings.volumeSettings.trigger : trigger);
		}
		else if (rrpCamera != null)
		{
			layerMask = rrpCamera.Settings.volumeSettings.layerMask;
			trigger = ((rrpCamera.Settings.volumeSettings.trigger != null) ? rrpCamera.Settings.volumeSettings.trigger : trigger);
		}
	}
}
