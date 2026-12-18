using System;
using HKTMVisionMachine.Application.Abstractions;
using HKTMVisionMachine.Application.Interfaces;
using HKTMVisionMachine.Domain.Models;

namespace HKTMVisionMachine.Application.Services
{
    public class SettingsService : ISettingsService
    {
        private const string LogSource = "SETTINGS";

        private readonly ISettingsStore _store;
        private readonly IAppLogger _logger;

        public SettingsService(ISettingsStore store, IAppLogger logger)
        {
            _store = store;
            _logger = logger;
        }

        public StationSettings Load()
        {
            return _store.Load();
        }

        public OperationResult Save(StationSettings settings)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            string error = Validate(settings);
            if (error != null)
            {
                return OperationResult.Failure(error);
            }

            try
            {
                _store.Save(settings);
            }
            catch (Exception ex)
            {
                _logger.Error(LogSource, "Could not save settings: " + ex.Message);
                return OperationResult.Failure("Could not save settings: " + ex.Message);
            }

            _logger.Info(LogSource, "Settings saved");
            return OperationResult.Success("Settings saved. Reconnect devices to apply communication changes.");
        }

        private static string Validate(StationSettings settings)
        {
            if (!InRange(settings.PlcPort, 1, 65535))
            {
                return "PLC port must be between 1 and 65535.";
            }

            if (!InRange(settings.RobotPort, 1, 65535))
            {
                return "Robot port must be between 1 and 65535.";
            }

            if (!InRange(settings.CameraPort, 1, 65535))
            {
                return "Camera port must be between 1 and 65535.";
            }

            if (!InRange(settings.GmesPort, 1, 65535))
            {
                return "GMES port must be between 1 and 65535.";
            }

            if (!InRange(settings.TriggerTimeoutMilliseconds, 1, 600000))
            {
                return "Trigger timeout must be between 1 and 600000.";
            }

            return null;
        }

        private static bool InRange(int value, int minimum, int maximum)
        {
            return value >= minimum && value <= maximum;
        }
    }
}
