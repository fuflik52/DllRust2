using System;
using System.IO;
using Facepunch;
using SilentOrbit.ProtocolBuffers;
using UnityEngine;

namespace ProtoBuf;

public class DeepSeaPortal : IDisposable, Pool.IPooled, IProto<DeepSeaPortal>, IProto
{
	public bool ShouldPool = true;

	private bool _disposed;

	[NonSerialized]
	public Vector3 triggerSize;

	[NonSerialized]
	public int portalMode;

	public static void ResetToPool(DeepSeaPortal instance)
	{
		if (instance.ShouldPool)
		{
			instance.triggerSize = default(Vector3);
			instance.portalMode = 0;
			Pool.Free(ref instance);
		}
	}

	public void ResetToPool()
	{
		ResetToPool(this);
	}

	public virtual void Dispose()
	{
		if (!ShouldPool)
		{
			throw new Exception("Trying to dispose DeepSeaPortal with ShouldPool set to false!");
		}
		if (!_disposed)
		{
			ResetToPool();
			_disposed = true;
		}
	}

	public virtual void EnterPool()
	{
		_disposed = true;
	}

	public virtual void LeavePool()
	{
		_disposed = false;
	}

	public void CopyTo(DeepSeaPortal instance)
	{
		instance.triggerSize = triggerSize;
		instance.portalMode = portalMode;
	}

	public DeepSeaPortal Copy()
	{
		DeepSeaPortal deepSeaPortal = Pool.Get<DeepSeaPortal>();
		CopyTo(deepSeaPortal);
		return deepSeaPortal;
	}

	public static DeepSeaPortal Deserialize(BufferStream stream)
	{
		DeepSeaPortal deepSeaPortal = Pool.Get<DeepSeaPortal>();
		Deserialize(stream, deepSeaPortal, isDelta: false);
		return deepSeaPortal;
	}

	public static DeepSeaPortal DeserializeLengthDelimited(BufferStream stream)
	{
		DeepSeaPortal deepSeaPortal = Pool.Get<DeepSeaPortal>();
		DeserializeLengthDelimited(stream, deepSeaPortal, isDelta: false);
		return deepSeaPortal;
	}

	public static DeepSeaPortal DeserializeLength(BufferStream stream, int length)
	{
		DeepSeaPortal deepSeaPortal = Pool.Get<DeepSeaPortal>();
		DeserializeLength(stream, length, deepSeaPortal, isDelta: false);
		return deepSeaPortal;
	}

	public static DeepSeaPortal Deserialize(byte[] buffer)
	{
		DeepSeaPortal deepSeaPortal = Pool.Get<DeepSeaPortal>();
		using BufferStream stream = Pool.Get<BufferStream>().Initialize(buffer);
		Deserialize(stream, deepSeaPortal, isDelta: false);
		return deepSeaPortal;
	}

	public void FromProto(BufferStream stream, bool isDelta = false)
	{
		Deserialize(stream, this, isDelta);
	}

	public virtual void WriteToStream(BufferStream stream)
	{
		Serialize(stream, this);
	}

	public virtual void WriteToStreamDelta(BufferStream stream, DeepSeaPortal previous)
	{
		if (previous == null)
		{
			Serialize(stream, this);
		}
		else
		{
			SerializeDelta(stream, this, previous);
		}
	}

	public virtual void ReadFromStream(BufferStream stream, bool isDelta = false)
	{
		Deserialize(stream, this, isDelta);
	}

	public virtual void ReadFromStream(BufferStream stream, int size, bool isDelta = false)
	{
		DeserializeLength(stream, size, this, isDelta);
	}

	public static DeepSeaPortal Deserialize(BufferStream stream, DeepSeaPortal instance, bool isDelta)
	{
		while (true)
		{
			int num = stream.ReadByte();
			switch (num)
			{
			case 10:
				Vector3Serialized.DeserializeLengthDelimited(stream, ref instance.triggerSize, isDelta);
				continue;
			case 16:
				instance.portalMode = (int)ProtocolParser.ReadUInt64(stream);
				continue;
			case -1:
			case 0:
				return instance;
			}
			Key key = ProtocolParser.ReadKey((byte)num, stream);
			_ = key.Field;
			ProtocolParser.SkipKey(stream, key);
		}
	}

	public static DeepSeaPortal DeserializeLengthDelimited(BufferStream stream, DeepSeaPortal instance, bool isDelta)
	{
		long num = ProtocolParser.ReadUInt32(stream);
		num += stream.Position;
		while (stream.Position < num)
		{
			int num2 = stream.ReadByte();
			switch (num2)
			{
			case -1:
				throw new EndOfStreamException();
			case 10:
				Vector3Serialized.DeserializeLengthDelimited(stream, ref instance.triggerSize, isDelta);
				continue;
			case 16:
				instance.portalMode = (int)ProtocolParser.ReadUInt64(stream);
				continue;
			}
			Key key = ProtocolParser.ReadKey((byte)num2, stream);
			_ = key.Field;
			ProtocolParser.SkipKey(stream, key);
		}
		if (stream.Position != num)
		{
			throw new ProtocolBufferException("Read past max limit");
		}
		return instance;
	}

	public static DeepSeaPortal DeserializeLength(BufferStream stream, int length, DeepSeaPortal instance, bool isDelta)
	{
		long num = stream.Position + length;
		while (stream.Position < num)
		{
			int num2 = stream.ReadByte();
			switch (num2)
			{
			case -1:
				throw new EndOfStreamException();
			case 10:
				Vector3Serialized.DeserializeLengthDelimited(stream, ref instance.triggerSize, isDelta);
				continue;
			case 16:
				instance.portalMode = (int)ProtocolParser.ReadUInt64(stream);
				continue;
			}
			Key key = ProtocolParser.ReadKey((byte)num2, stream);
			_ = key.Field;
			ProtocolParser.SkipKey(stream, key);
		}
		if (stream.Position != num)
		{
			throw new ProtocolBufferException("Read past max limit");
		}
		return instance;
	}

	public static void SerializeDelta(BufferStream stream, DeepSeaPortal instance, DeepSeaPortal previous)
	{
		if (instance.triggerSize != previous.triggerSize)
		{
			stream.WriteByte(10);
			BufferStream.RangeHandle range = stream.GetRange(1);
			int position = stream.Position;
			Vector3Serialized.SerializeDelta(stream, instance.triggerSize, previous.triggerSize);
			int num = stream.Position - position;
			if (num > 127)
			{
				throw new InvalidOperationException("Not enough space was reserved for the length prefix of field triggerSize (UnityEngine.Vector3)");
			}
			Span<byte> span = range.GetSpan();
			ProtocolParser.WriteUInt32((uint)num, span, 0);
		}
		if (instance.portalMode != previous.portalMode)
		{
			stream.WriteByte(16);
			ProtocolParser.WriteUInt64(stream, (ulong)instance.portalMode);
		}
	}

	public static void Serialize(BufferStream stream, DeepSeaPortal instance)
	{
		if (instance.triggerSize != default(Vector3))
		{
			stream.WriteByte(10);
			BufferStream.RangeHandle range = stream.GetRange(1);
			int position = stream.Position;
			Vector3Serialized.Serialize(stream, instance.triggerSize);
			int num = stream.Position - position;
			if (num > 127)
			{
				throw new InvalidOperationException("Not enough space was reserved for the length prefix of field triggerSize (UnityEngine.Vector3)");
			}
			Span<byte> span = range.GetSpan();
			ProtocolParser.WriteUInt32((uint)num, span, 0);
		}
		if (instance.portalMode != 0)
		{
			stream.WriteByte(16);
			ProtocolParser.WriteUInt64(stream, (ulong)instance.portalMode);
		}
	}

	public void ToProto(BufferStream stream)
	{
		Serialize(stream, this);
	}

	public void InspectUids(UidInspector<ulong> action)
	{
	}
}
