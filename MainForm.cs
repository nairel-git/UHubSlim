using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace UHubSlim
{
    public partial class MainForm : Form
    {
        // --- Theme Colors ---
        readonly Color C_Back = Color.FromArgb(32, 33, 36);
        readonly Color C_Side = Color.FromArgb(40, 41, 45);
        readonly Color C_Panel = Color.FromArgb(48, 49, 53);
        readonly Color C_Accent = Color.FromArgb(66, 133, 244);
        readonly Color C_Text = Color.FromArgb(232, 234, 237);

        readonly Font F_Header = new Font("Segoe UI", 12F, FontStyle.Bold);
        readonly Font F_Normal = new Font("Segoe UI", 10F);

        // --- UI Components ---
        Panel pnlContainer;
        Panel sideMenu;
        Label lblGlobalStatus;
        ProgressBar progressBar;
        
        // Navigation
        List<Button> menuButtons = new List<Button>();

        // Create Tab
        ComboBox cmbVersionsCreate;
        TextBox txtProjName, txtLocation;
        Button btnCreateAction;

        // Open Tab
        ListView lvProjects;
        TextBox txtScanPath;

        // Logic
        UnityRunner runner = new UnityRunner();

        public MainForm()
        {
            DataManager.Load();
            InitializeUI();

            try { Icon = DataManager.LoadEmbeddedIcon(); } catch { /* Icon missing, ignore */ }

            // Connect Runner Logs to the Pretty Status Bar
            runner.OnLog += (msg) => Invoke(new Action(() => lblGlobalStatus.Text = $"> {msg}"));
        }

        private void InitializeUI()
        {
            // Window Setup
            Text = "UHub Slim";
            Size = new Size(1000, 700);
            MinimumSize = new Size(1000, 700);
            MaximumSize = new Size(1000, 700);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            BackColor = C_Back;
            ForeColor = C_Text;
            Font = F_Normal;
            StartPosition = FormStartPosition.CenterScreen;

            // 1. Side Menu
            sideMenu = new Panel { Dock = DockStyle.Left, Width = 220, BackColor = C_Side, Padding = new Padding(0, 20, 0, 0) };
            Label lblTitle = new Label { Text = "UNITY HUB SLIM", Font = F_Header, ForeColor = C_Accent, Dock = DockStyle.Top, Height = 60, TextAlign = ContentAlignment.MiddleCenter };
            sideMenu.Controls.Add(lblTitle);

            sideMenu.Controls.Add(CreateNavButton("Manage Versions", "VERSIONS"));
            sideMenu.Controls.Add(CreateNavButton("Open Project", "OPEN"));
            sideMenu.Controls.Add(CreateNavButton("Create New", "CREATE"));

            // 2. Main Container
            pnlContainer = new Panel { Dock = DockStyle.Fill, BackColor = C_Back };

            // 3. Pretty Status Bar (Inside Container)
            lblGlobalStatus = new Label { 
                Text = "> System Ready", 
                Dock = DockStyle.Bottom, 
                Height = 40, 
                BackColor = Color.FromArgb(25, 26, 28),
                ForeColor = Color.FromArgb(150, 150, 150), 
                TextAlign = ContentAlignment.MiddleLeft, 
                Padding = new Padding(20, 0, 0, 0),
                Font = new Font("Consolas", 9F) 
            };
            pnlContainer.Controls.Add(lblGlobalStatus);

            Controls.Add(pnlContainer);
            Controls.Add(sideMenu);
            sideMenu.SendToBack();

            BuildCreatePanel();
            BuildOpenPanel();
            BuildVersionsPanel();

            SwitchView("OPEN"); // Default to Open view for convenience
        }

        private void SwitchView(string viewName)
        {
            foreach (Control c in pnlContainer.Controls)
                if (c is FlowLayoutPanel) c.Visible = (c.Name == viewName);

            if (viewName == "OPEN") RefreshProjectList();

            foreach (var btn in menuButtons) {
                bool active = btn.Tag.ToString() == viewName;
                btn.BackColor = active ? C_Back : C_Side;
                btn.ForeColor = active ? C_Accent : C_Text;
                btn.Font = new Font("Segoe UI", 10F, active ? FontStyle.Bold : FontStyle.Regular);
            }
        }

        private Button CreateNavButton(string text, string tag)
        {
            Button btn = new Button { 
                Text = "      " + text, Tag = tag, Dock = DockStyle.Top, Height = 50, 
                FlatStyle = FlatStyle.Flat, TextAlign = ContentAlignment.MiddleLeft, Cursor = Cursors.Hand,
                FlatAppearance = { BorderSize = 0, MouseOverBackColor = Color.FromArgb(50, 51, 55) }
            };
            btn.Click += (s, e) => SwitchView(tag);
            menuButtons.Add(btn);
            return btn;
        }

        // --- View Builders ---

        private void BuildCreatePanel()
        {
            var flow = CreateBaseFlowPanel("CREATE");
            flow.Controls.Add(new Label { Text = "New Project", Font = F_Header, AutoSize = true, Margin = new Padding(0, 0, 0, 20) });

            flow.Controls.Add(CreateLabel("Unity Editor Version:"));
            cmbVersionsCreate = new ComboBox { Width = 500, DropDownStyle = ComboBoxStyle.DropDownList, BackColor = C_Panel, ForeColor = C_Text, FlatStyle = FlatStyle.Flat };
            RefreshVersionCombo();
            flow.Controls.Add(AddBottomMargin(cmbVersionsCreate, 15));

            flow.Controls.Add(CreateLabel("Project Name:"));
            txtProjName = CreateStyledTextBox("MyAwesomeGame", false); // Regular single line
            flow.Controls.Add(AddBottomMargin(txtProjName, 15));

            flow.Controls.Add(CreateLabel("Save Location:"));
            
            // --- UI FIX START: Using Multiline TextBox to match Button Height ---
            Panel pnlLoc = new Panel { Width = 500, Height = 30, Margin = new Padding(0, 0, 0, 20) };
            
            txtLocation = CreateStyledTextBox(DataManager.Data.DefaultProjectFolder, true); // Multiline = true
            txtLocation.Dock = DockStyle.Fill;
            txtLocation.Height = 30; // Explicit height match

            Button btnB = new Button { Text = "...", Dock = DockStyle.Right, Width = 40, FlatStyle = FlatStyle.Flat, BackColor = C_Panel, Cursor = Cursors.Hand };
            btnB.FlatAppearance.BorderColor = Color.Gray;
            btnB.Click += (s, e) => { using(var f = new FolderBrowserDialog()) if(f.ShowDialog()==DialogResult.OK) txtLocation.Text=f.SelectedPath; };
            
            pnlLoc.Controls.Add(txtLocation); 
            pnlLoc.Controls.Add(btnB);
            // --- UI FIX END ---

            flow.Controls.Add(pnlLoc);

            btnCreateAction = new Button { Text = "INITIALIZE PROJECT", Width = 500, Height = 50, BackColor = C_Accent, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = F_Header, Cursor = Cursors.Hand };
            btnCreateAction.Click += BtnCreate_Click;
            flow.Controls.Add(btnCreateAction);

            progressBar = new ProgressBar { Width = 500, Height = 10, Style = ProgressBarStyle.Marquee, Visible = false, Margin = new Padding(0, 10, 0, 0) };
            flow.Controls.Add(progressBar);

            pnlContainer.Controls.Add(flow);
        }

        private void BuildOpenPanel()
        {
            var flow = CreateBaseFlowPanel("OPEN");
            flow.Controls.Add(new Label { Text = "Local Projects", Font = F_Header, AutoSize = true, Margin = new Padding(0, 0, 0, 20) });

            flow.Controls.Add(CreateLabel("Scanning Path:"));
            
            // --- UI FIX START: Matching heights ---
            Panel pnlP = new Panel { Width = 600, Height = 30, Margin = new Padding(0, 0, 0, 15) };
            
            txtScanPath = CreateStyledTextBox(DataManager.Data.DefaultProjectFolder, true); // Multiline true
            txtScanPath.Dock = DockStyle.Fill;
            txtScanPath.Height = 30; // Match Panel Height

            Button btnS = new Button { Text = "Browse", Dock = DockStyle.Right, Width = 80, FlatStyle = FlatStyle.Flat, BackColor = C_Panel, Cursor = Cursors.Hand };
            btnS.FlatAppearance.BorderColor = Color.Gray;
            btnS.Click += (s, e) => {
                using(var f = new FolderBrowserDialog()) if(f.ShowDialog()==DialogResult.OK) {
                    txtScanPath.Text=f.SelectedPath; DataManager.Data.DefaultProjectFolder=f.SelectedPath;
                    DataManager.Save(); RefreshProjectList();
                }
            };
            pnlP.Controls.Add(txtScanPath); 
            pnlP.Controls.Add(btnS);
            // --- UI FIX END ---

            flow.Controls.Add(pnlP);

            lvProjects = new ListView { View = View.Details, Width = 600, Height = 320, BackColor = C_Panel, ForeColor = C_Text, BorderStyle = BorderStyle.FixedSingle, FullRowSelect = true };
            lvProjects.Columns.Add("Name", 180); lvProjects.Columns.Add("Version", 120); lvProjects.Columns.Add("Path", 280);
            flow.Controls.Add(AddBottomMargin(lvProjects, 15));

            Button btnO = new Button { Text = "LAUNCH EDITOR", Width = 600, Height = 45, BackColor = C_Accent, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = F_Header, Cursor = Cursors.Hand };
            btnO.Click += BtnOpen_Click;
            flow.Controls.Add(btnO);

            pnlContainer.Controls.Add(flow);
        }

        private void BuildVersionsPanel()
        {
            var flow = CreateBaseFlowPanel("VERSIONS");
            flow.Controls.Add(new Label { Text = "Editor Installations", Font = F_Header, AutoSize = true, Margin = new Padding(0, 0, 0, 20) });
            
            // List box to show versions nicely
            ListBox lst = new ListBox { Width = 500, Height = 250, BackColor = C_Panel, ForeColor = C_Text, BorderStyle = BorderStyle.FixedSingle };
            
            // Helper to display friendly names
            Action RefreshList = () => {
                lst.Items.Clear();
                foreach (var v in DataManager.Data.InstalledVersions) {
                    string ver = runner.GetEditorVersion(v);
                    lst.Items.Add($"[{ver}] - {v}");
                }
            };
            RefreshList();
            
            flow.Controls.Add(AddBottomMargin(lst, 10));

            Button btnA = new Button { Text = "Register Unity.exe", Width = 500, Height = 40, BackColor = C_Accent, FlatStyle = FlatStyle.Flat, ForeColor = Color.White, Cursor = Cursors.Hand };
            btnA.Click += (s, e) => {
                using(var o = new OpenFileDialog { Filter = "Unity.exe|Unity.exe" }) if(o.ShowDialog()==DialogResult.OK) {
                    if(!DataManager.Data.InstalledVersions.Contains(o.FileName)) {
                        DataManager.Data.InstalledVersions.Add(o.FileName); DataManager.Save();
                        RefreshList(); RefreshVersionCombo();
                    }
                }
            };
            flow.Controls.Add(btnA);

            // Remove button
            Button btnR = new Button { Text = "Remove Selected", Width = 500, Height = 30, BackColor = Color.IndianRed, FlatStyle = FlatStyle.Flat, ForeColor = Color.White, Cursor = Cursors.Hand, Margin = new Padding(0, 10, 0, 0) };
            btnR.Click += (s, e) => {
                if(lst.SelectedIndex >= 0) {
                     DataManager.Data.InstalledVersions.RemoveAt(lst.SelectedIndex);
                     DataManager.Save();
                     RefreshList(); RefreshVersionCombo();
                }
            };
            flow.Controls.Add(btnR);

            pnlContainer.Controls.Add(flow);
        }

        // --- Logic Methods ---

        private async void BtnCreate_Click(object sender, EventArgs e)
        {
            if (cmbVersionsCreate.SelectedItem == null) return;
            string selectedString = cmbVersionsCreate.SelectedItem.ToString();
            
            // Extract the path from the combo box string (format: [Version] Path)
            string exe = DataManager.Data.InstalledVersions.FirstOrDefault(v => selectedString.Contains(v));
            if (string.IsNullOrEmpty(exe)) return;

            string path = Path.Combine(txtLocation.Text, txtProjName.Text);

            btnCreateAction.Enabled = false;
            progressBar.Visible = true;
            
            try {
                await runner.RunUnityAsync(exe, $"-createProject \"{path}\"");
                SwitchView("OPEN"); // Auto switch to open tab
            } catch (Exception ex) { MessageBox.Show(ex.Message); }
            finally { btnCreateAction.Enabled = true; progressBar.Visible = false; }
        }

        private void BtnOpen_Click(object sender, EventArgs e)
        {
            if (lvProjects.SelectedItems.Count == 0) return;
            var item = lvProjects.SelectedItems[0];
            string projectVersion = item.SubItems[1].Text;
            string projectPath = item.SubItems[2].Text;

            // --- LOGIC FIX START: Better Version Matching ---
            string exeToUse = runner.FindBestEditor(DataManager.Data.InstalledVersions, projectVersion);

            if (exeToUse == null)
            {
                // Strict check failed. Ask user.
                var result = MessageBox.Show(
                    $"Exact Unity version {projectVersion} not found.\n\n" +
                    "Do you want to try opening it with the default available editor?", 
                    "Version Mismatch", 
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

                if (result == DialogResult.Yes && DataManager.Data.InstalledVersions.Count > 0)
                {
                    exeToUse = DataManager.Data.InstalledVersions[0];
                }
                else
                {
                    return; // Cancel
                }
            }
            // --- LOGIC FIX END ---

            if (exeToUse != null) 
                _ = runner.RunUnityAsync(exeToUse, $"-projectPath \"{projectPath}\"");
        }

        private void RefreshProjectList() {
            lvProjects.Items.Clear();
            if (!Directory.Exists(txtScanPath.Text)) return;
            
            var dirs = Directory.GetDirectories(txtScanPath.Text);
            foreach (var f in dirs) {
                if (Directory.Exists(Path.Combine(f, "Assets"))) {
                    var i = new ListViewItem(Path.GetFileName(f));
                    string ver = runner.DetectProjectVersion(f);
                    i.SubItems.Add(ver);
                    i.SubItems.Add(f);
                    
                    // Highlight if version is missing
                    if(runner.FindBestEditor(DataManager.Data.InstalledVersions, ver) == null)
                        i.ForeColor = Color.Orange; // Orange text for missing version

                    lvProjects.Items.Add(i);
                }
            }
        }

        private FlowLayoutPanel CreateBaseFlowPanel(string name) => new FlowLayoutPanel { Name = name, Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(40), AutoScroll = true, Visible = false };
        
        private void RefreshVersionCombo() { 
            cmbVersionsCreate.Items.Clear(); 
            foreach (var v in DataManager.Data.InstalledVersions) {
                string ver = runner.GetEditorVersion(v);
                cmbVersionsCreate.Items.Add($"[{ver}] {v}"); 
            }
            if (cmbVersionsCreate.Items.Count > 0) cmbVersionsCreate.SelectedIndex = 0; 
        }

        private TextBox CreateStyledTextBox(string t, bool multiline) => new TextBox { 
            Text = t, 
            Width = 500, 
            BackColor = C_Panel, 
            ForeColor = C_Text, 
            BorderStyle = BorderStyle.FixedSingle, 
            Font = F_Normal,
            Multiline = multiline,
            WordWrap = false
        };
        
        private Label CreateLabel(string t) => new Label { Text = t, AutoSize = true, ForeColor = Color.Gray, Margin = new Padding(0, 0, 0, 5) };
        private Control AddBottomMargin(Control c, int m) { c.Margin = new Padding(0, 0, 0, m); return c; }
    }
}