using System.Drawing;
using System.Windows.Forms;

namespace VisionMachine.UI.Pages
{
    public class ModelPage : UserControl
    {
        public ModelPage()
        {
            var title = new Label
            {
                AutoSize = true,
                Font = new Font("Segoe UI", 18F, FontStyle.Bold),
                Location = new Point(24, 24),
                Text = "Model"
            };

            Controls.Add(title);
        }
    }
}
