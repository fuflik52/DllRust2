using Coffee.UIEffects;
using UnityEngine;

namespace Rust.UI;

public struct StyleColorSet(StyleAsset.Group baseColors)
{
	public bool UseGradient = baseColors.UseGradient;

	public UIGradient.Direction GradientDirection = baseColors.GradientDirection;

	public Color BgStart = baseColors.BgStart;

	public Color BgEnd = baseColors.BgEnd;

	public float BgOffset = baseColors.BgOffset;

	public Color Bg = baseColors.Bg;

	public Color Fg = baseColors.Fg;

	public Color Icon = baseColors.Icon;

	public void Apply(StyleAsset.OverrideGroup overrideColors)
	{
		if (overrideColors.OverrideBg)
		{
			Bg = overrideColors.Bg;
		}
		if (overrideColors.OverrideFg)
		{
			Fg = overrideColors.Fg;
		}
		if (overrideColors.OverrideIcon)
		{
			Icon = overrideColors.Icon;
		}
		UseGradient = overrideColors.UseGradient;
		GradientDirection = overrideColors.GradientDirection;
		BgStart = overrideColors.BgStart;
		BgEnd = overrideColors.BgEnd;
		BgOffset = overrideColors.BgOffset;
	}
}
