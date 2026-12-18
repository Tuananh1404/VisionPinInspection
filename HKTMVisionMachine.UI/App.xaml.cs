using System;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using HKTMVisionMachine.Application;
using HKTMVisionMachine.Application.Options;
using HKTMVisionMachine.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using HKTMVisionMachine.UI.Dialogs;
using HKTMVisionMachine.UI.State;
using HKTMVisionMachine.UI.ViewModels;

namespace HKTMVisionMachine.UI
{
    /// <summary>Composition root: noi duy nhat biet ca Application lan Infrastructure.</summary>
    public partial class App : System.Windows.Application
    {
        private ServiceProvider _serviceProvider;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            _serviceProvider = ConfigureServices().BuildServiceProvider();

            var splash = new SplashWindow();
            splash.Show();
            PumpAndWait(splash, "Loading configuration...", 25);
            PumpAndWait(splash, "Preparing services...", 50);
            PumpAndWait(splash, "Checking machine modules...", 75);
            PumpAndWait(splash, "Starting application...", 100);

            var mainWindow = _serviceProvider.GetRequiredService<MainWindow>();
            MainWindow = mainWindow;
            splash.Close();
            mainWindow.Show();
        }

        /// <summary>
        /// Tat PC/log off khi app dang mo: WPF khong goi Window.Closing, nen bao PLC (Alive/Ready = 0) tai day.
        /// </summary>
        protected override void OnSessionEnding(SessionEndingCancelEventArgs e)
        {
            ShutdownMachine();
            base.OnSessionEnding(e);
        }

        protected override void OnExit(ExitEventArgs e)
        {
            ShutdownMachine();

            if (_serviceProvider != null)
            {
                _serviceProvider.Dispose();
            }

            base.OnExit(e);
        }

        private void ShutdownMachine()
        {
            if (_serviceProvider == null)
            {
                return;
            }

            try
            {
                _serviceProvider.GetRequiredService<MainViewModel>().Shutdown();
            }
            catch (Exception)
            {
                // Dang thoat app: khong de loi chan viec dong
            }
        }

        private static void PumpAndWait(SplashWindow splash, string message, int progress)
        {
            splash.UpdateStatus(message, progress);
            Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.Render, new Action(delegate { }));
            Thread.Sleep(350);
        }

        private static ServiceCollection ConfigureServices()
        {
            string settingsPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "appsettings.json");
            IConfiguration configuration = new ConfigurationBuilder()
                .SetBasePath(AppDomain.CurrentDomain.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
                .Build();

            var services = new ServiceCollection();

            services.AddApplication(configuration.GetSection("PlcAddresses").Get<PlcSignalMap>());
            services.AddInfrastructure(configuration, settingsPath);

            // UI
            services.AddSingleton<IDialogService, DialogService>();
            services.AddSingleton<PageFactory>();
            services.AddSingleton<CurrentModelState>();
            services.AddSingleton<HomeViewModel>();
            services.AddSingleton<GmesViewModel>();
            services.AddSingleton<CycleViewModel>();
            services.AddSingleton<VisionProViewModel>();
            services.AddTransient<PlcViewModel>();
            services.AddTransient<VisionViewModel>();
            services.AddTransient<RobotViewModel>();
            services.AddTransient<ModelViewModel>();
            services.AddTransient<SettingsViewModel>();
            services.AddSingleton<MainViewModel>();
            services.AddTransient<MainWindow>();

            return services;
        }
    }
}
