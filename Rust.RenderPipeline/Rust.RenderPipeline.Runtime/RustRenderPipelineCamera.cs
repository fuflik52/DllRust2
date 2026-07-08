using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rust.RenderPipeline.Runtime;

[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
[ExecuteAlways]
public class RustRenderPipelineCamera : MonoBehaviour
{
	private static List<VolumeStack> cachedVolumeStacks;

	[SerializeField]
	private CameraSettings settings;

	private ProfilingSampler sampler;

	private Dictionary<RustRendererFeature, RustRendererFeatureCameraBase> featureComponents;

	private CameraFeatureContexts featureContexts;

	private Camera camera;

	private VolumeStack volumeStack;

	public CameraSettings Settings => settings ?? (settings = new CameraSettings());

	public ProfilingSampler Sampler => sampler ?? (sampler = new ProfilingSampler(GetComponent<Camera>().name));

	public Dictionary<RustRendererFeature, RustRendererFeatureCameraBase> FeatureComponents => featureComponents ?? (featureComponents = new Dictionary<RustRendererFeature, RustRendererFeatureCameraBase>());

	public CameraFeatureContexts FeatureContexts => featureContexts ?? (featureContexts = new CameraFeatureContexts());

	public RustRenderPipeline Pipeline { get; set; }

	public bool PipelineCameraInitialized { get; set; }

	public Camera Camera
	{
		get
		{
			if (camera == null)
			{
				base.gameObject.TryGetComponent<Camera>(out camera);
			}
			return camera;
		}
	}

	public bool RequiresVolumeFrameworkUpdate
	{
		get
		{
			if (Settings.volumeSettings.updateMode == RustRenderPipelineSettings.VolumeFrameworkUpdateMode.UsePipelineSettings)
			{
				return RustRenderPipelineAsset.Asset.Settings.volumeFrameworkUpdateMode != RustRenderPipelineSettings.VolumeFrameworkUpdateMode.ViaScripting;
			}
			return Settings.volumeSettings.updateMode == RustRenderPipelineSettings.VolumeFrameworkUpdateMode.EveryFrame;
		}
	}

	public VolumeStack VolumeStack
	{
		get
		{
			return volumeStack;
		}
		set
		{
			if (value == null && volumeStack != null)
			{
				if (cachedVolumeStacks == null)
				{
					cachedVolumeStacks = new List<VolumeStack>(4);
				}
				cachedVolumeStacks.Add(volumeStack);
			}
			volumeStack = value;
		}
	}

	internal void GetOrCreateVolumeStack()
	{
		if (cachedVolumeStacks != null && cachedVolumeStacks.Count > 0)
		{
			int index = cachedVolumeStacks.Count - 1;
			volumeStack = cachedVolumeStacks[index];
			cachedVolumeStacks.RemoveAt(index);
		}
		if (volumeStack == null)
		{
			volumeStack = VolumeManager.instance.CreateStack();
		}
	}

	private void OnDestroy()
	{
		ShutdownPipelineCamera();
	}

	internal void ShutdownPipelineCamera()
	{
		if (featureComponents != null)
		{
			foreach (KeyValuePair<RustRendererFeature, RustRendererFeatureCameraBase> featureComponent in featureComponents)
			{
				featureComponent.Value.Shutdown();
			}
			featureComponents.Clear();
		}
		if (featureContexts != null)
		{
			featureContexts.Clear();
		}
		if (Pipeline != null)
		{
			Pipeline.UnregisterCamera(base.gameObject);
			Pipeline = null;
		}
		Camera.DestroyVolumeStack(this);
		PipelineCameraInitialized = false;
	}
}
