using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;

namespace Facepunch;

public static class Pool
{
	public interface IPooled
	{
		void EnterPool();

		void LeavePool();
	}

	public interface IPoolCollection
	{
		long ItemsCapacity { get; }

		long ItemsInStack { get; }

		long ItemsInUse { get; }

		long ItemsCreated { get; }

		long ItemsTaken { get; }

		long ItemsSpilled { get; }

		long MaxItemsInUse { get; }

		void Reset();

		void ResetMaxUsageCounter();

		void Add(object obj);

		IPoolCollection AsPool();

		IPoolCollection AsMutexPool();
	}

	public class PoolCollection<T> : IPoolCollection where T : class, new()
	{
		private struct Slot
		{
			public CacheLine<long> Turn;

			public CacheLine<T> Item;
		}

		private Slot[] buffer;

		protected CacheLine<long> _itemsInUse;

		protected CacheLine<long> _itemsCreated;

		protected CacheLine<long> _itemsTaken;

		protected CacheLine<long> _itemsSpilled;

		protected CacheLine<long> _maxItemsInUse;

		private CacheLine<long> _writerHead;

		private CacheLine<long> _readerHead;

		protected CacheLineVolInt _fuzzyCount;

		private const long WriterFlag = 4294967296L;

		private const long InProgressFlag = 8589934592L;

		private const long TurnBits = 4294967295L;

		private const long TurnAndWriterBits = 8589934591L;

		public long ItemsCapacity { get; protected set; }

		public long ItemsInStack => _fuzzyCount.Value;

		public long ItemsInUse => _itemsInUse.Value;

		public long ItemsCreated => _itemsCreated.Value;

		public long ItemsTaken => _itemsTaken.Value;

		public long ItemsSpilled => _itemsSpilled.Value;

		public long MaxItemsInUse => _maxItemsInUse.Value;

		public PoolCollection()
		{
			Resize(512);
		}

		public void Reset()
		{
			Resize((int)ItemsCapacity);
		}

		public void ResetMaxUsageCounter()
		{
			_maxItemsInUse = _itemsInUse;
		}

		public virtual void Resize(int size)
		{
			buffer = new Slot[size];
			ItemsCapacity = size;
			_itemsInUse.Value = 0L;
			_itemsCreated.Value = 0L;
			_itemsTaken.Value = 0L;
			_itemsSpilled.Value = 0L;
			_maxItemsInUse.Value = 0L;
			_writerHead.Value = 0L;
			_readerHead.Value = 0L;
			_fuzzyCount.Value = 0;
		}

		private static void GetTurnAndPosition(long head, long capacity, out int turn, out int pos)
		{
			turn = (int)(head / capacity);
			pos = (int)(head - turn * capacity);
		}

		private static long GetTurnTicket(int turn, bool isReader, bool isInProgress)
		{
			long num = (isReader ? 0 : 4294967296L);
			long num2 = (isInProgress ? 8589934592L : 0);
			return (uint)turn | num | num2;
		}

		private static bool IsTurnTicketPreceeding(long left, long right)
		{
			bool num = (left & 0x100000000L) == (right & 0x100000000L);
			bool flag = (left & 0xFFFFFFFFu) < (right & 0xFFFFFFFFu);
			return num && flag;
		}

		private bool TryAdd(T obj)
		{
			if (Interlocked.Increment(ref _fuzzyCount.Value) <= ItemsCapacity)
			{
				GetTurnAndPosition(Interlocked.Increment(ref _writerHead.Value) - 1, ItemsCapacity, out var turn, out var pos);
				long turnTicket = GetTurnTicket(turn, isReader: false, isInProgress: true);
				long num = GetTurnTicket(turn, isReader: true, isInProgress: false);
				ref Slot reference = ref buffer[pos];
				while (true)
				{
					long num2 = Interlocked.CompareExchange(ref reference.Turn.Value, turnTicket, num);
					if (num2 == num)
					{
						reference.Item.Value = obj;
						long value = turnTicket & 0x1FFFFFFFFL;
						Volatile.Write(ref reference.Turn.Value, value);
						return true;
					}
					if ((num2 & 0x1FFFFFFFFL) != num)
					{
						if (!IsTurnTicketPreceeding(num2, num))
						{
							break;
						}
						num = num2 & 0x1FFFFFFFFL;
					}
				}
			}
			Interlocked.Decrement(ref _fuzzyCount.Value);
			return false;
		}

		private bool TryTake(out T obj)
		{
			if (_fuzzyCount.Value > 0)
			{
				GetTurnAndPosition(Interlocked.Increment(ref _readerHead.Value) - 1, ItemsCapacity, out var turn, out var pos);
				long turnTicket = GetTurnTicket(turn, isReader: false, isInProgress: false);
				long turnTicket2 = GetTurnTicket(turn, isReader: true, isInProgress: true);
				long num = turnTicket;
				ref Slot reference = ref buffer[pos];
				while (true)
				{
					long num2 = Interlocked.CompareExchange(ref reference.Turn.Value, turnTicket2, num);
					if (num2 == num)
					{
						obj = reference.Item.Value;
						reference.Item.Value = null;
						long value = turnTicket2 & 0x1FFFFFFFFL;
						Volatile.Write(ref reference.Turn.Value, value);
						Interlocked.Decrement(ref _fuzzyCount.Value);
						return true;
					}
					if ((num2 & 0x1FFFFFFFFL) != num)
					{
						if (!IsTurnTicketPreceeding(num2, num))
						{
							break;
						}
						num = num2 & 0x1FFFFFFFFL;
					}
				}
			}
			obj = null;
			return false;
		}

		public virtual void Add(T obj)
		{
			if (obj is IPooled pooled)
			{
				pooled.EnterPool();
			}
			Interlocked.Decrement(ref _itemsInUse.Value);
			if (!TryAdd(obj))
			{
				Interlocked.Increment(ref _itemsSpilled.Value);
			}
		}

		public virtual T Take()
		{
			long num = Interlocked.Increment(ref _itemsInUse.Value);
			long num2;
			do
			{
				num2 = Interlocked.Read(ref _maxItemsInUse.Value);
			}
			while (num >= num2 && Interlocked.CompareExchange(ref _maxItemsInUse.Value, num, num2) != num2);
			T obj = null;
			if (TryTake(out obj))
			{
				Interlocked.Increment(ref _itemsTaken.Value);
			}
			else
			{
				obj = new T();
				Interlocked.Increment(ref _itemsCreated.Value);
			}
			if (obj is IPooled pooled)
			{
				pooled.LeavePool();
			}
			return obj;
		}

		public void Fill()
		{
			long num = ItemsCapacity - ItemsInStack;
			for (int i = 0; i < num; i++)
			{
				Add(new T());
				_itemsInUse.Value++;
			}
		}

		void IPoolCollection.Add(object obj)
		{
			Add((T)obj);
		}

		void IPoolCollection.Reset()
		{
			Resize((int)ItemsCapacity);
		}

		void IPoolCollection.ResetMaxUsageCounter()
		{
			_maxItemsInUse.Value = 0L;
		}

		public virtual IPoolCollection AsPool()
		{
			return this;
		}

		public virtual IPoolCollection AsMutexPool()
		{
			MutexPoolCollection<T> mutexPoolCollection = new MutexPoolCollection<T>();
			mutexPoolCollection.Resize((int)ItemsCapacity);
			return mutexPoolCollection;
		}
	}

	internal class MutexPoolCollection<T> : PoolCollection<T> where T : class, new()
	{
		private object _lock = new object();

		private BufferList<T> _buffer;

		private HashSet<T> _hashset;

		public override void Resize(int size)
		{
			base.Resize(0);
			lock (_lock)
			{
				_buffer = new BufferList<T>(size);
				_hashset = new HashSet<T>(size);
				base.ItemsCapacity = size;
			}
		}

		public override void Add(T obj)
		{
			if (obj is IPooled pooled)
			{
				pooled.EnterPool();
			}
			lock (_lock)
			{
				_itemsInUse.Value--;
				if (base.ItemsInStack < base.ItemsCapacity)
				{
					_buffer.Push(obj);
					_fuzzyCount.Value++;
				}
				else
				{
					_itemsSpilled.Value++;
				}
			}
		}

		public override T Take()
		{
			T val;
			lock (_lock)
			{
				_itemsInUse.Value++;
				_maxItemsInUse.Value = Math.Max(base.ItemsInUse, base.MaxItemsInUse);
				if (base.ItemsInStack > 0)
				{
					val = _buffer.Pop();
					_fuzzyCount.Value--;
					_itemsTaken.Value++;
				}
				else
				{
					val = new T();
					_itemsCreated.Value++;
				}
			}
			if (val is IPooled pooled)
			{
				pooled.LeavePool();
			}
			return val;
		}

		public override IPoolCollection AsPool()
		{
			PoolCollection<T> poolCollection = new PoolCollection<T>();
			poolCollection.Resize((int)base.ItemsCapacity);
			return poolCollection;
		}

		public override IPoolCollection AsMutexPool()
		{
			return this;
		}
	}

	public static bool UseMutexPool;

	public static ConcurrentDictionary<Type, IPoolCollection> Directory = new ConcurrentDictionary<Type, IPoolCollection>();

	public static void Free<T>(ref T obj) where T : class, IPooled, new()
	{
		if (obj == null)
		{
			throw new ArgumentNullException();
		}
		FreeInternal(ref obj);
	}

	public static void Free<T>(ref List<T> obj, bool freeElements = false) where T : class, IPooled, new()
	{
		if (obj == null)
		{
			throw new ArgumentNullException();
		}
		if (freeElements)
		{
			foreach (T item in obj)
			{
				if (item != null)
				{
					T obj2 = item;
					Free(ref obj2);
				}
			}
		}
		obj.Clear();
		FreeInternal(ref obj);
	}

	public static void Free<T>(ref HashSet<T> obj, bool freeElements = false) where T : class, IPooled, new()
	{
		if (obj == null)
		{
			throw new ArgumentNullException();
		}
		if (freeElements)
		{
			foreach (T item in obj)
			{
				if (item != null)
				{
					T obj2 = item;
					Free(ref obj2);
				}
			}
		}
		obj.Clear();
		FreeInternal(ref obj);
	}

	public static void Free<TKey, TVal>(ref Dictionary<TKey, TVal> dict, bool freeElements = false) where TVal : class, IPooled, new()
	{
		if (dict == null)
		{
			throw new ArgumentNullException();
		}
		if (freeElements)
		{
			foreach (KeyValuePair<TKey, TVal> item in dict)
			{
				if (item.Value != null)
				{
					TVal obj = item.Value;
					Free(ref obj);
				}
			}
		}
		dict.Clear();
		FreeInternal(ref dict);
	}

	public static void Free<T>(ref BufferList<T> obj, bool freeElements = false) where T : class, IPooled, new()
	{
		if (obj == null)
		{
			throw new ArgumentNullException();
		}
		if (freeElements)
		{
			foreach (T item in obj)
			{
				if (item != null)
				{
					T obj2 = item;
					Free(ref obj2);
				}
			}
		}
		obj.Clear();
		FreeInternal(ref obj);
	}

	public static void Free<TKey, TVal>(ref ListDictionary<TKey, TVal> dict, bool freeElements = false) where TVal : class, IPooled, new()
	{
		if (dict == null)
		{
			throw new ArgumentNullException();
		}
		if (freeElements)
		{
			for (int i = 0; i < dict.Values.Count; i++)
			{
				TVal obj = dict.Values[i];
				if (obj != null)
				{
					Free(ref obj);
				}
			}
		}
		dict.Clear();
		FreeInternal(ref dict);
	}

	public static void Free<T>(ref Queue<T> obj, bool freeElements = false) where T : class, IPooled, new()
	{
		if (obj == null)
		{
			throw new ArgumentNullException();
		}
		if (freeElements)
		{
			foreach (T item in obj)
			{
				if (item != null)
				{
					T obj2 = item;
					Free(ref obj2);
				}
			}
		}
		obj.Clear();
		FreeInternal(ref obj);
	}

	public static void Free<T>(ref ListHashSet<T> obj, bool freeElements = false) where T : class, IPooled, new()
	{
		if (obj == null)
		{
			throw new ArgumentNullException();
		}
		if (freeElements)
		{
			foreach (T item in obj)
			{
				if (item != null)
				{
					T obj2 = item;
					Free(ref obj2);
				}
			}
		}
		obj.Clear();
		FreeInternal(ref obj);
	}

	public static void FreeUnsafe<T>(ref T obj) where T : class, new()
	{
		if (obj == null)
		{
			throw new ArgumentNullException();
		}
		FreeInternal(ref obj);
	}

	public static void FreeUnmanaged(ref MemoryStream obj)
	{
		if (obj == null)
		{
			throw new ArgumentNullException();
		}
		obj.SetLength(0L);
		FreeInternal(ref obj);
	}

	public static void FreeUnmanaged(ref StringBuilder obj)
	{
		if (obj == null)
		{
			throw new ArgumentNullException();
		}
		obj.Clear();
		FreeInternal(ref obj);
	}

	public static void FreeUnmanaged(ref Stopwatch obj)
	{
		if (obj == null)
		{
			throw new ArgumentNullException();
		}
		obj.Reset();
		FreeInternal(ref obj);
	}

	public static void FreeUnmanaged<T>(ref List<T> obj)
	{
		if (obj == null)
		{
			throw new ArgumentNullException();
		}
		obj.Clear();
		FreeInternal(ref obj);
	}

	public static void FreeUnmanaged<T>(ref HashSet<T> obj)
	{
		if (obj == null)
		{
			throw new ArgumentNullException();
		}
		obj.Clear();
		FreeInternal(ref obj);
	}

	public static void FreeUnmanaged<TKey, TVal>(ref Dictionary<TKey, TVal> dict)
	{
		if (dict == null)
		{
			throw new ArgumentNullException();
		}
		dict.Clear();
		FreeInternal(ref dict);
	}

	public static void FreeUnmanaged<T>(ref BufferList<T> obj)
	{
		if (obj == null)
		{
			throw new ArgumentNullException();
		}
		obj.Clear();
		FreeInternal(ref obj);
	}

	public static void FreeUnmanaged<TKey, TVal>(ref ListDictionary<TKey, TVal> dict)
	{
		if (dict == null)
		{
			throw new ArgumentNullException();
		}
		dict.Clear();
		FreeInternal(ref dict);
	}

	public static void FreeUnmanaged<T>(ref Queue<T> obj)
	{
		if (obj == null)
		{
			throw new ArgumentNullException();
		}
		obj.Clear();
		FreeInternal(ref obj);
	}

	public static void FreeUnmanaged<T>(ref ListHashSet<T> obj)
	{
		if (obj == null)
		{
			throw new ArgumentNullException();
		}
		obj.Clear();
		FreeInternal(ref obj);
	}

	private static void FreeInternal<T>(ref T obj) where T : class, new()
	{
		FindCollection<T>().Add(obj);
		obj = null;
	}

	public static T Get<T>() where T : class, new()
	{
		return FindCollection<T>().Take();
	}

	public static void ResizeBuffer<T>(int size) where T : class, new()
	{
		FindCollection<T>().Resize(size);
	}

	public static void FillBuffer<T>() where T : class, new()
	{
		FindCollection<T>().Fill();
	}

	public static PoolCollection<T> FindCollection<T>() where T : class, new()
	{
		return Pool<T>.Collection;
	}

	public static void Clear(string filter = null)
	{
		if (string.IsNullOrEmpty(filter))
		{
			foreach (KeyValuePair<Type, IPoolCollection> item in Directory)
			{
				item.Value.Reset();
			}
			return;
		}
		foreach (KeyValuePair<Type, IPoolCollection> item2 in Directory)
		{
			if (item2.Key.FullName.Contains(filter, CompareOptions.IgnoreCase))
			{
				item2.Value.Reset();
			}
		}
	}

	private static bool Contains(this string haystack, string needle, CompareOptions options)
	{
		return CultureInfo.InvariantCulture.CompareInfo.IndexOf(haystack, needle, options) >= 0;
	}
}
internal static class Pool<T> where T : class, new()
{
	private static Pool.PoolCollection<T> _collection;

	private static bool _usingMutexPool;

	public static Pool.PoolCollection<T> Collection
	{
		get
		{
			if (_usingMutexPool != Pool.UseMutexPool)
			{
				Pool.IPoolCollection poolCollection = (Pool.UseMutexPool ? _collection.AsMutexPool() : _collection.AsPool());
				if (Pool.Directory.TryUpdate(typeof(T), poolCollection, _collection))
				{
					_collection = (Pool.PoolCollection<T>)poolCollection;
				}
				_usingMutexPool = Pool.UseMutexPool;
			}
			return _collection;
		}
	}

	static Pool()
	{
		if (Pool.UseMutexPool)
		{
			_collection = new Pool.MutexPoolCollection<T>();
		}
		else
		{
			_collection = new Pool.PoolCollection<T>();
		}
		_usingMutexPool = Pool.UseMutexPool;
		Pool.Directory[typeof(T)] = _collection;
	}
}
