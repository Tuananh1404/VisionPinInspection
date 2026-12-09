namespace VisionMachine.UI
{
    partial class MainForm
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            this.machineHeader = new VisionMachine.UI.Controls.MachineHeaderControl();
            this.panelContent = new System.Windows.Forms.Panel();
            this.SuspendLayout();
            // 
            // machineHeader
            // 
            this.machineHeader.Dock = System.Windows.Forms.DockStyle.Top;
            this.machineHeader.Location = new System.Drawing.Point(0, 0);
            this.machineHeader.Name = "machineHeader";
            this.machineHeader.Size = new System.Drawing.Size(1184, 108);
            this.machineHeader.TabIndex = 0;
            // 
            // panelContent
            // 
            this.panelContent.BackColor = System.Drawing.Color.White;
            this.panelContent.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panelContent.Location = new System.Drawing.Point(0, 108);
            this.panelContent.Name = "panelContent";
            this.panelContent.Size = new System.Drawing.Size(1184, 573);
            this.panelContent.TabIndex = 1;
            // 
            // MainForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1184, 681);
            this.Controls.Add(this.panelContent);
            this.Controls.Add(this.machineHeader);
            this.Name = "MainForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "HKTM Vision Machine";
            this.ResumeLayout(false);

        }

        #endregion

        private Controls.MachineHeaderControl machineHeader;
        private System.Windows.Forms.Panel panelContent;
    }
}
