using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using EquipmentBorrowing.Application.Interfaces;
using EquipmentBorrowing.Application.Services;
using EquipmentBorrowing.Desktop.ViewModels;
using EquipmentBorrowing.Infrastructure.Persistence;
using EquipmentBorrowing.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System;

namespace EquipmentBorrowing.Desktop;

public partial class App : Avalonia.Application
{
    /// <summary>
    /// The single composition root for the whole desktop application.
    /// Every repository, application service, and ViewModel is registered
    /// here exactly once, and dependencies are resolved through
    /// constructor injection from this point on.
    /// </summary>
    public static IServiceProvider Services { get; private set; } = null!;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        var services = new ServiceCollection();
        ConfigureServices(services);
        Services = services.BuildServiceProvider();

        // Apply any pending migrations and seed initial data (only if the
        // tables are empty). This runs once at startup and never wipes the database.
        using (var scope = Services.CreateScope())
        {
            // ADDED: keep the context in a variable so the SQL inspector can reuse it
            var db = scope.ServiceProvider.GetRequiredService<EquipmentBorrowingDbContext>();
            DatabaseInitializer.Initialize(db);
            SqlInspector.WriteGeneratedSql(db);
        }

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow
            {
                DataContext = Services.GetRequiredService<MainWindowViewModel>()
            };
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static void ConfigureServices(IServiceCollection services)
    {
        // Infrastructure now uses SQLite through EF Core instead of
        // in-memory lists. The interfaces are the same, so the application
        // services and ViewModels do not change.
        services.AddDbContext<EquipmentBorrowingDbContext>(options =>
            options.UseSqlite(DatabasePaths.ConnectionString));

        services.AddScoped<IStudentRepository, EfStudentRepository>();
        services.AddScoped<IEquipmentRepository, EfEquipmentRepository>();
        services.AddScoped<IBorrowingRepository, EfBorrowingRepository>();
        services.AddScoped<BorrowingQueries>();

        // Application services - stateless, so Transient is fine.
        services.AddTransient<BorrowEquipmentService>();
        services.AddTransient<ReturnEquipmentService>();

        // ViewModels
        services.AddTransient<EquipmentViewModel>();
        services.AddTransient<BorrowingsViewModel>();
        services.AddSingleton<MainWindowViewModel>();
    }
}