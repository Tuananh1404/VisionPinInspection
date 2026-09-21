using System;
using System.Drawing;
using System.Windows.Forms;

namespace VisionMachine.UI.Pages
{
    public class ModelPage : UserControl
    {
        private readonly ComboBox cboModelList;
        private readonly Label lblCurrentModel;
        private readonly Label lblModelName;
        private readonly Label lblRevision;
        private readonly Label lblCamera;
        private readonly Label lblLastUpdated;
        private readonly Label lblDescription;

        public ModelPage()
        {
            BackColor = Color.FromArgb(12, 14, 16);

            var title = new Label
            {
                AutoSize = true,
                Font = new Font("Segoe UI", 20F, FontStyle.Bold),
                ForeColor = Color.FromArgb(240, 242, 245),
                Location = new Point(28, 22),
                Text = "Model Store"
            };

            var subtitle = new Label
            {
                AutoSize = true,
                Font = new Font("Segoe UI", 9F),
                ForeColor = Color.FromArgb(170, 177, 184),
                Location = new Point(31, 60),
                Text = "Change active model for inspection and teaching data"
            };

            var statusCard = CreateCard(new Point(28, 96), new Size(760, 86));
            var statusLamp = new Panel
            {
                BackColor = Color.FromArgb(34, 197, 94),
                Location = new Point(18, 24),
                Size = new Size(18, 18)
            };

            lblCurrentModel = CreateValueLabel(new Point(48, 20), "Current model: JEA-FPD");
            var lblStatusText = CreateMutedLabel(new Point(48, 48), "Model loaded and ready for production");
            statusCard.Controls.Add(statusLamp);
            statusCard.Controls.Add(lblCurrentModel);
            statusCard.Controls.Add(lblStatusText);

            var modelCard = CreateCard(new Point(28, 208), new Size(350, 320));
            modelCard.Controls.Add(CreateSectionTitle(new Point(18, 16), "Select Model"));
            modelCard.Controls.Add(CreateMutedLabel(new Point(20, 58), "Available models"));

            cboModelList = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 10F),
                ForeColor = Color.FromArgb(30, 41, 59),
                Location = new Point(20, 82),
                Size = new Size(300, 30),
                Items = { "JEA-FPD", "JEA-STD", "JEA-LARGE", "JEA-DEBUG" }
            };
            cboModelList.SelectedIndex = 0;
            cboModelList.SelectedIndexChanged += cboModelList_SelectedIndexChanged;
            modelCard.Controls.Add(cboModelList);

            var btnLoadModel = CreatePrimaryButton(new Point(20, 130), new Size(110, 30), "Load");
            btnLoadModel.Click += BtnLoadModel_Click;
            modelCard.Controls.Add(btnLoadModel);

            var btnImport = CreateSecondaryButton(new Point(145, 130), new Size(110, 30), "Import");
            btnImport.Click += BtnImport_Click;
            modelCard.Controls.Add(btnImport);

            var btnDeleteModel = CreateDangerButton(new Point(270, 130), new Size(60, 30), "Del");
            btnDeleteModel.Click += BtnDeleteModel_Click;
            modelCard.Controls.Add(btnDeleteModel);

            var note = CreateMutedLabel(new Point(20, 180), "Description");
            modelCard.Controls.Add(note);

            lblDescription = new Label
            {
                AutoSize = false,
                Font = new Font("Segoe UI", 9F),
                ForeColor = Color.FromArgb(71, 85, 105),
                Location = new Point(20, 202),
                Size = new Size(300, 90),
                Text = "JEA-FPD: Standard model for FPD inspection with default calibration and teaching points.",
                BackColor = Color.FromArgb(248, 250, 252),
                BorderStyle = BorderStyle.FixedSingle
            };
            modelCard.Controls.Add(lblDescription);

            var detailCard = CreateCard(new Point(398, 208), new Size(390, 320));
            detailCard.Controls.Add(CreateSectionTitle(new Point(18, 16), "Model Detail"));

            detailCard.Controls.Add(CreateMutedLabel(new Point(20, 58), "Model name"));
            lblModelName = CreateValueLabel(new Point(130, 54), "JEA-FPD");
            detailCard.Controls.Add(lblModelName);

            detailCard.Controls.Add(CreateMutedLabel(new Point(20, 92), "Revision"));
            lblRevision = CreateValueLabel(new Point(130, 88), "V2.4");
            detailCard.Controls.Add(lblRevision);

            detailCard.Controls.Add(CreateMutedLabel(new Point(20, 126), "Camera"));
            lblCamera = CreateValueLabel(new Point(130, 122), "MV-CA050-11GM");
            detailCard.Controls.Add(lblCamera);

            detailCard.Controls.Add(CreateMutedLabel(new Point(20, 160), "Last updated"));
            lblLastUpdated = CreateValueLabel(new Point(130, 156), "2026-09-21");
            detailCard.Controls.Add(lblLastUpdated);

            var btnSaveModel = CreatePrimaryButton(new Point(20, 210), new Size(120, 30), "Apply Model");
            btnSaveModel.Click += BtnApplyModel_Click;
            detailCard.Controls.Add(btnSaveModel);

            var btnRefresh = CreateSecondaryButton(new Point(150, 210), new Size(110, 30), "Refresh");
            btnRefresh.Click += BtnRefresh_Click;
            detailCard.Controls.Add(btnRefresh);

            Controls.Add(title);
            Controls.Add(subtitle);
            Controls.Add(statusCard);
            Controls.Add(modelCard);
            Controls.Add(detailCard);

            UpdateModelDetail();
        }

        private Panel CreateCard(Point location, Size size)
        {
            return new Panel
            {
                BackColor = Color.FromArgb(28, 30, 32),
                BorderStyle = BorderStyle.FixedSingle,
                Location = location,
                Size = size
            };
        }

        private Label CreateSectionTitle(Point location, string text)
        {
            return new Label
            {
                AutoSize = true,
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = Color.FromArgb(236, 238, 242),
                Location = location,
                Text = text
            };
        }

        private Label CreateMutedLabel(Point location, string text)
        {
            return new Label
            {
                AutoSize = true,
                Font = new Font("Segoe UI", 9F),
                ForeColor = Color.FromArgb(170, 177, 184),
                Location = location,
                Text = text
            };
        }

        private Label CreateValueLabel(Point location, string text)
        {
            return new Label
            {
                AutoSize = true,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = Color.FromArgb(245, 247, 250),
                Location = location,
                Text = text
            };
        }

        private Button CreatePrimaryButton(Point location, Size size, string text)
        {
            return CreateButton(location, size, text, Color.FromArgb(34, 197, 94), Color.Black);
        }

        private Button CreateSecondaryButton(Point location, Size size, string text)
        {
            return CreateButton(location, size, text, Color.FromArgb(58, 62, 68), Color.FromArgb(233, 236, 240));
        }

        private Button CreateDangerButton(Point location, Size size, string text)
        {
            return CreateButton(location, size, text, Color.FromArgb(220, 38, 38), Color.White);
        }

        private Button CreateButton(Point location, Size size, string text, Color backColor, Color foreColor)
        {
            return new Button
            {
                BackColor = backColor,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                ForeColor = foreColor,
                Location = location,
                Size = size,
                Text = text,
                UseVisualStyleBackColor = false
            };
        }

        private void cboModelList_SelectedIndexChanged(object sender, EventArgs e)
        {
            UpdateModelDetail();
        }

        private void UpdateModelDetail()
        {
            var modelName = cboModelList.SelectedItem?.ToString() ?? "JEA-FPD";
            string description;
            string revision;
            string camera;

            if (modelName == "JEA-FPD")
            {
                description = "JEA-FPD: Standard model for FPD inspection with default calibration and teaching points.";
                revision = "V2.4";
                camera = "MV-CA050-11GM";
            }
            else if (modelName == "JEA-STD")
            {
                description = "JEA-STD: Standard production model for general part inspection.";
                revision = "V1.8";
                camera = "MV-CA050-11GM";
            }
            else if (modelName == "JEA-LARGE")
            {
                description = "JEA-LARGE: Large format model for extra-wide panel inspection.";
                revision = "V3.1";
                camera = "MV-CA100-11GM";
            }
            else if (modelName == "JEA-DEBUG")
            {
                description = "JEA-DEBUG: Debug model with extra tolerances for setup and calibration.";
                revision = "V0.9";
                camera = "MV-CA050-11GM";
            }
            else
            {
                description = "Custom model configured for this machine.";
                revision = "V1.0";
                camera = "Custom camera";
            }

            lblModelName.Text = modelName;
            lblRevision.Text = revision;
            lblCamera.Text = camera;
            lblLastUpdated.Text = DateTime.Today.ToString("yyyy-MM-dd");
            lblDescription.Text = description;
            lblCurrentModel.Text = "Current model: " + modelName;
        }

        private void BtnLoadModel_Click(object sender, EventArgs e)
        {
            var selected = cboModelList.SelectedItem?.ToString();
            if (string.IsNullOrEmpty(selected))
            {
                MessageBox.Show("Please select a model first.", "Model Store", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            lblCurrentModel.Text = "Current model: " + selected;
            MessageBox.Show($"Model '{selected}' has been loaded.", "Model Store", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void BtnApplyModel_Click(object sender, EventArgs e)
        {
            var selected = cboModelList.SelectedItem?.ToString() ?? "JEA-FPD";
            lblCurrentModel.Text = "Current model: " + selected;
            MessageBox.Show($"Model '{selected}' applied successfully.", "Model Store", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void BtnRefresh_Click(object sender, EventArgs e)
        {
            UpdateModelDetail();
            MessageBox.Show("Model list refreshed.", "Model Store", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void BtnImport_Click(object sender, EventArgs e)
        {
            MessageBox.Show("Import model from folder / database is not implemented yet.", "Model Store", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void BtnDeleteModel_Click(object sender, EventArgs e)
        {
            var selected = cboModelList.SelectedItem?.ToString();
            if (string.IsNullOrEmpty(selected))
            {
                MessageBox.Show("Please select a model to delete.", "Model Store", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (MessageBox.Show($"Delete model '{selected}'?", "Model Store", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
            {
                MessageBox.Show($"Model '{selected}' deleted.", "Model Store", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }
    }
}
