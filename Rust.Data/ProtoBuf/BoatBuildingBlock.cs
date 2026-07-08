using System;
using System.IO;
using Facepunch;
using SilentOrbit.ProtocolBuffers;

namespace ProtoBuf;

public class BoatBuildingBlock : IDisposable, Pool.IPooled, IProto<BoatBuildingBlock>, IProto
{
	public bool ShouldPool = true;

	private bool _disposed;

	[NonSerialized]
	public float damageTaken;

	public static void ResetToPool(BoatBuildingBlock instance)
	{
		if (instance.ShouldPool)
		{
			instance.damageTaken = 0f;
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
			throw new Exception("Trying to dispose BoatBuildingBlock with ShouldPool set to false!");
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

	public void CopyTo(BoatBuildingBlock instance)
	{
		instance.damageTaken = damageTaken;
	}

	public BoatBuildingBlock Copy()
	{
		BoatBuildingBlock boatBuildingBlock = Pool.Get<BoatBuildingBlock>();
		CopyTo(boatBuildingBlock);
		return boatBuildingBlock;
	}

	public static BoatBuildingBlock Deserialize(BufferStream stream)
	{
		BoatBuildingBlock boatBuildingBlock = Pool.Get<BoatBuildingBlock>();
		Deserialize(stream, boatBuildingBlock, isDelta: false);
		return boatBuildingBlock;
	}

	public static BoatBuildingBlock DeserializeLengthDelimited(BufferStream stream)
	{
		BoatBuildingBlock boatBuildingBlock = Pool.Get<BoatBuildingBlock>();
		DeserializeLengthDelimited(stream, boatBuildingBlock, isDelta: false);
		return boatBuildingBlock;
	}

	public static BoatBuildingBlock DeserializeLength(BufferStream stream, int length)
	{
		BoatBuildingBlock boatBuildingBlock = Pool.Get<BoatBuildingBlock>();
		DeserializeLength(stream, length, boatBuildingBlock, isDelta: false);
		return boatBuildingBlock;
	}

	public static BoatBuildingBlock Deserialize(byte[] buffer)
	{
		BoatBuildingBlock boatBuildingBlock = Pool.Get<BoatBuildingBlock>();
		using BufferStream stream = Pool.Get<BufferStream>().Initialize(buffer);
		Deserialize(stream, boatBuildingBlock, isDelta: false);
		return boatBuildingBlock;
	}

	public void FromProto(BufferStream stream, bool isDelta = false)
	{
		Deserialize(stream, this, isDelta);
	}

	public virtual void WriteToStream(BufferStream stream)
	{
		Serialize(stream, this);
	}

	public virtual void WriteToStreamDelta(BufferStream stream, BoatBuildingBlock previous)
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

	public static BoatBuildingBlock Deserialize(BufferStream stream, BoatBuildingBlock instance, bool isDelta)
	{
		while (true)
		{
			int num = stream.ReadByte();
			switch (num)
			{
			case 13:
				instance.damageTaken = ProtocolParser.ReadSingle(stream);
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

	public static BoatBuildingBlock DeserializeLengthDelimited(BufferStream stream, BoatBuildingBlock instance, bool isDelta)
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
			case 13:
				instance.damageTaken = ProtocolParser.ReadSingle(stream);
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

	public static BoatBuildingBlock DeserializeLength(BufferStream stream, int length, BoatBuildingBlock instance, bool isDelta)
	{
		long num = stream.Position + length;
		while (stream.Position < num)
		{
			int num2 = stream.ReadByte();
			switch (num2)
			{
			case -1:
				throw new EndOfStreamException();
			case 13:
				instance.damageTaken = ProtocolParser.ReadSingle(stream);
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

	public static void SerializeDelta(BufferStream stream, BoatBuildingBlock instance, BoatBuildingBlock previous)
	{
		if (instance.damageTaken != previous.damageTaken)
		{
			stream.WriteByte(13);
			ProtocolParser.WriteSingle(stream, instance.damageTaken);
		}
	}

	public static void Serialize(BufferStream stream, BoatBuildingBlock instance)
	{
		if (instance.damageTaken != 0f)
		{
			stream.WriteByte(13);
			ProtocolParser.WriteSingle(stream, instance.damageTaken);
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
