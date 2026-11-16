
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

        // Apply pending PostgreSQL migrations and initialize seed data.
        using (var scope = Services.CreateScope())
        {
            var db = scope.ServiceProvider
                .GetRequiredService<EquipmentBorrowingDbContext>();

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
        // PostgreSQL database configuration through Npgsql.
        services.AddDbContext<EquipmentBorrowingDbContext>(options =>
            options.UseNpgsql(DatabaseConnection.ConnectionString));

        // Repository registrations.
        services.AddScoped<IStudentRepository, EfStudentRepository>();
        services.AddScoped<IEquipmentRepository, EfEquipmentRepository>();
        services.AddScoped<IBorrowingRepository, EfBorrowingRepository>();
        services.AddScoped<BorrowingQueries>();

        // Application services.
        services.AddTransient<BorrowEquipmentService>();
        services.AddTransient<ReturnEquipmentService>();
        services.AddTransient<RegisterStudentService>();

        // ViewModels.
        services.AddTransient<EquipmentViewModel>();
        services.AddTransient<BorrowingsViewModel>();
        services.AddTransient<StudentsViewModel>();

        services.AddSingleton<MainWindowViewModel>();
    }
}
