using System;
using System.Collections.Generic;
using System.Globalization;
using HKTMVisionMachine.Application.Abstractions;
using HKTMVisionMachine.Application.Interfaces;
using HKTMVisionMachine.Domain.Models;

namespace HKTMVisionMachine.Application.Services
{
    public class VisionJobService : IVisionJobService
    {
        private const string LogSource = "VPRO";

        private readonly IVisionJobEngine _engine;
        private readonly IAppLogger _logger;

        public VisionJobService(IVisionJobEngine engine, IAppLogger logger)
        {
            _engine = engine;
            _logger = logger;
        }

        public string JobPath
        {
            get { return _engine.JobPath; }
        }

        public string DefaultJobPath
        {
            get { return _engine.DefaultJobPath; }
        }

        public string DefaultImageFolder
        {
            get { return _engine.DefaultImageFolder; }
        }

        public OperationResult EnsureJob()
        {
            if (_engine.HasJob)
            {
                return OperationResult.Success("Job ready");
            }

            return _engine.DefaultJobExists ? LoadJob(_engine.DefaultJobPath) : CreatePinJob();
        }

        public OperationResult LoadJob(string path)
        {
            return Execute("Load job " + path, () => _engine.LoadJob(path));
        }

        public OperationResult CreatePinJob()
        {
            return Execute("Create pin check job", _engine.CreatePinJob);
        }

        public OperationResult SaveJob(string path)
        {
            return Execute("Save job " + path, () => _engine.SaveJob(path));
        }

        public IReadOnlyList<VisionJobValue> GetParameters()
        {
            return _engine.GetParameters();
        }

        public OperationResult SetParameter(string name, double value)
        {
            return Execute(
                "Set " + name + " = " + value.ToString(CultureInfo.InvariantCulture),
                () => _engine.SetParameter(name, value));
        }

        public VisionJobResult Run(string imagePath)
        {
            VisionJobResult result;
            try
            {
                result = _engine.Run(imagePath);
            }
            catch (Exception ex)
            {
                result = new VisionJobResult(false, ex.Message, new VisionJobValue[0], 0);
            }

            _logger.Info(LogSource, imagePath + ": " + (result.IsOk ? "OK" : "NG") + " - " + result.Message);
            return result;
        }

        public IReadOnlyList<string> ListImages(string folder)
        {
            return _engine.ListImages(folder);
        }

        public object GetEditorView()
        {
            return _engine.GetEditorView();
        }

        public object GetResultView()
        {
            return _engine.GetResultView();
        }

        private OperationResult Execute(string action, Action work)
        {
            try
            {
                work();
                _logger.Info(LogSource, action + ": done");
                return OperationResult.Success(action + ": done");
            }
            catch (Exception ex)
            {
                _logger.Error(LogSource, action + " failed: " + ex.Message);
                return OperationResult.Failure(action + " failed: " + ex.Message);
            }
        }
    }
}
