using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading.Tasks;
using HVisionMachine.Domain.Enums;
using HVisionMachine.Domain.Interfaces;
using HVisionMachine.Infrastructure.Configuration;
using MvCameraControl;

namespace HVisionMachine.Infrastructure.Vision
{
    public class HikCameraClient : IVisionClient
    {
        private readonly JsonAppSettingsService _appSettingsService;
        private IDevice _device;

        public ConnectionStatus Status { get; private set; }

        public HikCameraClient(JsonAppSettingsService appSettingsService)
        {
            _appSettingsService = appSettingsService;
            Status = ConnectionStatus.Disconnected;
        }

        public Task<bool> ConnectAsync()
        {
            return Task.Run(() =>
            {
                try
                {
                    Disconnect();
                    Status = ConnectionStatus.Connecting;

                    var settings = _appSettingsService.Load();
                    var visionConfig = settings.Vision;

                    if (visionConfig == null || string.IsNullOrWhiteSpace(visionConfig.CameraIpAddress))
                    {
                        _device = CreateFirstAvailableDevice();
                    }
                    else
                    {
                        string networkInterfaceIp = visionConfig.NetworkInterfaceIp ?? string.Empty;
                        _device = DeviceFactory.CreateDeviceByIp(visionConfig.CameraIpAddress, networkInterfaceIp);
                    }

                    int openResult = _device.Open();
                    if (openResult != 0)
                    {
                        _device = null;
                        Status = ConnectionStatus.Error;
                        return false;
                    }

                    int grabResult = _device.StreamGrabber.StartGrabbing();
                    if (grabResult != 0)
                    {
                        _device.Close();
                        _device = null;
                        Status = ConnectionStatus.Error;
                        return false;
                    }

                    Status = ConnectionStatus.Connected;
                    return true;
                }
                catch
                {
                    if (_device != null)
                    {
                        _device.Close();
                        _device = null;
                    }

                    Status = ConnectionStatus.Error;
                    return false;
                }
            });
        }

        public void Disconnect()
        {
            if (_device == null)
            {
                Status = ConnectionStatus.Disconnected;
                return;
            }

            _device.StreamGrabber.StopGrabbing();
            _device.Close();
            _device = null;
            Status = ConnectionStatus.Disconnected;
        }

        public Task<bool> GrabAsync()
        {
            return Task.Run(() =>
            {
                Bitmap bitmap = TryGetFrameBitmap();
                if (bitmap == null)
                {
                    return false;
                }

                bitmap.Dispose();
                return true;
            });
        }

        public Task<Bitmap> GrabImageAsync()
        {
            return Task.Run(() =>
            {
                return TryGetFrameBitmap();
            });
        }

        private IDevice CreateFirstAvailableDevice()
        {
            var devices = new List<IDeviceInfo>();
            int enumResult = DeviceEnumerator.EnumDevices(
                DeviceTLayerType.MvGigEDevice | DeviceTLayerType.MvUsbDevice,
                out devices);

            if (enumResult != 0 || devices.Count == 0)
            {
                throw new InvalidOperationException("No HIK camera found.");
            }

            return DeviceFactory.CreateDevice(devices[0]);
        }

        private Bitmap TryGetFrameBitmap()
        {
            if (_device == null || Status != ConnectionStatus.Connected)
            {
                return null;
            }

            IFrameOut frame = null;

            try
            {
                int grabResult = _device.StreamGrabber.GetImageBuffer(1000, out frame);
                if (grabResult != 0 || frame == null || frame.Image == null)
                {
                    return null;
                }

                return frame.Image.ToBitmap();
            }
            finally
            {
                if (frame != null)
                {
                    _device.StreamGrabber.FreeImageBuffer(frame);
                }
            }
        }
    }
}
