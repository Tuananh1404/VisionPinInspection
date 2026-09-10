using System;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using HVisionMachine.Application.Interfaces;
using HVisionMachine.Application.Services;
using HVisionMachine.Domain.Interfaces;
using HVisionMachine.Infrastructure.Configuration;
using HVisionMachine.Infrastructure.Plc;
using HVisionMachine.Infrastructure.Robot;
using HVisionMachine.Infrastructure.Vision;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace VisionMachine.UI
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            var services = ConfigureServices();

            using (var serviceProvider = services.BuildServiceProvider())
            {
                ShowSplash();
                Application.Run(serviceProvider.GetRequiredService<MainForm>());
            }
        }

        private static void ShowSplash()
        {
            using (var splash = new SplashForm())
            {
                splash.Show();

                splash.UpdateStatus("Loading configuration...", 25);
                Thread.Sleep(350);

                splash.UpdateStatus("Preparing services...", 50);
                Thread.Sleep(350);

                splash.UpdateStatus("Checking machine modules...", 75);
                Thread.Sleep(350);

                splash.UpdateStatus("Starting application...", 100);
                Thread.Sleep(350);

                splash.Close();
            }
        }

        private static ServiceCollection ConfigureServices()
        {
            var appSettingsPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "appsettings.json");

            var configuration = new ConfigurationBuilder()
                .SetBasePath(AppDomain.CurrentDomain.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                .Build();

            var services = new ServiceCollection();

            services.AddSingleton<IConfiguration>(configuration);
            services.AddSingleton<IPlcClient, MitsubishiMcProtocolClient>();
            services.AddSingleton<IMachineService, MachineService>();
            services.AddSingleton<IAutoRunService, AutoRunService>();
            services.AddSingleton(new JsonAppSettingsService(appSettingsPath));
            services.AddSingleton<IVisionClient, HikCameraClient>();
            services.AddSingleton<IVisionProcessor, CognexVisionProcessor>();
            services.AddSingleton<IVisionService, VisionService>();
            services.AddSingleton<IRobotClient, InnovanRobotClient>();
            services.AddSingleton<IRobotService, RobotService>();
            services.AddTransient<MainForm>();

            return services;
        }
    }
}
