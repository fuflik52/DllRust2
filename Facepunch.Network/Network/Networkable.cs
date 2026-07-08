#define UNITY_ASSERTIONS
using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Facepunch;
using Facepunch.Extend;
using Network.Visibility;
using Oxide.Core;
using Unity.Collections;
using UnityEngine;

namespace Network;

public class Networkable : Pool.IPooled
{
	private class UpdateSubs_AsyncState
	{
		public BufferList<Networkable> Networkables;

		public BufferList<List<Group>> Added = new BufferList<List<Group>>();

		public BufferList<List<Group>> Removed = new BufferList<List<Group>>();

		public BufferList<bool> IsDone = new BufferList<bool>();
	}

	public NetworkableId ID;

	public Group group;

	public Group secondaryGroup;

	public Subscriber subscriber;

	public NetworkHandler handler;

	public bool updateSubscriptions;

	public Server sv;

	internal Client cl;

	private static UpdateSubs_AsyncState updateSubsAsyncState = new UpdateSubs_AsyncState();

	public Connection connection { get; private set; }

	public ISubscriberStrategy SubStrategy { get; set; }

	public bool ShouldUpdateSubscriptions
	{
		get
		{
			if (updateSubscriptions)
			{
				return subscriber != null;
			}
			return false;
		}
	}

	public void Destroy()
	{
		CloseSubscriber();
		if (ID.IsValid)
		{
			SwitchGroup(null);
			if (sv != null)
			{
				sv.ReturnUID(ID.Value);
			}
		}
	}

	public void EnterPool()
	{
		ID = default(NetworkableId);
		connection = null;
		group = null;
		secondaryGroup = null;
		sv = null;
		cl = null;
		handler = null;
		updateSubscriptions = false;
		SubStrategy = null;
	}

	public void LeavePool()
	{
	}

	public void StartSubscriber()
	{
		if (subscriber != null)
		{
			Debug.Log("BecomeSubscriber called twice!");
			return;
		}
		subscriber = sv.visibility.CreateSubscriber(connection);
		OnSubscriptionChange();
	}

	public void OnConnected(Connection c)
	{
		connection = c;
	}

	public void OnDisconnected()
	{
		connection = null;
		CloseSubscriber();
	}

	public void CloseSubscriber()
	{
		if (subscriber != null)
		{
			sv.visibility.DestroySubscriber(ref subscriber);
		}
	}

	public bool UpdateGroups(Vector3 position, EntityNetworkRange range)
	{
		Debug.Assert(sv != null, "SV IS NULL");
		Debug.Assert(sv.visibility != null, "sv.visibility IS NULL");
		Group newGroup = sv.visibility.GetGroup(position, range);
		return SwitchGroup(newGroup);
	}

	public bool SwitchGroup(Group newGroup)
	{
		if (newGroup == group)
		{
			return false;
		}
		using (TimeWarning.New("SwitchGroup"))
		{
			if (group != null)
			{
				using (TimeWarning.New("group.Leave"))
				{
					group.Leave(this);
				}
			}
			Group oldGroup = group;
			group = newGroup;
			if (group != null)
			{
				using (TimeWarning.New("group.Join"))
				{
					group.Join(this);
				}
			}
			using (TimeWarning.New("OnSubscriptionChange"))
			{
				OnSubscriptionChange();
			}
			if (handler != null)
			{
				using (TimeWarning.New("OnNetworkGroupChange"))
				{
					handler.OnNetworkGroupChange(oldGroup);
				}
			}
			using (TimeWarning.New("OnGroupTransition"))
			{
				OnGroupTransition(oldGroup);
			}
		}
		return true;
	}

	public void OnGroupTransition(Group oldGroup)
	{
		if (oldGroup == null)
		{
			if (group != null && group.HasSubscribers() && handler != null)
			{
				handler.OnNetworkSubscribersEnter(group.subscribers);
			}
			return;
		}
		if (group == null)
		{
			if (oldGroup != null && handler != null)
			{
				handler.OnNetworkSubscribersLeave(oldGroup.subscribers);
			}
			return;
		}
		List<Connection> obj = Pool.Get<List<Connection>>();
		List<Connection> obj2 = Pool.Get<List<Connection>>();
		oldGroup.subscribers.Compare(group.subscribers, obj, obj2, null);
		if (handler != null)
		{
			handler.OnNetworkSubscribersEnter(obj);
		}
		if (handler != null)
		{
			handler.OnNetworkSubscribersLeave(obj2);
		}
		Pool.FreeUnmanaged(ref obj);
		Pool.FreeUnmanaged(ref obj2);
	}

	public void OnSubscriptionChange()
	{
		if (subscriber == null)
		{
			return;
		}
		if (group != null && !subscriber.IsSubscribed(group))
		{
			subscriber.Subscribe(group);
			if (handler != null)
			{
				handler.OnNetworkGroupEnter(group);
			}
		}
		updateSubscriptions = true;
		UpdateHighPrioritySubscriptions();
	}

	public bool SwitchSecondaryGroup(Group newGroup)
	{
		if (newGroup == secondaryGroup)
		{
			return false;
		}
		using (TimeWarning.New("SwitchSecondaryGroup"))
		{
			secondaryGroup = newGroup;
			using (TimeWarning.New("OnSubscriptionChange"))
			{
				OnSubscriptionChange();
			}
		}
		return true;
	}

	public void SetUpdateSubscriptions(bool shouldUpdate)
	{
		updateSubscriptions = shouldUpdate;
	}

	public bool UpdateSubscriptions(int removeLimit, int addLimit)
	{
		if (!ShouldUpdateSubscriptions)
		{
			return false;
		}
		using (TimeWarning.New("UpdateSubscriptions"))
		{
			updateSubscriptions = false;
			List<Group> obj = Pool.Get<List<Group>>();
			List<Group> obj2 = Pool.Get<List<Group>>();
			ListHashSet<Group> obj3 = Pool.Get<ListHashSet<Group>>();
			SubStrategy.GatherSubscriptions(this, obj3);
			ListHashSet<Group>.Compare(subscriber.subscribed, obj3, obj, obj2, null);
			if (Interface.CallHook("OnNetworkSubscriptionsUpdate", this, obj, obj2) == null)
			{
				for (int i = 0; i < obj2.Count; i++)
				{
					Group obj4 = obj2[i];
					if (removeLimit > 0)
					{
						subscriber.Unsubscribe(obj4);
						if (handler != null)
						{
							handler.OnNetworkGroupLeave(obj4);
						}
						removeLimit -= obj4.networkables?.Count ?? 0;
					}
					else
					{
						updateSubscriptions = true;
					}
				}
				for (int j = 0; j < obj.Count; j++)
				{
					Group obj5 = obj[j];
					if (addLimit > 0)
					{
						subscriber.Subscribe(obj5);
						if (handler != null)
						{
							handler.OnNetworkGroupEnter(obj5);
						}
						addLimit -= obj5.networkables?.Count ?? 0;
					}
					else
					{
						updateSubscriptions = true;
					}
				}
			}
			Pool.FreeUnmanaged(ref obj);
			Pool.FreeUnmanaged(ref obj2);
			Pool.FreeUnmanaged(ref obj3);
		}
		return true;
	}

	public bool UpdateHighPrioritySubscriptions()
	{
		if (subscriber == null)
		{
			return false;
		}
		using (TimeWarning.New("UpdateHighPrioritySubscriptions"))
		{
			List<Group> obj = Pool.Get<List<Group>>();
			ListHashSet<Group> obj2 = Pool.Get<ListHashSet<Group>>();
			SubStrategy.GatherHighPrioSubscriptions(this, obj2);
			ListHashSet<Group>.Compare(subscriber.subscribed, obj2, obj, null, null);
			if (Interface.CallHook("OnNetworkSubscriptionsUpdate", this, obj, null) == null)
			{
				for (int i = 0; i < obj.Count; i++)
				{
					Group obj3 = obj[i];
					subscriber.Subscribe(obj3);
					if (handler != null && obj3.HasSubscribers())
					{
						handler.OnNetworkGroupEnter(obj3);
					}
				}
			}
			Pool.FreeUnmanaged(ref obj);
			Pool.FreeUnmanaged(ref obj2);
		}
		return true;
	}

	public void InvalidateSubscriptions(int maxNewCells)
	{
		if (subscriber == null)
		{
			return;
		}
		bool flag = false;
		using (TimeWarning.New("InvalidateSubscriptions"))
		{
			List<Group> obj = Pool.Get<List<Group>>();
			List<Group> obj2 = Pool.Get<List<Group>>();
			ListHashSet<Group> obj3 = Pool.Get<ListHashSet<Group>>();
			SubStrategy.GatherHighPrioSubscriptions(this, obj3);
			using (TimeWarning.New("Compare"))
			{
				ListHashSet<Group>.Compare(subscriber.subscribed, obj3, obj, obj2, null);
			}
			using (TimeWarning.New("Unsubscribe"))
			{
				for (int i = 0; i < obj2.Count; i++)
				{
					Group obj4 = obj2[i];
					subscriber.Unsubscribe(obj4);
					if (handler != null)
					{
						handler.OnNetworkGroupLeave(obj4);
					}
				}
			}
			using (TimeWarning.New("Subscribe"))
			{
				int num = Mathf.Min(obj.Count, maxNewCells);
				for (int j = 0; j < num; j++)
				{
					Group obj5 = obj[j];
					subscriber.Subscribe(obj5);
					if (handler != null)
					{
						handler.OnNetworkGroupEnter(obj5);
					}
				}
				flag = num == obj.Count;
			}
			Pool.FreeUnmanaged(ref obj);
			Pool.FreeUnmanaged(ref obj2);
			Pool.FreeUnmanaged(ref obj3);
		}
		updateSubscriptions = !flag;
	}

	public static void UpdateSubscriptions(BufferList<Networkable> nets, NativeArray<int> removeLimits, NativeArray<int> addLimits)
	{
		using (TimeWarning.New("UpdateSubscriptions"))
		{
			updateSubsAsyncState.Networkables = nets;
			if (updateSubsAsyncState.Added.Capacity < nets.Count)
			{
				int capacity = updateSubsAsyncState.Added.Capacity;
				updateSubsAsyncState.Added.Resize(nets.Count);
				updateSubsAsyncState.Removed.Resize(nets.Count);
				updateSubsAsyncState.IsDone.Resize(nets.Count);
				for (int i = capacity; i < nets.Count; i++)
				{
					updateSubsAsyncState.Added[i] = new List<Group>();
					updateSubsAsyncState.Removed[i] = new List<Group>();
					updateSubsAsyncState.IsDone[i] = false;
				}
			}
			int processorCount = Environment.ProcessorCount;
			int a = nets.Count / processorCount / 2;
			a = Mathf.Max(a, 1);
			int num = (nets.Count + a - 1) / a;
			List<UniTask> obj = Pool.Get<List<UniTask>>();
			for (int j = 1; j < num; j++)
			{
				obj.Add(ProcessBatchAsync(updateSubsAsyncState, j, a));
			}
			int num2 = Mathf.Min(num, 1);
			for (int k = 0; k < num2; k++)
			{
				ProcessBatch(updateSubsAsyncState, 0, a);
			}
			WaitAndIntegrate(updateSubsAsyncState, obj, removeLimits, addLimits);
			Pool.FreeUnmanaged(ref obj);
		}
		static void IntegrateResults(UpdateSubs_AsyncState state, int index, NativeArray<int> nativeArray, NativeArray<int> nativeArray2)
		{
			Networkable networkable = state.Networkables[index];
			using (TimeWarning.New("Unsubscribe"))
			{
				List<Group> list = state.Removed[index];
				int num3 = nativeArray[index];
				foreach (Group item in list)
				{
					if (num3 <= 0)
					{
						num3 = int.MinValue;
						break;
					}
					networkable.subscriber.Unsubscribe(item);
					if (networkable.handler != null)
					{
						networkable.handler.OnNetworkGroupLeave(item);
					}
					num3 -= item.networkables?.Count ?? 0;
				}
				list.Clear();
				nativeArray[index] = num3;
			}
			using (TimeWarning.New("Subscribe"))
			{
				List<Group> list2 = state.Added[index];
				int num4 = nativeArray2[index];
				foreach (Group item2 in list2)
				{
					if (num4 <= 0)
					{
						num4 = int.MinValue;
						break;
					}
					networkable.subscriber.Subscribe(item2);
					if (networkable.handler != null)
					{
						networkable.handler.OnNetworkGroupEnter(item2);
					}
					num4 -= item2.networkables?.Count ?? 0;
				}
				list2.Clear();
				nativeArray2[index] = num4;
			}
			state.IsDone[index] = false;
		}
		static void ProcessBatch(UpdateSubs_AsyncState state, int batchIndex, int batchSize)
		{
			int num3 = batchIndex * batchSize;
			int num4 = Mathf.Min(batchSize, state.Networkables.Count - num3);
			ListHashSet<Group> obj2 = Pool.Get<ListHashSet<Group>>();
			for (int l = 0; l < num4; l++)
			{
				int index = num3 + l;
				Networkable networkable = state.Networkables[index];
				obj2.Clear();
				networkable.SubStrategy.GatherSubscriptions(networkable, obj2);
				using (TimeWarning.New("Compare"))
				{
					List<Group> added = state.Added[index];
					List<Group> removed = state.Removed[index];
					ListHashSet<Group>.Compare(networkable.subscriber.subscribed, obj2, added, removed, null);
				}
				state.IsDone[index] = true;
			}
			Pool.FreeUnmanaged(ref obj2);
		}
		static async UniTask ProcessBatchAsync(UpdateSubs_AsyncState state, int batchIndex, int batchSize)
		{
			await UniTask.SwitchToThreadPool();
			ProcessBatch(state, batchIndex, batchSize);
		}
		static void WaitAndIntegrate(UpdateSubs_AsyncState state, List<UniTask> tasks, NativeArray<int> removeLimits2, NativeArray<int> addLimits2)
		{
			using (TimeWarning.New("WaitAndIntegrate"))
			{
				bool flag;
				do
				{
					flag = false;
					foreach (UniTask task in tasks)
					{
						flag |= !task.Status.IsCompleted();
					}
					for (int l = 0; l < state.Networkables.Count; l++)
					{
						if (state.IsDone.Buffer[l])
						{
							IntegrateResults(state, l, removeLimits2, addLimits2);
						}
					}
				}
				while (flag);
				foreach (UniTask task2 in tasks)
				{
					task2.GetAwaiter().GetResult();
				}
			}
		}
	}
}
