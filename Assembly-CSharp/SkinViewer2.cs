using System.Collections.Generic;
using Rust.Workshop;
using UnityEngine;
using UnityEngine.Rendering;

public class SkinViewer2 : SingletonComponent<SkinViewer2>
{
	public Camera cam;

	public Camera viewmodelCam;

	[SerializeField]
	private GameObject parent;

	[SerializeField]
	private GameObject modelsParent;

	[SerializeField]
	private GameObject defaultLightingRig;

	[SerializeField]
	private GameObject vmLightingRig;

	[SerializeField]
	private Cubemap reflectionCubemap;

	private Cubemap originalReflectionCubemap;

	private DefaultReflectionMode originalReflectionMode;

	public List<SkinViewerRenderSettings> renderSettings;

	private CoverImage targetImage;

	private static ItemSchema.Item[] schemaItems;

	private BaseViewModel currentBaseViewModel;

	private ItemDefinition currentItemDef;

	private bool currentItemIsMelee;

	private bool currentItemHasADS;

	private GameObject currentEntityPrefab;

	private int currentSkinID;

	private ulong currentWorkshopID;

	public GameObject currentSkinGameObject { get; private set; }

	public GameObject currentViewmodelGameObject { get; private set; }

	public bool isShowingViewmodel { get; private set; }

	public bool isViewmodelAdsing { get; private set; }

	public bool IsOpen => parent.activeSelf;
}
