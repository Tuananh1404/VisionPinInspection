using System.Collections.Generic;
using HKTMVisionMachine.Domain.Models;

namespace HKTMVisionMachine.Application.Interfaces
{
    /// <summary>Mo, sua, luu va chay job xu ly anh tren anh co san (chua can camera).</summary>
    public interface IVisionJobService
    {
        /// <summary>File job dang mo; null = job moi chua luu.</summary>
        string JobPath { get; }

        string DefaultJobPath { get; }
        string DefaultImageFolder { get; }

        /// <summary>Lan dau: mo file job mac dinh, chua co file thi tao job check pin moi.</summary>
        OperationResult EnsureJob();

        OperationResult LoadJob(string path);
        OperationResult CreatePinJob();
        OperationResult SaveJob(string path);

        IReadOnlyList<VisionJobValue> GetParameters();
        OperationResult SetParameter(string name, double value);

        VisionJobResult Run(string imagePath);
        IReadOnlyList<string> ListImages(string folder);

        object GetEditorView();
        object GetResultView();
    }
}
