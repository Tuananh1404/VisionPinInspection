using System;
using System.Collections.Generic;

namespace HKTMVisionMachine.Domain.Models
{
    /// <summary>Mot gia tri cua job: tham so vao (sua duoc) hoac ket qua ra.</summary>
    public sealed class VisionJobValue
    {
        public VisionJobValue(string name, double value, bool? isOk)
        {
            Name = name;
            Value = value;
            IsOk = isOk;
        }

        public string Name { get; }
        public double Value { get; }

        /// <summary>null = chi la so do, khong co ket luan OK/NG.</summary>
        public bool? IsOk { get; }
    }

    /// <summary>Ket qua chay job tren mot anh. Loi (khong chay duoc, thieu output) tinh la NG.</summary>
    public sealed class VisionJobResult
    {
        public VisionJobResult(bool isOk, string message, IReadOnlyList<VisionJobValue> outputs, double elapsedMilliseconds)
        {
            if (outputs == null)
            {
                throw new ArgumentNullException(nameof(outputs));
            }

            IsOk = isOk;
            Message = message;
            Outputs = outputs;
            ElapsedMilliseconds = elapsedMilliseconds;
        }

        public bool IsOk { get; }
        public string Message { get; }
        public IReadOnlyList<VisionJobValue> Outputs { get; }
        public double ElapsedMilliseconds { get; }
    }
}
