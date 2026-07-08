using System;
using System.IO;
using Facepunch;
using SilentOrbit.ProtocolBuffers;

namespace ProtoBuf;

public class Landmine : IDisposable, Pool.IPooled, IProto<Landmine>, IProto
{
	public bool ShouldPool = true;

	private bool _disposed;

	[NonSerialized]
	public ulong triggeredID;

	public static void ResetToPool(Landmine instance)
	{
		if (instance.ShouldPool)
		{
			instance.triggeredID = 0uL;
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
			throw new Exception("Trying to dispose Landmine with ShouldPool set to false!");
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

	public void CopyTo(Landmine instance)
	{
		instance.triggeredID = triggeredID;
	}

	public Landmine Copy()
	{
		Landmine landmine = Pool.Get<Landmine>();
		CopyTo(landmine);
		return landmine;
	}

	public static Landmine Deserialize(BufferStream stream)
	{
		Landmine landmine = Pool.Get<Landmine>();
		Deserialize(stream, landmine, isDelta: false);
		return landmine;
	}

	public static Landmine DeserializeLengthDelimited(BufferStream stream)
	{
		Landmine landmine = Pool.Get<Landmine>();
		DeserializeLengthDelimited(stream, landmine, isDelta: false);
		return landmine;
	}

	public static Landmine DeserializeLength(BufferStream stream, int length)
	{
		Landmine landmine = Pool.Get<Landmine>();
		DeserializeLength(stream, length, landmine, isDelta: false);
		return landmine;
	}

	public static Landmine Deserialize(byte[] buffer)
	{
		Landmine landmine = Pool.Get<Landmine>();
		using BufferStream stream = Pool.Get<BufferStream>().Initialize(buffer);
		Deserialize(stream, landmine, isDelta: false);
		return landmine;
	}

	public void FromProto(BufferStream stream, bool isDelta = false)
	{
		Deserialize(stream, this, isDelta);
	}

	public virtual void WriteToStream(BufferStream stream)
	{
		Serialize(stream, this);
	}

	public virtual void WriteToStreamDelta(BufferStream stream, Landmine previous)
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

	public static Landmine Deserialize(BufferStream stream, Landmine instance, bool isDelta)
	{
		while (true)
		{
			int num = stream.ReadByte();
			switch (num)
			{
			case 8:
				instance.triggeredID = ProtocolParser.ReadUInt64(stream);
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

	public static Landmine DeserializeLengthDelimited(BufferStream stream, Landmine instance, bool isDelta)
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
				instance.triggeredID = ProtocolParser.ReadUInt64(stream);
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

	public static Landmine DeserializeLength(BufferStream stream, int length, Landmine instance, bool isDelta)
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
				instance.triggeredID = ProtocolParser.ReadUInt64(stream);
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

	public static void SerializeDelta(BufferStream stream, Landmine instance, Landmine previous)
	{
		if (instance.triggeredID != previous.triggeredID)
		{
			stream.WriteByte(8);
			ProtocolParser.WriteUInt64(stream, instance.triggeredID);
		}
	}

	public static void Serialize(BufferStream stream, Landmine instance)
	{
		if (instance.triggeredID != 0L)
		{
			stream.WriteByte(8);
			ProtocolParser.WriteUInt64(stream, instance.triggeredID);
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
