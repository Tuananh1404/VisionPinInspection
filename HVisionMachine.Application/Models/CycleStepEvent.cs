using System;

namespace HVisionMachine.Application.Models
{
    /// <summary>Cac buoc cua mot chu ky Auto (handshake PLC - camera).</summary>
    public enum CycleStep
    {
        /// <summary>PLC bat TriggerCapture (B202): bat dau chu ky.</summary>
        TriggerOn,

        /// <summary>PC da bat VisionTriggerAck (B252).</summary>
        AckSent,

        /// <summary>Camera tra ve ket qua kiem tra.</summary>
        Inspected,

        /// <summary>PC da ghi Result (D3150).</summary>
        ResultWritten,

        /// <summary>PC da bat TriggerComplete (B253): ket thuc phan viec cua PC.</summary>
        Complete,

        /// <summary>PLC tat TriggerCapture, PC tat Ack/Complete: san sang chu ky sau.</summary>
        TriggerOff,

        /// <summary>Chu ky bi loi giua chung.</summary>
        Error
    }

    /// <summary>Thong bao mot buoc cua chu ky Auto, dung cho man hinh theo doi realtime.</summary>
    public sealed class CycleStepEvent
    {
        public CycleStepEvent(CycleStep step, DateTime time, bool? isOk = null, string detail = null)
        {
            Step = step;
            Time = time;
            IsOk = isOk;
            Detail = detail;
        }

        public CycleStep Step { get; }
        public DateTime Time { get; }

        /// <summary>Chi co o buoc Inspected / ResultWritten.</summary>
        public bool? IsOk { get; }

        public string Detail { get; }
    }
}
