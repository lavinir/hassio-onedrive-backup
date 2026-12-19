using hassio_onedrive_backup;
using System.Net;

namespace onedrive_backup.Middleware
{
	/// <summary>
	/// Only allows requests coming from the Home Assistant Ingress proxy. The add-on has no authentication of its own
	/// and relies on Ingress (Home Assistant login) for access control, so any other source must be rejected.
	/// </summary>
	public class IncomingHassFirewallMiddleware
	{
		public const string AllowedIP = "172.30.32.2";

		private readonly RequestDelegate _next;
		private readonly IHostEnvironment _env;
		private readonly ConsoleLogger _logger;

		public IncomingHassFirewallMiddleware(RequestDelegate next, IHostEnvironment env, ConsoleLogger logger)
		{
			_next = next;
			_env = env;
			_logger = logger;
		}

		public async Task InvokeAsync(HttpContext context)
		{
			if (_env.IsDevelopment() == false && IsAllowedSource(context.Connection.RemoteIpAddress) == false)
			{
				_logger.LogError($"Blocked request from unauthorized source IP : {context.Connection.RemoteIpAddress?.MapToIPv4().ToString() ?? "unknown"}");
				context.Response.StatusCode = StatusCodes.Status403Forbidden;
				await context.Response.WriteAsync("Forbidden");
				return;
			}

			await _next(context);
		}

		public static bool IsAllowedSource(IPAddress? remoteIp)
		{
			if (remoteIp == null)
			{
				return false;
			}

			return remoteIp.MapToIPv4().ToString().Equals(AllowedIP, StringComparison.OrdinalIgnoreCase);
		}
	}
}
