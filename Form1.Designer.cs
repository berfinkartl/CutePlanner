namespace CutePlanner
{
    partial class Form1
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        ///  Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            pnlUstBar = new Panel();
            lblLogo = new Label();
            btnMenu = new Button();
            flpDefterRaf = new FlowLayoutPanel();
            pnlUstBar.SuspendLayout();
            SuspendLayout();
            // 
            // pnlUstBar
            // 
            pnlUstBar.Controls.Add(lblLogo);
            pnlUstBar.Controls.Add(btnMenu);
            pnlUstBar.Dock = DockStyle.Top;
            pnlUstBar.Location = new Point(0, 0);
            pnlUstBar.Name = "pnlUstBar";
            pnlUstBar.Size = new Size(1780, 79);
            pnlUstBar.TabIndex = 0;
            // 
            // lblLogo
            // 
            lblLogo.AutoSize = true;
            lblLogo.Font = new Font("Yu Gothic UI Semibold", 11.1428576F, FontStyle.Bold, GraphicsUnit.Point, 0);
            lblLogo.Location = new Point(97, 22);
            lblLogo.Name = "lblLogo";
            lblLogo.Size = new Size(167, 37);
            lblLogo.TabIndex = 2;
            lblLogo.Text = "CutePlanner";
            // 
            // btnMenu
            // 
            btnMenu.Font = new Font("Segoe UI", 14.1428576F, FontStyle.Bold, GraphicsUnit.Point, 162);
            btnMenu.Location = new Point(26, 11);
            btnMenu.Name = "btnMenu";
            btnMenu.Size = new Size(65, 53);
            btnMenu.TabIndex = 1;
            btnMenu.Text = "≡";
            btnMenu.TextImageRelation = TextImageRelation.ImageAboveText;
            btnMenu.UseVisualStyleBackColor = true;
            // 
            // flpDefterRaf
            // 
            flpDefterRaf.Dock = DockStyle.Fill;
            flpDefterRaf.Font = new Font("Yu Gothic UI Semibold", 9F, FontStyle.Bold, GraphicsUnit.Point, 162);
            flpDefterRaf.Location = new Point(0, 0);
            flpDefterRaf.Name = "flpDefterRaf";
            flpDefterRaf.Size = new Size(1780, 981);
            flpDefterRaf.TabIndex = 1;
            // 
            // Form1
            // 
            AutoScaleDimensions = new SizeF(12F, 30F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = Color.LavenderBlush;
            ClientSize = new Size(1780, 981);
            Controls.Add(pnlUstBar);
            Controls.Add(flpDefterRaf);
            Name = "Form1";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "CutePlanner";
            pnlUstBar.ResumeLayout(false);
            pnlUstBar.PerformLayout();
            ResumeLayout(false);
        }

        #endregion

        private Panel pnlUstBar;
        private Button btnMenu;
        private Label lblLogo;
        private FlowLayoutPanel flpDefterRaf;
    }
}
