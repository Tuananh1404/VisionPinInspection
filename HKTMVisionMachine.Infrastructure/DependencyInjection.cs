using System;
using System.IO;
using HKTMVisionMachine.Application.Abstractions;
using HKTMVisionMachine.Infrastructure.Configuration;
using HKTMVisionMachine.Infrastructure.Gmes;
using HKTMVisionMachine.Infrastructure.Logging;
using HKTMVisionMachine.Infrastructure.Persistence;
using HKTMVisionMachine.Infrastructure.Plc;
using HKTMVisionMachine.Infrastructure.Robot;
using HKTMVisionMachine.Infrastructure.Vision;
using HKTMVisionMachine.Infrastructure.VisionPro;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace HKTMVisionMachine.Infrastructure
{
    public static class DependencyInjection
    {
        /// <summary>
        /// Dang ky cai dat phan cung, log va luu cau hinh cho cac port cua Application.
        /// </summary>
        /// <param name="settingsFilePath">Duong dan appsettings.json ma trang Settings ghi vao.</param>
        public static IServiceCollection AddInfrastructure(
            this IServiceCollection services,
            IConfiguration configuration,
            string settingsFilePath)
        {
            services.AddSingleton(Bind<StationInfoOptions>(configuration, "System"));
            services.AddSingleton(Bind<MxComponentOptions>(configuration, "Plc"));
            services.AddSingleton(Bind<RobotOptions>(configuration, "Robot"));
            services.AddSingleton(Bind<KeyenceOptions>(configuration, "Vision"));
            services.AddSingleton(Bind<VisionProOptions>(configuration, "VisionPro"));
            services.AddSingleton(Bind<GmesOptions>(configuration, "Gmes"));

            services.AddSingleton<IAppLogger, FileAppLogger>();
            services.AddSingleton<IPlcGateway, MxComponentPlcGateway>();
            services.AddSingleton<IVisionSensor, KeyenceVisionSensor>();
            services.AddSingleton<IVisionJobEngine, VisionProJobEngine>();
            services.AddSingleton<IRobotGateway, InnovanRobotGateway>();
            services.AddSingleton<IGmesGateway, TcpGmesGateway>();
            services.AddSingleton<ISettingsStore>(provider => new JsonSettingsStore(
                settingsFilePath ?? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "appsettings.json"),
                provider.GetRequiredService<StationInfoOptions>(),
                provider.GetRequiredService<MxComponentOptions>(),
                provider.GetRequiredService<RobotOptions>(),
                provider.GetRequiredService<KeyenceOptions>(),
                provider.GetRequiredService<GmesOptions>()));

            return services;
        }

        private static T Bind<T>(IConfiguration configuration, string section) where T : class, new()
        {
            return configuration.GetSection(section).Get<T>() ?? new T();
        }
    }
}
