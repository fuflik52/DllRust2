using Newtonsoft.Json;

namespace Facepunch;

[JsonModel]
public class Hello
{
	[JsonProperty("notifications")]
	public AccountNotice[] Notices { get; set; }

	[JsonProperty("loc")]
	public string Country { get; set; }

	[JsonProperty("lo")]
	public float Longitude { get; set; }

	[JsonProperty("la")]
	public float Latitude { get; set; }

	[JsonProperty("con")]
	public string Continent { get; set; }
}
