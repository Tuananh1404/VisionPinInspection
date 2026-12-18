namespace HKTMVisionMachine.Domain.Inspection
{
    /// <summary>Ket qua cua mot tool kiem tra (vi du tool 01, 02 cua cam bien).</summary>
    public sealed class ToolResult
    {
        public ToolResult(int toolNumber, Judgement judgement, double value)
        {
            ToolNumber = toolNumber;
            Judgement = judgement;
            Value = value;
        }

        public int ToolNumber { get; }
        public Judgement Judgement { get; }
        public double Value { get; }

        public bool IsOk
        {
            get { return Judgement == Judgement.Ok; }
        }
    }
}
