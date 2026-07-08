using System;
using UnityEngine;

[AttributeUsage(AttributeTargets.Field)]
public class FilteredEnumAttribute : PropertyAttribute
{
	public int OmittedValue { get; }

	public int DefaultValue { get; }

	public FilteredEnumAttribute(int omittedValue, int defaultValue)
	{
		OmittedValue = omittedValue;
		DefaultValue = defaultValue;
	}
}
