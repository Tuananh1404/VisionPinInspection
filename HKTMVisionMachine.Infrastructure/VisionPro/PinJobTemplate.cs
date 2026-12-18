using System;
using Cognex.VisionPro;
using Cognex.VisionPro.Blob;
using Cognex.VisionPro.Implementation.Internal;
using Cognex.VisionPro.ToolBlock;

namespace HKTMVisionMachine.Infrastructure.VisionPro
{
    /// <summary>
    /// Job mau check mot hang chan pin: Blob tim pin, script dem pin, kiem tra dien tich,
    /// khoang cach (pitch) va do thang hang. Don vi la pixel. Sua tiep duoc trong app hoac QuickBuild.
    /// </summary>
    internal static class PinJobTemplate
    {
        public static CogToolBlock Create()
        {
            var block = new CogToolBlock { Name = "PinCheck" };
            block.Inputs.Add(new CogToolBlockTerminal("InputImage", typeof(CogImage8Grey)));
            block.Inputs.Add(new CogToolBlockTerminal("ExpectedPinCount", 10));
            block.Inputs.Add(new CogToolBlockTerminal("MinPinArea", 500.0));
            block.Inputs.Add(new CogToolBlockTerminal("MaxPinArea", 100000.0));
            block.Inputs.Add(new CogToolBlockTerminal("MaxPitchError", 5.0));
            block.Inputs.Add(new CogToolBlockTerminal("MaxRowError", 5.0));

            block.Outputs.Add(new CogToolBlockTerminal("PinCount", 0));
            block.Outputs.Add(new CogToolBlockTerminal("PitchError", 0.0));
            block.Outputs.Add(new CogToolBlockTerminal("RowError", 0.0));
            block.Outputs.Add(new CogToolBlockTerminal("CountOk", false));
            block.Outputs.Add(new CogToolBlockTerminal("AreaOk", false));
            block.Outputs.Add(new CogToolBlockTerminal("PitchOk", false));
            block.Outputs.Add(new CogToolBlockTerminal("RowOk", false));

            var blob = new CogBlobTool { Name = "PinBlob" };
            blob.RunParams.SegmentationParams.Mode = CogBlobSegmentationModeConstants.HardFixedThreshold;
            blob.RunParams.SegmentationParams.HardFixedThreshold = 128;
            blob.RunParams.SegmentationParams.Polarity = CogBlobSegmentationPolarityConstants.LightBlobs;
            blob.RunParams.ConnectivityMinPixels = 50;
            block.Tools.Add(blob);
            blob.DataBindings.Add("InputImage", block, "Inputs.Item[\"InputImage\"].Value");

            AddScript(block);

            // Doi Source khong lam VisionPro bien dich lai; nap lai qua serializer thi script moi chay
            return (CogToolBlock)CogSerializer.DeepCopyObject(block);
        }

        private static void AddScript(CogToolBlock block)
        {
            block.CreateNewScript(CogScriptLanguageConstants.ScriptCSharp, CogToolBlockScriptTypeConstants.Simple);
            CogScriptSupport script = block.Script;

            // Chi thay phan lop nguoi dung; phan auto-generated cua VisionPro giu nguyen
            string source = script.Source;
            int start = source.IndexOf("public class CogToolBlockSimpleScript", StringComparison.Ordinal);
            int end = source.IndexOf("#region auto-generated", StringComparison.Ordinal);
            if (start < 0 || end < start)
            {
                throw new InvalidOperationException("Unexpected VisionPro script template.");
            }

            script.Source = "using System.Collections.Generic;\r\nusing Cognex.VisionPro.Blob;\r\n"
                + source.Substring(0, start) + ScriptClass + "\r\n" + source.Substring(end);
        }

        // Script do VisionPro bien dich: chi dung cu phap C# cu
        private const string ScriptClass = @"public class CogToolBlockSimpleScript : CogToolBlockAdvancedScript
{
  private CogToolBlock mBlock;
  private List<CogBlobResult> mPins = new List<CogBlobResult>();
  private List<bool> mPinOk = new List<bool>();

  public override bool GroupRun(ref string message, ref CogToolResultConstants result)
  {
    mPins.Clear();
    mPinOk.Clear();
    SetOutputs(0, 0, 0, false, false, false, false);

    foreach (ICogTool tool in mBlock.Tools)
      mBlock.RunTool(tool, ref message, ref result);

    CogBlobTool blob = (CogBlobTool)mBlock.Tools[""PinBlob""];
    if (blob.Results == null)
      return false;

    int expected = Convert.ToInt32(mBlock.Inputs[""ExpectedPinCount""].Value);
    double minArea = Convert.ToDouble(mBlock.Inputs[""MinPinArea""].Value);
    double maxArea = Convert.ToDouble(mBlock.Inputs[""MaxPinArea""].Value);
    double maxPitch = Convert.ToDouble(mBlock.Inputs[""MaxPitchError""].Value);
    double maxRow = Convert.ToDouble(mBlock.Inputs[""MaxRowError""].Value);

    foreach (CogBlobResult pin in blob.Results.GetBlobs())
      mPins.Add(pin);

    // Hang pin nam ngang hay doc: lay chieu trai dai hon
    double minX = double.MaxValue, maxX = double.MinValue, minY = double.MaxValue, maxY = double.MinValue;
    foreach (CogBlobResult pin in mPins)
    {
      minX = Math.Min(minX, pin.CenterOfMassX); maxX = Math.Max(maxX, pin.CenterOfMassX);
      minY = Math.Min(minY, pin.CenterOfMassY); maxY = Math.Max(maxY, pin.CenterOfMassY);
    }
    bool horizontal = maxX - minX >= maxY - minY;
    mPins.Sort(delegate(CogBlobResult a, CogBlobResult b) { return Along(a, horizontal).CompareTo(Along(b, horizontal)); });

    int n = mPins.Count;
    double[] along = new double[n];
    double[] across = new double[n];
    double[] index = new double[n];
    bool areaOk = n > 0;
    for (int i = 0; i < n; i++)
    {
      along[i] = Along(mPins[i], horizontal);
      across[i] = horizontal ? mPins[i].CenterOfMassY : mPins[i].CenterOfMassX;
      bool ok = mPins[i].Area >= minArea && mPins[i].Area <= maxArea;
      areaOk = areaOk && ok;
      mPinOk.Add(ok);
    }

    double pitchError = 0, rowError = 0;
    if (n >= 3)
    {
      double[] gaps = new double[n - 1];
      for (int i = 1; i < n; i++) gaps[i - 1] = along[i] - along[i - 1];
      double[] sorted = (double[])gaps.Clone();
      Array.Sort(sorted);
      double pitch = Math.Max(1, sorted[sorted.Length / 2]);

      // Thieu pin thi khoang trong gap 2, 3... lan pitch: nhay chi so de khong bao sai cac pin con lai
      for (int i = 1; i < n; i++) index[i] = index[i - 1] + Math.Max(1, Math.Round(gaps[i - 1] / pitch));

      double[] pitchDev = Residuals(index, along);
      double[] rowDev = Residuals(along, across);
      for (int i = 0; i < n; i++)
      {
        pitchError = Math.Max(pitchError, Math.Abs(pitchDev[i]));
        rowError = Math.Max(rowError, Math.Abs(rowDev[i]));
        if (Math.Abs(pitchDev[i]) > maxPitch || Math.Abs(rowDev[i]) > maxRow) mPinOk[i] = false;
      }
    }

    SetOutputs(n, pitchError, rowError, n == expected, areaOk, n > 0 && pitchError <= maxPitch, n > 0 && rowError <= maxRow);
    return false;
  }

  private static double Along(CogBlobResult pin, bool horizontal)
  {
    return horizontal ? pin.CenterOfMassX : pin.CenterOfMassY;
  }

  // Sai lech so voi duong thang binh phuong toi thieu
  private static double[] Residuals(double[] x, double[] y)
  {
    int n = x.Length;
    double mx = 0, my = 0, sxx = 0, sxy = 0;
    for (int i = 0; i < n; i++) { mx += x[i] / n; my += y[i] / n; }
    for (int i = 0; i < n; i++) { sxx += (x[i] - mx) * (x[i] - mx); sxy += (x[i] - mx) * (y[i] - my); }
    double slope = sxx > 0 ? sxy / sxx : 0;
    double[] r = new double[n];
    for (int i = 0; i < n; i++) r[i] = y[i] - my - slope * (x[i] - mx);
    return r;
  }

  private void SetOutputs(int count, double pitch, double row, bool countOk, bool areaOk, bool pitchOk, bool rowOk)
  {
    mBlock.Outputs[""PinCount""].Value = count;
    mBlock.Outputs[""PitchError""].Value = pitch;
    mBlock.Outputs[""RowError""].Value = row;
    mBlock.Outputs[""CountOk""].Value = countOk;
    mBlock.Outputs[""AreaOk""].Value = areaOk;
    mBlock.Outputs[""PitchOk""].Value = pitchOk;
    mBlock.Outputs[""RowOk""].Value = rowOk;
  }

  // Danh so tung pin tren anh: xanh = OK, do = NG
  public override void ModifyLastRunRecord(ICogRecord lastRecord)
  {
    for (int i = 0; i < mPins.Count; i++)
    {
      CogGraphicLabel label = new CogGraphicLabel();
      label.SetXYText(mPins[i].CenterOfMassX, mPins[i].CenterOfMassY, (i + 1).ToString());
      label.Color = mPinOk[i] ? CogColorConstants.Green : CogColorConstants.Red;
      label.BackgroundColor = CogColorConstants.Black;
      mBlock.AddGraphicToRunRecord(label, lastRecord, ""PinBlob.InputImage"", ""script"");
    }
  }

  public override void Initialize(Cognex.VisionPro.ToolGroup.CogToolGroup host)
  {
    base.Initialize(host);
    mBlock = (CogToolBlock)host;
  }
}
";
    }
}
