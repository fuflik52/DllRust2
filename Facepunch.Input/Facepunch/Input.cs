using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.InputSystem.Controls;

namespace Facepunch;

public static class Input
{
	public class Button
	{
		public string Name;

		public Func<bool> TestFunction;

		public bool CurrentValue;

		public bool LastValue;

		public string[] Binds;

		public bool Transient;

		public bool Cycle;

		public int CycleIndex;

		public ButtonControl Control;

		public virtual void Update()
		{
			LastValue = CurrentValue;
			CurrentValue = TestFunction();
			if (CurrentValue && !LastValue)
			{
				RunBinds(pressed: true);
			}
			if (!CurrentValue && LastValue)
			{
				RunBinds(pressed: false);
			}
		}

		private void RunBinds(bool pressed)
		{
			if (Binds == null || Input.RunBind == null)
			{
				return;
			}
			if (Cycle)
			{
				int num = (pressed ? CycleIndex : CycleIndex++);
				if (CycleIndex >= Binds.Length)
				{
					CycleIndex = 0;
				}
				if (num < Binds.Length)
				{
					RunBindImpl(Binds[num], pressed);
				}
			}
			else
			{
				for (int i = 0; i < Binds.Length; i++)
				{
					RunBindImpl(Binds[i], pressed);
				}
			}
		}

		private static void RunBindImpl(string bind, bool pressed)
		{
			if (bind.Length != 0)
			{
				if (bind[0] == '+')
				{
					Input.RunBind(WithoutFirstChar.Get(bind), pressed);
				}
				else if (pressed)
				{
					Input.RunBind(bind, pressed);
				}
			}
		}
	}

	private static readonly Memoized<string, string> WithoutFirstChar = new Memoized<string, string>((string s) => s.Substring(1));

	private static List<Button> buttons = new List<Button>();

	private static List<Action> frameThinks = new List<Action>();

	private static List<string[]> KeybindRealms = new List<string[]>
	{
		new string[2] { "+prevskin", "+nextskin" },
		new string[1] { "+focusmap" }
	};

	public static event Action<string> OnKeybindChanged;

	public static event Action<string, bool> RunBind;

	public static void Frame()
	{
		for (int i = 0; i < frameThinks.Count; i++)
		{
			frameThinks[i]();
		}
	}

	public static void Update()
	{
		for (int i = 0; i < buttons.Count; i++)
		{
			Button button = buttons[i];
			if (button.Transient && (button.Binds == null || button.Binds.Length == 0))
			{
				buttons.RemoveAt(i);
				i--;
			}
			else
			{
				button.Update();
			}
		}
	}

	public static void AddButton(string name, Func<bool> TestFunction, Action FrameThink = null, bool transient = false, ButtonControl control = null)
	{
		if (!HasButton(name))
		{
			Button button = new Button();
			button.Name = name.ToLower();
			button.TestFunction = TestFunction;
			button.Transient = transient;
			button.Control = control;
			buttons.Add(button);
			if (FrameThink != null)
			{
				frameThinks.Add(FrameThink);
			}
		}
	}

	public static bool HasButton(string name)
	{
		return GetButton(name) != null;
	}

	private static int FindBindRealm(string bind)
	{
		return KeybindRealms.FindIndex((string[] x) => x.Contains(bind));
	}

	public static void SetBind(string name, string rawBind, bool cycled = false, bool clear = false)
	{
		Button button = GetButton(name);
		if (button == null)
		{
			return;
		}
		if (rawBind == null)
		{
			rawBind = "no_input";
		}
		IGrouping<int, string>[] array = (from x in rawBind.Split(new char[1] { ';' }, StringSplitOptions.RemoveEmptyEntries)
			select x.Trim() into x
			group x by FindBindRealm(x)).ToArray();
		foreach (IGrouping<int, string> grouping in array)
		{
			int bindRealm = FindBindRealm(grouping.First());
			if (button.Binds != null)
			{
				button.Binds = button.Binds.Where((string x) => FindBindRealm(x) != bindRealm).ToArray();
			}
			else
			{
				button.Binds = Array.Empty<string>();
			}
			if (!clear)
			{
				button.Binds = button.Binds.Concat(grouping).ToArray();
			}
			for (int num2 = 0; num2 < button.Binds.Length; num2++)
			{
				button.Binds[num2] = button.Binds[num2].Trim();
			}
		}
		button.Cycle = cycled;
		button.CycleIndex = 0;
		Input.OnKeybindChanged?.Invoke(rawBind);
	}

	public static string GetBind(string name)
	{
		Button button = GetButton(name);
		if (button == null)
		{
			return "(button not found)";
		}
		if (button.Binds == null)
		{
			return "(nothing)";
		}
		return string.Join(";", button.Binds);
	}

	public static Button GetButton(string name)
	{
		return buttons.FirstOrDefault((Button x) => x.Name.Equals(name, StringComparison.InvariantCultureIgnoreCase));
	}

	public static void ClearBinds()
	{
		foreach (Button button in buttons)
		{
			button.Binds = null;
		}
	}

	public static Dictionary<string, Button> GetAllBinds()
	{
		return buttons.Where((Button x) => x.Binds != null && x.Binds.Length != 0).ToDictionary((Button x) => x.Name);
	}

	public static string[] GetAllButtons()
	{
		return buttons.Select((Button x) => x.Name).ToArray();
	}

	public static string[] GetPressedButtons()
	{
		return (from x in buttons
			where x.CurrentValue
			select x.Name).ToArray();
	}

	public static string[] GetButtonsWithBind(string bind, bool strict = true)
	{
		return (from x in buttons
			where x.Binds != null && x.Binds.Any((string s) => BindMatchesCommand(s, bind, strict))
			select x.Name).ToArray();
	}

	private static bool BindMatchesCommand(string storedBind, string command, bool strict)
	{
		if (!strict)
		{
			storedBind = StripFactoryPrefix(storedBind);
			command = StripFactoryPrefix(command);
		}
		if (storedBind.Equals(command, StringComparison.OrdinalIgnoreCase))
		{
			return true;
		}
		int num = storedBind.IndexOf(' ');
		if (num > 0)
		{
			return storedBind.Substring(0, num).Equals(command, StringComparison.OrdinalIgnoreCase);
		}
		return false;
	}

	public static string[] GetConflictingBinds(string name, string newBind)
	{
		Button button = GetButton(name);
		if (button == null || button.Binds == null)
		{
			return Array.Empty<string>();
		}
		int newRealm = FindBindRealm(newBind);
		return button.Binds.Where((string b) => FindBindRealm(b) == newRealm && !b.Equals(newBind, StringComparison.OrdinalIgnoreCase)).ToArray();
	}

	public static bool IsBindInUse(string bind)
	{
		return buttons.Exists((Button x) => x.Binds != null && x.Binds.Contains(bind));
	}

	public static bool IsBindPressed(string bind)
	{
		return buttons.Exists((Button x) => x.Binds != null && x.Binds.Any((string b) => b.Contains(bind)) && x.CurrentValue);
	}

	public static string GetButtonWithBind(string bind, bool strict = true)
	{
		string[] buttonsWithBind = GetButtonsWithBind(bind, strict);
		if (buttonsWithBind.Length == 0)
		{
			return "UNSET";
		}
		return buttonsWithBind[0];
	}

	public static Button GetButtonObjectWithBind(string bind, bool strict = true)
	{
		if (strict)
		{
			return buttons.FirstOrDefault((Button x) => x.Binds != null && x.Binds.Contains(bind));
		}
		string command = StripFactoryPrefix(bind);
		return buttons.FirstOrDefault((Button x) => x.Binds != null && x.Binds.Any((string s) => StripFactoryPrefix(s).Equals(command, StringComparison.OrdinalIgnoreCase)));
	}

	private static string StripFactoryPrefix(string bind)
	{
		int num = bind.IndexOf('.');
		if (num < 0)
		{
			return bind;
		}
		return bind.Substring(num + 1);
	}

	public static void GetButtonsWithBind(string bind, List<Button> results, bool strict = true)
	{
		foreach (Button button in buttons)
		{
			if (button.Binds != null && button.Binds.Any((string s) => BindMatchesCommand(s, bind, strict)))
			{
				results.Add(button);
			}
		}
	}
}
