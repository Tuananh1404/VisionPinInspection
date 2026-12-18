using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using Cognex.VisionPro;
using Cognex.VisionPro.QuickBuild;
using Cognex.VisionPro.ToolBlock;
using Cognex.VisionPro.ToolGroup;
using HKTMVisionMachine.Application.Abstractions;
using HKTMVisionMachine.Domain.Models;

namespace HKTMVisionMachine.Infrastructure.VisionPro
{
    /// <summary>
    /// Chay job Cognex VisionPro trong app. Mo duoc file .vpp chua CogToolBlock, CogJob hoac CogJobManager
    /// (job QuickBuild: dung ToolBlock dau tien ben trong). Luu lai dung kieu da mo de QuickBuild van mo duoc.
    /// Quy uoc ket qua: moi output kieu bool la mot dieu kien OK/NG, output so chi de hien thi.
    /// </summary>
    public sealed class VisionProJobEngine : IVisionJobEngine, IDisposable
    {
        private static readonly string[] ImageExtensions = { ".bmp", ".jpg", ".jpeg", ".png", ".tif", ".tiff" };

        private readonly VisionProOptions _options;

        // Doi tuong goc trong file .vpp (ToolBlock hoac job chua ToolBlock); luu file thi luu doi tuong nay
        private object _root;
        private CogToolBlock _block;
        private CogToolBlockEditV2 _editor;
        private CogRecordDisplay _display;
        private bool _settingSubject;

        // Ket qua gan nhat, giu lai de hien khi khung anh duoc gan len man hinh
        private ICogRecord _lastRecord;
        private ICogImage _lastImage;

        public VisionProJobEngine(VisionProOptions options)
        {
            _options = options;
        }

        public bool HasJob
        {
            get { return _block != null; }
        }

        public string JobPath { get; private set; }

        public string DefaultJobPath
        {
            get { return FullPath(_options.JobFile, @"Jobs\PinCheck.vpp"); }
        }

        public bool DefaultJobExists
        {
            get { return File.Exists(DefaultJobPath); }
        }

        public string DefaultImageFolder
        {
            get { return FullPath(_options.ImageFolder, "Images"); }
        }

        public void LoadJob(string path)
        {
            object root = CogSerializer.LoadObjectFromFile(path);
            CogToolBlock block = FindToolBlock(root);
            if (block == null)
            {
                ShutdownJob(root);
                throw new InvalidOperationException(
                    "No CogToolBlock found in this file. In QuickBuild, put the tools inside a CogToolBlock first.");
            }

            SetJob(root, block, path);
        }

        public void CreatePinJob()
        {
            CogToolBlock block = PinJobTemplate.Create();
            SetJob(block, block, null);
        }

        /// <summary>Luu khong kem anh va ket qua de file nho. Ghi file tam truoc, loi giua chung khong lam hong job cu.</summary>
        public void SaveJob(string path)
        {
            RequireJob();
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
            string temp = path + ".tmp";
            CogSerializer.SaveObjectToFile(
                _root,
                temp,
                typeof(System.Runtime.Serialization.Formatters.Binary.BinaryFormatter),
                CogSerializationOptionsConstants.Minimum);

            if (File.Exists(path))
            {
                File.Replace(temp, path, null);
            }
            else
            {
                File.Move(temp, path);
            }

            JobPath = path;
        }

        public IReadOnlyList<VisionJobValue> GetParameters()
        {
            return _block == null ? new List<VisionJobValue>() : ReadNumbers(_block.Inputs);
        }

        public void SetParameter(string name, double value)
        {
            RequireJob();
            CogToolBlockTerminal input = _block.Inputs[name];
            object converted = Convert.ChangeType(value, input.ValueType);
            if (input.ValueType == typeof(int) && (int)converted != value)
            {
                throw new ArgumentException(name + " must be a whole number.");
            }

            input.Value = converted;
        }

        public VisionJobResult Run(string imagePath)
        {
            RequireJob();
            CogToolBlockTerminal imageInput = _block.Inputs.Cast<CogToolBlockTerminal>()
                .FirstOrDefault(x => typeof(ICogImage).IsAssignableFrom(x.ValueType));
            if (imageInput == null)
            {
                throw new InvalidOperationException("The ToolBlock has no image input.");
            }

            // Xoa anh cu truoc: anh moi doc loi thi khong hien anh cua lan truoc
            _lastImage = null;
            _lastRecord = null;
            ShowLastResult();
            imageInput.Value = ReadImage(imagePath, imageInput.ValueType);

            // Xoa ket luan cu: tool/script khong chay thi ket qua la NG, khong phai OK cua lan truoc
            foreach (CogToolBlockTerminal output in _block.Outputs)
            {
                if (output.ValueType == typeof(bool))
                {
                    output.Value = false;
                }
            }

            var watch = Stopwatch.StartNew();
            _block.Run();
            watch.Stop();
            _lastImage = (ICogImage)imageInput.Value;
            _lastRecord = FindImageRecord(_block.CreateLastRunRecord());
            ShowLastResult();

            double elapsed = watch.Elapsed.TotalMilliseconds;
            List<VisionJobValue> outputs = ReadOutputs();
            if (_block.RunStatus.Result != CogToolResultConstants.Accept)
            {
                return new VisionJobResult(
                    false,
                    "Job " + _block.RunStatus.Result + ": " + _block.RunStatus.Message,
                    outputs,
                    elapsed);
            }

            List<VisionJobValue> checks = outputs.Where(x => x.IsOk.HasValue).ToList();
            if (checks.Count == 0)
            {
                // khong co dieu kien nao thi khong duoc coi la OK
                return new VisionJobResult(false, "The job has no bool output to judge OK/NG", outputs, elapsed);
            }

            string failed = string.Join(", ", checks.Where(x => x.IsOk == false).Select(x => x.Name));
            return new VisionJobResult(
                failed.Length == 0,
                failed.Length == 0 ? "All checks OK" : "Failed: " + failed,
                outputs,
                elapsed);
        }

        public IReadOnlyList<string> ListImages(string folder)
        {
            if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
            {
                return new List<string>();
            }

            return Directory.EnumerateFiles(folder)
                .Where(x => ImageExtensions.Contains(Path.GetExtension(x).ToLowerInvariant()))
                .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        public object GetEditorView()
        {
            if (_editor == null)
            {
                _editor = new CogToolBlockEditV2();
                _editor.SubjectChanged += Editor_SubjectChanged;
                SetEditorSubject();
            }

            return _editor;
        }

        public object GetResultView()
        {
            if (_display == null)
            {
                // CogRecordDisplay la ActiveX: chi dat anh duoc sau khi control da co handle
                _display = new CogRecordDisplay();
                _display.HandleCreated += (s, e) => _display.BeginInvoke(new Action(ShowLastResult));
            }

            return _display;
        }

        public void Dispose()
        {
            if (_editor != null)
            {
                _editor.SubjectChanged -= Editor_SubjectChanged;
                _editor.Dispose();
                _editor = null;
            }

            if (_display != null)
            {
                _display.Dispose();
                _display = null;
            }

            ShutdownJob(_root);
            _root = null;
            _block = null;
        }

        private void SetJob(object root, CogToolBlock block, string path)
        {
            object oldRoot = _root;
            _root = root;
            _block = block;
            JobPath = path;
            SetEditorSubject();
            _lastRecord = null;
            _lastImage = null;
            ShowLastResult();
            ShutdownJob(oldRoot);
        }

        private void SetEditorSubject()
        {
            if (_editor == null)
            {
                return;
            }

            _settingSubject = true;
            try
            {
                _editor.Subject = _block;
            }
            finally
            {
                _settingSubject = false;
            }
        }

        /// <summary>Nguoi dung mo/tao job khac bang nut cua chinh khung sua: chay va luu theo job do, coi nhu chua luu.</summary>
        private void Editor_SubjectChanged(object sender, EventArgs e)
        {
            if (_settingSubject || _editor.Subject == null || ReferenceEquals(_editor.Subject, _block))
            {
                return;
            }

            object oldRoot = _root;
            _block = _editor.Subject;
            _root = _block;
            JobPath = null;
            ShutdownJob(oldRoot);
        }

        private static CogToolBlock FindToolBlock(object item)
        {
            var block = item as CogToolBlock;
            if (block != null)
            {
                return block;
            }

            var manager = item as CogJobManager;
            if (manager != null)
            {
                return Enumerable.Range(0, manager.JobCount)
                    .Select(i => FindToolBlock(manager.Job(i)))
                    .FirstOrDefault(x => x != null);
            }

            var job = item as CogJob;
            if (job != null)
            {
                return FindToolBlock(job.VisionTool);
            }

            var group = item as CogToolGroup;
            return group == null
                ? null
                : group.Tools.Cast<ICogTool>().Select(FindToolBlock).FirstOrDefault(x => x != null);
        }

        private static void ShutdownJob(object root)
        {
            var manager = root as CogJobManager;
            if (manager != null)
            {
                manager.Shutdown();
                return;
            }

            var job = root as CogJob;
            if (job != null)
            {
                job.Shutdown();
            }
        }

        private static ICogImage ReadImage(string path, Type inputType)
        {
            using (var bitmap = new Bitmap(path))
            {
                if (inputType.IsAssignableFrom(typeof(CogImage8Grey)))
                {
                    return new CogImage8Grey(bitmap);
                }

                if (inputType.IsAssignableFrom(typeof(CogImage24PlanarColor)))
                {
                    return new CogImage24PlanarColor(bitmap);
                }
            }

            throw new NotSupportedException("Image input type " + inputType.Name + " is not supported.");
        }

        /// <summary>Ban ghi anh co nhieu hinh ve nhat; null neu job khong co.</summary>
        private static ICogRecord FindImageRecord(ICogRecord last)
        {
            return last == null
                ? null
                : last.SubRecords.Cast<ICogRecord>()
                    .Where(x => x.Content is ICogImage)
                    .OrderByDescending(x => x.SubRecords.Count)
                    .FirstOrDefault();
        }

        private void ShowLastResult()
        {
            if (_display == null || !_display.IsHandleCreated)
            {
                return;
            }

            _display.Record = _lastRecord;
            if (_lastRecord == null)
            {
                _display.Image = _lastImage;
            }

            if (_display.Image != null)
            {
                _display.Fit(true);
            }
        }
        private List<VisionJobValue> ReadOutputs()
        {
            List<VisionJobValue> values = ReadNumbers(_block.Outputs);
            foreach (CogToolBlockTerminal output in _block.Outputs)
            {
                if (output.ValueType == typeof(bool))
                {
                    bool ok = output.Value is bool && (bool)output.Value;
                    values.Add(new VisionJobValue(output.Name, ok ? 1 : 0, ok));
                }
            }

            return values;
        }

        private static List<VisionJobValue> ReadNumbers(CogToolBlockTerminalCollection terminals)
        {
            var values = new List<VisionJobValue>();
            foreach (CogToolBlockTerminal terminal in terminals)
            {
                if (terminal.Value is int || terminal.Value is double)
                {
                    values.Add(new VisionJobValue(terminal.Name, Convert.ToDouble(terminal.Value), null));
                }
            }

            return values;
        }

        private void RequireJob()
        {
            if (_block == null)
            {
                throw new InvalidOperationException("No vision job is loaded.");
            }
        }

        private static string FullPath(string path, string fallback)
        {
            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, string.IsNullOrWhiteSpace(path) ? fallback : path);
        }
    }
}
