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
            this.panelMenu = new System.Windows.Forms.Panel();
            this.menuLayout = new System.Windows.Forms.TableLayoutPanel();
            this.btnModel = new System.Windows.Forms.Button();
            this.btnRobot = new System.Windows.Forms.Button();
            this.btnVision = new System.Windows.Forms.Button();
            this.btnPlc = new System.Windows.Forms.Button();
            this.btnHome = new System.Windows.Forms.Button();
            this.panelContent = new System.Windows.Forms.Panel();
            this.panelMenu.SuspendLayout();
            this.menuLayout.SuspendLayout();
            this.SuspendLayout();
            // 
            // panelMenu
            // 
            this.panelMenu.BackColor = System.Drawing.Color.FromArgb(42, 48, 56);
            this.panelMenu.Controls.Add(this.menuLayout);
            this.panelMenu.Dock = System.Windows.Forms.DockStyle.Top;
            this.panelMenu.Location = new System.Drawing.Point(0, 0);
            this.panelMenu.Name = "panelMenu";
            this.panelMenu.Padding = new System.Windows.Forms.Padding(12, 8, 12, 8);
            this.panelMenu.Size = new System.Drawing.Size(1184, 58);
            this.panelMenu.TabIndex = 0;
            // 
            // menuLayout
            // 
            this.menuLayout.ColumnCount = 5;
            this.menuLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 20F));
            this.menuLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 20F));
            this.menuLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 20F));
            this.menuLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 20F));
            this.menuLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 20F));
            this.menuLayout.Controls.Add(this.btnHome, 0, 0);
            this.menuLayout.Controls.Add(this.btnPlc, 1, 0);
            this.menuLayout.Controls.Add(this.btnVision, 2, 0);
            this.menuLayout.Controls.Add(this.btnRobot, 3, 0);
            this.menuLayout.Controls.Add(this.btnModel, 4, 0);
            this.menuLayout.Dock = System.Windows.Forms.DockStyle.Fill;
            this.menuLayout.Location = new System.Drawing.Point(12, 8);
            this.menuLayout.Margin = new System.Windows.Forms.Padding(0);
            this.menuLayout.Name = "menuLayout";
            this.menuLayout.RowCount = 1;
            this.menuLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.menuLayout.Size = new System.Drawing.Size(1160, 42);
            this.menuLayout.TabIndex = 0;
            // 
            // btnModel
            // 
            this.btnModel.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btnModel.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnModel.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            this.btnModel.ForeColor = System.Drawing.Color.White;
            this.btnModel.Location = new System.Drawing.Point(0, 0);
            this.btnModel.Margin = new System.Windows.Forms.Padding(8, 0, 8, 0);
            this.btnModel.Name = "btnModel";
            this.btnModel.Size = new System.Drawing.Size(220, 42);
            this.btnModel.TabIndex = 4;
            this.btnModel.Text = "▦  Model";
            this.btnModel.UseVisualStyleBackColor = true;
            this.btnModel.Click += new System.EventHandler(this.btnModel_Click);
            // 
            // btnRobot
            // 
            this.btnRobot.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btnRobot.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnRobot.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            this.btnRobot.ForeColor = System.Drawing.Color.White;
            this.btnRobot.Location = new System.Drawing.Point(0, 0);
            this.btnRobot.Margin = new System.Windows.Forms.Padding(8, 0, 8, 0);
            this.btnRobot.Name = "btnRobot";
            this.btnRobot.Size = new System.Drawing.Size(220, 42);
            this.btnRobot.TabIndex = 3;
            this.btnRobot.Text = "⚙  Robot";
            this.btnRobot.UseVisualStyleBackColor = true;
            this.btnRobot.Click += new System.EventHandler(this.btnRobot_Click);
            // 
            // btnVision
            // 
            this.btnVision.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btnVision.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnVision.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            this.btnVision.ForeColor = System.Drawing.Color.White;
            this.btnVision.Location = new System.Drawing.Point(0, 0);
            this.btnVision.Margin = new System.Windows.Forms.Padding(8, 0, 8, 0);
            this.btnVision.Name = "btnVision";
            this.btnVision.Size = new System.Drawing.Size(220, 42);
            this.btnVision.TabIndex = 2;
            this.btnVision.Text = "◉  Vision";
            this.btnVision.UseVisualStyleBackColor = true;
            this.btnVision.Click += new System.EventHandler(this.btnVision_Click);
            // 
            // btnPlc
            // 
            this.btnPlc.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btnPlc.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnPlc.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            this.btnPlc.ForeColor = System.Drawing.Color.White;
            this.btnPlc.Location = new System.Drawing.Point(0, 0);
            this.btnPlc.Margin = new System.Windows.Forms.Padding(8, 0, 8, 0);
            this.btnPlc.Name = "btnPlc";
            this.btnPlc.Size = new System.Drawing.Size(220, 42);
            this.btnPlc.TabIndex = 1;
            this.btnPlc.Text = "▣  PLC";
            this.btnPlc.UseVisualStyleBackColor = true;
            this.btnPlc.Click += new System.EventHandler(this.btnPlc_Click);
            // 
            // btnHome
            // 
            this.btnHome.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btnHome.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnHome.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            this.btnHome.ForeColor = System.Drawing.Color.White;
            this.btnHome.Location = new System.Drawing.Point(0, 0);
            this.btnHome.Margin = new System.Windows.Forms.Padding(8, 0, 8, 0);
            this.btnHome.Name = "btnHome";
            this.btnHome.Size = new System.Drawing.Size(220, 42);
            this.btnHome.TabIndex = 0;
            this.btnHome.Text = "⌂  Home";
            this.btnHome.UseVisualStyleBackColor = true;
            this.btnHome.Click += new System.EventHandler(this.btnHome_Click);
            // 
            // panelContent
            // 
            this.panelContent.BackColor = System.Drawing.Color.White;
            this.panelContent.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panelContent.Location = new System.Drawing.Point(0, 58);
            this.panelContent.Name = "panelContent";
            this.panelContent.Size = new System.Drawing.Size(1184, 623);
            this.panelContent.TabIndex = 1;
            // 
            // MainForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1184, 681);
            this.Controls.Add(this.panelContent);
            this.Controls.Add(this.panelMenu);
            this.Name = "MainForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "HKTM Vision Machine";
            this.panelMenu.ResumeLayout(false);
            this.menuLayout.ResumeLayout(false);
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.Panel panelMenu;
        private System.Windows.Forms.TableLayoutPanel menuLayout;
        private System.Windows.Forms.Button btnHome;
        private System.Windows.Forms.Button btnPlc;
        private System.Windows.Forms.Button btnVision;
        private System.Windows.Forms.Button btnRobot;
        private System.Windows.Forms.Button btnModel;
        private System.Windows.Forms.Panel panelContent;
    }
}
