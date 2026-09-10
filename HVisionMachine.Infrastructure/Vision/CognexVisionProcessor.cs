using System;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using Cognex.VisionPro;
using Cognex.VisionPro.ToolBlock;
using HVisionMachine.Domain.Interfaces;
using HVisionMachine.Domain.Models;
using HVisionMachine.Infrastructure.Configuration;

namespace HVisionMachine.Infrastructure.Vision
{
    public class CognexVisionProcessor : IVisionProcessor
    {
        private readonly JsonAppSettingsService _appSettingsService;
        private CogToolBlock _toolBlock;
        private string _loadedJobPath;

        public CognexVisionProcessor(JsonAppSettingsService appSettingsService)
        {
            _appSettingsService = appSettingsService;
        }

        public Task<VisionResult> InspectAsync(Bitmap image)
        {
            return Task.Run(() =>
            {
                if (image == null)
                {
                    return VisionResult.Ng("Input image is empty", image);
                }

                string jobPath = GetVisionProJobPath();
                if (string.IsNullOrWhiteSpace(jobPath))
                {
                    return VisionResult.Ng("VisionPro job path is empty", image);
                }

                if (!File.Exists(jobPath))
                {
                    return VisionResult.Ng("VisionPro job file not found: " + jobPath, image);
                }

                try
                {
                    LoadToolBlockIfNeeded(jobPath);

                    var inputImage = new CogImage8Grey(image);
                    SetInputImage(inputImage);

                    _toolBlock.Run();

                    bool isOk = ReadInspectionResult();
                    return isOk
                        ? VisionResult.Ok("VisionPro inspection OK", image)
                        : VisionResult.Ng("VisionPro inspection NG", image);
                }
                catch (Exception ex)
                {
                    return VisionResult.Ng("VisionPro error: " + ex.Message, image);
                }
            });
        }

        private string GetVisionProJobPath()
        {
            var settings = _appSettingsService.Load();
            return settings.Vision == null ? null : settings.Vision.VisionProJobPath;
        }

        private void LoadToolBlockIfNeeded(string jobPath)
        {
            if (_toolBlock != null && string.Equals(_loadedJobPath, jobPath, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            object loadedObject = CogSerializer.LoadObjectFromFile(jobPath);
            _toolBlock = loadedObject as CogToolBlock;

            if (_toolBlock == null)
            {
                throw new InvalidOperationException("VisionPro job is not a CogToolBlock.");
            }

            _loadedJobPath = jobPath;
        }

        private void SetInputImage(ICogImage inputImage)
        {
            if (_toolBlock.Inputs.Contains("InputImage"))
            {
                _toolBlock.Inputs["InputImage"].Value = inputImage;
                return;
            }

            if (_toolBlock.Inputs.Count > 0)
            {
                _toolBlock.Inputs[0].Value = inputImage;
                return;
            }

            throw new InvalidOperationException("VisionPro ToolBlock has no input terminal.");
        }

        private bool ReadInspectionResult()
        {
            if (_toolBlock.Outputs.Contains("Result"))
            {
                return Convert.ToBoolean(_toolBlock.Outputs["Result"].Value);
            }

            if (_toolBlock.Outputs.Contains("OK"))
            {
                return Convert.ToBoolean(_toolBlock.Outputs["OK"].Value);
            }

            if (_toolBlock.Outputs.Contains("IsOk"))
            {
                return Convert.ToBoolean(_toolBlock.Outputs["IsOk"].Value);
            }

            return _toolBlock.RunStatus.Result == CogToolResultConstants.Accept;
        }
    }
}
