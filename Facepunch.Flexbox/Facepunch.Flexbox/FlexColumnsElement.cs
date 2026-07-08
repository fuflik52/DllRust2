using System;
using UnityEngine;
using UnityEngine.Serialization;

namespace Facepunch.Flexbox;

[ExecuteAlways]
[RequireComponent(typeof(RectTransform))]
[DisallowMultipleComponent]
public class FlexColumnsElement : FlexElementBase
{
	private struct ColumnParameters
	{
		public float Height;

		public float Offset;
	}

	[Tooltip("Spacing to add from this elements borders to where children are laid out.")]
	public FlexPadding Padding;

	[Min(0f)]
	[Tooltip("Horizontal spacing between columns.")]
	public float HorizontalSpacing;

	[Min(0f)]
	[Tooltip("Vertical spacing between rows.")]
	public float VerticalSpacing;

	[Tooltip("Enable this to use a fixed number of columns.")]
	public bool FixedColumnCount;

	[Min(1f)]
	[Tooltip("The number of columns to use when using a fixed number of columns.")]
	public int ColumnCount = 1;

	[Min(1f)]
	[Tooltip("The minimum width of each column when not using a fixed number of columns.")]
	[FormerlySerializedAs("ColumnWidth")]
	public int ColumnMinWidth = 100;

	[Tooltip("Fill columns vertically (top-to-bottom, then next column) instead of horizontally (left-to-right, then next row).")]
	public bool VerticalFill;

	private int _calculatedColumnCount;

	private int _calculatedRowCount;

	private ColumnParameters[] _columnParams = Array.Empty<ColumnParameters>();

	public int CalculatedColumnCount => _calculatedColumnCount;

	protected override void MeasureHorizontalImpl()
	{
		float num = 0f;
		float scaleY;
		if (FixedColumnCount && ColumnCount > 0)
		{
			int num2 = Mathf.Min(ColumnCount, Children.Count);
			int num3 = (VerticalFill ? Mathf.Max((int)Mathf.Ceil((float)Children.Count / (float)num2), 1) : 0);
			Span<float> span = stackalloc float[num2];
			int num4 = 0;
			int num5 = 0;
			foreach (IFlexNode child in Children)
			{
				if (child.IsDirty)
				{
					child.MeasureHorizontal();
				}
				child.GetScale(out var scaleX, out scaleY);
				child.GetPreferredSize(out var preferredWidth, out scaleY);
				int index = (VerticalFill ? (num5 / num3) : num4);
				span[index] = Mathf.Max(span[index], preferredWidth * scaleX);
				num4++;
				if (num4 >= num2)
				{
					num4 = 0;
				}
				num5++;
			}
			bool flag = true;
			for (int i = 0; i < num2; i++)
			{
				float num6 = (flag ? 0f : HorizontalSpacing);
				num += span[i] + num6;
				if (flag)
				{
					flag = false;
				}
			}
		}
		else
		{
			bool flag2 = true;
			foreach (IFlexNode child2 in Children)
			{
				if (child2.IsDirty)
				{
					child2.MeasureHorizontal();
				}
				child2.GetScale(out var scaleX2, out scaleY);
				child2.GetPreferredSize(out var preferredWidth2, out scaleY);
				float num7 = (flag2 ? 0f : HorizontalSpacing);
				num += preferredWidth2 * scaleX2 + num7;
				if (flag2)
				{
					flag2 = false;
				}
			}
		}
		float b = ((Basis.HasValue && Basis.Unit == FlexUnit.Pixels) ? Basis.Value : 0f);
		float a = ((MinWidth.HasValue && MinWidth.Unit == FlexUnit.Pixels) ? MinWidth.Value : 0f);
		float max = ((MaxWidth.HasValue && MaxWidth.Unit == FlexUnit.Pixels) ? MaxWidth.Value : float.PositiveInfinity);
		float num8 = Padding.left + Padding.right;
		PrefWidth = Mathf.Clamp(num + num8, Mathf.Max(a, b), max);
	}

	protected override void LayoutHorizontalImpl(float maxWidth, float maxHeight)
	{
		float num = maxWidth - Padding.left - Padding.right;
		_calculatedColumnCount = (FixedColumnCount ? ColumnCount : Mathf.Max(Mathf.FloorToInt((num + HorizontalSpacing) / ((float)ColumnMinWidth + HorizontalSpacing)), 1));
		if (VerticalFill)
		{
			_calculatedRowCount = ((Children.Count <= 0) ? 1 : Mathf.Max((int)Mathf.Ceil((float)Children.Count / (float)_calculatedColumnCount), 1));
		}
		int num2 = Mathf.Max(_calculatedColumnCount - 1, 0);
		float num3 = (num - HorizontalSpacing * (float)num2) / (float)_calculatedColumnCount;
		int num4 = 0;
		int num5 = 0;
		float num6 = 0f;
		int num7 = -1;
		foreach (IFlexNode child in Children)
		{
			int num8 = (VerticalFill ? (num5 / _calculatedRowCount) : num4);
			if (!VerticalFill)
			{
				if (num4 <= num7)
				{
					num6 = 0f;
				}
				num7 = num4;
			}
			child.GetScale(out var scaleX, out var _);
			float min = FlexElementBase.CalculateLengthValue(child.MinWidth, num, 0f);
			float max = FlexElementBase.CalculateLengthValue(child.MaxWidth, num, float.PositiveInfinity);
			float num9 = Mathf.Clamp(num3, min, max);
			child.LayoutHorizontal(num9, float.PositiveInfinity);
			RectTransform rectTransform = child.Transform;
			rectTransform.sizeDelta = new Vector2(num9, rectTransform.sizeDelta.y);
			Vector2 anchoredPosition = rectTransform.anchoredPosition;
			float x = (VerticalFill ? (Padding.left + (float)num8 * (num3 + HorizontalSpacing)) : (Padding.left + num6));
			rectTransform.anchoredPosition = new Vector2(x, anchoredPosition.y);
			if (!VerticalFill)
			{
				num6 += num9 * scaleX + HorizontalSpacing;
			}
			num4++;
			if (num4 >= _calculatedColumnCount)
			{
				num4 = 0;
			}
			num5++;
		}
	}

	protected override void MeasureVerticalImpl()
	{
		EnsureColumnParamsSize();
		for (int i = 0; i < _calculatedColumnCount; i++)
		{
			_columnParams[i].Height = 0f;
		}
		Span<bool> span = stackalloc bool[_calculatedColumnCount];
		for (int j = 0; j < _calculatedColumnCount; j++)
		{
			span[j] = true;
		}
		int num = 0;
		int num2 = 0;
		foreach (IFlexNode child in Children)
		{
			if (child.IsDirty)
			{
				child.MeasureVertical();
			}
			child.GetScale(out var scaleX, out var scaleY);
			child.GetPreferredSize(out scaleX, out var preferredHeight);
			int num3 = (VerticalFill ? (num2 / _calculatedRowCount) : num);
			float num4 = (span[num3] ? 0f : VerticalSpacing);
			_columnParams[num3].Height += preferredHeight * scaleY + num4;
			span[num3] = false;
			num++;
			if (num >= _calculatedColumnCount)
			{
				num = 0;
			}
			num2++;
		}
		float b = ((Basis.HasValue && Basis.Unit == FlexUnit.Pixels) ? Basis.Value : 0f);
		float a = ((MinHeight.HasValue && MinHeight.Unit == FlexUnit.Pixels) ? MinHeight.Value : 0f);
		float max = ((MaxHeight.HasValue && MaxHeight.Unit == FlexUnit.Pixels) ? MaxHeight.Value : float.PositiveInfinity);
		float num5 = 0f;
		for (int k = 0; k < _calculatedColumnCount; k++)
		{
			float height = _columnParams[k].Height;
			if (height > num5)
			{
				num5 = height;
			}
		}
		float num6 = Padding.top + Padding.bottom;
		PrefHeight = Mathf.Clamp(num5 + num6, Mathf.Max(a, b), max);
	}

	protected override void LayoutVerticalImpl(float maxWidth, float maxHeight)
	{
		float fillValue = maxHeight - Padding.top - Padding.bottom;
		EnsureColumnParamsSize();
		for (int i = 0; i < _calculatedColumnCount; i++)
		{
			_columnParams[i].Offset = 0f;
		}
		int num = 0;
		int num2 = 0;
		foreach (IFlexNode child in Children)
		{
			int num3 = (VerticalFill ? (num2 / _calculatedRowCount) : num);
			ref ColumnParameters reference = ref _columnParams[num3];
			child.GetScale(out var scaleX, out var scaleY);
			float min = FlexElementBase.CalculateLengthValue(child.MinHeight, fillValue, 0f);
			float max = FlexElementBase.CalculateLengthValue(child.MaxHeight, fillValue, float.PositiveInfinity);
			child.GetPreferredSize(out scaleX, out var preferredHeight);
			float num4 = Mathf.Clamp(preferredHeight, min, max);
			child.LayoutVertical(float.PositiveInfinity, num4);
			RectTransform rectTransform = child.Transform;
			rectTransform.sizeDelta = new Vector2(rectTransform.sizeDelta.x, num4);
			rectTransform.anchoredPosition = new Vector2(rectTransform.anchoredPosition.x, 0f - (Padding.top + reference.Offset));
			reference.Offset += num4 * scaleY + VerticalSpacing;
			num++;
			if (num >= _calculatedColumnCount)
			{
				num = 0;
			}
			num2++;
		}
	}

	private void EnsureColumnParamsSize()
	{
		if (_columnParams.Length < _calculatedColumnCount)
		{
			Array.Resize(ref _columnParams, _calculatedColumnCount);
		}
	}
}
