using Rust.UI;

public class WorkshopAnimatorButton : FacepunchBehaviour
{
	public RustIcon icon;

	public RustText text;

	private WorkshopAnimatorControls controls;

	private WorkshopAnimatorControls.WorkshopAnimatorControlSettings settings;

	public void Setup(WorkshopAnimatorControls animatorControls, WorkshopAnimatorControls.WorkshopAnimatorControlSettings animatorControlSettings)
	{
		controls = animatorControls;
		settings = animatorControlSettings;
		icon.Icon = settings.icon;
		text.SetToken(settings.Token);
	}

	public void OnClick()
	{
		if (!(controls == null))
		{
			switch (settings.controlType)
			{
			case WorkshopAnimatorControls.WorkshopAnimatorControlType.Boolean:
			{
				bool flag = controls.animator.GetBool(settings.parameterName);
				controls.animator.SetBool(settings.parameterName, !flag);
				break;
			}
			case WorkshopAnimatorControls.WorkshopAnimatorControlType.Trigger:
				controls.animator.SetTrigger(settings.parameterName);
				break;
			}
		}
	}
}
