using UnityEngine;

public static class CanvasGroupEx
{
	public static void Set(this CanvasGroup canvasGroup, float alpha, bool interactable, bool blocksRaycasts)
	{
		canvasGroup.alpha = alpha;
		canvasGroup.interactable = interactable;
		canvasGroup.blocksRaycasts = blocksRaycasts;
	}

	public static void Toggle(this CanvasGroup canvasGroup, bool enabled)
	{
		if (enabled)
		{
			canvasGroup.Set(1f, interactable: true, blocksRaycasts: true);
		}
		else
		{
			canvasGroup.Set(0f, interactable: false, blocksRaycasts: false);
		}
	}
}
