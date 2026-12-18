using System.Collections.Generic;
using HKTMVisionMachine.Domain.Models;

namespace HKTMVisionMachine.Application.Abstractions
{
    /// <summary>
    /// Bo xu ly anh chay file job (.vpp). Infrastructure cai dat bang Cognex VisionPro.
    /// Goi tu UI thread: khung sua tool gan truc tiep voi job dang chay.
    /// </summary>
    public interface IVisionJobEngine
    {
        bool HasJob { get; }

        /// <summary>File job dang mo; null = job moi chua luu.</summary>
        string JobPath { get; }

        /// <summary>File job mac dinh trong cau hinh.</summary>
        string DefaultJobPath { get; }

        bool DefaultJobExists { get; }

        /// <summary>Thu muc anh mac dinh trong cau hinh.</summary>
        string DefaultImageFolder { get; }

        void LoadJob(string path);
        void CreatePinJob();
        void SaveJob(string path);

        /// <summary>Cac tham so dang so cua job (vd. ExpectedPinCount).</summary>
        IReadOnlyList<VisionJobValue> GetParameters();
        void SetParameter(string name, double value);

        VisionJobResult Run(string imagePath);
        IReadOnlyList<string> ListImages(string folder);

        /// <summary>Control WinForms sua tool truc tiep; kieu object de Application khong phu thuoc UI.</summary>
        object GetEditorView();

        /// <summary>Control WinForms hien anh va ket qua ve tren anh.</summary>
        object GetResultView();
    }
}
