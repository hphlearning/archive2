namespace Archive
{
    partial class Form1
    {
        /// <summary>
        /// 必需的设计器变量。
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// 清理所有正在使用的资源。
        /// </summary>
        /// <param name="disposing">如果应释放托管资源，为 true；否则为 false。</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows 窗体设计器生成的代码

        /// <summary>
        /// 设计器支持所需的方法 - 不要修改
        /// 使用代码编辑器修改此方法的内容。
        /// </summary>
        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            this.btnLoadFolder = new System.Windows.Forms.Button();
            this.lblStatus = new System.Windows.Forms.Label();
            this.pictureBoxPreview = new System.Windows.Forms.PictureBox();
            this.listBoxDrivers = new System.Windows.Forms.ListBox();
            this.txtEditName = new System.Windows.Forms.TextBox();
            this.btnConfirm = new System.Windows.Forms.Button();
            this.btnLoadArchive = new System.Windows.Forms.Button();
            this.lblFileNamePreview = new System.Windows.Forms.Label();
            this.chkIsDriver = new System.Windows.Forms.CheckBox();
            this.btnOpenFolder = new System.Windows.Forms.Button();
            this.chkMonitor = new System.Windows.Forms.CheckBox();
            this.timerClipboard = new System.Windows.Forms.Timer(this.components);
            this.btnManage = new System.Windows.Forms.Button();
            this.btnUndo = new System.Windows.Forms.Button();
            this.btnSkip = new System.Windows.Forms.Button();
            this.chkSimpleMode = new System.Windows.Forms.CheckBox();
            this.btnManageSchool = new System.Windows.Forms.Button();
            this.chkAddSchoolPrefix = new System.Windows.Forms.CheckBox();
            this.picAvatar = new System.Windows.Forms.PictureBox();
            this.label1 = new System.Windows.Forms.Label();
            this.btnCopyReport = new System.Windows.Forms.Button();
            this.chkAutoClipboard = new System.Windows.Forms.CheckBox();
            this.btnOCR = new System.Windows.Forms.Button();
            this.chkAutoOCR = new System.Windows.Forms.CheckBox();
            this.btnCreateZip = new System.Windows.Forms.Button();
            this.btnShortcut = new System.Windows.Forms.Button();
            this.btnHelp = new System.Windows.Forms.Button();
            ((System.ComponentModel.ISupportInitialize)(this.pictureBoxPreview)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.picAvatar)).BeginInit();
            this.SuspendLayout();
            // 
            // btnLoadFolder
            // 
            this.btnLoadFolder.Location = new System.Drawing.Point(205, 13);
            this.btnLoadFolder.Name = "btnLoadFolder";
            this.btnLoadFolder.Size = new System.Drawing.Size(177, 37);
            this.btnLoadFolder.TabIndex = 0;
            this.btnLoadFolder.Text = "加载图片文件夹";
            this.btnLoadFolder.UseVisualStyleBackColor = true;
            this.btnLoadFolder.Click += new System.EventHandler(this.btnLoadFolder_Click);
            // 
            // lblStatus
            // 
            this.lblStatus.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.lblStatus.AutoSize = true;
            this.lblStatus.Location = new System.Drawing.Point(412, 22);
            this.lblStatus.Name = "lblStatus";
            this.lblStatus.Size = new System.Drawing.Size(188, 18);
            this.lblStatus.TabIndex = 1;
            this.lblStatus.Text = "准备就绪，请加载图片";
            this.lblStatus.Click += new System.EventHandler(this.lblStatus_Click);
            // 
            // pictureBoxPreview
            // 
            this.pictureBoxPreview.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.pictureBoxPreview.Location = new System.Drawing.Point(678, 272);
            this.pictureBoxPreview.Name = "pictureBoxPreview";
            this.pictureBoxPreview.Size = new System.Drawing.Size(654, 666);
            this.pictureBoxPreview.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom;
            this.pictureBoxPreview.TabIndex = 2;
            this.pictureBoxPreview.TabStop = false;
            // 
            // listBoxDrivers
            // 
            this.listBoxDrivers.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left)));
            this.listBoxDrivers.FormattingEnabled = true;
            this.listBoxDrivers.ItemHeight = 18;
            this.listBoxDrivers.Location = new System.Drawing.Point(1, 89);
            this.listBoxDrivers.Name = "listBoxDrivers";
            this.listBoxDrivers.Size = new System.Drawing.Size(298, 850);
            this.listBoxDrivers.TabIndex = 3;
            this.listBoxDrivers.Click += new System.EventHandler(this.listBoxDrivers_SelectedIndexChanged);
            this.listBoxDrivers.DoubleClick += new System.EventHandler(this.listBoxDrivers_DoubleClick);
            // 
            // txtEditName
            // 
            this.txtEditName.Location = new System.Drawing.Point(24, 56);
            this.txtEditName.Name = "txtEditName";
            this.txtEditName.Size = new System.Drawing.Size(166, 28);
            this.txtEditName.TabIndex = 4;
            this.txtEditName.TextChanged += new System.EventHandler(this.txtEditName_TextChanged);
            // 
            // btnConfirm
            // 
            this.btnConfirm.Location = new System.Drawing.Point(262, 56);
            this.btnConfirm.Name = "btnConfirm";
            this.btnConfirm.Size = new System.Drawing.Size(120, 28);
            this.btnConfirm.TabIndex = 5;
            this.btnConfirm.Text = "确认归档";
            this.btnConfirm.UseVisualStyleBackColor = true;
            this.btnConfirm.Click += new System.EventHandler(this.btnConfirm_Click);
            // 
            // btnLoadArchive
            // 
            this.btnLoadArchive.Location = new System.Drawing.Point(24, 12);
            this.btnLoadArchive.Name = "btnLoadArchive";
            this.btnLoadArchive.Size = new System.Drawing.Size(130, 38);
            this.btnLoadArchive.TabIndex = 6;
            this.btnLoadArchive.Text = "加载压缩包";
            this.btnLoadArchive.UseVisualStyleBackColor = true;
            this.btnLoadArchive.Click += new System.EventHandler(this.btnLoadArchive_Click);
            // 
            // lblFileNamePreview
            // 
            this.lblFileNamePreview.AutoSize = true;
            this.lblFileNamePreview.Font = new System.Drawing.Font("宋体", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.lblFileNamePreview.ForeColor = System.Drawing.Color.Red;
            this.lblFileNamePreview.Location = new System.Drawing.Point(325, 206);
            this.lblFileNamePreview.Name = "lblFileNamePreview";
            this.lblFileNamePreview.Size = new System.Drawing.Size(161, 24);
            this.lblFileNamePreview.TabIndex = 7;
            this.lblFileNamePreview.Text = "文件名预览..";
            this.lblFileNamePreview.Click += new System.EventHandler(this.lblFileNamePreview_Click);
            // 
            // chkIsDriver
            // 
            this.chkIsDriver.AutoSize = true;
            this.chkIsDriver.Location = new System.Drawing.Point(329, 91);
            this.chkIsDriver.Name = "chkIsDriver";
            this.chkIsDriver.Size = new System.Drawing.Size(106, 22);
            this.chkIsDriver.TabIndex = 8;
            this.chkIsDriver.Text = "我是司机";
            this.chkIsDriver.UseVisualStyleBackColor = true;
            this.chkIsDriver.CheckedChanged += new System.EventHandler(this.chkIsDriver_CheckedChanged_1);
            // 
            // btnOpenFolder
            // 
            this.btnOpenFolder.Location = new System.Drawing.Point(441, 82);
            this.btnOpenFolder.Name = "btnOpenFolder";
            this.btnOpenFolder.Size = new System.Drawing.Size(145, 38);
            this.btnOpenFolder.TabIndex = 9;
            this.btnOpenFolder.Text = "打开归档目录";
            this.btnOpenFolder.UseVisualStyleBackColor = true;
            this.btnOpenFolder.Click += new System.EventHandler(this.btnOpenFolder_Click);
            // 
            // chkMonitor
            // 
            this.chkMonitor.AutoSize = true;
            this.chkMonitor.Location = new System.Drawing.Point(592, 91);
            this.chkMonitor.Name = "chkMonitor";
            this.chkMonitor.Size = new System.Drawing.Size(178, 22);
            this.chkMonitor.TabIndex = 10;
            this.chkMonitor.Text = "开启微信截图监听";
            this.chkMonitor.UseVisualStyleBackColor = true;
            this.chkMonitor.CheckedChanged += new System.EventHandler(this.chkMonitor_CheckedChanged);
            // 
            // timerClipboard
            // 
            this.timerClipboard.Interval = 1000;
            this.timerClipboard.Tick += new System.EventHandler(this.timerClipboard_Tick);
            // 
            // btnManage
            // 
            this.btnManage.Location = new System.Drawing.Point(321, 127);
            this.btnManage.Name = "btnManage";
            this.btnManage.Size = new System.Drawing.Size(114, 29);
            this.btnManage.TabIndex = 11;
            this.btnManage.Text = "管理名单";
            this.btnManage.UseVisualStyleBackColor = true;
            this.btnManage.Click += new System.EventHandler(this.btnManage_Click);
            // 
            // btnUndo
            // 
            this.btnUndo.BackColor = System.Drawing.Color.Yellow;
            this.btnUndo.Location = new System.Drawing.Point(592, 128);
            this.btnUndo.Name = "btnUndo";
            this.btnUndo.Size = new System.Drawing.Size(145, 29);
            this.btnUndo.TabIndex = 13;
            this.btnUndo.Text = "撤销上一次保存";
            this.btnUndo.UseVisualStyleBackColor = false;
            this.btnUndo.Click += new System.EventHandler(this.btnUndo_Click);
            // 
            // btnSkip
            // 
            this.btnSkip.BackColor = System.Drawing.Color.LightSalmon;
            this.btnSkip.Location = new System.Drawing.Point(472, 127);
            this.btnSkip.Name = "btnSkip";
            this.btnSkip.Size = new System.Drawing.Size(93, 29);
            this.btnSkip.TabIndex = 14;
            this.btnSkip.Text = "跳过此图";
            this.btnSkip.UseVisualStyleBackColor = false;
            this.btnSkip.Click += new System.EventHandler(this.btnSkip_Click);
            // 
            // chkSimpleMode
            // 
            this.chkSimpleMode.AutoSize = true;
            this.chkSimpleMode.Checked = true;
            this.chkSimpleMode.CheckState = System.Windows.Forms.CheckState.Checked;
            this.chkSimpleMode.Location = new System.Drawing.Point(776, 91);
            this.chkSimpleMode.Name = "chkSimpleMode";
            this.chkSimpleMode.Size = new System.Drawing.Size(205, 22);
            this.chkSimpleMode.TabIndex = 15;
            this.chkSimpleMode.Text = "极简命名 (黄江模式)";
            this.chkSimpleMode.UseVisualStyleBackColor = true;
            this.chkSimpleMode.CheckedChanged += new System.EventHandler(this.chkSimpleMode_CheckedChanged);
            // 
            // btnManageSchool
            // 
            this.btnManageSchool.Location = new System.Drawing.Point(762, 127);
            this.btnManageSchool.Name = "btnManageSchool";
            this.btnManageSchool.Size = new System.Drawing.Size(103, 28);
            this.btnManageSchool.TabIndex = 16;
            this.btnManageSchool.Text = "学校管理";
            this.btnManageSchool.UseVisualStyleBackColor = true;
            this.btnManageSchool.Click += new System.EventHandler(this.btnManageSchool_Click);
            // 
            // chkAddSchoolPrefix
            // 
            this.chkAddSchoolPrefix.AutoSize = true;
            this.chkAddSchoolPrefix.Location = new System.Drawing.Point(987, 89);
            this.chkAddSchoolPrefix.Name = "chkAddSchoolPrefix";
            this.chkAddSchoolPrefix.Size = new System.Drawing.Size(178, 22);
            this.chkAddSchoolPrefix.TabIndex = 17;
            this.chkAddSchoolPrefix.Text = "文件名前有学校名";
            this.chkAddSchoolPrefix.UseVisualStyleBackColor = true;
            // 
            // picAvatar
            // 
            this.picAvatar.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.picAvatar.Location = new System.Drawing.Point(297, 438);
            this.picAvatar.Name = "picAvatar";
            this.picAvatar.Size = new System.Drawing.Size(375, 500);
            this.picAvatar.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom;
            this.picAvatar.TabIndex = 18;
            this.picAvatar.TabStop = false;
            this.picAvatar.Visible = false;
            // 
            // label1
            // 
            this.label1.AutoSize = true;
            this.label1.Location = new System.Drawing.Point(305, 169);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(1025, 18);
            this.label1.TabIndex = 19;
            this.label1.Text = "[Ctrl+Q]搜索 [Ctrl+S]保存 [Ctrl+Z]撤销 [Shift+Enter]强制归档 [Ctrl+D]OCR识别 [Ctrl+右键]下一个 [C" +
    "trl+左键]上一个";
            this.label1.Click += new System.EventHandler(this.label1_Click);
            // 
            // btnCopyReport
            // 
            this.btnCopyReport.BackColor = System.Drawing.Color.LawnGreen;
            this.btnCopyReport.Location = new System.Drawing.Point(903, 128);
            this.btnCopyReport.Name = "btnCopyReport";
            this.btnCopyReport.Size = new System.Drawing.Size(130, 28);
            this.btnCopyReport.TabIndex = 20;
            this.btnCopyReport.Text = "复制统计结果";
            this.btnCopyReport.UseVisualStyleBackColor = false;
            this.btnCopyReport.Click += new System.EventHandler(this.btnCopyReport_Click);
            // 
            // chkAutoClipboard
            // 
            this.chkAutoClipboard.AutoSize = true;
            this.chkAutoClipboard.Location = new System.Drawing.Point(1040, 128);
            this.chkAutoClipboard.Name = "chkAutoClipboard";
            this.chkAutoClipboard.Size = new System.Drawing.Size(205, 22);
            this.chkAutoClipboard.TabIndex = 21;
            this.chkAutoClipboard.Text = "复制即导入 (Ctrl+C)";
            this.chkAutoClipboard.UseVisualStyleBackColor = true;
            this.chkAutoClipboard.CheckedChanged += new System.EventHandler(this.chkAutoClipboard_CheckedChanged);
            // 
            // btnOCR
            // 
            this.btnOCR.Location = new System.Drawing.Point(1171, 190);
            this.btnOCR.Name = "btnOCR";
            this.btnOCR.Size = new System.Drawing.Size(110, 32);
            this.btnOCR.TabIndex = 22;
            this.btnOCR.Text = "OCR 识别";
            this.btnOCR.UseVisualStyleBackColor = true;
            this.btnOCR.Click += new System.EventHandler(this.btnOCR_Click);
            // 
            // chkAutoOCR
            // 
            this.chkAutoOCR.AutoSize = true;
            this.chkAutoOCR.Location = new System.Drawing.Point(1171, 89);
            this.chkAutoOCR.Name = "chkAutoOCR";
            this.chkAutoOCR.Size = new System.Drawing.Size(133, 22);
            this.chkAutoOCR.TabIndex = 23;
            this.chkAutoOCR.Text = "自动OCR识别";
            this.chkAutoOCR.UseVisualStyleBackColor = true;
            // 
            // btnCreateZip
            // 
            this.btnCreateZip.Location = new System.Drawing.Point(1022, 190);
            this.btnCreateZip.Name = "btnCreateZip";
            this.btnCreateZip.Size = new System.Drawing.Size(120, 32);
            this.btnCreateZip.TabIndex = 24;
            this.btnCreateZip.Text = "生成压缩包";
            this.btnCreateZip.UseVisualStyleBackColor = true;
            this.btnCreateZip.Click += new System.EventHandler(this.btnCreateZip_Click);
            // 
            // btnShortcut
            // 
            this.btnShortcut.Location = new System.Drawing.Point(857, 190);
            this.btnShortcut.Name = "btnShortcut";
            this.btnShortcut.Size = new System.Drawing.Size(143, 31);
            this.btnShortcut.TabIndex = 25;
            this.btnShortcut.Text = "生成快捷方式";
            this.btnShortcut.UseVisualStyleBackColor = true;
            this.btnShortcut.Click += new System.EventHandler(this.btnShortcut_Click);
            // 
            // btnHelp
            // 
            this.btnHelp.Location = new System.Drawing.Point(729, 191);
            this.btnHelp.Name = "btnHelp";
            this.btnHelp.Size = new System.Drawing.Size(106, 31);
            this.btnHelp.TabIndex = 26;
            this.btnHelp.Text = "使用说明";
            this.btnHelp.UseVisualStyleBackColor = true;
            this.btnHelp.Click += new System.EventHandler(this.btnHelp_Click);
            // 
            // Form1
            // 
            this.AllowDrop = true;
            this.AutoScaleDimensions = new System.Drawing.SizeF(9F, 18F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1332, 935);
            this.Controls.Add(this.btnHelp);
            this.Controls.Add(this.btnShortcut);
            this.Controls.Add(this.btnCreateZip);
            this.Controls.Add(this.chkAutoOCR);
            this.Controls.Add(this.btnOCR);
            this.Controls.Add(this.chkAutoClipboard);
            this.Controls.Add(this.btnCopyReport);
            this.Controls.Add(this.label1);
            this.Controls.Add(this.picAvatar);
            this.Controls.Add(this.chkAddSchoolPrefix);
            this.Controls.Add(this.btnManageSchool);
            this.Controls.Add(this.chkSimpleMode);
            this.Controls.Add(this.btnSkip);
            this.Controls.Add(this.btnUndo);
            this.Controls.Add(this.btnManage);
            this.Controls.Add(this.chkMonitor);
            this.Controls.Add(this.btnOpenFolder);
            this.Controls.Add(this.chkIsDriver);
            this.Controls.Add(this.lblFileNamePreview);
            this.Controls.Add(this.btnLoadArchive);
            this.Controls.Add(this.btnConfirm);
            this.Controls.Add(this.txtEditName);
            this.Controls.Add(this.listBoxDrivers);
            this.Controls.Add(this.pictureBoxPreview);
            this.Controls.Add(this.lblStatus);
            this.Controls.Add(this.btnLoadFolder);
            this.Name = "Form1";
            this.Text = "校车照片自动归档助手 (道滘版)";
            this.Load += new System.EventHandler(this.Form1_Load);
            ((System.ComponentModel.ISupportInitialize)(this.pictureBoxPreview)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.picAvatar)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.Button btnLoadFolder;
        private System.Windows.Forms.Label lblStatus;
        private System.Windows.Forms.PictureBox pictureBoxPreview;
        private System.Windows.Forms.ListBox listBoxDrivers;
        private System.Windows.Forms.TextBox txtEditName;
        private System.Windows.Forms.Button btnConfirm;
        private System.Windows.Forms.Button btnLoadArchive;
        private System.Windows.Forms.Label lblFileNamePreview;
        private System.Windows.Forms.CheckBox chkIsDriver;
        private System.Windows.Forms.Button btnOpenFolder;
        private System.Windows.Forms.CheckBox chkMonitor;
        private System.Windows.Forms.Timer timerClipboard;
        private System.Windows.Forms.Button btnManage;
        private System.Windows.Forms.Button btnUndo;
        private System.Windows.Forms.Button btnSkip;
        private System.Windows.Forms.CheckBox chkSimpleMode;
        private System.Windows.Forms.Button btnManageSchool;
        private System.Windows.Forms.CheckBox chkAddSchoolPrefix;
        private System.Windows.Forms.PictureBox picAvatar;
        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.Button btnCopyReport;
        private System.Windows.Forms.CheckBox chkAutoClipboard;
        private System.Windows.Forms.Button btnOCR;
        private System.Windows.Forms.CheckBox chkAutoOCR;
        private System.Windows.Forms.Button btnCreateZip;
        private System.Windows.Forms.Button btnShortcut;
        private System.Windows.Forms.Button btnHelp;
    }
}

