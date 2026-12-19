using hassio_onedrive_backup;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Moq;
using onedrive_backup.Middleware;
using System.Net;

namespace test.onedrive_backup
{
	[TestClass]
	public class IncomingHassFirewallMiddlewareTests
	{
		private static async Task<(bool nextCalled, int statusCode)> Invoke(IPAddress? remoteIp, string environment = "Production")
		{
			bool nextCalled = false;
			var env = new Mock<IHostEnvironment>();
			env.SetupGet(e => e.EnvironmentName).Returns(environment);
			var middleware = new IncomingHassFirewallMiddleware(_ =>
			{
				nextCalled = true;
				return Task.CompletedTask;
			}, env.Object, new ConsoleLogger());

			var context = new DefaultHttpContext();
			context.Connection.RemoteIpAddress = remoteIp;
			context.Response.Body = new MemoryStream();
			await middleware.InvokeAsync(context);
			return (nextCalled, context.Response.StatusCode);
		}

		[TestMethod]
		public async Task BlocksNonIngressSource()
		{
			var (nextCalled, statusCode) = await Invoke(IPAddress.Parse("172.30.33.5"));
			Assert.IsFalse(nextCalled);
			Assert.AreEqual(StatusCodes.Status403Forbidden, statusCode);
		}

		[TestMethod]
		public async Task BlocksHassHostGateway()
		{
			var (nextCalled, statusCode) = await Invoke(IPAddress.Parse("172.30.32.1"));
			Assert.IsFalse(nextCalled);
			Assert.AreEqual(StatusCodes.Status403Forbidden, statusCode);
		}

		[TestMethod]
		public async Task BlocksNullSource()
		{
			var (nextCalled, statusCode) = await Invoke(null);
			Assert.IsFalse(nextCalled);
			Assert.AreEqual(StatusCodes.Status403Forbidden, statusCode);
		}

		[TestMethod]
		public async Task AllowsIngressSource()
		{
			var (nextCalled, statusCode) = await Invoke(IPAddress.Parse(IncomingHassFirewallMiddleware.AllowedIP));
			Assert.IsTrue(nextCalled);
			Assert.AreEqual(StatusCodes.Status200OK, statusCode);
		}

		[TestMethod]
		public async Task AllowsIngressSourceAsIPv4MappedIPv6()
		{
			var (nextCalled, _) = await Invoke(IPAddress.Parse(IncomingHassFirewallMiddleware.AllowedIP).MapToIPv6());
			Assert.IsTrue(nextCalled);
		}

		[TestMethod]
		public async Task DevelopmentEnvironmentIsNotFiltered()
		{
			var (nextCalled, _) = await Invoke(IPAddress.Parse("10.0.0.5"), Environments.Development);
			Assert.IsTrue(nextCalled);
		}
	}
}
