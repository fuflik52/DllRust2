using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;

namespace Rust.RenderPipeline.Runtime;

public class RustRenderPipelineUtils
{
	public struct RTDesc
	{
		public RenderTextureDescriptor desc;

		public string name;

		public TextureWrapMode wrapMode;

		public FilterMode filterMode;

		public static RTDesc FromTextureDesc(TextureDesc desc)
		{
			RTDesc result = new RTDesc
			{
				name = desc.name,
				filterMode = desc.filterMode,
				wrapMode = desc.wrapMode,
				desc = new RenderTextureDescriptor(desc.width, desc.height)
				{
					graphicsFormat = desc.colorFormat,
					dimension = desc.dimension,
					enableRandomWrite = desc.enableRandomWrite,
					volumeDepth = desc.slices,
					autoGenerateMips = desc.autoGenerateMips,
					bindMS = desc.bindTextureMS,
					memoryless = desc.memoryless,
					depthBufferBits = DepthBitsToInt(desc.depthBufferBits)
				}
			};
			switch (desc.msaaSamples)
			{
			case MSAASamples.None:
				result.desc.msaaSamples = 1;
				break;
			case MSAASamples.MSAA2x:
				result.desc.msaaSamples = 2;
				break;
			case MSAASamples.MSAA4x:
				result.desc.msaaSamples = 4;
				break;
			case MSAASamples.MSAA8x:
				result.desc.msaaSamples = 8;
				break;
			}
			return result;
		}
	}

	public static RenderTexture MakeRenderTexture(TextureDesc desc)
	{
		RTDesc rTDesc = RTDesc.FromTextureDesc(desc);
		RenderTexture renderTexture = new RenderTexture(rTDesc.desc);
		renderTexture.name = rTDesc.name;
		renderTexture.wrapMode = rTDesc.wrapMode;
		renderTexture.filterMode = rTDesc.filterMode;
		renderTexture.hideFlags = HideFlags.HideAndDontSave;
		renderTexture.Create();
		return renderTexture;
	}

	public static int DepthBitsToInt(DepthBits bits)
	{
		return bits switch
		{
			DepthBits.None => 0, 
			DepthBits.Depth8 => 8, 
			DepthBits.Depth16 => 16, 
			DepthBits.Depth24 => 24, 
			DepthBits.Depth32 => 32, 
			_ => 0, 
		};
	}

	public static void GetTemporaryRT(CommandBuffer cb, int nameID, TextureDesc desc)
	{
		RTDesc rTDesc = RTDesc.FromTextureDesc(desc);
		cb.GetTemporaryRT(nameID, rTDesc.desc, rTDesc.filterMode);
	}

	public static void GetTemporaryRT(CommandBuffer cb, int nameID, TextureDesc desc, int width, int height)
	{
		desc.width = width;
		desc.height = height;
		RTDesc rTDesc = RTDesc.FromTextureDesc(desc);
		cb.GetTemporaryRT(nameID, rTDesc.desc, rTDesc.filterMode);
	}

	public static TextureDesc TextureDescSetSize(TextureDesc desc, int width, int height, int slices = -1)
	{
		desc.width = width;
		desc.height = height;
		if (slices != -1)
		{
			desc.slices = slices;
		}
		return desc;
	}

	public static GraphicsBuffer MakeGraphicsBuffer(BufferDesc desc)
	{
		return new GraphicsBuffer(desc.target, desc.count, desc.stride)
		{
			name = desc.name
		};
	}

	public static void CheckCreateRenderTexture(ref RenderTexture rt, TextureDesc desc, int width = -1, int height = -1)
	{
		if (width == -1)
		{
			width = desc.width;
		}
		if (height == -1)
		{
			height = desc.height;
		}
		if (rt == null || !rt.IsCreated())
		{
			SafeDestroyRenderTexture(ref rt);
			desc.width = width;
			desc.height = height;
			rt = MakeRenderTexture(desc);
			rt.Create();
		}
		else if (rt.width != width || rt.height != height)
		{
			rt.Release();
			rt.width = width;
			rt.height = height;
			rt.Create();
		}
	}

	public static void CheckCreateRenderTexture(ref RenderTexture rt, ref RTHandle handle, TextureDesc desc, int width = -1, int height = -1)
	{
		if (width == -1)
		{
			width = desc.width;
		}
		if (height == -1)
		{
			height = desc.height;
		}
		if (rt == null || !rt.IsCreated())
		{
			SafeDestroyRenderTexture(ref rt, ref handle);
			desc.width = width;
			desc.height = height;
			rt = MakeRenderTexture(desc);
			rt.Create();
			handle = RTHandles.Alloc(rt);
		}
		else if (rt.width != width || rt.height != height)
		{
			rt.Release();
			rt.width = width;
			rt.height = height;
			rt.Create();
		}
	}

	public static void SafeDestroyRenderTexture(ref RenderTexture rt)
	{
		if (rt != null)
		{
			rt.Release();
			Object.DestroyImmediate(rt);
			rt = null;
		}
	}

	public static void SafeDestroyRenderTexture(ref RenderTexture rt, ref RTHandle handle)
	{
		if (rt != null)
		{
			rt.Release();
			Object.DestroyImmediate(rt);
			rt = null;
		}
		if (handle != null)
		{
			handle.Release();
			handle = null;
		}
	}
}
