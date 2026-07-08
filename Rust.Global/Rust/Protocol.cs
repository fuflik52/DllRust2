namespace Rust;

public static class Protocol
{
	public const int network = 2627;

	public const int save = 285;

	public const int report = 1;

	public const int persistance = 14;

	public const int analytics_db = 1;

	public const int ping = 1;

	public static string printable => 2627 + "." + 285 + "." + 1;
}
