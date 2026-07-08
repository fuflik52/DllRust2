using System;
using System.Collections.Generic;
using Rust.UI;
using UnityEngine;

public class WorkshopAnimatorControls : FacepunchBehaviour
{
	public enum WorkshopAnimatorControlType
	{
		Boolean,
		Trigger
	}

	[Serializable]
	public struct WorkshopAnimatorControlSettings
	{
		public string parameterName;

		public WorkshopAnimatorControlType controlType;

		[Tooltip("Casted to int, 0 for false bool, 1 for true, 1 for activated trigger")]
		public int defaultValue;

		public Icons icon;

		[LocalizationToken]
		public string Token;
	}

	public Animator animator;

	public List<WorkshopAnimatorControlSettings> settings;

	private void Reset()
	{
		if (animator == null)
		{
			animator = GetComponent<Animator>();
		}
	}
}
