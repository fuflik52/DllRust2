using UnityEngine;

namespace ConVar;

[Factory("voice")]
public class Voice : ConsoleSystem
{
	[ClientVar(Saved = true, Help = "(Generated) When enabled, routes the local player microphone input back through the voice chat system so they can hear their own voice; useful for testing microphone levels")]
	public static bool loopback = false;

	private static float _voiceRangeBoostAmount = 50f;

	private static float _bufferResetThreshold = 3.5f;

	[ReplicatedVar]
	public static float voiceRangeBoostAmount
	{
		get
		{
			return _voiceRangeBoostAmount;
		}
		set
		{
			_voiceRangeBoostAmount = Mathf.Clamp(value, 0f, 200f);
		}
	}

	[ClientVar(Saved = true, Help = "Maximum voice playback buffer in seconds before skipping ahead to reduce latency (0 to disable)")]
	public static float bufferResetThreshold
	{
		get
		{
			return _bufferResetThreshold;
		}
		set
		{
			_bufferResetThreshold = Mathf.Clamp(value, 0f, 5f);
		}
	}

	[ServerVar(Help = "Enabled/disables voice range boost for a player eg. ToggleVoiceRangeBoost sam 1")]
	public static void ToggleVoiceRangeBoost(Arg arg)
	{
		BasePlayer player = ArgEx.GetPlayer(arg, 0);
		if (player == null)
		{
			arg.ReplyWith("Invalid player: " + arg.GetString(0));
			return;
		}
		bool flag = arg.GetBool(1);
		player.SetPlayerFlag(BasePlayer.PlayerFlags.VoiceRangeBoost, flag);
		arg.ReplyWith($"Set {player.displayName} volume boost to {flag}");
	}
}
