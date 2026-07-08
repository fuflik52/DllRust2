using System;
using System.IO;
using Facepunch;
using SilentOrbit.ProtocolBuffers;
using UnityEngine;

namespace ProtoBuf;

public class NPCMovementState : IDisposable, Pool.IPooled, IProto<NPCMovementState>, IProto
{
	[NonSerialized]
	public Vector3 overrideDirection;

	public bool ShouldPool = true;

	private bool _disposed;

	public static void ResetToPool(NPCMovementState instance)
	{
		if (instance.ShouldPool)
		{
			instance.overrideDirection = default(Vector3);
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
			throw new Exception("Trying to dispose NPCMovementState with ShouldPool set to false!");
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

	public void CopyTo(NPCMovementState instance)
	{
		instance.overrideDirection = overrideDirection;
	}

	public NPCMovementState Copy()
	{
		NPCMovementState nPCMovementState = Pool.Get<NPCMovementState>();
		CopyTo(nPCMovementState);
		return nPCMovementState;
	}

	public static NPCMovementState Deserialize(BufferStream stream)
	{
		NPCMovementState nPCMovementState = Pool.Get<NPCMovementState>();
		Deserialize(stream, nPCMovementState, isDelta: false);
		return nPCMovementState;
	}

	public static NPCMovementState DeserializeLengthDelimited(BufferStream stream)
	{
		NPCMovementState nPCMovementState = Pool.Get<NPCMovementState>();
		DeserializeLengthDelimited(stream, nPCMovementState, isDelta: false);
		return nPCMovementState;
	}

	public static NPCMovementState DeserializeLength(BufferStream stream, int length)
	{
		NPCMovementState nPCMovementState = Pool.Get<NPCMovementState>();
		DeserializeLength(stream, length, nPCMovementState, isDelta: false);
		return nPCMovementState;
	}

	public static NPCMovementState Deserialize(byte[] buffer)
	{
		NPCMovementState nPCMovementState = Pool.Get<NPCMovementState>();
		using BufferStream stream = Pool.Get<BufferStream>().Initialize(buffer);
		Deserialize(stream, nPCMovementState, isDelta: false);
		return nPCMovementState;
	}

	public void FromProto(BufferStream stream, bool isDelta = false)
	{
		Deserialize(stream, this, isDelta);
	}

	public virtual void WriteToStream(BufferStream stream)
	{
		Serialize(stream, this);
	}

	public virtual void WriteToStreamDelta(BufferStream stream, NPCMovementState previous)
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

	public static NPCMovementState Deserialize(BufferStream stream, NPCMovementState instance, bool isDelta)
	{
		while (true)
		{
			int num = stream.ReadByte();
			switch (num)
			{
			case 10:
				Vector3Serialized.DeserializeLengthDelimited(stream, ref instance.overrideDirection, isDelta);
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

	public static NPCMovementState DeserializeLengthDelimited(BufferStream stream, NPCMovementState instance, bool isDelta)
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
				Vector3Serialized.DeserializeLengthDelimited(stream, ref instance.overrideDirection, isDelta);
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

	public static NPCMovementState DeserializeLength(BufferStream stream, int length, NPCMovementState instance, bool isDelta)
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
				Vector3Serialized.DeserializeLengthDelimited(stream, ref instance.overrideDirection, isDelta);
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

	public static void SerializeDelta(BufferStream stream, NPCMovementState instance, NPCMovementState previous)
	{
		if (instance.overrideDirection != previous.overrideDirection)
		{
			stream.WriteByte(10);
			BufferStream.RangeHandle range = stream.GetRange(1);
			int position = stream.Position;
			Vector3Serialized.SerializeDelta(stream, instance.overrideDirection, previous.overrideDirection);
			int num = stream.Position - position;
			if (num > 127)
			{
				throw new InvalidOperationException("Not enough space was reserved for the length prefix of field overrideDirection (UnityEngine.Vector3)");
			}
			Span<byte> span = range.GetSpan();
			ProtocolParser.WriteUInt32((uint)num, span, 0);
		}
	}

	public static void Serialize(BufferStream stream, NPCMovementState instance)
	{
		if (instance.overrideDirection != default(Vector3))
		{
			stream.WriteByte(10);
			BufferStream.RangeHandle range = stream.GetRange(1);
			int position = stream.Position;
			Vector3Serialized.Serialize(stream, instance.overrideDirection);
			int num = stream.Position - position;
			if (num > 127)
			{
				throw new InvalidOperationException("Not enough space was reserved for the length prefix of field overrideDirection (UnityEngine.Vector3)");
			}
			Span<byte> span = range.GetSpan();
			ProtocolParser.WriteUInt32((uint)num, span, 0);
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
