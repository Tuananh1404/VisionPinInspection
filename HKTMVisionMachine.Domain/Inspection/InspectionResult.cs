using System;
using System.Collections.Generic;
using System.Linq;

namespace HKTMVisionMachine.Domain.Inspection
{
    /// <summary>
    /// Ket qua kiem tra mot san pham. Quy tac nghiep vu: san pham OK khi va chi khi moi tool deu OK.
    /// </summary>
    public sealed class InspectionResult
    {
        private InspectionResult(Judgement judgement, IReadOnlyList<ToolResult> tools, DateTime inspectedAt)
        {
            Judgement = judgement;
            Tools = tools;
            InspectedAt = inspectedAt;
        }

        public Judgement Judgement { get; }
        public IReadOnlyList<ToolResult> Tools { get; }
        public DateTime InspectedAt { get; }

        public bool IsOk
        {
            get { return Judgement == Judgement.Ok; }
        }

        public static InspectionResult FromTools(IEnumerable<ToolResult> tools, DateTime inspectedAt)
        {
            if (tools == null)
            {
                throw new ArgumentNullException(nameof(tools));
            }

            var list = tools.ToList().AsReadOnly();
            if (list.Count == 0)
            {
                throw new ArgumentException("An inspection needs at least one tool result.", nameof(tools));
            }

            var judgement = list.All(tool => tool.IsOk) ? Judgement.Ok : Judgement.Ng;
            return new InspectionResult(judgement, list, inspectedAt);
        }
    }
}
