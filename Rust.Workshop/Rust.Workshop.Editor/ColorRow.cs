using Rust.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Rust.Workshop.Editor;

public class ColorRow : MaterialRow
{
	public Button Reset;

	public RustSlider Red;

	public RustSlider Green;

	public RustSlider Blue;

	public GameObject ColourPickerGameObject;

	private Color defaultColour;

	private float defaultColourIntensity;

	private IWorkshopColourPicker colourPicker;

	private TimeSince disableSlidersOnChanged;

	private TimeSince disableColourPickerOnChanged;

	public bool IsDefault
	{
		get
		{
			if (defaultColour.r == Red.Value && Green.Value == defaultColour.g)
			{
				return Blue.Value == defaultColour.b;
			}
			return false;
		}
	}

	public void Update()
	{
		Reset.gameObject.SetActive(!IsDefault);
	}

	public override void Read(Material source, Material def)
	{
		Color newColour = source.GetColor(ParamName);
		defaultColour = def.GetColor(ParamName);
		defaultColourIntensity = defaultColour.GetHDRIntensity();
		if (defaultColourIntensity != 1f)
		{
			float num = 0.7490196f * Mathf.Pow(2f, defaultColourIntensity);
			newColour = new Color(newColour.r / num, newColour.g / num, newColour.b / num, newColour.a);
		}
		Red.Value = newColour.r * 255f;
		Green.Value = newColour.g * 255f;
		Blue.Value = newColour.b * 255f;
		UpdateColour(newColour);
	}

	public void ResetToDefault()
	{
		Red.Value = defaultColour.r * 255f;
		Green.Value = defaultColour.g * 255f;
		Blue.Value = defaultColour.b * 255f;
		UpdateColour(defaultColour);
	}

	public void OnChanged()
	{
		if (!((float)disableSlidersOnChanged < 0.1f))
		{
			disableColourPickerOnChanged = 0f;
			Color newColour = new Color(Red.Value / 255f, Green.Value / 255f, Blue.Value / 255f);
			UpdateColour(newColour);
		}
	}

	private void UpdateColour(Color newColour, bool skipColourPicker = false)
	{
		float hDRIntensity = newColour.GetHDRIntensity();
		if (hDRIntensity > defaultColourIntensity)
		{
			float num = 0.7490196f * Mathf.Pow(2f, defaultColourIntensity);
			float num2 = newColour.maxColorComponent / num;
			newColour = new Color(newColour.r / num2, newColour.g / num2, newColour.b / num2, newColour.a);
		}
		if (!Mathf.Approximately(defaultColourIntensity, 1f) && Mathf.Approximately(hDRIntensity, 1f))
		{
			newColour = newColour.WithHDRIntensity(defaultColourIntensity);
		}
		base.Editor.SetColor(ParamName, newColour);
	}
}
