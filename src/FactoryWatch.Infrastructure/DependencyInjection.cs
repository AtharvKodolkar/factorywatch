using FactoryWatch.Application;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FactoryWatch.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<AppDbContext>(o => o.UseSqlite(connectionString));
        services.AddScoped<IReadingRepository, ReadingRepository>();
        services.AddSingleton<IReportGenerator, QuestPdfReportGenerator>();
        return services;
    }
}
