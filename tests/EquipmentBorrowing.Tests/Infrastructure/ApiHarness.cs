using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace EquipmentBorrowing.Tests.Infrastructure;

/// <summary>Real ASP.NET Core pipeline (routing, middleware, status mapping) over real PostgreSQL.</summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    private readonly Action<IServiceCollection>? _extraServices;

    public ApiFactory(Action<IServiceCollection>? extraServices = null) => _extraServices = extraServices;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureTestServices(services =>
        {
            // Only the clock is replaced; routing, validation, services and repositories are production code.
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(new FixedClock(TestData.D));
            _extraServices?.Invoke(services);
        });
    }
}

/// <summary>Shared once per run: migrates the disposable database and hosts the API.</summary>
public sealed class ApiHarness : IAsyncLifetime
{
    public Db Db { get; }
    public ApiFactory Factory { get; private set; } = null!;

    public ApiHarness()
    {
        var connectionString = TestEnvironment.RequireConnectionString();
        // The API reads its connection from this variable each time a DbContext is created.
        Environment.SetEnvironmentVariable("EQUIPMENTBORROWING_DB_CONNECTION", connectionString);
        Db = new Db(connectionString);
    }

    public Task InitializeAsync()
    {
        Db.Migrate();
        Factory = new ApiFactory();
        return Task.CompletedTask;
    }

    public Task DisposeAsync()
    {
        Factory.Dispose();
        return Task.CompletedTask;
    }
}

[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<ApiHarness>
{
    public const string Name = "Api";
}
