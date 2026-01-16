using Microsoft.Extensions.DependencyInjection;

namespace RehabCenter.API.Extensions;

public static class PrometheusServiceCollectionExtensions
{
	public static IServiceCollection AddPrometheusMetrics(this IServiceCollection services)
	{
		// MetricsService is already registered as hosted service in Program.cs.
		// This extension exists to keep DI registration backward-compatible.
		return services;
	}
}


