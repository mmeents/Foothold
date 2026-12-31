namespace FootholdApp {
  partial class Form1 {
    /// <summary>
    ///  Required designer variable.
    /// </summary>
    private System.ComponentModel.IContainer components = null;

    /// <summary>
    ///  Clean up any resources being used.
    /// </summary>
    /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
    protected override void Dispose(bool disposing) {
      if (disposing && (components != null)) {
        components.Dispose();
      }
      base.Dispose(disposing);
    }

    #region Windows Form Designer generated code

    /// <summary>
    ///  Required method for Designer support - do not modify
    ///  the contents of this method with the code editor.
    /// </summary>
    private void InitializeComponent() {
      components = new System.ComponentModel.Container();
      System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(Form1));
      scLogRoot = new SplitContainer();
      scTreeLv1 = new SplitContainer();
      pnlTreeBottomMenu = new Panel();
      btnRefreshTree1 = new Button();
      btnShowErrors = new Button();
      tvKb = new TreeView();
      ilTreeImages = new ImageList(components);
      tcRoot = new TabControl();
      tpItem = new TabPage();
      btnBrowse = new Button();
      btnAbortItem = new Button();
      btnUpdateItem = new Button();
      lbType = new Label();
      edItemType = new ComboBox();
      lbFilePath = new Label();
      edFilePath = new TextBox();
      lbItemName = new Label();
      edItemName = new TextBox();
      tcItem = new TabControl();
      tpItemContent = new TabPage();
      edContent = new FastColoredTextBoxNS.FastColoredTextBox();
      tpHtml = new TabPage();
      wvContent = new Microsoft.Web.WebView2.WinForms.WebView2();
      lbSelectedDetails = new TextBox();
      tpSettings = new TabPage();
      label8 = new Label();
      lbGrokLaunch = new LinkLabel();
      label5 = new Label();
      lbClaudeLaunch = new LinkLabel();
      tpLogViewer = new TabPage();
      edLog = new FastColoredTextBoxNS.FastColoredTextBox();
      pnlLogTop = new Panel();
      btnRefreshTree2 = new Button();
      button1 = new Button();
      tLog = new System.Windows.Forms.Timer(components);
      edItemRank = new NumericUpDown();
      labelRank = new Label();
      ((System.ComponentModel.ISupportInitialize)scLogRoot).BeginInit();
      scLogRoot.Panel1.SuspendLayout();
      scLogRoot.Panel2.SuspendLayout();
      scLogRoot.SuspendLayout();
      ((System.ComponentModel.ISupportInitialize)scTreeLv1).BeginInit();
      scTreeLv1.Panel1.SuspendLayout();
      scTreeLv1.Panel2.SuspendLayout();
      scTreeLv1.SuspendLayout();
      pnlTreeBottomMenu.SuspendLayout();
      tcRoot.SuspendLayout();
      tpItem.SuspendLayout();
      tcItem.SuspendLayout();
      tpItemContent.SuspendLayout();
      ((System.ComponentModel.ISupportInitialize)edContent).BeginInit();
      tpHtml.SuspendLayout();
      ((System.ComponentModel.ISupportInitialize)wvContent).BeginInit();
      tpSettings.SuspendLayout();
      ((System.ComponentModel.ISupportInitialize)edLog).BeginInit();
      pnlLogTop.SuspendLayout();
      ((System.ComponentModel.ISupportInitialize)edItemRank).BeginInit();
      SuspendLayout();
      // 
      // scLogRoot
      // 
      scLogRoot.BackColor = SystemColors.ActiveCaption;
      scLogRoot.Dock = DockStyle.Fill;
      scLogRoot.Location = new Point(0, 0);
      scLogRoot.Name = "scLogRoot";
      scLogRoot.Orientation = Orientation.Horizontal;
      // 
      // scLogRoot.Panel1
      // 
      scLogRoot.Panel1.BackColor = SystemColors.Control;
      scLogRoot.Panel1.Controls.Add(scTreeLv1);
      // 
      // scLogRoot.Panel2
      // 
      scLogRoot.Panel2.BackColor = SystemColors.Control;
      scLogRoot.Panel2.Controls.Add(edLog);
      scLogRoot.Panel2.Controls.Add(pnlLogTop);
      scLogRoot.Size = new Size(1038, 753);
      scLogRoot.SplitterDistance = 551;
      scLogRoot.TabIndex = 0;
      // 
      // scTreeLv1
      // 
      scTreeLv1.BackColor = SystemColors.ActiveCaption;
      scTreeLv1.Dock = DockStyle.Fill;
      scTreeLv1.Location = new Point(0, 0);
      scTreeLv1.Name = "scTreeLv1";
      // 
      // scTreeLv1.Panel1
      // 
      scTreeLv1.Panel1.BackColor = SystemColors.Control;
      scTreeLv1.Panel1.Controls.Add(pnlTreeBottomMenu);
      scTreeLv1.Panel1.Controls.Add(tvKb);
      // 
      // scTreeLv1.Panel2
      // 
      scTreeLv1.Panel2.BackColor = SystemColors.Control;
      scTreeLv1.Panel2.Controls.Add(tcRoot);
      scTreeLv1.Size = new Size(1038, 551);
      scTreeLv1.SplitterDistance = 346;
      scTreeLv1.TabIndex = 0;
      // 
      // pnlTreeBottomMenu
      // 
      pnlTreeBottomMenu.AutoSizeMode = AutoSizeMode.GrowAndShrink;
      pnlTreeBottomMenu.Controls.Add(btnRefreshTree1);
      pnlTreeBottomMenu.Controls.Add(btnShowErrors);
      pnlTreeBottomMenu.Dock = DockStyle.Bottom;
      pnlTreeBottomMenu.Location = new Point(0, 521);
      pnlTreeBottomMenu.Name = "pnlTreeBottomMenu";
      pnlTreeBottomMenu.Size = new Size(346, 30);
      pnlTreeBottomMenu.TabIndex = 2;
      // 
      // btnRefreshTree1
      // 
      btnRefreshTree1.Font = new Font("Segoe UI", 7.8F, FontStyle.Regular, GraphicsUnit.Point, 0);
      btnRefreshTree1.Location = new Point(12, 2);
      btnRefreshTree1.Name = "btnRefreshTree1";
      btnRefreshTree1.Size = new Size(88, 24);
      btnRefreshTree1.TabIndex = 9;
      btnRefreshTree1.Text = "Reload Tree";
      btnRefreshTree1.UseVisualStyleBackColor = true;
      btnRefreshTree1.Click += btnRefreshTree1_Click;
      // 
      // btnShowErrors
      // 
      btnShowErrors.Anchor = AnchorStyles.Top | AnchorStyles.Right;
      btnShowErrors.Font = new Font("Segoe UI", 7.8F, FontStyle.Regular, GraphicsUnit.Point, 0);
      btnShowErrors.Location = new Point(249, 2);
      btnShowErrors.Name = "btnShowErrors";
      btnShowErrors.Size = new Size(88, 24);
      btnShowErrors.TabIndex = 6;
      btnShowErrors.Text = "Show Errors";
      btnShowErrors.UseVisualStyleBackColor = true;
      btnShowErrors.Click += btnShowErrors_Click;
      // 
      // tvKb
      // 
      tvKb.AllowDrop = true;
      tvKb.Dock = DockStyle.Fill;
      tvKb.FullRowSelect = true;
      tvKb.HideSelection = false;
      tvKb.ImageIndex = 0;
      tvKb.ImageList = ilTreeImages;
      tvKb.Location = new Point(0, 0);
      tvKb.Margin = new Padding(3, 2, 3, 2);
      tvKb.Name = "tvKb";
      tvKb.SelectedImageIndex = 0;
      tvKb.Size = new Size(346, 551);
      tvKb.TabIndex = 1;
      tvKb.BeforeExpand += TvKb_BeforeExpand;
      tvKb.BeforeSelect += tvKb_BeforeSelect;
      tvKb.AfterSelect += tvKb_AfterSelect;
      // 
      // ilTreeImages
      // 
      ilTreeImages.ColorDepth = ColorDepth.Depth32Bit;
      ilTreeImages.ImageStream = (ImageListStreamer)resources.GetObject("ilTreeImages.ImageStream");
      ilTreeImages.TransparentColor = Color.Transparent;
      ilTreeImages.Images.SetKeyName(0, "transparent.png");
      ilTreeImages.Images.SetKeyName(1, "folder.png");
      ilTreeImages.Images.SetKeyName(2, "callsheet.png");
      ilTreeImages.Images.SetKeyName(3, "filemodel.png");
      ilTreeImages.Images.SetKeyName(4, "DiModel.png");
      ilTreeImages.Images.SetKeyName(5, "InterfaceModel.png");
      ilTreeImages.Images.SetKeyName(6, "propertyModel.png");
      ilTreeImages.Images.SetKeyName(7, "MethodModel.png");
      ilTreeImages.Images.SetKeyName(8, "paramModel.png");
      ilTreeImages.Images.SetKeyName(9, "ClassModel.png");
      ilTreeImages.Images.SetKeyName(10, "HandlerModel.png");
      ilTreeImages.Images.SetKeyName(11, "DblCabnet.png");
      ilTreeImages.Images.SetKeyName(12, "deliverable.png");
      ilTreeImages.Images.SetKeyName(13, "story.png");
      ilTreeImages.Images.SetKeyName(14, "EntityProperty.png");
      ilTreeImages.Images.SetKeyName(15, "importBrick.png");
      ilTreeImages.Images.SetKeyName(16, "globe.png");
      ilTreeImages.Images.SetKeyName(17, "scroll.png");
      ilTreeImages.Images.SetKeyName(18, "scene.png");
      ilTreeImages.Images.SetKeyName(19, "character.png");
      ilTreeImages.Images.SetKeyName(20, "Galactic-Senate--Streamline-Font-Awesome.png");
      ilTreeImages.Images.SetKeyName(21, "Ai-Settings-Cog-Spark--Streamline-Micro.png");
      ilTreeImages.Images.SetKeyName(22, "Mail-Send--Streamline-Micro.png");
      ilTreeImages.Images.SetKeyName(23, "Inbox-Open--Streamline-Micro.png");
      ilTreeImages.Images.SetKeyName(24, "narration.png");
      ilTreeImages.Images.SetKeyName(25, "GatwayWeave.png");
      ilTreeImages.Images.SetKeyName(26, "beat.png");
      ilTreeImages.Images.SetKeyName(27, "performance.png");
      ilTreeImages.Images.SetKeyName(28, "dungeon-solid-full.png");
      ilTreeImages.Images.SetKeyName(29, "icons8-locked-16.png");
      ilTreeImages.Images.SetKeyName(30, "icons8-music-16.png");
      ilTreeImages.Images.SetKeyName(31, "icons8-bank-16.png");
      ilTreeImages.Images.SetKeyName(32, "icons8-at-sign-16.png");
      ilTreeImages.Images.SetKeyName(33, "icons8-picture-16.png");
      ilTreeImages.Images.SetKeyName(34, "icons8-color-wheel-16.png");
      ilTreeImages.Images.SetKeyName(35, "icons8-slider-16.png");
      // 
      // tcRoot
      // 
      tcRoot.Controls.Add(tpItem);
      tcRoot.Controls.Add(tpSettings);
      tcRoot.Controls.Add(tpLogViewer);
      tcRoot.Dock = DockStyle.Fill;
      tcRoot.Location = new Point(0, 0);
      tcRoot.Name = "tcRoot";
      tcRoot.SelectedIndex = 0;
      tcRoot.Size = new Size(688, 551);
      tcRoot.TabIndex = 0;
      // 
      // tpItem
      // 
      tpItem.Controls.Add(labelRank);
      tpItem.Controls.Add(edItemRank);
      tpItem.Controls.Add(btnBrowse);
      tpItem.Controls.Add(btnAbortItem);
      tpItem.Controls.Add(btnUpdateItem);
      tpItem.Controls.Add(lbType);
      tpItem.Controls.Add(edItemType);
      tpItem.Controls.Add(lbFilePath);
      tpItem.Controls.Add(edFilePath);
      tpItem.Controls.Add(lbItemName);
      tpItem.Controls.Add(edItemName);
      tpItem.Controls.Add(tcItem);
      tpItem.Controls.Add(lbSelectedDetails);
      tpItem.Location = new Point(4, 29);
      tpItem.Name = "tpItem";
      tpItem.Padding = new Padding(3);
      tpItem.Size = new Size(680, 518);
      tpItem.TabIndex = 0;
      tpItem.Text = "Details";
      tpItem.UseVisualStyleBackColor = true;
      tpItem.Resize += tpItem_Resize;
      // 
      // btnBrowse
      // 
      btnBrowse.Anchor = AnchorStyles.Top | AnchorStyles.Right;
      btnBrowse.Font = new Font("Segoe UI", 7.8F);
      btnBrowse.Location = new Point(607, 75);
      btnBrowse.Margin = new Padding(3, 2, 3, 2);
      btnBrowse.Name = "btnBrowse";
      btnBrowse.Size = new Size(59, 24);
      btnBrowse.TabIndex = 60;
      btnBrowse.Text = "Folder";
      btnBrowse.UseVisualStyleBackColor = true;
      btnBrowse.Click += btnBrowse_Click;
      // 
      // btnAbortItem
      // 
      btnAbortItem.Anchor = AnchorStyles.Top | AnchorStyles.Right;
      btnAbortItem.Font = new Font("Segoe UI", 7.8F);
      btnAbortItem.Location = new Point(608, 107);
      btnAbortItem.Margin = new Padding(3, 2, 3, 2);
      btnAbortItem.Name = "btnAbortItem";
      btnAbortItem.Size = new Size(66, 25);
      btnAbortItem.TabIndex = 59;
      btnAbortItem.Text = "Abort";
      btnAbortItem.UseVisualStyleBackColor = true;
      btnAbortItem.Click += btnAbortItem_Click;
      // 
      // btnUpdateItem
      // 
      btnUpdateItem.Anchor = AnchorStyles.Top | AnchorStyles.Right;
      btnUpdateItem.Font = new Font("Segoe UI", 7.8F);
      btnUpdateItem.Location = new Point(536, 107);
      btnUpdateItem.Margin = new Padding(3, 2, 3, 2);
      btnUpdateItem.Name = "btnUpdateItem";
      btnUpdateItem.Size = new Size(66, 25);
      btnUpdateItem.TabIndex = 58;
      btnUpdateItem.Text = "Update";
      btnUpdateItem.UseVisualStyleBackColor = true;
      btnUpdateItem.Click += btnUpdateItem_Click;
      // 
      // lbType
      // 
      lbType.AutoSize = true;
      lbType.Location = new Point(55, 107);
      lbType.Name = "lbType";
      lbType.Size = new Size(40, 20);
      lbType.TabIndex = 57;
      lbType.Text = "Type";
      // 
      // edItemType
      // 
      edItemType.DisplayMember = "Name";
      edItemType.FormattingEnabled = true;
      edItemType.Location = new Point(98, 105);
      edItemType.Margin = new Padding(3, 2, 3, 2);
      edItemType.MinimumSize = new Size(176, 0);
      edItemType.Name = "edItemType";
      edItemType.Size = new Size(192, 28);
      edItemType.TabIndex = 56;
      edItemType.ValueMember = "Id";
      // 
      // lbFilePath
      // 
      lbFilePath.AutoSize = true;
      lbFilePath.Location = new Point(15, 77);
      lbFilePath.Name = "lbFilePath";
      lbFilePath.Size = new Size(64, 20);
      lbFilePath.TabIndex = 55;
      lbFilePath.Text = "File Path";
      // 
      // edFilePath
      // 
      edFilePath.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
      edFilePath.Location = new Point(98, 74);
      edFilePath.Margin = new Padding(3, 2, 3, 2);
      edFilePath.Name = "edFilePath";
      edFilePath.Size = new Size(571, 27);
      edFilePath.TabIndex = 54;
      // 
      // lbItemName
      // 
      lbItemName.AutoSize = true;
      lbItemName.Location = new Point(30, 46);
      lbItemName.Name = "lbItemName";
      lbItemName.Size = new Size(49, 20);
      lbItemName.TabIndex = 53;
      lbItemName.Text = "Name";
      // 
      // edItemName
      // 
      edItemName.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
      edItemName.Location = new Point(98, 43);
      edItemName.Margin = new Padding(3, 2, 3, 2);
      edItemName.Name = "edItemName";
      edItemName.Size = new Size(574, 27);
      edItemName.TabIndex = 52;
      // 
      // tcItem
      // 
      tcItem.Controls.Add(tpItemContent);
      tcItem.Controls.Add(tpHtml);
      tcItem.Dock = DockStyle.Bottom;
      tcItem.Location = new Point(3, 150);
      tcItem.Name = "tcItem";
      tcItem.SelectedIndex = 0;
      tcItem.Size = new Size(674, 365);
      tcItem.TabIndex = 51;
      // 
      // tpItemContent
      // 
      tpItemContent.Controls.Add(edContent);
      tpItemContent.Location = new Point(4, 29);
      tpItemContent.Name = "tpItemContent";
      tpItemContent.Padding = new Padding(3);
      tpItemContent.Size = new Size(666, 332);
      tpItemContent.TabIndex = 0;
      tpItemContent.Text = "Content";
      tpItemContent.UseVisualStyleBackColor = true;
      // 
      // edContent
      // 
      edContent.AllowMacroRecording = false;
      edContent.AutoCompleteBracketsList = new char[]
  {
    '(',
    ')',
    '{',
    '}',
    '[',
    ']',
    '"',
    '"',
    '\'',
    '\''
  };
      edContent.AutoIndent = false;
      edContent.AutoIndentCharsPatterns = "^\\s*[\\w\\.]+(\\s\\w+)?\\s*(?<range>=)\\s*(?<range>[^;=]+);\r\n^\\s*(case|default)\\s*[^:]*(?<range>:)\\s*(?<range>[^;]+);";
      edContent.AutoIndentExistingLines = false;
      edContent.AutoScrollMinSize = new Size(121, 18);
      edContent.AutoSizeMode = AutoSizeMode.GrowAndShrink;
      edContent.BackBrush = null;
      edContent.CharHeight = 18;
      edContent.CharWidth = 10;
      edContent.DefaultMarkerSize = 8;
      edContent.DisabledColor = Color.FromArgb(100, 180, 180, 180);
      edContent.Dock = DockStyle.Fill;
      edContent.FindForm = null;
      edContent.Font = new Font("Courier New", 9.75F);
      edContent.GoToForm = null;
      edContent.Hotkeys = resources.GetString("edContent.Hotkeys");
      edContent.IsReplaceMode = false;
      edContent.Location = new Point(3, 3);
      edContent.Name = "edContent";
      edContent.Paddings = new Padding(0);
      edContent.ReplaceForm = null;
      edContent.SelectionColor = Color.FromArgb(60, 0, 0, 255);
      edContent.ServiceColors = (FastColoredTextBoxNS.ServiceColors)resources.GetObject("edContent.ServiceColors");
      edContent.ShowFoldingLines = true;
      edContent.Size = new Size(660, 326);
      edContent.TabIndex = 2;
      edContent.TabLength = 2;
      edContent.Text = "edContent";
      edContent.Zoom = 100;
      // 
      // tpHtml
      // 
      tpHtml.Controls.Add(wvContent);
      tpHtml.Location = new Point(4, 29);
      tpHtml.Name = "tpHtml";
      tpHtml.Padding = new Padding(3);
      tpHtml.Size = new Size(666, 332);
      tpHtml.TabIndex = 1;
      tpHtml.Text = "Html";
      tpHtml.UseVisualStyleBackColor = true;
      // 
      // wvContent
      // 
      wvContent.AllowExternalDrop = true;
      wvContent.CreationProperties = null;
      wvContent.DefaultBackgroundColor = Color.White;
      wvContent.Dock = DockStyle.Fill;
      wvContent.Location = new Point(3, 3);
      wvContent.Name = "wvContent";
      wvContent.Size = new Size(660, 326);
      wvContent.TabIndex = 0;
      wvContent.ZoomFactor = 1D;
      // 
      // lbSelectedDetails
      // 
      lbSelectedDetails.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
      lbSelectedDetails.BackColor = SystemColors.GradientActiveCaption;
      lbSelectedDetails.BorderStyle = BorderStyle.None;
      lbSelectedDetails.Font = new Font("Segoe UI", 12F, FontStyle.Regular, GraphicsUnit.Point, 0);
      lbSelectedDetails.Location = new Point(6, 6);
      lbSelectedDetails.Name = "lbSelectedDetails";
      lbSelectedDetails.ReadOnly = true;
      lbSelectedDetails.Size = new Size(666, 27);
      lbSelectedDetails.TabIndex = 50;
      // 
      // tpSettings
      // 
      tpSettings.Controls.Add(label8);
      tpSettings.Controls.Add(lbGrokLaunch);
      tpSettings.Controls.Add(label5);
      tpSettings.Controls.Add(lbClaudeLaunch);
      tpSettings.Location = new Point(4, 29);
      tpSettings.Name = "tpSettings";
      tpSettings.Size = new Size(680, 518);
      tpSettings.TabIndex = 2;
      tpSettings.Text = "Settings";
      tpSettings.UseVisualStyleBackColor = true;
      // 
      // label8
      // 
      label8.AutoSize = true;
      label8.Location = new Point(39, 94);
      label8.Name = "label8";
      label8.Size = new Size(433, 20);
      label8.TabIndex = 27;
      label8.Text = "The Grok Build Gateway launches Claude in the following folder:";
      // 
      // lbGrokLaunch
      // 
      lbGrokLaunch.AutoSize = true;
      lbGrokLaunch.Location = new Point(56, 113);
      lbGrokLaunch.Name = "lbGrokLaunch";
      lbGrokLaunch.Size = new Size(99, 20);
      lbGrokLaunch.TabIndex = 26;
      lbGrokLaunch.TabStop = true;
      lbGrokLaunch.Text = "lbGrokLaunch";
      lbGrokLaunch.LinkClicked += lbGrokLaunch_LinkClicked;
      // 
      // label5
      // 
      label5.AutoSize = true;
      label5.Location = new Point(39, 44);
      label5.Name = "label5";
      label5.Size = new Size(449, 20);
      label5.TabIndex = 25;
      label5.Text = "The Claude Code Gateway launches Claude in the following folder:";
      // 
      // lbClaudeLaunch
      // 
      lbClaudeLaunch.AutoSize = true;
      lbClaudeLaunch.Location = new Point(56, 63);
      lbClaudeLaunch.Name = "lbClaudeLaunch";
      lbClaudeLaunch.Size = new Size(114, 20);
      lbClaudeLaunch.TabIndex = 24;
      lbClaudeLaunch.TabStop = true;
      lbClaudeLaunch.Text = "lbClaudeLaunch";
      lbClaudeLaunch.LinkClicked += lbClaudeLaunch_LinkClicked;
      // 
      // tpLogViewer
      // 
      tpLogViewer.Location = new Point(4, 29);
      tpLogViewer.Name = "tpLogViewer";
      tpLogViewer.Padding = new Padding(3);
      tpLogViewer.Size = new Size(680, 518);
      tpLogViewer.TabIndex = 1;
      tpLogViewer.Text = "Log Viewer";
      tpLogViewer.UseVisualStyleBackColor = true;
      // 
      // edLog
      // 
      edLog.AutoCompleteBracketsList = new char[]
  {
    '(',
    ')',
    '{',
    '}',
    '[',
    ']',
    '"',
    '"',
    '\'',
    '\''
  };
      edLog.AutoIndentCharsPatterns = "^\\s*[\\w\\.]+(\\s\\w+)?\\s*(?<range>=)\\s*(?<range>[^;=]+);\r\n^\\s*(case|default)\\s*[^:]*(?<range>:)\\s*(?<range>[^;]+);";
      edLog.AutoScrollMinSize = new Size(52, 18);
      edLog.BackBrush = null;
      edLog.CharHeight = 18;
      edLog.CharWidth = 10;
      edLog.DefaultMarkerSize = 8;
      edLog.DisabledColor = Color.FromArgb(100, 180, 180, 180);
      edLog.Dock = DockStyle.Fill;
      edLog.FindForm = null;
      edLog.GoToForm = null;
      edLog.Hotkeys = resources.GetString("edLog.Hotkeys");
      edLog.IsReplaceMode = false;
      edLog.Location = new Point(0, 30);
      edLog.Name = "edLog";
      edLog.Paddings = new Padding(0);
      edLog.ReplaceForm = null;
      edLog.SelectionColor = Color.FromArgb(60, 0, 0, 255);
      edLog.ServiceColors = (FastColoredTextBoxNS.ServiceColors)resources.GetObject("edLog.ServiceColors");
      edLog.ShowLineNumbers = false;
      edLog.Size = new Size(1038, 168);
      edLog.TabIndex = 1;
      edLog.Text = "edLog";
      edLog.Zoom = 100;
      // 
      // pnlLogTop
      // 
      pnlLogTop.AutoSizeMode = AutoSizeMode.GrowAndShrink;
      pnlLogTop.Controls.Add(btnRefreshTree2);
      pnlLogTop.Controls.Add(button1);
      pnlLogTop.Dock = DockStyle.Top;
      pnlLogTop.Location = new Point(0, 0);
      pnlLogTop.Name = "pnlLogTop";
      pnlLogTop.Size = new Size(1038, 30);
      pnlLogTop.TabIndex = 0;
      // 
      // btnRefreshTree2
      // 
      btnRefreshTree2.Font = new Font("Segoe UI", 7.8F, FontStyle.Regular, GraphicsUnit.Point, 0);
      btnRefreshTree2.Location = new Point(12, 2);
      btnRefreshTree2.Name = "btnRefreshTree2";
      btnRefreshTree2.Size = new Size(88, 24);
      btnRefreshTree2.TabIndex = 8;
      btnRefreshTree2.Text = "Reload Tree";
      btnRefreshTree2.UseVisualStyleBackColor = true;
      btnRefreshTree2.Click += btnRefreshTree1_Click;
      // 
      // button1
      // 
      button1.Anchor = AnchorStyles.Top | AnchorStyles.Right;
      button1.Font = new Font("Segoe UI", 7.8F, FontStyle.Regular, GraphicsUnit.Point, 0);
      button1.Location = new Point(986, 2);
      button1.Name = "button1";
      button1.Size = new Size(45, 24);
      button1.TabIndex = 7;
      button1.Text = "Hide";
      button1.UseVisualStyleBackColor = true;
      button1.Click += tsBtnDismiss_Click;
      // 
      // tLog
      // 
      tLog.Interval = 997;
      tLog.Tick += tLog_Tick;
      // 
      // edItemRank
      // 
      edItemRank.Location = new Point(354, 107);
      edItemRank.Maximum = new decimal(new int[] { 1000000000, 0, 0, 0 });
      edItemRank.Name = "edItemRank";
      edItemRank.Size = new Size(102, 27);
      edItemRank.TabIndex = 61;
      // 
      // labelRank
      // 
      labelRank.AutoSize = true;
      labelRank.Location = new Point(300, 108);
      labelRank.Name = "labelRank";
      labelRank.Size = new Size(41, 20);
      labelRank.TabIndex = 62;
      labelRank.Text = "Rank";
      // 
      // Form1
      // 
      AutoScaleDimensions = new SizeF(8F, 20F);
      AutoScaleMode = AutoScaleMode.Font;
      ClientSize = new Size(1038, 753);
      Controls.Add(scLogRoot);
      Icon = (Icon)resources.GetObject("$this.Icon");
      Name = "Form1";
      Text = "Form1";
      FormClosing += Form1_FormClosing;
      Shown += Form1_Shown;
      scLogRoot.Panel1.ResumeLayout(false);
      scLogRoot.Panel2.ResumeLayout(false);
      ((System.ComponentModel.ISupportInitialize)scLogRoot).EndInit();
      scLogRoot.ResumeLayout(false);
      scTreeLv1.Panel1.ResumeLayout(false);
      scTreeLv1.Panel2.ResumeLayout(false);
      ((System.ComponentModel.ISupportInitialize)scTreeLv1).EndInit();
      scTreeLv1.ResumeLayout(false);
      pnlTreeBottomMenu.ResumeLayout(false);
      tcRoot.ResumeLayout(false);
      tpItem.ResumeLayout(false);
      tpItem.PerformLayout();
      tcItem.ResumeLayout(false);
      tpItemContent.ResumeLayout(false);
      ((System.ComponentModel.ISupportInitialize)edContent).EndInit();
      tpHtml.ResumeLayout(false);
      ((System.ComponentModel.ISupportInitialize)wvContent).EndInit();
      tpSettings.ResumeLayout(false);
      tpSettings.PerformLayout();
      ((System.ComponentModel.ISupportInitialize)edLog).EndInit();
      pnlLogTop.ResumeLayout(false);
      ((System.ComponentModel.ISupportInitialize)edItemRank).EndInit();
      ResumeLayout(false);
    }

    #endregion

    private SplitContainer scLogRoot;
    private Panel pnlLogTop;
    private FastColoredTextBoxNS.FastColoredTextBox edLog;
    private System.Windows.Forms.Timer tLog;
    private SplitContainer scTreeLv1;
    private TreeView tvKb;
    private Panel pnlTreeBottomMenu;
    private Button btnRefreshTree1;
    private Button btnShowErrors;
    private Button btnRefreshTree2;
    private Button button1;
    private TabControl tcRoot;
    private TabPage tpItem;
    private TabPage tpSettings;
    private TabPage tpLogViewer;
    private TextBox lbSelectedDetails;
    private TabControl tcItem;
    private TabPage tpItemContent;
    private TabPage tpHtml;
    private FastColoredTextBoxNS.FastColoredTextBox edContent;
    private Label lbItemName;
    private TextBox edItemName;
    private Label lbFilePath;
    private TextBox edFilePath;
    private Button btnBrowse;
    private Button btnAbortItem;
    private Button btnUpdateItem;
    private Label lbType;
    private ComboBox edItemType;
    private ImageList ilTreeImages;
    private Label label8;
    private LinkLabel lbGrokLaunch;
    private Label label5;
    private LinkLabel lbClaudeLaunch;
    private Microsoft.Web.WebView2.WinForms.WebView2 wvContent;
    private NumericUpDown edItemRank;
    private Label labelRank;
  }
}
