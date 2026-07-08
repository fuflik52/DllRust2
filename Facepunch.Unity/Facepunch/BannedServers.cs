using System;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Newtonsoft.Json;
using UnityEngine;

namespace Facepunch;

public static class BannedServers
{
	private const string BANNED_SERVEERS_URL = "https://api.facepunch.com/api/public/serverlist/banned";

	private static BanChecker banChecker = new BanChecker(Array.Empty<string>());

	private static string[] banned = Array.Empty<string>();

	private static HttpClient httpClient;

	public static string[] Banned
	{
		get
		{
			return banned;
		}
		set
		{
			banned = value ?? Array.Empty<string>();
			banChecker = new BanChecker(banned);
		}
	}

	public static async Task FetchBannedServers()
	{
		if (Banned.Length != 0)
		{
			return;
		}
		if (httpClient == null)
		{
			httpClient = new HttpClient();
		}
		HttpResponseMessage httpResponseMessage = await httpClient.GetAsync("https://api.facepunch.com/api/public/serverlist/banned");
		if (httpResponseMessage.StatusCode != HttpStatusCode.OK)
		{
			return;
		}
		try
		{
			Banned = JsonConvert.DeserializeObject<string[]>(await httpResponseMessage.Content.ReadAsStringAsync());
		}
		catch (Exception ex)
		{
			Debug.Log("Error fetching banned servers: " + ex);
		}
	}

	public static bool IsBannedServer(string ip)
	{
		if (banned.Length == 0)
		{
			return false;
		}
		using (TimeWarning.New("BannedServers.IsBannedServer"))
		{
			return banChecker.IsBanned(ip);
		}
	}
}
