using System.Collections.Generic;
using UnityEngine;

public class WorkshopItemAnimator : FacepunchBehaviour
{
	public Transform buttonSpawingAnchor;

	public WorkshopAnimatorButton buttonPrefab;

	private List<WorkshopAnimatorButton> buttons = new List<WorkshopAnimatorButton>();

	public void Setup(GameObject prefab)
	{
		ClearButtons();
		if (prefab == null)
		{
			return;
		}
		WorkshopAnimatorControls componentInChildren = prefab.GetComponentInChildren<WorkshopAnimatorControls>();
		if (componentInChildren == null || componentInChildren.settings == null)
		{
			return;
		}
		foreach (WorkshopAnimatorControls.WorkshopAnimatorControlSettings setting in componentInChildren.settings)
		{
			WorkshopAnimatorButton workshopAnimatorButton = Object.Instantiate(buttonPrefab, buttonSpawingAnchor);
			if (workshopAnimatorButton != null)
			{
				workshopAnimatorButton.Setup(componentInChildren, setting);
				buttons.Add(workshopAnimatorButton);
			}
		}
	}

	public void ClearButtons()
	{
		foreach (WorkshopAnimatorButton button in buttons)
		{
			if (button != null)
			{
				Object.Destroy(button.gameObject);
			}
		}
		buttons.Clear();
	}
}
