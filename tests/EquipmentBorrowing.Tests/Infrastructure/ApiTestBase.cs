using Xunit;

namespace EquipmentBorrowing.Tests.Infrastructure;

/// <summary>
/// Every test starts from a freshly reset S1-S4/E1-E7 fixture, so no test depends on another.
/// Derived classes must carry [Collection(ApiCollection.Name)].
/// </summary>
public abstract class ApiTestBase : IAsyncLifetime
{
    protected ApiHarness Harness { get; }
    protected Db Db => Harness.Db;
    protected TestApi Api { get; private set; } = null!;
    protected FixtureIds Ids { get; private set; } = null!;
    protected static DateOnly D => TestData.D;

    protected ApiTestBase(ApiHarness harness) => Harness = harness;

    public virtual async Task InitializeAsync()
    {
        await Db.ResetAndSeedAsync();
        Api = new TestApi(Harness.Factory.CreateClient());
        Ids = await FixtureIds.LoadAsync(Api);
    }

    public virtual Task DisposeAsync() => Task.CompletedTask;
}
