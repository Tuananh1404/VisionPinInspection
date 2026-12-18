using System;
using HKTMVisionMachine.Domain.Inspection;

namespace HKTMVisionMachine.Domain.Models
{
    public enum InspectionSource
    {
        Auto,
        Manual
    }

    /// <summary>
    /// Ket qua cua mot lan goi cam bien: hoac co ket qua kiem tra (Result), hoac loi truyen thong (IsSuccess = false).
    /// </summary>
    public sealed class InspectionOutcome
    {
        private InspectionOutcome(bool isSuccess, InspectionResult result, string message, string rawResponse, ImageFrame image, InspectionSource source)
        {
            IsSuccess = isSuccess;
            Result = result;
            Message = message;
            RawResponse = rawResponse;
            Image = image;
            Source = source;
            CompletedAt = result != null ? result.InspectedAt : DateTime.Now;
        }

        public bool IsSuccess { get; }
        public InspectionResult Result { get; }
        public string Message { get; }
        public string RawResponse { get; }
        public ImageFrame Image { get; }
        public InspectionSource Source { get; }
        public DateTime CompletedAt { get; }

        /// <summary>Chi OK khi doc duoc ket qua va ket qua la OK. Loi truyen thong tinh la NG.</summary>
        public bool IsOk
        {
            get { return IsSuccess && Result != null && Result.IsOk; }
        }

        public static InspectionOutcome Success(InspectionResult result, string message, string rawResponse, ImageFrame image)
        {
            if (result == null)
            {
                throw new ArgumentNullException(nameof(result));
            }

            return new InspectionOutcome(true, result, message, rawResponse, image, InspectionSource.Manual);
        }

        public static InspectionOutcome Failure(string message, string rawResponse = null)
        {
            return new InspectionOutcome(false, null, message, rawResponse, null, InspectionSource.Manual);
        }

        public InspectionOutcome WithSource(InspectionSource source)
        {
            return new InspectionOutcome(IsSuccess, Result, Message, RawResponse, Image, source);
        }
    }
}
