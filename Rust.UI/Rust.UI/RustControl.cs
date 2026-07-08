using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Rust.UI;

public class RustControl : UIBehaviour, IPointerEnterHandler, IEventSystemHandler, IPointerExitHandler
{
	[Flags]
	public enum State
	{
		Normal = 1,
		Hovered = 2,
		Pressed = 4,
		Active = 8,
		Disabled = 0x10
	}

	protected static bool IsDragging;

	[SerializeField]
	protected StyleAsset _styles;

	[SerializeField]
	private bool _useCustomStyle;

	[SerializeField]
	private StyleAsset.Group _embeddedNormal = new StyleAsset.Group();

	[SerializeField]
	private StyleAsset.OverrideGroup _embeddedHovered = new StyleAsset.OverrideGroup();

	[SerializeField]
	private StyleAsset.OverrideGroup _embeddedPressed = new StyleAsset.OverrideGroup();

	[SerializeField]
	private StyleAsset.OverrideGroup _embeddedDisabled = new StyleAsset.OverrideGroup();

	[NonSerialized]
	private StyleAsset _customStyle;

	[NonSerialized]
	public RustWrapper FormField;

	[InspectorFlags]
	public State CurrentState;

	public virtual StyleAsset Styles
	{
		get
		{
			if (!_useCustomStyle)
			{
				return _styles;
			}
			if (_customStyle == null)
			{
				_customStyle = ScriptableObject.CreateInstance<StyleAsset>();
			}
			_customStyle.Normal = _embeddedNormal;
			_customStyle.Hovered = _embeddedHovered;
			_customStyle.Pressed = _embeddedPressed;
			_customStyle.Disabled = _embeddedDisabled;
			return _customStyle;
		}
		set
		{
			_styles = value;
			ApplyStyles();
		}
	}

	public RectTransform rectTransform => base.transform as RectTransform;

	public virtual bool IsDisabled => (CurrentState & State.Disabled) != 0;

	public virtual bool IsPressed => (CurrentState & State.Pressed) != 0;

	public virtual bool IsHovered => (CurrentState & State.Hovered) != 0;

	public virtual StyleColorSet CurrentStyleCollection
	{
		get
		{
			StyleColorSet result = new StyleColorSet(Styles.Normal);
			if (IsHovered && !IsDragging)
			{
				result.Apply(Styles.Hovered);
			}
			if (IsPressed)
			{
				result.Apply(Styles.Pressed);
			}
			if (IsDisabled)
			{
				result.Apply(Styles.Disabled);
			}
			return result;
		}
	}

	protected override void OnEnable()
	{
		base.OnEnable();
		ApplyStyles();
	}

	protected override void OnDestroy()
	{
		base.OnDestroy();
		if (_customStyle != null)
		{
			UnityEngine.Object.Destroy(_customStyle);
			_customStyle = null;
		}
	}

	public virtual void OnPointerEnter(PointerEventData eventData)
	{
		CurrentState |= State.Hovered;
		ApplyStyles();
	}

	public virtual void OnPointerExit(PointerEventData eventData)
	{
		CurrentState &= ~State.Hovered;
		ApplyStyles();
	}

	public virtual void SetDisabled(bool value)
	{
		if (IsDisabled != value)
		{
			if (!value)
			{
				CurrentState &= ~State.Disabled;
			}
			else
			{
				CurrentState |= State.Disabled;
			}
			ApplyStyles();
		}
	}

	public virtual void SetPressed(bool value)
	{
		if (IsPressed != value)
		{
			if (!value)
			{
				CurrentState &= ~State.Pressed;
			}
			else
			{
				CurrentState |= State.Pressed;
			}
			ApplyStyles();
		}
	}

	public virtual void ApplyStyles()
	{
		if (!(Styles == null))
		{
			ApplyStyle(CurrentStyleCollection);
		}
	}

	protected virtual void ApplyStyle(StyleColorSet style)
	{
	}
}
