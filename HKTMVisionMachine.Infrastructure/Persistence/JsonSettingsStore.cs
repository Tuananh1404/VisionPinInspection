using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using HKTMVisionMachine.Application.Abstractions;
using HKTMVisionMachine.Domain.Models;
using HKTMVisionMachine.Infrastructure.Configuration;
using HKTMVisionMachine.Infrastructure.Gmes;
using HKTMVisionMachine.Infrastructure.Plc;
using HKTMVisionMachine.Infrastructure.Robot;
using HKTMVisionMachine.Infrastructure.Vision;

namespace HKTMVisionMachine.Infrastructure.Persistence
{
    /// <summary>
    /// Doc/ghi cau hinh tram vao appsettings.json trong thu muc chay (ban copy trong bin), va cap nhat
    /// cac options dang dung de lan ket noi sau dung gia tri moi.
    /// </summary>
    public sealed class JsonSettingsStore : ISettingsStore
    {
        private readonly string _path;
        private readonly StationInfoOptions _station;
        private readonly MxComponentOptions _plc;
        private readonly RobotOptions _robot;
        private readonly KeyenceOptions _vision;
        private readonly GmesOptions _gmes;

        public JsonSettingsStore(
            string path,
            StationInfoOptions station,
            MxComponentOptions plc,
            RobotOptions robot,
            KeyenceOptions vision,
            GmesOptions gmes)
        {
            _path = path;
            _station = station;
            _plc = plc;
            _robot = robot;
            _vision = vision;
            _gmes = gmes;
        }

        public StationSettings Load()
        {
            return new StationSettings
            {
                MachineName = _station.MachineName ?? string.Empty,
                ModelName = _station.ModelName ?? string.Empty,
                LineNumber = _station.LineNumber ?? string.Empty,
                ImagePath = _station.ImagePath ?? string.Empty,
                LogPath = _station.LogPath ?? string.Empty,
                PlcIpAddress = _plc.IpAddress ?? string.Empty,
                PlcPort = _plc.Port,
                RobotIpAddress = _robot.IpAddress ?? string.Empty,
                RobotPort = _robot.Port,
                CameraIpAddress = _vision.CameraIpAddress ?? string.Empty,
                CameraPort = _vision.CameraPort,
                NetworkInterfaceIp = _vision.NetworkInterfaceIp ?? string.Empty,
                TriggerTimeoutMilliseconds = _vision.TriggerTimeoutMilliseconds,
                CameraName = _vision.CameraName ?? string.Empty,
                GmesHost = _gmes.HostMes ?? string.Empty,
                GmesPort = _gmes.PortMes,
                UseGmes = _gmes.UseGmes
            };
        }

        public void Save(StationSettings settings)
        {
            if (!File.Exists(_path))
            {
                throw new FileNotFoundException("appsettings.json was not found.", _path);
            }

            var root = JsonNode.Parse(File.ReadAllText(_path)) as JsonObject;
            if (root == null)
            {
                throw new InvalidOperationException("appsettings.json does not contain a JSON object.");
            }

            var system = GetSection(root, "System");
            system["MachineName"] = settings.MachineName;
            system["ModelName"] = settings.ModelName;
            system["LineNumber"] = settings.LineNumber;
            system["ImagePath"] = settings.ImagePath;
            system["LogPath"] = settings.LogPath;

            var plc = GetSection(root, "Plc");
            plc["IpAddress"] = settings.PlcIpAddress;
            plc["Port"] = settings.PlcPort;

            var robot = GetSection(root, "Robot");
            robot["IpAddress"] = settings.RobotIpAddress;
            robot["Port"] = settings.RobotPort;

            var vision = GetSection(root, "Vision");
            vision["CameraIpAddress"] = settings.CameraIpAddress;
            vision["CameraPort"] = settings.CameraPort;
            vision["NetworkInterfaceIp"] = settings.NetworkInterfaceIp;
            vision["TriggerTimeoutMilliseconds"] = settings.TriggerTimeoutMilliseconds;
            vision["CameraName"] = settings.CameraName;

            var gmes = GetSection(root, "Gmes");
            gmes["HostMes"] = settings.GmesHost;
            gmes["PortMes"] = settings.GmesPort;
            gmes["UseGmes"] = settings.UseGmes;

            File.WriteAllText(_path, root.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
            ApplyRuntime(settings);
        }

        private void ApplyRuntime(StationSettings settings)
        {
            _station.MachineName = settings.MachineName;
            _station.ModelName = settings.ModelName;
            _station.LineNumber = settings.LineNumber;
            _station.ImagePath = settings.ImagePath;
            _station.LogPath = settings.LogPath;
            _plc.IpAddress = settings.PlcIpAddress;
            _plc.Port = settings.PlcPort;
            _robot.IpAddress = settings.RobotIpAddress;
            _robot.Port = settings.RobotPort;
            _vision.CameraIpAddress = settings.CameraIpAddress;
            _vision.CameraPort = settings.CameraPort;
            _vision.NetworkInterfaceIp = settings.NetworkInterfaceIp;
            _vision.TriggerTimeoutMilliseconds = settings.TriggerTimeoutMilliseconds;
            _vision.CameraName = settings.CameraName;
            _gmes.HostMes = settings.GmesHost;
            _gmes.PortMes = settings.GmesPort;
            _gmes.UseGmes = settings.UseGmes;
        }

        private static JsonObject GetSection(JsonObject root, string name)
        {
            var section = root[name] as JsonObject;
            if (section == null)
            {
                section = new JsonObject();
                root[name] = section;
            }

            return section;
        }
    }
}
