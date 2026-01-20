
namespace LTSP_Management
{
    partial class formSetup
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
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
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.groupBox1 = new System.Windows.Forms.GroupBox();
            this.cmbSensorEnabled1 = new System.Windows.Forms.ComboBox();
            this.label11 = new System.Windows.Forms.Label();
            this.cmb_sensorType1 = new System.Windows.Forms.ComboBox();
            this.label9 = new System.Windows.Forms.Label();
            this.label6 = new System.Windows.Forms.Label();
            this.txtRcvLen1 = new System.Windows.Forms.TextBox();
            this.label4 = new System.Windows.Forms.Label();
            this.txtSendLen1 = new System.Windows.Forms.TextBox();
            this.label2 = new System.Windows.Forms.Label();
            this.label1 = new System.Windows.Forms.Label();
            this.txtPort1 = new System.Windows.Forms.TextBox();
            this.txtIP1 = new System.Windows.Forms.TextBox();
            this.groupBox1.SuspendLayout();
            this.SuspendLayout();
            // 
            // groupBox1
            // 
            this.groupBox1.Controls.Add(this.cmbSensorEnabled1);
            this.groupBox1.Controls.Add(this.label11);
            this.groupBox1.Controls.Add(this.cmb_sensorType1);
            this.groupBox1.Controls.Add(this.label9);
            this.groupBox1.Controls.Add(this.label6);
            this.groupBox1.Controls.Add(this.txtRcvLen1);
            this.groupBox1.Controls.Add(this.label4);
            this.groupBox1.Controls.Add(this.txtSendLen1);
            this.groupBox1.Controls.Add(this.label2);
            this.groupBox1.Controls.Add(this.label1);
            this.groupBox1.Controls.Add(this.txtPort1);
            this.groupBox1.Controls.Add(this.txtIP1);
            this.groupBox1.Location = new System.Drawing.Point(12, 12);
            this.groupBox1.Name = "groupBox1";
            this.groupBox1.Size = new System.Drawing.Size(217, 365);
            this.groupBox1.TabIndex = 4;
            this.groupBox1.TabStop = false;
            this.groupBox1.Text = "Sensor 1";
            // 
            // cmbSensorEnabled1
            // 
            this.cmbSensorEnabled1.FormattingEnabled = true;
            this.cmbSensorEnabled1.Location = new System.Drawing.Point(22, 232);
            this.cmbSensorEnabled1.Name = "cmbSensorEnabled1";
            this.cmbSensorEnabled1.Size = new System.Drawing.Size(121, 20);
            this.cmbSensorEnabled1.TabIndex = 15;
            // 
            // label11
            // 
            this.label11.AutoSize = true;
            this.label11.Location = new System.Drawing.Point(22, 217);
            this.label11.Name = "label11";
            this.label11.Size = new System.Drawing.Size(95, 12);
            this.label11.TabIndex = 14;
            this.label11.Text = "Sensor Enabled";
            // 
            // cmb_sensorType1
            // 
            this.cmb_sensorType1.FormattingEnabled = true;
            this.cmb_sensorType1.Location = new System.Drawing.Point(22, 180);
            this.cmb_sensorType1.Name = "cmb_sensorType1";
            this.cmb_sensorType1.Size = new System.Drawing.Size(121, 20);
            this.cmb_sensorType1.TabIndex = 13;
            // 
            // label9
            // 
            this.label9.AutoSize = true;
            this.label9.Location = new System.Drawing.Point(22, 165);
            this.label9.Name = "label9";
            this.label9.Size = new System.Drawing.Size(78, 12);
            this.label9.TabIndex = 12;
            this.label9.Text = "Sensor Type";
            // 
            // label6
            // 
            this.label6.AutoSize = true;
            this.label6.Location = new System.Drawing.Point(113, 106);
            this.label6.Name = "label6";
            this.label6.Size = new System.Drawing.Size(92, 12);
            this.label6.TabIndex = 11;
            this.label6.Text = "Receive Length";
            // 
            // txtRcvLen1
            // 
            this.txtRcvLen1.ForeColor = System.Drawing.SystemColors.ActiveCaptionText;
            this.txtRcvLen1.Location = new System.Drawing.Point(113, 121);
            this.txtRcvLen1.Name = "txtRcvLen1";
            this.txtRcvLen1.Size = new System.Drawing.Size(72, 21);
            this.txtRcvLen1.TabIndex = 10;
            this.txtRcvLen1.Text = "30";
            // 
            // label4
            // 
            this.label4.AutoSize = true;
            this.label4.Location = new System.Drawing.Point(22, 106);
            this.label4.Name = "label4";
            this.label4.Size = new System.Drawing.Size(76, 12);
            this.label4.TabIndex = 7;
            this.label4.Text = "Send Length";
            // 
            // txtSendLen1
            // 
            this.txtSendLen1.ForeColor = System.Drawing.SystemColors.ActiveCaptionText;
            this.txtSendLen1.Location = new System.Drawing.Point(22, 121);
            this.txtSendLen1.Name = "txtSendLen1";
            this.txtSendLen1.Size = new System.Drawing.Size(72, 21);
            this.txtSendLen1.TabIndex = 6;
            this.txtSendLen1.Text = "30";
            // 
            // label2
            // 
            this.label2.AutoSize = true;
            this.label2.Location = new System.Drawing.Point(22, 63);
            this.label2.Name = "label2";
            this.label2.Size = new System.Drawing.Size(27, 12);
            this.label2.TabIndex = 3;
            this.label2.Text = "Port";
            // 
            // label1
            // 
            this.label1.AutoSize = true;
            this.label1.Location = new System.Drawing.Point(22, 19);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(66, 12);
            this.label1.TabIndex = 2;
            this.label1.Text = "IP address";
            // 
            // txtPort1
            // 
            this.txtPort1.Location = new System.Drawing.Point(22, 78);
            this.txtPort1.Name = "txtPort1";
            this.txtPort1.Size = new System.Drawing.Size(179, 21);
            this.txtPort1.TabIndex = 1;
            this.txtPort1.Text = "7000";
            // 
            // txtIP1
            // 
            this.txtIP1.Location = new System.Drawing.Point(22, 37);
            this.txtIP1.Name = "txtIP1";
            this.txtIP1.Size = new System.Drawing.Size(179, 21);
            this.txtIP1.TabIndex = 0;
            // 
            // formSetup
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 12F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(241, 391);
            this.Controls.Add(this.groupBox1);
            this.Name = "formSetup";
            this.Text = "Setup";
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.formSetup_FormClosing);
            this.Load += new System.EventHandler(this.formSetup_Load);
            this.groupBox1.ResumeLayout(false);
            this.groupBox1.PerformLayout();
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.GroupBox groupBox1;
        private System.Windows.Forms.Label label9;
        private System.Windows.Forms.Label label6;
        private System.Windows.Forms.TextBox txtRcvLen1;
        private System.Windows.Forms.Label label4;
        private System.Windows.Forms.TextBox txtSendLen1;
        private System.Windows.Forms.Label label2;
        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.TextBox txtPort1;
        private System.Windows.Forms.TextBox txtIP1;
        private System.Windows.Forms.ComboBox cmb_sensorType1;
        private System.Windows.Forms.ComboBox cmbSensorEnabled1;
        private System.Windows.Forms.Label label11;
    }
}