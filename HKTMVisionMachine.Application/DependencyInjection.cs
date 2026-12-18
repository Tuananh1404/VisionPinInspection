using System;
using HKTMVisionMachine.Application.Interfaces;
using HKTMVisionMachine.Application.Options;
using HKTMVisionMachine.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace HKTMVisionMachine.Application
{
    public static class DependencyInjection
    {
        /// <summary>Dang ky cac service cua Application. Port (IPlcGateway, IVisionSensor...) do Infrastructure dang ky.</summary>
        public static IServiceCollection AddApplication(this IServiceCollection services, PlcSignalMap plcSignals)
        {
            if (plcSignals == null)
            {
                throw new ArgumentNullException(nameof(plcSignals), "PlcAddresses section is missing in appsettings.json.");
            }

            services.AddSingleton(plcSignals);
            services.AddSingleton<IVisionService, VisionService>();
            services.AddSingleton<IVisionJobService, VisionJobService>();
            services.AddSingleton<IAutoRunService, AutoRunService>();
            services.AddSingleton<IMachineService, MachineService>();
            services.AddSingleton<IRobotService, RobotService>();
            services.AddSingleton<IPlcDiagnosticsService, PlcDiagnosticsService>();
            services.AddSingleton<ISettingsService, SettingsService>();
            services.AddSingleton<IGmesService, GmesService>();
            return services;
        }
    }
}
