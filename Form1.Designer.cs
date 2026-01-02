namespace usb_notice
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
            label1 = new Label();
            openDriveButton = new Button();
            ejectDriveButton = new Button();
            SuspendLayout();
            // 
            // label1
            // 
            label1.AutoSize = true;
            label1.Location = new Point(12, 21);
            label1.Name = "label1";
            label1.Size = new Size(43, 17);
            label1.TabIndex = 0;
            label1.Text = "label1";
            // 
            // openDriveButton
            // 
            openDriveButton.Location = new Point(140, 33);
            openDriveButton.Name = "openDriveButton";
            openDriveButton.Size = new Size(75, 23);
            openDriveButton.TabIndex = 1;
            openDriveButton.Text = "打开U盘";
            openDriveButton.UseVisualStyleBackColor = true;
            openDriveButton.Visible = false;
            openDriveButton.Click += openDriveButton_Click;
            // 
            // ejectDriveButton
            // 
            ejectDriveButton.Location = new Point(241, 33);
            ejectDriveButton.Name = "ejectDriveButton";
            ejectDriveButton.Size = new Size(86, 23);
            ejectDriveButton.TabIndex = 2;
            ejectDriveButton.Text = "安全弹出U盘";
            ejectDriveButton.UseVisualStyleBackColor = true;
            ejectDriveButton.Visible = false;
            ejectDriveButton.Click += ejectDriveButton_Click;
            // 
            // Form1
            // 
            AutoScaleDimensions = new SizeF(7F, 17F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(339, 94);
            Controls.Add(ejectDriveButton);
            Controls.Add(openDriveButton);
            Controls.Add(label1);
            Name = "Form1";
            Text = "Form1";
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private Label label1;
        private Button openDriveButton;
        private Button ejectDriveButton;
    }
}
