using UnityEngine;

namespace Rust.UI.MainMenu;

public class UI_NotificationEntry : MonoBehaviour
{
	[Header("Icons")]
	[SerializeField]
	private RustIcon _basicIcon;

	[SerializeField]
	private RustIcon _standardIcon;

	[SerializeField]
	private RustIcon _banIcon;

	[SerializeField]
	private RustIcon _warningIcon;

	[SerializeField]
	[Header("UI Elements")]
	private GameObject _linkIcon;

	[SerializeField]
	private RustButton _linkButton;

	[SerializeField]
	private RustText _notificationText;
}
