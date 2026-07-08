using System;
using System.IO;
using Facepunch;
using SilentOrbit.ProtocolBuffers;

namespace ProtoBuf;

public class BaseMountable : IDisposable, Pool.IPooled, IProto<BaseMountable>, IProto
{
	public bool ShouldPool = true;

	private bool _disposed;

	[NonSerialized]
	public NetworkableId mounted;

	public static void ResetToPool(BaseMountable instance)
	{
		if (instance.ShouldPool)
		{
			instance.mounted = default(NetworkableId);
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
			throw new Exception("Trying to dispose BaseMountable with ShouldPool set to false!");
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

	public void CopyTo(BaseMountable instance)
	{
		instance.mounted = mounted;
	}

	public BaseMountable Copy()
	{
		BaseMountable baseMountable = Pool.Get<BaseMountable>();
		CopyTo(baseMountable);
		return baseMountable;
	}

	public static BaseMountable Deserialize(BufferStream stream)
	{
		BaseMountable baseMountable = Pool.Get<BaseMountable>();
		Deserialize(stream, baseMountable, isDelta: false);
		return baseMountable;
	}

	public static BaseMountable DeserializeLengthDelimited(BufferStream stream)
	{
		BaseMountable baseMountable = Pool.Get<BaseMountable>();
		DeserializeLengthDelimited(stream, baseMountable, isDelta: false);
		return baseMountable;
	}

	public static BaseMountable DeserializeLength(BufferStream stream, int length)
	{
		BaseMountable baseMountable = Pool.Get<BaseMountable>();
		DeserializeLength(stream, length, baseMountable, isDelta: false);
		return baseMountable;
	}

	public static BaseMountable Deserialize(byte[] buffer)
	{
		BaseMountable baseMountable = Pool.Get<BaseMountable>();
		using BufferStream stream = Pool.Get<BufferStream>().Initialize(buffer);
		Deserialize(stream, baseMountable, isDelta: false);
		return baseMountable;
	}

	public void FromProto(BufferStream stream, bool isDelta = false)
	{
		Deserialize(stream, this, isDelta);
	}

	public virtual void WriteToStream(BufferStream stream)
	{
		Serialize(stream, this);
	}

	public virtual void WriteToStreamDelta(BufferStream stream, BaseMountable previous)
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

	public static BaseMountable Deserialize(BufferStream stream, BaseMountable instance, bool isDelta)
	{
		while (true)
		{
			int num = stream.ReadByte();
			switch (num)
			{
			case 8:
				instance.mounted = new NetworkableId(ProtocolParser.ReadUInt64(stream));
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

	public static BaseMountable DeserializeLengthDelimited(BufferStream stream, BaseMountable instance, bool isDelta)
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
			case 8:
				instance.mounted = new NetworkableId(ProtocolParser.ReadUInt64(stream));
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

	public static BaseMountable DeserializeLength(BufferStream stream, int length, BaseMountable instance, bool isDelta)
	{
		long num = stream.Position + length;
		while (stream.Position < num)
		{
			int num2 = stream.ReadByte();
			switch (num2)
			{
			case -1:
				throw new EndOfStreamException();
			case 8:
				instance.mounted = new NetworkableId(ProtocolParser.ReadUInt64(stream));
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

	public static void SerializeDelta(BufferStream stream, BaseMountable instance, BaseMountable previous)
	{
		stream.WriteByte(8);
		ProtocolParser.WriteUInt64(stream, instance.mounted.Value);
	}

	public static void Serialize(BufferStream stream, BaseMountable instance)
	{
		if (instance.mounted != default(NetworkableId))
		{
			stream.WriteByte(8);
			ProtocolParser.WriteUInt64(stream, instance.mounted.Value);
		}
	}

	public void ToProto(BufferStream stream)
	{
		Serialize(stream, this);
	}

	public void InspectUids(UidInspector<ulong> action)
	{
		action(UidType.NetworkableId, ref mounted.Value);
	}
}
