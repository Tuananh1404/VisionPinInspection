using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using HKTMVisionMachine.Domain.Inspection;

namespace HKTMVisionMachine.Infrastructure.Vision
{
    /// <summary>
    /// Doc phan hoi trigger cua Keyence IV dang "NN,OK|NG,value" cho tung tool.
    /// Chi chuyen chuoi thanh ToolResult; ket luan OK/NG do Domain (InspectionResult.FromTools) quyet dinh.
    /// </summary>
    internal sealed class KeyenceResponseParser
    {
        private static readonly Regex ToolPattern = new Regex(
            @"(?<number>\d{2}),(?<status>OK|NG),(?<value>-?\d+(?:\.\d+)?)",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        public bool TryParse(string response, DateTime inspectedAt, out InspectionResult result, out string error)
        {
            result = null;

            if (string.IsNullOrWhiteSpace(response))
            {
                error = "Keyence response is empty";
                return false;
            }

            var tools = new List<ToolResult>();
            foreach (Match match in ToolPattern.Matches(response))
            {
                double value;
                double.TryParse(
                    match.Groups["value"].Value,
                    NumberStyles.Float,
                    CultureInfo.InvariantCulture,
                    out value);

                bool isOk = string.Equals(match.Groups["status"].Value, "OK", StringComparison.OrdinalIgnoreCase);
                tools.Add(new ToolResult(
                    int.Parse(match.Groups["number"].Value, CultureInfo.InvariantCulture),
                    isOk ? Judgement.Ok : Judgement.Ng,
                    value));
            }

            if (tools.Count == 0)
            {
                error = "No tool result found in Keyence response";
                return false;
            }

            result = InspectionResult.FromTools(tools, inspectedAt);
            error = null;
            return true;
        }
    }
}
