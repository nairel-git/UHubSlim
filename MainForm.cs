using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Collections.Generic;

namespace UHubSlim
{
    public partial class MainForm : Form
    {
        // Colors
        readonly Color C_Back = Color.FromArgb(32, 33, 36);      // Content Background
        readonly Color C_Side = Color.FromArgb(40, 41, 45);      // Side Menu Background
        readonly Color C_Panel = Color.FromArgb(48, 49, 53);     // Input Fields / Inactive
        readonly Color C_Accent = Color.FromArgb(66, 133, 244);  // Blue
        readonly Color C_Text = Color.FromArgb(232, 234, 237);   // Text

        readonly Font F_Header = new Font("Segoe UI", 12F, FontStyle.Bold);
        readonly Font F_Normal = new Font("Segoe UI", 10F);

        // UI Global
        Panel pnlContainer;
        Panel sideMenu;
        UnityRunner runner = new UnityRunner();
        Label lblStatus;

        // Navigation Management
        List<Button> menuButtons = new List<Button>();

        // Create Tab Controls
        ComboBox cmbVersionsCreate;
        TextBox txtProjName, txtLocation;
        Button btnCreateAction;
        ProgressBar progressBar;

        // Open Tab Controls
        ListView lvProjects;
        TextBox txtScanPath;

        public MainForm()
        {
            DataManager.Load();
            InitializeUI();

            // Thread-safe logging
            runner.OnLog += (msg) => Invoke(new Action(() => lblStatus.Text = msg));
        }

        private void InitializeUI()
        {
            Text = "UHub Slim v2";
            Size = new Size(1000, 700);
            BackColor = C_Back;
            ForeColor = C_Text;
            Font = F_Normal;
            StartPosition = FormStartPosition.CenterScreen;

            // --- 1. CONTENT CONTAINER (Dock Fill) ---
            // We initialize this first, but add it to the form after the menu
            pnlContainer = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = C_Back,
                Location = new Point(220, 0) // Visual hint, though Dock.Fill handles this
            };

            // --- 2. SIDE MENU (Dock Left) ---
            sideMenu = new Panel
            {
                Dock = DockStyle.Left,
                Width = 220,
                BackColor = C_Side,
                Padding = new Padding(0, 20, 0, 0)
            };

            Label lblTitle = new Label
            {
                Text = "UNITY HUB SLIM",
                Font = F_Header,
                ForeColor = C_Accent,
                Dock = DockStyle.Top,
                Height = 60,
                TextAlign = ContentAlignment.MiddleCenter
            };
            sideMenu.Controls.Add(lblTitle);

            // Create Navigation Buttons
            // Note: Add them in reverse order or use BringToFront to stack them Top-Down
            sideMenu.Controls.Add(CreateNavButton("Manage Versions", "VERSIONS"));
            sideMenu.Controls.Add(CreateNavButton("Open Project", "OPEN"));
            sideMenu.Controls.Add(CreateNavButton("Create New", "CREATE"));

            lblStatus = new Label
            {
                Text = "Ready",
                Dock = DockStyle.Bottom,
                Height = 40,
                ForeColor = Color.Gray,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(15, 0, 0, 0),
                Font = new Font("Segoe UI", 8F)
            };
            sideMenu.Controls.Add(lblStatus);

            // --- 3. ADDING CONTROLS (The "Side-by-Side" Secret) ---
            // In WinForms, the control that should "take space" first must be sent to the back
            // or added in a specific order.
            this.Controls.Add(pnlContainer);
            this.Controls.Add(sideMenu);

            sideMenu.SendToBack(); // This forces pnlContainer to stay to the RIGHT of sideMenu
            pnlContainer.BringToFront();

            // Build the views into the container
            BuildCreatePanel();
            BuildOpenPanel();
            BuildVersionsPanel();

            // Initial View
            SwitchView("CREATE");
        }
        // =================================================================================
        // NAVIGATION & VISUALS
        // =================================================================================

        private void SwitchView(string viewName)
        {
            // 1. Toggle Panel Visibility
            foreach (Control c in pnlContainer.Controls)
            {
                c.Visible = (c.Name == viewName);
            }

            // 2. Specialized Refresh
            if (viewName == "OPEN") RefreshProjectList();

            // 3. Update Button Highlights
            foreach (var btn in menuButtons)
            {
                if (btn.Tag.ToString() == viewName)
                {
                    // Active: "Merged" look with the content area
                    btn.BackColor = C_Back;
                    btn.ForeColor = C_Accent;
                    btn.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
                }
                else
                {
                    // Inactive: Blend into the sidebar
                    btn.BackColor = C_Side;
                    btn.ForeColor = C_Text;
                    btn.Font = new Font("Segoe UI", 10F, FontStyle.Regular);
                }
            }
        }

        private Button CreateNavButton(string text, string viewTag)
        {
            Button btn = new Button
            {
                Text = "      " + text, // Spaces for "indent" look
                Tag = viewTag,
                Dock = DockStyle.Top,
                Height = 50,
                FlatStyle = FlatStyle.Flat,
                TextAlign = ContentAlignment.MiddleLeft,
                Cursor = Cursors.Hand,
                FlatAppearance = { BorderSize = 0, MouseOverBackColor = Color.FromArgb(50, 51, 55) }
            };

            btn.Click += (s, e) => SwitchView(viewTag);
            menuButtons.Add(btn);
            return btn;
        }
        // =================================================================================
        // ABA: CREATE PROJECT
        // =================================================================================
        private void BuildCreatePanel()
        {
            FlowLayoutPanel flow = CreateBaseFlowPanel("CREATE");

            flow.Controls.Add(new Label { Text = "Create New Project", Font = F_Header, AutoSize = true, Margin = new Padding(0, 0, 0, 20) });

            flow.Controls.Add(CreateLabel("Unity Version:"));
            cmbVersionsCreate = new ComboBox { Width = 500, DropDownStyle = ComboBoxStyle.DropDownList, BackColor = C_Panel, ForeColor = C_Text, FlatStyle = FlatStyle.Flat };
            RefreshVersionCombo();
            flow.Controls.Add(AddBottomMargin(cmbVersionsCreate, 15));

            flow.Controls.Add(CreateLabel("Project Name:"));
            txtProjName = CreateStyledTextBox("MyNewGame");
            flow.Controls.Add(AddBottomMargin(txtProjName, 15));

            // Location Selector
            flow.Controls.Add(CreateLabel("Location:"));
            Panel pnlLoc = new Panel { Width = 500, Height = 35, Margin = new Padding(0, 0, 0, 15) };
            txtLocation = CreateStyledTextBox(DataManager.Data.DefaultProjectFolder);
            txtLocation.Dock = DockStyle.Fill;
            Button btnBrowse = new Button { Text = "...", Dock = DockStyle.Right, Width = 50, FlatStyle = FlatStyle.Flat, BackColor = C_Panel, ForeColor = C_Text };
            btnBrowse.Click += (s, e) => { using (var fbd = new FolderBrowserDialog()) if (fbd.ShowDialog() == DialogResult.OK) txtLocation.Text = fbd.SelectedPath; };
            pnlLoc.Controls.Add(txtLocation);
            pnlLoc.Controls.Add(btnBrowse);
            flow.Controls.Add(pnlLoc);

            // Action
            btnCreateAction = new Button { Text = "CREATE PROJECT", Width = 500, Height = 50, BackColor = C_Accent, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = F_Header, Margin = new Padding(0, 0, 0, 10) };
            btnCreateAction.Click += BtnCreate_Click;
            flow.Controls.Add(btnCreateAction);

            progressBar = new ProgressBar { Width = 500, Height = 5, Style = ProgressBarStyle.Marquee, Visible = false };
            flow.Controls.Add(progressBar);

            pnlContainer.Controls.Add(flow);
        }

        // =================================================================================
        // ABA: OPEN PROJECT
        // =================================================================================
        private void BuildOpenPanel()
        {
            FlowLayoutPanel flow = CreateBaseFlowPanel("OPEN");

            flow.Controls.Add(new Label { Text = "Open Existing Project", Font = F_Header, AutoSize = true, Margin = new Padding(0, 0, 0, 20) });

            // Scan Path
            flow.Controls.Add(CreateLabel("Projects Folder:"));
            Panel pnlPath = new Panel { Width = 600, Height = 35, Margin = new Padding(0, 0, 0, 10) };
            txtScanPath = CreateStyledTextBox(DataManager.Data.DefaultProjectFolder);
            txtScanPath.Dock = DockStyle.Fill;
            Button btnChangePath = new Button { Text = "Change", Dock = DockStyle.Right, Width = 80, FlatStyle = FlatStyle.Flat, BackColor = C_Panel, ForeColor = C_Text };
            btnChangePath.Click += (s, e) =>
            {
                using (var fbd = new FolderBrowserDialog()) if (fbd.ShowDialog() == DialogResult.OK)
                {
                    txtScanPath.Text = fbd.SelectedPath;
                    DataManager.Data.DefaultProjectFolder = fbd.SelectedPath;
                    DataManager.Save();
                    RefreshProjectList();
                }
            };
            pnlPath.Controls.Add(txtScanPath);
            pnlPath.Controls.Add(btnChangePath);
            flow.Controls.Add(pnlPath);

            // List
            lvProjects = new ListView
            {
                View = View.Details,
                Width = 600,
                Height = 300,
                BackColor = C_Panel,
                ForeColor = C_Text,
                BorderStyle = BorderStyle.FixedSingle,
                FullRowSelect = true,
                Margin = new Padding(0, 0, 0, 15)
            };
            lvProjects.Columns.Add("Project Name", 200);
            lvProjects.Columns.Add("Unity Version", 120);
            lvProjects.Columns.Add("Path", 180);
            flow.Controls.Add(lvProjects);

            Button btnOpen = new Button { Text = "OPEN SELECTED PROJECT", Width = 600, Height = 45, BackColor = C_Accent, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = F_Header };
            btnOpen.Click += BtnOpen_Click;
            flow.Controls.Add(btnOpen);

            pnlContainer.Controls.Add(flow);
        }

        // =================================================================================
        // ABA: VERSIONS
        // =================================================================================
        private void BuildVersionsPanel()
        {
            FlowLayoutPanel flow = CreateBaseFlowPanel("VERSIONS");
            flow.Controls.Add(new Label { Text = "Unity Installations", Font = F_Header, AutoSize = true, Margin = new Padding(0, 0, 0, 20) });

            ListBox lst = new ListBox { Width = 500, Height = 200, BackColor = C_Panel, ForeColor = C_Text, BorderStyle = BorderStyle.FixedSingle };
            foreach (var v in DataManager.Data.InstalledVersions) lst.Items.Add(v);
            flow.Controls.Add(lst);

            Button btnAdd = new Button { Text = "Add Unity.exe", Width = 500, Height = 40, BackColor = C_Accent, FlatStyle = FlatStyle.Flat, ForeColor = Color.White, Margin = new Padding(0, 10, 0, 0) };
            btnAdd.Click += (s, e) =>
            {
                using (var ofd = new OpenFileDialog { Filter = "Unity.exe|Unity.exe" }) if (ofd.ShowDialog() == DialogResult.OK)
                {
                    if (!DataManager.Data.InstalledVersions.Contains(ofd.FileName))
                    {
                        DataManager.Data.InstalledVersions.Add(ofd.FileName);
                        DataManager.Save();
                        lst.Items.Add(ofd.FileName);
                        RefreshVersionCombo();
                    }
                }
            };
            flow.Controls.Add(btnAdd);
            pnlContainer.Controls.Add(flow);
        }

        // =================================================================================
        // LOGIC
        // =================================================================================

        private void RefreshProjectList()
        {
            lvProjects.Items.Clear();
            string rootPath = txtScanPath.Text;
            if (!Directory.Exists(rootPath)) return;

            try
            {
                var folders = Directory.GetDirectories(rootPath);
                foreach (var folder in folders)
                {
                    if (Directory.Exists(Path.Combine(folder, "Assets")) &&
                        Directory.Exists(Path.Combine(folder, "ProjectSettings")))
                    {
                        string name = Path.GetFileName(folder);
                        var known = DataManager.Data.KnownProjects.FirstOrDefault(p => p.FullPath == folder);
                        string detectedVersion = runner.DetectProjectVersion(folder);

                        ListViewItem item = new ListViewItem(name);
                        item.SubItems.Add(detectedVersion);
                        item.SubItems.Add(folder);
                        lvProjects.Items.Add(item);
                    }
                }
            }
            catch { }
        }

        private async void BtnCreate_Click(object sender, EventArgs e)
        {
            if (cmbVersionsCreate.SelectedItem == null) { MessageBox.Show("Select Unity Version"); return; }
            string exe = cmbVersionsCreate.SelectedItem.ToString();
            string path = Path.Combine(txtLocation.Text, txtProjName.Text);

            progressBar.Visible = true;
            btnCreateAction.Enabled = false;

            try
            {
                await runner.CreateAndOpenAsync(exe, path);
                lblStatus.Text = "Success!";
            }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
            finally { progressBar.Visible = false; btnCreateAction.Enabled = true; }
        }

        private void BtnOpen_Click(object sender, EventArgs e)
        {
            if (lvProjects.SelectedItems.Count == 0) return;
            var item = lvProjects.SelectedItems[0];
            string version = item.SubItems[1].Text;
            string path = item.SubItems[3].Text;

            string bestExe = DataManager.Data.InstalledVersions.FirstOrDefault(v => v.Contains(version));

            if (bestExe == null)
            {
                if (DataManager.Data.InstalledVersions.Count > 0)
                {
                    if (MessageBox.Show($"Versão {version} não encontrada. Usar {DataManager.Data.InstalledVersions[0]}?", "Aviso", MessageBoxButtons.YesNo) == DialogResult.Yes)
                        bestExe = DataManager.Data.InstalledVersions[0];
                    else return;
                }
                else return;
            }
            runner.OpenProject(bestExe, path);
        }

        // =================================================================================
        // HELPERS
        // =================================================================================

        private FlowLayoutPanel CreateBaseFlowPanel(string name)
        {
            return new FlowLayoutPanel
            {
                Name = name,
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Padding = new Padding(40),
                AutoScroll = true,
                Visible = false
            };
        }

        private void RefreshVersionCombo()
        {
            cmbVersionsCreate.Items.Clear();
            foreach (var v in DataManager.Data.InstalledVersions) cmbVersionsCreate.Items.Add(v);
            if (cmbVersionsCreate.Items.Count > 0) cmbVersionsCreate.SelectedIndex = 0;
        }

        private TextBox CreateStyledTextBox(string txt) => new TextBox { Text = txt, Width = 500, BackColor = C_Panel, ForeColor = C_Text, BorderStyle = BorderStyle.FixedSingle, Font = F_Normal, Height = 30 };
        private Label CreateLabel(string txt) => new Label { Text = txt, AutoSize = true, ForeColor = Color.Gray, Margin = new Padding(0, 0, 0, 5) };
        private Control AddBottomMargin(Control c, int m) { c.Margin = new Padding(0, 0, 0, m); return c; }
    }
}