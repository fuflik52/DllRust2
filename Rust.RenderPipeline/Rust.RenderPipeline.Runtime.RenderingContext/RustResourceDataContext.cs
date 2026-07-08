using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;

namespace Rust.RenderPipeline.Runtime.RenderingContext;

public class RustResourceDataContext : ContextItem
{
	internal enum ActiveID
	{
		Camera,
		BackBuffer
	}

	public static readonly int gBufferTextureCount = 4;

	private TextureHandle backBufferColor;

	private TextureHandle backBufferDepth;

	private TextureHandle cameraColor;

	private TextureHandle cameraDepth;

	private TextureHandle mainShadowsTexture;

	private TextureHandle additionalShadowsTexture;

	private BufferHandle shadowCascadesBuffer;

	private BufferHandle shadowMatricesBuffer;

	private BufferHandle additionalShadowDataBuffer;

	private BufferHandle directionalLightDataBuffer;

	private BufferHandle additionalLightDataBuffer;

	private BufferHandle lightTilesBuffer;

	private Dictionary<Light, Vector4> lightShadowData;

	private TextureHandle[] gBuffer = new TextureHandle[gBufferTextureCount];

	private TextureHandle cameraOpaqueTexture;

	private TextureHandle cameraDepthTexture;

	private TextureHandle indirectDiffuseHandle;

	private TextureHandle indirectSpecularHandle;

	private TextureHandle screenSpaceDLightMultHandle;

	internal bool IsAccessible { get; set; }

	internal ActiveID ActiveColorID { get; set; }

	public TextureHandle ActiveColorTexture
	{
		get
		{
			if (!CheckAndWarnAboutAccessibility())
			{
				return TextureHandle.nullHandle;
			}
			return ActiveColorID switch
			{
				ActiveID.Camera => CameraColor, 
				ActiveID.BackBuffer => BackBufferColor, 
				_ => throw new ArgumentOutOfRangeException(), 
			};
		}
	}

	internal ActiveID ActiveDepthID { get; set; }

	public TextureHandle ActiveDepthTexture
	{
		get
		{
			if (!CheckAndWarnAboutAccessibility())
			{
				return TextureHandle.nullHandle;
			}
			return ActiveDepthID switch
			{
				ActiveID.Camera => CameraDepth, 
				ActiveID.BackBuffer => BackBufferDepth, 
				_ => throw new ArgumentOutOfRangeException(), 
			};
		}
	}

	public TextureHandle BackBufferColor
	{
		get
		{
			return CheckAndGetTextureHandle(ref backBufferColor);
		}
		internal set
		{
			CheckAndSetTextureHandle(ref backBufferColor, value);
		}
	}

	public TextureHandle BackBufferDepth
	{
		get
		{
			return CheckAndGetTextureHandle(ref backBufferDepth);
		}
		internal set
		{
			CheckAndSetTextureHandle(ref backBufferDepth, value);
		}
	}

	public TextureHandle CameraColor
	{
		get
		{
			return CheckAndGetTextureHandle(ref cameraColor);
		}
		set
		{
			CheckAndSetTextureHandle(ref cameraColor, value);
		}
	}

	public TextureHandle CameraDepth
	{
		get
		{
			return CheckAndGetTextureHandle(ref cameraDepth);
		}
		set
		{
			CheckAndSetTextureHandle(ref cameraDepth, value);
		}
	}

	public TextureHandle MainShadowsTexture
	{
		get
		{
			return CheckAndGetTextureHandle(ref mainShadowsTexture);
		}
		set
		{
			CheckAndSetTextureHandle(ref mainShadowsTexture, value);
		}
	}

	public TextureHandle AdditionalShadowsTexture
	{
		get
		{
			return CheckAndGetTextureHandle(ref additionalShadowsTexture);
		}
		set
		{
			CheckAndSetTextureHandle(ref additionalShadowsTexture, value);
		}
	}

	public BufferHandle ShadowCascadesBuffer
	{
		get
		{
			return CheckAndGetBufferHandle(ref shadowCascadesBuffer);
		}
		set
		{
			CheckAndSetBufferHandle(ref shadowCascadesBuffer, value);
		}
	}

	public BufferHandle ShadowMatricesBuffer
	{
		get
		{
			return CheckAndGetBufferHandle(ref shadowMatricesBuffer);
		}
		set
		{
			CheckAndSetBufferHandle(ref shadowMatricesBuffer, value);
		}
	}

	public BufferHandle AdditionalShadowDataBuffer
	{
		get
		{
			return CheckAndGetBufferHandle(ref additionalShadowDataBuffer);
		}
		set
		{
			CheckAndSetBufferHandle(ref additionalShadowDataBuffer, value);
		}
	}

	public BufferHandle DirectionalLightDataBuffer
	{
		get
		{
			return CheckAndGetBufferHandle(ref directionalLightDataBuffer);
		}
		set
		{
			CheckAndSetBufferHandle(ref directionalLightDataBuffer, value);
		}
	}

	public BufferHandle AdditionalLightDataBuffer
	{
		get
		{
			return CheckAndGetBufferHandle(ref additionalLightDataBuffer);
		}
		set
		{
			CheckAndSetBufferHandle(ref additionalLightDataBuffer, value);
		}
	}

	public BufferHandle LightTilesBuffer
	{
		get
		{
			return CheckAndGetBufferHandle(ref lightTilesBuffer);
		}
		set
		{
			CheckAndSetBufferHandle(ref lightTilesBuffer, value);
		}
	}

	public Dictionary<Light, Vector4> LightShadowData
	{
		get
		{
			return lightShadowData;
		}
		set
		{
			lightShadowData = value;
		}
	}

	public TextureHandle[] GBuffer
	{
		get
		{
			return CheckAndGetTextureHandle(ref gBuffer);
		}
		set
		{
			CheckAndSetTextureHandle(ref gBuffer, value);
		}
	}

	public TextureHandle CameraOpaqueTexture
	{
		get
		{
			return CheckAndGetTextureHandle(ref cameraOpaqueTexture);
		}
		internal set
		{
			CheckAndSetTextureHandle(ref cameraOpaqueTexture, value);
		}
	}

	public TextureHandle CameraDepthTexture
	{
		get
		{
			return CheckAndGetTextureHandle(ref cameraDepthTexture);
		}
		internal set
		{
			CheckAndSetTextureHandle(ref cameraDepthTexture, value);
		}
	}

	public TextureHandle IndirectDiffuseHandle
	{
		get
		{
			return CheckAndGetTextureHandle(ref indirectDiffuseHandle);
		}
		internal set
		{
			CheckAndSetTextureHandle(ref indirectDiffuseHandle, value);
		}
	}

	public TextureHandle IndirectSpecularHandle
	{
		get
		{
			return CheckAndGetTextureHandle(ref indirectSpecularHandle);
		}
		internal set
		{
			CheckAndSetTextureHandle(ref indirectSpecularHandle, value);
		}
	}

	public TextureHandle ScreenSpaceDLightMultHandle
	{
		get
		{
			return CheckAndGetTextureHandle(ref screenSpaceDLightMultHandle);
		}
		set
		{
			CheckAndSetTextureHandle(ref screenSpaceDLightMultHandle, value);
		}
	}

	internal void InitFrame()
	{
		IsAccessible = true;
	}

	internal void EndFrame()
	{
		IsAccessible = false;
	}

	private void CheckAndSetTextureHandle(ref TextureHandle handle, TextureHandle newHandle)
	{
		if (CheckAndWarnAboutAccessibility())
		{
			handle = newHandle;
		}
	}

	private TextureHandle CheckAndGetTextureHandle(ref TextureHandle handle)
	{
		if (CheckAndWarnAboutAccessibility())
		{
			return handle;
		}
		return TextureHandle.nullHandle;
	}

	private void CheckAndSetTextureHandle(ref TextureHandle[] handle, TextureHandle[] newHandle)
	{
		if (CheckAndWarnAboutAccessibility())
		{
			if (handle == null || handle.Length != newHandle.Length)
			{
				handle = new TextureHandle[newHandle.Length];
			}
			for (int i = 0; i < newHandle.Length; i++)
			{
				handle[i] = newHandle[i];
			}
		}
	}

	private TextureHandle[] CheckAndGetTextureHandle(ref TextureHandle[] handle)
	{
		if (!CheckAndWarnAboutAccessibility())
		{
			return new TextureHandle[1] { TextureHandle.nullHandle };
		}
		return handle;
	}

	private BufferHandle CheckAndGetBufferHandle(ref BufferHandle handle)
	{
		if (CheckAndWarnAboutAccessibility())
		{
			return handle;
		}
		return BufferHandle.nullHandle;
	}

	private void CheckAndSetBufferHandle(ref BufferHandle handle, BufferHandle newHandle)
	{
		if (CheckAndWarnAboutAccessibility())
		{
			handle = newHandle;
		}
	}

	private bool CheckAndWarnAboutAccessibility()
	{
		if (!IsAccessible)
		{
			Debug.LogError("Trying to access Universal Resources outside of the current frame setup.");
		}
		return IsAccessible;
	}

	public override void Reset()
	{
		backBufferColor = TextureHandle.nullHandle;
		backBufferDepth = TextureHandle.nullHandle;
		cameraColor = TextureHandle.nullHandle;
		cameraDepth = TextureHandle.nullHandle;
		mainShadowsTexture = TextureHandle.nullHandle;
		additionalShadowsTexture = TextureHandle.nullHandle;
		shadowCascadesBuffer = BufferHandle.nullHandle;
		shadowMatricesBuffer = BufferHandle.nullHandle;
		additionalShadowDataBuffer = BufferHandle.nullHandle;
		directionalLightDataBuffer = BufferHandle.nullHandle;
		additionalLightDataBuffer = BufferHandle.nullHandle;
		lightTilesBuffer = BufferHandle.nullHandle;
		cameraOpaqueTexture = TextureHandle.nullHandle;
		cameraDepthTexture = TextureHandle.nullHandle;
		indirectDiffuseHandle = TextureHandle.nullHandle;
		indirectSpecularHandle = TextureHandle.nullHandle;
		screenSpaceDLightMultHandle = TextureHandle.nullHandle;
		for (int i = 0; i < gBuffer.Length; i++)
		{
			gBuffer[i] = TextureHandle.nullHandle;
		}
	}
}
