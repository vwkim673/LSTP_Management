
namespace LTSP_Management
{
    partial class Form1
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
            this.components = new System.ComponentModel.Container();
            this.txtEvent = new System.Windows.Forms.TextBox();
            this.menuStrip1 = new System.Windows.Forms.MenuStrip();
            this.setupToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.tmrService = new System.Windows.Forms.Timer(this.components);
            this.tabControl = new System.Windows.Forms.TabControl();
            this.tabIOList = new System.Windows.Forms.TabPage();
            this.lvIOViewer = new System.Windows.Forms.ListView();
            this.tabPage1 = new System.Windows.Forms.TabPage();
            this.displayTimer = new System.Windows.Forms.Timer(this.components);
            this.lbl_Current_Time = new System.Windows.Forms.Label();
            this.timer1 = new System.Windows.Forms.Timer(this.components);
            this.groupBox1 = new System.Windows.Forms.GroupBox();
            this.groupBox8 = new System.Windows.Forms.GroupBox();
            this.btnNginxDownload = new System.Windows.Forms.Button();
            this.txtZB_CPS3 = new System.Windows.Forms.TextBox();
            this.label3 = new System.Windows.Forms.Label();
            this.txtZB_CPS2 = new System.Windows.Forms.TextBox();
            this.label2 = new System.Windows.Forms.Label();
            this.txtZB_CPS1 = new System.Windows.Forms.TextBox();
            this.label1 = new System.Windows.Forms.Label();
            this.groupBox7 = new System.Windows.Forms.GroupBox();
            this.rbLane6_Job_Done = new System.Windows.Forms.CheckBox();
            this.rbLane6_CPS_Done = new System.Windows.Forms.CheckBox();
            this.rbLane6_Job_Running = new System.Windows.Forms.CheckBox();
            this.rbLane6_Occupied = new System.Windows.Forms.CheckBox();
            this.rbLane6_CPS_Running = new System.Windows.Forms.CheckBox();
            this.groupBox6 = new System.Windows.Forms.GroupBox();
            this.rbLane5_Job_Done = new System.Windows.Forms.CheckBox();
            this.rbLane5_CPS_Done = new System.Windows.Forms.CheckBox();
            this.rbLane5_Job_Running = new System.Windows.Forms.CheckBox();
            this.rbLane5_Occupied = new System.Windows.Forms.CheckBox();
            this.rbLane5_CPS_Running = new System.Windows.Forms.CheckBox();
            this.groupBox5 = new System.Windows.Forms.GroupBox();
            this.rbLane4_Job_Done = new System.Windows.Forms.CheckBox();
            this.rbLane4_CPS_Done = new System.Windows.Forms.CheckBox();
            this.rbLane4_Job_Running = new System.Windows.Forms.CheckBox();
            this.rbLane4_Occupied = new System.Windows.Forms.CheckBox();
            this.rbLane4_CPS_Running = new System.Windows.Forms.CheckBox();
            this.groupBox4 = new System.Windows.Forms.GroupBox();
            this.rbLane3_Job_Done = new System.Windows.Forms.CheckBox();
            this.rbLane3_CPS_Done = new System.Windows.Forms.CheckBox();
            this.rbLane3_CPS_Running = new System.Windows.Forms.CheckBox();
            this.rbLane3_Job_Running = new System.Windows.Forms.CheckBox();
            this.rbLane3_Occupied = new System.Windows.Forms.CheckBox();
            this.groupBox3 = new System.Windows.Forms.GroupBox();
            this.rbLane2_Job_Done = new System.Windows.Forms.CheckBox();
            this.rbLane2_CPS_Done = new System.Windows.Forms.CheckBox();
            this.rbLane2_Job_Running = new System.Windows.Forms.CheckBox();
            this.rbLane2_Occupied = new System.Windows.Forms.CheckBox();
            this.rbLane2_CPS_Running = new System.Windows.Forms.CheckBox();
            this.groupBox2 = new System.Windows.Forms.GroupBox();
            this.rbLane1_Job_Done = new System.Windows.Forms.CheckBox();
            this.rbLane1_Job_Running = new System.Windows.Forms.CheckBox();
            this.rbLane1_CPS_Done = new System.Windows.Forms.CheckBox();
            this.rbLane1_CPS_Running = new System.Windows.Forms.CheckBox();
            this.rbLane1_Occupied = new System.Windows.Forms.CheckBox();
            this.lblBlockNum = new System.Windows.Forms.Label();
            this.lblThreadCount = new System.Windows.Forms.Label();
            this.menuStrip1.SuspendLayout();
            this.tabControl.SuspendLayout();
            this.tabIOList.SuspendLayout();
            this.tabPage1.SuspendLayout();
            this.groupBox1.SuspendLayout();
            this.groupBox8.SuspendLayout();
            this.groupBox7.SuspendLayout();
            this.groupBox6.SuspendLayout();
            this.groupBox5.SuspendLayout();
            this.groupBox4.SuspendLayout();
            this.groupBox3.SuspendLayout();
            this.groupBox2.SuspendLayout();
            this.SuspendLayout();
            // 
            // txtEvent
            // 
            this.txtEvent.Location = new System.Drawing.Point(6, 6);
            this.txtEvent.Multiline = true;
            this.txtEvent.Name = "txtEvent";
            this.txtEvent.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.txtEvent.Size = new System.Drawing.Size(815, 397);
            this.txtEvent.TabIndex = 0;
            // 
            // menuStrip1
            // 
            this.menuStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.setupToolStripMenuItem});
            this.menuStrip1.Location = new System.Drawing.Point(0, 0);
            this.menuStrip1.Name = "menuStrip1";
            this.menuStrip1.Size = new System.Drawing.Size(1212, 24);
            this.menuStrip1.TabIndex = 4;
            this.menuStrip1.Text = "menuStrip1";
            // 
            // setupToolStripMenuItem
            // 
            this.setupToolStripMenuItem.Name = "setupToolStripMenuItem";
            this.setupToolStripMenuItem.Size = new System.Drawing.Size(49, 20);
            this.setupToolStripMenuItem.Text = "Setup";
            this.setupToolStripMenuItem.Visible = false;
            this.setupToolStripMenuItem.Click += new System.EventHandler(this.setupToolStripMenuItem_Click);
            // 
            // tmrService
            // 
            this.tmrService.Tick += new System.EventHandler(this.tmrService_Tick);
            // 
            // tabControl
            // 
            this.tabControl.Controls.Add(this.tabIOList);
            this.tabControl.Controls.Add(this.tabPage1);
            this.tabControl.Location = new System.Drawing.Point(12, 27);
            this.tabControl.Name = "tabControl";
            this.tabControl.SelectedIndex = 0;
            this.tabControl.Size = new System.Drawing.Size(837, 435);
            this.tabControl.TabIndex = 11;
            // 
            // tabIOList
            // 
            this.tabIOList.Controls.Add(this.lvIOViewer);
            this.tabIOList.Location = new System.Drawing.Point(4, 22);
            this.tabIOList.Name = "tabIOList";
            this.tabIOList.Padding = new System.Windows.Forms.Padding(3);
            this.tabIOList.Size = new System.Drawing.Size(829, 409);
            this.tabIOList.TabIndex = 0;
            this.tabIOList.Text = "IO List";
            this.tabIOList.UseVisualStyleBackColor = true;
            // 
            // lvIOViewer
            // 
            this.lvIOViewer.HideSelection = false;
            this.lvIOViewer.Location = new System.Drawing.Point(6, 6);
            this.lvIOViewer.Name = "lvIOViewer";
            this.lvIOViewer.Size = new System.Drawing.Size(815, 400);
            this.lvIOViewer.TabIndex = 0;
            this.lvIOViewer.UseCompatibleStateImageBehavior = false;
            // 
            // tabPage1
            // 
            this.tabPage1.Controls.Add(this.txtEvent);
            this.tabPage1.Location = new System.Drawing.Point(4, 22);
            this.tabPage1.Name = "tabPage1";
            this.tabPage1.Padding = new System.Windows.Forms.Padding(3);
            this.tabPage1.Size = new System.Drawing.Size(829, 409);
            this.tabPage1.TabIndex = 2;
            this.tabPage1.Text = "Log";
            this.tabPage1.UseVisualStyleBackColor = true;
            // 
            // lbl_Current_Time
            // 
            this.lbl_Current_Time.AutoSize = true;
            this.lbl_Current_Time.Location = new System.Drawing.Point(14, 469);
            this.lbl_Current_Time.Name = "lbl_Current_Time";
            this.lbl_Current_Time.Size = new System.Drawing.Size(38, 12);
            this.lbl_Current_Time.TabIndex = 12;
            this.lbl_Current_Time.Text = "label4";
            // 
            // groupBox1
            // 
            this.groupBox1.Controls.Add(this.groupBox8);
            this.groupBox1.Controls.Add(this.groupBox7);
            this.groupBox1.Controls.Add(this.groupBox6);
            this.groupBox1.Controls.Add(this.groupBox5);
            this.groupBox1.Controls.Add(this.groupBox4);
            this.groupBox1.Controls.Add(this.groupBox3);
            this.groupBox1.Controls.Add(this.groupBox2);
            this.groupBox1.Location = new System.Drawing.Point(856, 49);
            this.groupBox1.Name = "groupBox1";
            this.groupBox1.Size = new System.Drawing.Size(320, 406);
            this.groupBox1.TabIndex = 13;
            this.groupBox1.TabStop = false;
            this.groupBox1.Text = "Lane Status";
            // 
            // groupBox8
            // 
            this.groupBox8.Controls.Add(this.btnNginxDownload);
            this.groupBox8.Controls.Add(this.txtZB_CPS3);
            this.groupBox8.Controls.Add(this.label3);
            this.groupBox8.Controls.Add(this.txtZB_CPS2);
            this.groupBox8.Controls.Add(this.label2);
            this.groupBox8.Controls.Add(this.txtZB_CPS1);
            this.groupBox8.Controls.Add(this.label1);
            this.groupBox8.Location = new System.Drawing.Point(6, 20);
            this.groupBox8.Name = "groupBox8";
            this.groupBox8.Size = new System.Drawing.Size(291, 116);
            this.groupBox8.TabIndex = 10;
            this.groupBox8.TabStop = false;
            this.groupBox8.Text = "ZedBox-CPS";
            // 
            // btnNginxDownload
            // 
            this.btnNginxDownload.Location = new System.Drawing.Point(184, 59);
            this.btnNginxDownload.Name = "btnNginxDownload";
            this.btnNginxDownload.Size = new System.Drawing.Size(75, 23);
            this.btnNginxDownload.TabIndex = 6;
            this.btnNginxDownload.Text = "Nginx Test";
            this.btnNginxDownload.UseVisualStyleBackColor = true;
            this.btnNginxDownload.Visible = false;
            this.btnNginxDownload.Click += new System.EventHandler(this.btnNginxDownload_Click);
            // 
            // txtZB_CPS3
            // 
            this.txtZB_CPS3.Location = new System.Drawing.Point(71, 68);
            this.txtZB_CPS3.Name = "txtZB_CPS3";
            this.txtZB_CPS3.Size = new System.Drawing.Size(33, 21);
            this.txtZB_CPS3.TabIndex = 5;
            // 
            // label3
            // 
            this.label3.AutoSize = true;
            this.label3.Location = new System.Drawing.Point(7, 71);
            this.label3.Name = "label3";
            this.label3.Size = new System.Drawing.Size(58, 12);
            this.label3.TabIndex = 4;
            this.label3.Text = "ZB_CPS3";
            // 
            // txtZB_CPS2
            // 
            this.txtZB_CPS2.Location = new System.Drawing.Point(71, 44);
            this.txtZB_CPS2.Name = "txtZB_CPS2";
            this.txtZB_CPS2.Size = new System.Drawing.Size(33, 21);
            this.txtZB_CPS2.TabIndex = 3;
            // 
            // label2
            // 
            this.label2.AutoSize = true;
            this.label2.Location = new System.Drawing.Point(7, 47);
            this.label2.Name = "label2";
            this.label2.Size = new System.Drawing.Size(58, 12);
            this.label2.TabIndex = 2;
            this.label2.Text = "ZB_CPS2";
            // 
            // txtZB_CPS1
            // 
            this.txtZB_CPS1.Location = new System.Drawing.Point(71, 18);
            this.txtZB_CPS1.Name = "txtZB_CPS1";
            this.txtZB_CPS1.Size = new System.Drawing.Size(33, 21);
            this.txtZB_CPS1.TabIndex = 1;
            // 
            // label1
            // 
            this.label1.AutoSize = true;
            this.label1.Location = new System.Drawing.Point(7, 21);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(58, 12);
            this.label1.TabIndex = 0;
            this.label1.Text = "ZB_CPS1";
            // 
            // groupBox7
            // 
            this.groupBox7.Controls.Add(this.rbLane6_Job_Done);
            this.groupBox7.Controls.Add(this.rbLane6_CPS_Done);
            this.groupBox7.Controls.Add(this.rbLane6_Job_Running);
            this.groupBox7.Controls.Add(this.rbLane6_Occupied);
            this.groupBox7.Controls.Add(this.rbLane6_CPS_Running);
            this.groupBox7.Location = new System.Drawing.Point(204, 267);
            this.groupBox7.Name = "groupBox7";
            this.groupBox7.Size = new System.Drawing.Size(93, 129);
            this.groupBox7.TabIndex = 9;
            this.groupBox7.TabStop = false;
            this.groupBox7.Text = "Lane6";
            // 
            // rbLane6_Job_Done
            // 
            this.rbLane6_Job_Done.AutoSize = true;
            this.rbLane6_Job_Done.Enabled = false;
            this.rbLane6_Job_Done.Location = new System.Drawing.Point(5, 105);
            this.rbLane6_Job_Done.Name = "rbLane6_Job_Done";
            this.rbLane6_Job_Done.Size = new System.Drawing.Size(77, 16);
            this.rbLane6_Job_Done.TabIndex = 19;
            this.rbLane6_Job_Done.Text = "Job Done";
            this.rbLane6_Job_Done.UseVisualStyleBackColor = true;
            // 
            // rbLane6_CPS_Done
            // 
            this.rbLane6_CPS_Done.AutoSize = true;
            this.rbLane6_CPS_Done.Enabled = false;
            this.rbLane6_CPS_Done.Location = new System.Drawing.Point(5, 61);
            this.rbLane6_CPS_Done.Name = "rbLane6_CPS_Done";
            this.rbLane6_CPS_Done.Size = new System.Drawing.Size(82, 16);
            this.rbLane6_CPS_Done.TabIndex = 17;
            this.rbLane6_CPS_Done.Text = "CPS Done";
            this.rbLane6_CPS_Done.UseVisualStyleBackColor = true;
            // 
            // rbLane6_Job_Running
            // 
            this.rbLane6_Job_Running.AutoSize = true;
            this.rbLane6_Job_Running.Enabled = false;
            this.rbLane6_Job_Running.Location = new System.Drawing.Point(5, 83);
            this.rbLane6_Job_Running.Name = "rbLane6_Job_Running";
            this.rbLane6_Job_Running.Size = new System.Drawing.Size(70, 16);
            this.rbLane6_Job_Running.TabIndex = 18;
            this.rbLane6_Job_Running.Text = "Job Run";
            this.rbLane6_Job_Running.UseVisualStyleBackColor = true;
            // 
            // rbLane6_Occupied
            // 
            this.rbLane6_Occupied.AutoSize = true;
            this.rbLane6_Occupied.Enabled = false;
            this.rbLane6_Occupied.Location = new System.Drawing.Point(5, 17);
            this.rbLane6_Occupied.Name = "rbLane6_Occupied";
            this.rbLane6_Occupied.Size = new System.Drawing.Size(78, 16);
            this.rbLane6_Occupied.TabIndex = 15;
            this.rbLane6_Occupied.Text = "Occupied";
            this.rbLane6_Occupied.UseVisualStyleBackColor = true;
            // 
            // rbLane6_CPS_Running
            // 
            this.rbLane6_CPS_Running.AutoSize = true;
            this.rbLane6_CPS_Running.Enabled = false;
            this.rbLane6_CPS_Running.Location = new System.Drawing.Point(5, 39);
            this.rbLane6_CPS_Running.Name = "rbLane6_CPS_Running";
            this.rbLane6_CPS_Running.Size = new System.Drawing.Size(75, 16);
            this.rbLane6_CPS_Running.TabIndex = 16;
            this.rbLane6_CPS_Running.Text = "CPS Run";
            this.rbLane6_CPS_Running.UseVisualStyleBackColor = true;
            // 
            // groupBox6
            // 
            this.groupBox6.Controls.Add(this.rbLane5_Job_Done);
            this.groupBox6.Controls.Add(this.rbLane5_CPS_Done);
            this.groupBox6.Controls.Add(this.rbLane5_Job_Running);
            this.groupBox6.Controls.Add(this.rbLane5_Occupied);
            this.groupBox6.Controls.Add(this.rbLane5_CPS_Running);
            this.groupBox6.Location = new System.Drawing.Point(105, 267);
            this.groupBox6.Name = "groupBox6";
            this.groupBox6.Size = new System.Drawing.Size(93, 129);
            this.groupBox6.TabIndex = 8;
            this.groupBox6.TabStop = false;
            this.groupBox6.Text = "Lane5";
            // 
            // rbLane5_Job_Done
            // 
            this.rbLane5_Job_Done.AutoSize = true;
            this.rbLane5_Job_Done.Enabled = false;
            this.rbLane5_Job_Done.Location = new System.Drawing.Point(3, 105);
            this.rbLane5_Job_Done.Name = "rbLane5_Job_Done";
            this.rbLane5_Job_Done.Size = new System.Drawing.Size(77, 16);
            this.rbLane5_Job_Done.TabIndex = 19;
            this.rbLane5_Job_Done.Text = "Job Done";
            this.rbLane5_Job_Done.UseVisualStyleBackColor = true;
            // 
            // rbLane5_CPS_Done
            // 
            this.rbLane5_CPS_Done.AutoSize = true;
            this.rbLane5_CPS_Done.Enabled = false;
            this.rbLane5_CPS_Done.Location = new System.Drawing.Point(3, 61);
            this.rbLane5_CPS_Done.Name = "rbLane5_CPS_Done";
            this.rbLane5_CPS_Done.Size = new System.Drawing.Size(82, 16);
            this.rbLane5_CPS_Done.TabIndex = 17;
            this.rbLane5_CPS_Done.Text = "CPS Done";
            this.rbLane5_CPS_Done.UseVisualStyleBackColor = true;
            // 
            // rbLane5_Job_Running
            // 
            this.rbLane5_Job_Running.AutoSize = true;
            this.rbLane5_Job_Running.Enabled = false;
            this.rbLane5_Job_Running.Location = new System.Drawing.Point(3, 83);
            this.rbLane5_Job_Running.Name = "rbLane5_Job_Running";
            this.rbLane5_Job_Running.Size = new System.Drawing.Size(70, 16);
            this.rbLane5_Job_Running.TabIndex = 18;
            this.rbLane5_Job_Running.Text = "Job Run";
            this.rbLane5_Job_Running.UseVisualStyleBackColor = true;
            // 
            // rbLane5_Occupied
            // 
            this.rbLane5_Occupied.AutoSize = true;
            this.rbLane5_Occupied.Enabled = false;
            this.rbLane5_Occupied.Location = new System.Drawing.Point(3, 17);
            this.rbLane5_Occupied.Name = "rbLane5_Occupied";
            this.rbLane5_Occupied.Size = new System.Drawing.Size(78, 16);
            this.rbLane5_Occupied.TabIndex = 15;
            this.rbLane5_Occupied.Text = "Occupied";
            this.rbLane5_Occupied.UseVisualStyleBackColor = true;
            // 
            // rbLane5_CPS_Running
            // 
            this.rbLane5_CPS_Running.AutoSize = true;
            this.rbLane5_CPS_Running.Enabled = false;
            this.rbLane5_CPS_Running.Location = new System.Drawing.Point(3, 39);
            this.rbLane5_CPS_Running.Name = "rbLane5_CPS_Running";
            this.rbLane5_CPS_Running.Size = new System.Drawing.Size(75, 16);
            this.rbLane5_CPS_Running.TabIndex = 16;
            this.rbLane5_CPS_Running.Text = "CPS Run";
            this.rbLane5_CPS_Running.UseVisualStyleBackColor = true;
            // 
            // groupBox5
            // 
            this.groupBox5.Controls.Add(this.rbLane4_Job_Done);
            this.groupBox5.Controls.Add(this.rbLane4_CPS_Done);
            this.groupBox5.Controls.Add(this.rbLane4_Job_Running);
            this.groupBox5.Controls.Add(this.rbLane4_Occupied);
            this.groupBox5.Controls.Add(this.rbLane4_CPS_Running);
            this.groupBox5.Location = new System.Drawing.Point(6, 267);
            this.groupBox5.Name = "groupBox5";
            this.groupBox5.Size = new System.Drawing.Size(93, 129);
            this.groupBox5.TabIndex = 7;
            this.groupBox5.TabStop = false;
            this.groupBox5.Text = "Lane4";
            // 
            // rbLane4_Job_Done
            // 
            this.rbLane4_Job_Done.AutoSize = true;
            this.rbLane4_Job_Done.Enabled = false;
            this.rbLane4_Job_Done.Location = new System.Drawing.Point(5, 105);
            this.rbLane4_Job_Done.Name = "rbLane4_Job_Done";
            this.rbLane4_Job_Done.Size = new System.Drawing.Size(77, 16);
            this.rbLane4_Job_Done.TabIndex = 19;
            this.rbLane4_Job_Done.Text = "Job Done";
            this.rbLane4_Job_Done.UseVisualStyleBackColor = true;
            // 
            // rbLane4_CPS_Done
            // 
            this.rbLane4_CPS_Done.AutoSize = true;
            this.rbLane4_CPS_Done.Enabled = false;
            this.rbLane4_CPS_Done.Location = new System.Drawing.Point(5, 61);
            this.rbLane4_CPS_Done.Name = "rbLane4_CPS_Done";
            this.rbLane4_CPS_Done.Size = new System.Drawing.Size(82, 16);
            this.rbLane4_CPS_Done.TabIndex = 17;
            this.rbLane4_CPS_Done.Text = "CPS Done";
            this.rbLane4_CPS_Done.UseVisualStyleBackColor = true;
            // 
            // rbLane4_Job_Running
            // 
            this.rbLane4_Job_Running.AutoSize = true;
            this.rbLane4_Job_Running.Enabled = false;
            this.rbLane4_Job_Running.Location = new System.Drawing.Point(5, 83);
            this.rbLane4_Job_Running.Name = "rbLane4_Job_Running";
            this.rbLane4_Job_Running.Size = new System.Drawing.Size(70, 16);
            this.rbLane4_Job_Running.TabIndex = 18;
            this.rbLane4_Job_Running.Text = "Job Run";
            this.rbLane4_Job_Running.UseVisualStyleBackColor = true;
            // 
            // rbLane4_Occupied
            // 
            this.rbLane4_Occupied.AutoSize = true;
            this.rbLane4_Occupied.Enabled = false;
            this.rbLane4_Occupied.Location = new System.Drawing.Point(5, 17);
            this.rbLane4_Occupied.Name = "rbLane4_Occupied";
            this.rbLane4_Occupied.Size = new System.Drawing.Size(78, 16);
            this.rbLane4_Occupied.TabIndex = 15;
            this.rbLane4_Occupied.Text = "Occupied";
            this.rbLane4_Occupied.UseVisualStyleBackColor = true;
            // 
            // rbLane4_CPS_Running
            // 
            this.rbLane4_CPS_Running.AutoSize = true;
            this.rbLane4_CPS_Running.Enabled = false;
            this.rbLane4_CPS_Running.Location = new System.Drawing.Point(5, 39);
            this.rbLane4_CPS_Running.Name = "rbLane4_CPS_Running";
            this.rbLane4_CPS_Running.Size = new System.Drawing.Size(75, 16);
            this.rbLane4_CPS_Running.TabIndex = 16;
            this.rbLane4_CPS_Running.Text = "CPS Run";
            this.rbLane4_CPS_Running.UseVisualStyleBackColor = true;
            // 
            // groupBox4
            // 
            this.groupBox4.Controls.Add(this.rbLane3_Job_Done);
            this.groupBox4.Controls.Add(this.rbLane3_CPS_Done);
            this.groupBox4.Controls.Add(this.rbLane3_CPS_Running);
            this.groupBox4.Controls.Add(this.rbLane3_Job_Running);
            this.groupBox4.Controls.Add(this.rbLane3_Occupied);
            this.groupBox4.Location = new System.Drawing.Point(204, 142);
            this.groupBox4.Name = "groupBox4";
            this.groupBox4.Size = new System.Drawing.Size(93, 119);
            this.groupBox4.TabIndex = 6;
            this.groupBox4.TabStop = false;
            this.groupBox4.Text = "Lane3";
            // 
            // rbLane3_Job_Done
            // 
            this.rbLane3_Job_Done.AutoSize = true;
            this.rbLane3_Job_Done.Enabled = false;
            this.rbLane3_Job_Done.Location = new System.Drawing.Point(6, 103);
            this.rbLane3_Job_Done.Name = "rbLane3_Job_Done";
            this.rbLane3_Job_Done.Size = new System.Drawing.Size(77, 16);
            this.rbLane3_Job_Done.TabIndex = 19;
            this.rbLane3_Job_Done.Text = "Job Done";
            this.rbLane3_Job_Done.UseVisualStyleBackColor = true;
            // 
            // rbLane3_CPS_Done
            // 
            this.rbLane3_CPS_Done.AutoSize = true;
            this.rbLane3_CPS_Done.Enabled = false;
            this.rbLane3_CPS_Done.Location = new System.Drawing.Point(6, 59);
            this.rbLane3_CPS_Done.Name = "rbLane3_CPS_Done";
            this.rbLane3_CPS_Done.Size = new System.Drawing.Size(82, 16);
            this.rbLane3_CPS_Done.TabIndex = 17;
            this.rbLane3_CPS_Done.Text = "CPS Done";
            this.rbLane3_CPS_Done.UseVisualStyleBackColor = true;
            // 
            // rbLane3_CPS_Running
            // 
            this.rbLane3_CPS_Running.AutoSize = true;
            this.rbLane3_CPS_Running.Enabled = false;
            this.rbLane3_CPS_Running.Location = new System.Drawing.Point(6, 37);
            this.rbLane3_CPS_Running.Name = "rbLane3_CPS_Running";
            this.rbLane3_CPS_Running.Size = new System.Drawing.Size(75, 16);
            this.rbLane3_CPS_Running.TabIndex = 16;
            this.rbLane3_CPS_Running.Text = "CPS Run";
            this.rbLane3_CPS_Running.UseVisualStyleBackColor = true;
            // 
            // rbLane3_Job_Running
            // 
            this.rbLane3_Job_Running.AutoSize = true;
            this.rbLane3_Job_Running.Enabled = false;
            this.rbLane3_Job_Running.Location = new System.Drawing.Point(6, 81);
            this.rbLane3_Job_Running.Name = "rbLane3_Job_Running";
            this.rbLane3_Job_Running.Size = new System.Drawing.Size(70, 16);
            this.rbLane3_Job_Running.TabIndex = 18;
            this.rbLane3_Job_Running.Text = "Job Run";
            this.rbLane3_Job_Running.UseVisualStyleBackColor = true;
            // 
            // rbLane3_Occupied
            // 
            this.rbLane3_Occupied.AutoSize = true;
            this.rbLane3_Occupied.Enabled = false;
            this.rbLane3_Occupied.Location = new System.Drawing.Point(6, 15);
            this.rbLane3_Occupied.Name = "rbLane3_Occupied";
            this.rbLane3_Occupied.Size = new System.Drawing.Size(78, 16);
            this.rbLane3_Occupied.TabIndex = 15;
            this.rbLane3_Occupied.Text = "Occupied";
            this.rbLane3_Occupied.UseVisualStyleBackColor = true;
            // 
            // groupBox3
            // 
            this.groupBox3.Controls.Add(this.rbLane2_Job_Done);
            this.groupBox3.Controls.Add(this.rbLane2_CPS_Done);
            this.groupBox3.Controls.Add(this.rbLane2_Job_Running);
            this.groupBox3.Controls.Add(this.rbLane2_Occupied);
            this.groupBox3.Controls.Add(this.rbLane2_CPS_Running);
            this.groupBox3.Location = new System.Drawing.Point(105, 142);
            this.groupBox3.Name = "groupBox3";
            this.groupBox3.Size = new System.Drawing.Size(93, 119);
            this.groupBox3.TabIndex = 5;
            this.groupBox3.TabStop = false;
            this.groupBox3.Text = "Lane2";
            // 
            // rbLane2_Job_Done
            // 
            this.rbLane2_Job_Done.AutoSize = true;
            this.rbLane2_Job_Done.Enabled = false;
            this.rbLane2_Job_Done.Location = new System.Drawing.Point(6, 103);
            this.rbLane2_Job_Done.Name = "rbLane2_Job_Done";
            this.rbLane2_Job_Done.Size = new System.Drawing.Size(77, 16);
            this.rbLane2_Job_Done.TabIndex = 14;
            this.rbLane2_Job_Done.Text = "Job Done";
            this.rbLane2_Job_Done.UseVisualStyleBackColor = true;
            // 
            // rbLane2_CPS_Done
            // 
            this.rbLane2_CPS_Done.AutoSize = true;
            this.rbLane2_CPS_Done.Enabled = false;
            this.rbLane2_CPS_Done.Location = new System.Drawing.Point(6, 59);
            this.rbLane2_CPS_Done.Name = "rbLane2_CPS_Done";
            this.rbLane2_CPS_Done.Size = new System.Drawing.Size(82, 16);
            this.rbLane2_CPS_Done.TabIndex = 12;
            this.rbLane2_CPS_Done.Text = "CPS Done";
            this.rbLane2_CPS_Done.UseVisualStyleBackColor = true;
            // 
            // rbLane2_Job_Running
            // 
            this.rbLane2_Job_Running.AutoSize = true;
            this.rbLane2_Job_Running.Enabled = false;
            this.rbLane2_Job_Running.Location = new System.Drawing.Point(6, 81);
            this.rbLane2_Job_Running.Name = "rbLane2_Job_Running";
            this.rbLane2_Job_Running.Size = new System.Drawing.Size(70, 16);
            this.rbLane2_Job_Running.TabIndex = 13;
            this.rbLane2_Job_Running.Text = "Job Run";
            this.rbLane2_Job_Running.UseVisualStyleBackColor = true;
            // 
            // rbLane2_Occupied
            // 
            this.rbLane2_Occupied.AutoSize = true;
            this.rbLane2_Occupied.Enabled = false;
            this.rbLane2_Occupied.Location = new System.Drawing.Point(6, 15);
            this.rbLane2_Occupied.Name = "rbLane2_Occupied";
            this.rbLane2_Occupied.Size = new System.Drawing.Size(78, 16);
            this.rbLane2_Occupied.TabIndex = 10;
            this.rbLane2_Occupied.Text = "Occupied";
            this.rbLane2_Occupied.UseVisualStyleBackColor = true;
            // 
            // rbLane2_CPS_Running
            // 
            this.rbLane2_CPS_Running.AutoSize = true;
            this.rbLane2_CPS_Running.Enabled = false;
            this.rbLane2_CPS_Running.Location = new System.Drawing.Point(6, 37);
            this.rbLane2_CPS_Running.Name = "rbLane2_CPS_Running";
            this.rbLane2_CPS_Running.Size = new System.Drawing.Size(75, 16);
            this.rbLane2_CPS_Running.TabIndex = 11;
            this.rbLane2_CPS_Running.Text = "CPS Run";
            this.rbLane2_CPS_Running.UseVisualStyleBackColor = true;
            // 
            // groupBox2
            // 
            this.groupBox2.Controls.Add(this.rbLane1_Job_Done);
            this.groupBox2.Controls.Add(this.rbLane1_Job_Running);
            this.groupBox2.Controls.Add(this.rbLane1_CPS_Done);
            this.groupBox2.Controls.Add(this.rbLane1_CPS_Running);
            this.groupBox2.Controls.Add(this.rbLane1_Occupied);
            this.groupBox2.Location = new System.Drawing.Point(6, 142);
            this.groupBox2.Name = "groupBox2";
            this.groupBox2.Size = new System.Drawing.Size(93, 119);
            this.groupBox2.TabIndex = 0;
            this.groupBox2.TabStop = false;
            this.groupBox2.Text = "Lane1";
            // 
            // rbLane1_Job_Done
            // 
            this.rbLane1_Job_Done.AutoSize = true;
            this.rbLane1_Job_Done.Enabled = false;
            this.rbLane1_Job_Done.Location = new System.Drawing.Point(6, 103);
            this.rbLane1_Job_Done.Name = "rbLane1_Job_Done";
            this.rbLane1_Job_Done.Size = new System.Drawing.Size(77, 16);
            this.rbLane1_Job_Done.TabIndex = 9;
            this.rbLane1_Job_Done.Text = "Job Done";
            this.rbLane1_Job_Done.UseVisualStyleBackColor = true;
            // 
            // rbLane1_Job_Running
            // 
            this.rbLane1_Job_Running.AutoSize = true;
            this.rbLane1_Job_Running.Enabled = false;
            this.rbLane1_Job_Running.Location = new System.Drawing.Point(6, 81);
            this.rbLane1_Job_Running.Name = "rbLane1_Job_Running";
            this.rbLane1_Job_Running.Size = new System.Drawing.Size(70, 16);
            this.rbLane1_Job_Running.TabIndex = 8;
            this.rbLane1_Job_Running.Text = "Job Run";
            this.rbLane1_Job_Running.UseVisualStyleBackColor = true;
            // 
            // rbLane1_CPS_Done
            // 
            this.rbLane1_CPS_Done.AutoSize = true;
            this.rbLane1_CPS_Done.Enabled = false;
            this.rbLane1_CPS_Done.Location = new System.Drawing.Point(6, 59);
            this.rbLane1_CPS_Done.Name = "rbLane1_CPS_Done";
            this.rbLane1_CPS_Done.Size = new System.Drawing.Size(82, 16);
            this.rbLane1_CPS_Done.TabIndex = 7;
            this.rbLane1_CPS_Done.Text = "CPS Done";
            this.rbLane1_CPS_Done.UseVisualStyleBackColor = true;
            // 
            // rbLane1_CPS_Running
            // 
            this.rbLane1_CPS_Running.AutoSize = true;
            this.rbLane1_CPS_Running.Enabled = false;
            this.rbLane1_CPS_Running.Location = new System.Drawing.Point(6, 37);
            this.rbLane1_CPS_Running.Name = "rbLane1_CPS_Running";
            this.rbLane1_CPS_Running.Size = new System.Drawing.Size(75, 16);
            this.rbLane1_CPS_Running.TabIndex = 6;
            this.rbLane1_CPS_Running.Text = "CPS Run";
            this.rbLane1_CPS_Running.UseVisualStyleBackColor = true;
            // 
            // rbLane1_Occupied
            // 
            this.rbLane1_Occupied.AutoSize = true;
            this.rbLane1_Occupied.Enabled = false;
            this.rbLane1_Occupied.Location = new System.Drawing.Point(6, 15);
            this.rbLane1_Occupied.Name = "rbLane1_Occupied";
            this.rbLane1_Occupied.Size = new System.Drawing.Size(78, 16);
            this.rbLane1_Occupied.TabIndex = 5;
            this.rbLane1_Occupied.Text = "Occupied";
            this.rbLane1_Occupied.UseVisualStyleBackColor = true;
            // 
            // lblBlockNum
            // 
            this.lblBlockNum.AutoSize = true;
            this.lblBlockNum.Location = new System.Drawing.Point(811, 469);
            this.lblBlockNum.Name = "lblBlockNum";
            this.lblBlockNum.Size = new System.Drawing.Size(38, 12);
            this.lblBlockNum.TabIndex = 14;
            this.lblBlockNum.Text = "label4";
            // 
            // lblThreadCount
            // 
            this.lblThreadCount.AutoSize = true;
            this.lblThreadCount.Location = new System.Drawing.Point(1138, 469);
            this.lblThreadCount.Name = "lblThreadCount";
            this.lblThreadCount.Size = new System.Drawing.Size(38, 12);
            this.lblThreadCount.TabIndex = 15;
            this.lblThreadCount.Text = "label4";
            // 
            // Form1
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 12F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1212, 489);
            this.Controls.Add(this.lblThreadCount);
            this.Controls.Add(this.lblBlockNum);
            this.Controls.Add(this.groupBox1);
            this.Controls.Add(this.lbl_Current_Time);
            this.Controls.Add(this.tabControl);
            this.Controls.Add(this.menuStrip1);
            this.MainMenuStrip = this.menuStrip1;
            this.Name = "Form1";
            this.Text = "LTSP_Management";
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.Form1_FormClosing);
            this.FormClosed += new System.Windows.Forms.FormClosedEventHandler(this.Form1_FormClosed);
            this.Load += new System.EventHandler(this.Form1_Load);
            this.ControlRemoved += new System.Windows.Forms.ControlEventHandler(this.Form1_ControlRemoved);
            this.menuStrip1.ResumeLayout(false);
            this.menuStrip1.PerformLayout();
            this.tabControl.ResumeLayout(false);
            this.tabIOList.ResumeLayout(false);
            this.tabPage1.ResumeLayout(false);
            this.tabPage1.PerformLayout();
            this.groupBox1.ResumeLayout(false);
            this.groupBox8.ResumeLayout(false);
            this.groupBox8.PerformLayout();
            this.groupBox7.ResumeLayout(false);
            this.groupBox7.PerformLayout();
            this.groupBox6.ResumeLayout(false);
            this.groupBox6.PerformLayout();
            this.groupBox5.ResumeLayout(false);
            this.groupBox5.PerformLayout();
            this.groupBox4.ResumeLayout(false);
            this.groupBox4.PerformLayout();
            this.groupBox3.ResumeLayout(false);
            this.groupBox3.PerformLayout();
            this.groupBox2.ResumeLayout(false);
            this.groupBox2.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.TextBox txtEvent;
        private System.Windows.Forms.MenuStrip menuStrip1;
        private System.Windows.Forms.ToolStripMenuItem setupToolStripMenuItem;
        private System.Windows.Forms.Timer tmrService;
        private System.Windows.Forms.TabControl tabControl;
        private System.Windows.Forms.TabPage tabIOList;
        private System.Windows.Forms.ListView lvIOViewer;
        private System.Windows.Forms.Timer displayTimer;
        private System.Windows.Forms.Label lbl_Current_Time;
        private System.Windows.Forms.Timer timer1;
        private System.Windows.Forms.TabPage tabPage1;
        private System.Windows.Forms.GroupBox groupBox1;
        private System.Windows.Forms.GroupBox groupBox2;
        private System.Windows.Forms.GroupBox groupBox4;
        private System.Windows.Forms.GroupBox groupBox3;
        private System.Windows.Forms.GroupBox groupBox7;
        private System.Windows.Forms.GroupBox groupBox6;
        private System.Windows.Forms.GroupBox groupBox5;
        private System.Windows.Forms.CheckBox rbLane6_Job_Done;
        private System.Windows.Forms.CheckBox rbLane6_CPS_Done;
        private System.Windows.Forms.CheckBox rbLane6_Job_Running;
        private System.Windows.Forms.CheckBox rbLane6_Occupied;
        private System.Windows.Forms.CheckBox rbLane6_CPS_Running;
        private System.Windows.Forms.CheckBox rbLane5_Job_Done;
        private System.Windows.Forms.CheckBox rbLane5_CPS_Done;
        private System.Windows.Forms.CheckBox rbLane5_Job_Running;
        private System.Windows.Forms.CheckBox rbLane5_Occupied;
        private System.Windows.Forms.CheckBox rbLane5_CPS_Running;
        private System.Windows.Forms.CheckBox rbLane4_Job_Done;
        private System.Windows.Forms.CheckBox rbLane4_CPS_Done;
        private System.Windows.Forms.CheckBox rbLane4_Job_Running;
        private System.Windows.Forms.CheckBox rbLane4_Occupied;
        private System.Windows.Forms.CheckBox rbLane4_CPS_Running;
        private System.Windows.Forms.CheckBox rbLane3_Job_Done;
        private System.Windows.Forms.CheckBox rbLane3_CPS_Done;
        private System.Windows.Forms.CheckBox rbLane3_CPS_Running;
        private System.Windows.Forms.CheckBox rbLane3_Job_Running;
        private System.Windows.Forms.CheckBox rbLane3_Occupied;
        private System.Windows.Forms.CheckBox rbLane2_Job_Done;
        private System.Windows.Forms.CheckBox rbLane2_CPS_Done;
        private System.Windows.Forms.CheckBox rbLane2_Job_Running;
        private System.Windows.Forms.CheckBox rbLane2_Occupied;
        private System.Windows.Forms.CheckBox rbLane2_CPS_Running;
        private System.Windows.Forms.CheckBox rbLane1_Job_Done;
        private System.Windows.Forms.CheckBox rbLane1_Job_Running;
        private System.Windows.Forms.CheckBox rbLane1_CPS_Done;
        private System.Windows.Forms.CheckBox rbLane1_CPS_Running;
        private System.Windows.Forms.CheckBox rbLane1_Occupied;
        private System.Windows.Forms.GroupBox groupBox8;
        private System.Windows.Forms.TextBox txtZB_CPS3;
        private System.Windows.Forms.Label label3;
        private System.Windows.Forms.TextBox txtZB_CPS2;
        private System.Windows.Forms.Label label2;
        private System.Windows.Forms.TextBox txtZB_CPS1;
        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.Button btnNginxDownload;
        private System.Windows.Forms.Label lblBlockNum;
        private System.Windows.Forms.Label lblThreadCount;
    }
}

