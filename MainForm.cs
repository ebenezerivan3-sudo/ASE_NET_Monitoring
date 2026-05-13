using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Net.NetworkInformation;

namespace ASE_Net_Monitoring
{
    public class MainForm : Form
    {
        private bool isDarkMode = false;
        private Button btnThemeToggle;
        private TabControl tabs = new TabControl() { Dock = DockStyle.Fill };
        private TabPage tabHealth = new TabPage("Health");
        private TabPage tabServers = new TabPage("Servers");
        private TabPage tabVMs = new TabPage("VMs");
        private TabPage tabNet = new TabPage("Network");
        private TabPage tabApps = new TabPage("Apps");
        private TabPage tabLogs = new TabPage("Logs");

        private ListView lvHealth = new ListView() { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true };
        private Button btnHealthScan = new Button() { Text = "Scan Now", Size = new Size(100, 30) };
        private Button btnExportReport = new Button() { Text = "Export Report", Size = new Size(120, 30) };
        private Button btnPrintReport = new Button() { Text = "Print Report", Size = new Size(110, 30) };
        private Label lblHealthTimer = new Label() { AutoSize = true };
        private System.Windows.Forms.Timer healthTimer = new System.Windows.Forms.Timer() { Interval = 1000 };
        private DateTime nextHealth = DateTime.Now.AddSeconds(30);
        private const int HealthIntervalSec = 30;

        private ListView lvServers = new ListView() { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true };
        private Button btnSrvAutoDiscover = new Button() { Text = "Auto Scan", Size = new Size(100, 30) };
        private Button btnSrvAdd = new Button() { Text = "Add Server", Size = new Size(100, 30) };
        private Button btnSrvDel = new Button() { Text = "Delete", Size = new Size(80, 30) };

        private ListView lvVMs = new ListView() { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true };
        private Panel vmDetail = new Panel() { Dock = DockStyle.Bottom, Height = 120, Padding = new Padding(10), Visible = false, BackColor = Color.WhiteSmoke };
        private System.Windows.Forms.Timer vmMetricTimer = new System.Windows.Forms.Timer() { Interval = 2000 };
        private Label lblVmName = new Label() { Font = new Font("Segoe UI", 11, FontStyle.Bold), AutoSize = true };
        private Label lblVmCpu = new Label() { AutoSize = true };
        private Label lblVmRam = new Label() { AutoSize = true };
        private Label lblVmDisk = new Label() { AutoSize = true };
        private Button btnVmEditCreds = new Button() { Text = "Set Credentials" };

        private ListView lvNics = new ListView() { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true };
        private ListView lvBr = new ListView() { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true };
        private ListView lvVl = new ListView() { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true };
        private ListView lvBo = new ListView() { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true };
        private Button btnBrAdd = new Button() { Text = "Add Bridge", Size = new Size(100, 30) };
        
        // Log ListView
        private ListView lvPassedLogs;
        private Button btnBrEdit = new Button() { Text = "Edit", Size = new Size(80, 30) };
        private Button btnBrDel = new Button() { Text = "Delete", Size = new Size(80, 30) };
        private Button btnVlAdd = new Button() { Text = "Add VLAN", Size = new Size(100, 30) };
        private Button btnVlEdit = new Button() { Text = "Edit", Size = new Size(80, 30) };
        private Button btnVlDel = new Button() { Text = "Delete", Size = new Size(80, 30) };
        private Button btnBoAdd = new Button() { Text = "Add Bond", Size = new Size(100, 30) };
        private Button btnBoEdit = new Button() { Text = "Edit", Size = new Size(80, 30) };
        private Button btnBoDel = new Button() { Text = "Delete", Size = new Size(80, 30) };

        private FlowLayoutPanel appsPanel = new FlowLayoutPanel() { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(8) };

        private TextBox txtLog = new TextBox() { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Both, Font = new Font("Consolas", 9) };

        private Button btnPrintLogs;

        private List<ServerItem> servers = new List<ServerItem>();
        private List<VMItem> vms = new List<VMItem>();
        private NetSimConfig netcfg = new NetSimConfig();
        private string lastReportPath = null;   // allow null in C# 7.3
        private VMItem selectedVm = null;       // allow null in C# 7.3

        public MainForm()
        {
            Text = "ASE Net Monitoring";
            Width = 1200; Height = 760; StartPosition = FormStartPosition.CenterScreen;

            // Add theme toggle button
            btnThemeToggle = new Button
            {
                Text = "Dark Mode",
                Size = new Size(90, 30),
                Location = new Point(1090, 10),
                Font = new Font("Segoe UI", 8F, FontStyle.Bold),
                BackColor = Color.FromArgb(52, 152, 219),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Cursor = Cursors.Hand
            };
            btnThemeToggle.FlatAppearance.BorderSize = 0;
            btnThemeToggle.FlatAppearance.MouseOverBackColor = Color.FromArgb(41, 128, 185);
            btnThemeToggle.FlatAppearance.MouseDownBackColor = Color.FromArgb(31, 97, 141);
            btnThemeToggle.Click += BtnThemeToggle_Click;
            Controls.Add(btnThemeToggle);

            tabs.TabPages.Add(tabHealth);
            tabs.TabPages.Add(tabServers);
            tabs.TabPages.Add(tabVMs);
            tabs.TabPages.Add(tabNet);
            tabs.TabPages.Add(tabApps);
            tabs.TabPages.Add(tabLogs);
            tabs.DrawItem += Tabs_DrawItem;
            Controls.Add(tabs);

            BuildHealth();
            BuildServers();
            BuildVMs();
            BuildNetwork();
            BuildApps();
            BuildLogs();

            LoadAll();

            healthTimer.Tick += (_, __) => TickHealth();
            healthTimer.Start();
            vmMetricTimer.Tick += (_, __) => UpdateSelectedVmMetrics();
            
            // Apply initial light theme
            ApplyTheme(false);
        }

        private void BtnThemeToggle_Click(object sender, EventArgs e)
        {
            isDarkMode = !isDarkMode;
            ApplyTheme(isDarkMode);
        }

        private void ApplyTheme(bool darkMode)
        {
            if (darkMode)
            {
                // Dark theme colors
                BackColor = Color.Black;
                
                // Theme toggle button
                btnThemeToggle.Text = "Light Mode";
                btnThemeToggle.BackColor = Color.FromArgb(60, 60, 60);
                btnThemeToggle.ForeColor = Color.White;
                
                // Tab control
                tabs.BackColor = Color.Black;
                tabs.ForeColor = Color.White;
                tabs.DrawMode = TabDrawMode.OwnerDrawFixed;
                
                // Tab pages
                foreach (TabPage tab in tabs.TabPages)
                {
                    tab.BackColor = Color.Black;
                    tab.ForeColor = Color.White;
                    ApplyModernTabTheme(tab, darkMode);
                }
                
                // ListViews
                ApplyListViewTheme(lvHealth, darkMode);
                ApplyListViewTheme(lvServers, darkMode);
                ApplyListViewTheme(lvVMs, darkMode);
                ApplyListViewTheme(lvNics, darkMode);
                ApplyListViewTheme(lvBr, darkMode);
                ApplyListViewTheme(lvVl, darkMode);
                ApplyListViewTheme(lvBo, darkMode);
                
                // VM Detail panel
                vmDetail.BackColor = Color.Black;
                
                // Text box
                txtLog.BackColor = Color.Black;
                txtLog.ForeColor = Color.White;
                
                // Log controls
                if (btnPrintLogs != null)
                {
                    ApplyButtonTheme(btnPrintLogs, darkMode);
                }
                
                // Apply theme to all buttons
                ApplyButtonTheme(btnHealthScan, darkMode);
                ApplyButtonTheme(btnExportReport, darkMode);
                ApplyButtonTheme(btnPrintReport, darkMode);
                ApplyButtonTheme(btnSrvAutoDiscover, darkMode);
                ApplyButtonTheme(btnSrvAdd, darkMode);
                ApplyButtonTheme(btnSrvDel, darkMode);
                ApplyButtonTheme(btnVmEditCreds, darkMode);
                ApplyButtonTheme(btnBrAdd, darkMode);
                ApplyButtonTheme(btnBrEdit, darkMode);
                ApplyButtonTheme(btnBrDel, darkMode);
                ApplyButtonTheme(btnVlAdd, darkMode);
                ApplyButtonTheme(btnVlEdit, darkMode);
                ApplyButtonTheme(btnVlDel, darkMode);
                ApplyButtonTheme(btnBoAdd, darkMode);
                ApplyButtonTheme(btnBoEdit, darkMode);
                ApplyButtonTheme(btnBoDel, darkMode);
                
                // Labels
                lblHealthTimer.ForeColor = Color.White;
                lblVmName.ForeColor = Color.White;
                lblVmCpu.ForeColor = Color.White;
                lblVmRam.ForeColor = Color.White;
                lblVmDisk.ForeColor = Color.White;
                
                // Apply theme to header panels and labels
                ApplyHeaderTheme(darkMode);
            }
            else
            {
                // Light theme colors
                BackColor = Color.White;
                
                // Theme toggle button
                btnThemeToggle.Text = "Dark Mode";
                btnThemeToggle.BackColor = Color.FromArgb(240, 240, 240);
                btnThemeToggle.ForeColor = Color.Black;
                
                // Tab control
                tabs.BackColor = Color.White;
                tabs.ForeColor = Color.Black;
                tabs.DrawMode = TabDrawMode.OwnerDrawFixed;
                
                // Tab pages
                foreach (TabPage tab in tabs.TabPages)
                {
                    tab.BackColor = Color.White;
                    tab.ForeColor = Color.Black;
                    ApplyModernTabTheme(tab, darkMode);
                }
                
                // ListViews
                ApplyListViewTheme(lvHealth, darkMode);
                ApplyListViewTheme(lvServers, darkMode);
                ApplyListViewTheme(lvVMs, darkMode);
                ApplyListViewTheme(lvNics, darkMode);
                ApplyListViewTheme(lvBr, darkMode);
                ApplyListViewTheme(lvVl, darkMode);
                ApplyListViewTheme(lvBo, darkMode);
                
                // VM Detail panel
                vmDetail.BackColor = Color.WhiteSmoke;
                
                // Text box
                txtLog.BackColor = Color.White;
                txtLog.ForeColor = Color.Black;
                
                // Log controls
                if (btnPrintLogs != null)
                {
                    ApplyButtonTheme(btnPrintLogs, darkMode);
                }
                
                // Apply theme to all buttons
                ApplyButtonTheme(btnHealthScan, darkMode);
                ApplyButtonTheme(btnExportReport, darkMode);
                ApplyButtonTheme(btnPrintReport, darkMode);
                ApplyButtonTheme(btnSrvAutoDiscover, darkMode);
                ApplyButtonTheme(btnSrvAdd, darkMode);
                ApplyButtonTheme(btnSrvDel, darkMode);
                ApplyButtonTheme(btnVmEditCreds, darkMode);
                ApplyButtonTheme(btnBrAdd, darkMode);
                ApplyButtonTheme(btnBrEdit, darkMode);
                ApplyButtonTheme(btnBrDel, darkMode);
                ApplyButtonTheme(btnVlAdd, darkMode);
                ApplyButtonTheme(btnVlEdit, darkMode);
                ApplyButtonTheme(btnVlDel, darkMode);
                ApplyButtonTheme(btnBoAdd, darkMode);
                ApplyButtonTheme(btnBoEdit, darkMode);
                ApplyButtonTheme(btnBoDel, darkMode);
                
                // Labels
                lblHealthTimer.ForeColor = Color.Black;
                lblVmName.ForeColor = Color.Black;
                lblVmCpu.ForeColor = Color.Black;
                lblVmRam.ForeColor = Color.Black;
                lblVmDisk.ForeColor = Color.Black;
                
                // Apply theme to header panels and labels
                ApplyHeaderTheme(darkMode);
            }
        }

        private void ApplyHeaderTheme(bool darkMode)
        {
            // Apply theme to all header panels and their labels
            foreach (TabPage tab in tabs.TabPages)
            {
                foreach (Control control in tab.Controls)
                {
                    if (control is Panel panel && panel.Controls.Count > 0)
                    {
                        // Check if this is a header panel (has title and subtitle labels)
                        var labels = panel.Controls.OfType<Label>().ToList();
                        if (labels.Count >= 2)
                        {
                            var titleLabel = labels.FirstOrDefault(l => l.Font.Bold);
                            var subtitleLabel = labels.FirstOrDefault(l => !l.Font.Bold);
                            
                            if (titleLabel != null && subtitleLabel != null)
                            {
                                // Set colors based on tab type
                                Color headerColor, subtitleColor;
                                
                                switch (tab.Text)
                                {
                                    case "Health":
                                        headerColor = darkMode ? Color.FromArgb(30, 30, 30) : Color.FromArgb(63, 81, 181);
                                        subtitleColor = darkMode ? Color.FromArgb(200, 200, 200) : Color.FromArgb(200, 200, 255);
                                        break;
                                    case "Servers":
                                        headerColor = darkMode ? Color.FromArgb(30, 30, 30) : Color.FromArgb(46, 204, 113);
                                        subtitleColor = darkMode ? Color.FromArgb(200, 200, 200) : Color.FromArgb(200, 255, 200);
                                        break;
                                    case "VMs":
                                        headerColor = darkMode ? Color.FromArgb(30, 30, 30) : Color.FromArgb(155, 89, 182);
                                        subtitleColor = darkMode ? Color.FromArgb(200, 200, 200) : Color.FromArgb(255, 200, 255);
                                        break;
                                    case "Network":
                                        headerColor = darkMode ? Color.FromArgb(30, 30, 30) : Color.FromArgb(231, 76, 60);
                                        subtitleColor = darkMode ? Color.FromArgb(200, 200, 200) : Color.FromArgb(255, 200, 200);
                                        break;
                                    case "Apps":
                                        headerColor = darkMode ? Color.FromArgb(30, 30, 30) : Color.FromArgb(52, 152, 219);
                                        subtitleColor = darkMode ? Color.FromArgb(200, 200, 200) : Color.FromArgb(200, 230, 255);
                                        break;
                                    case "Logs":
                                        headerColor = darkMode ? Color.FromArgb(30, 30, 30) : Color.FromArgb(149, 165, 166);
                                        subtitleColor = darkMode ? Color.FromArgb(200, 200, 200) : Color.FromArgb(220, 220, 220);
                                        break;
                                    default:
                                        headerColor = darkMode ? Color.FromArgb(30, 30, 30) : Color.FromArgb(63, 81, 181);
                                        subtitleColor = darkMode ? Color.FromArgb(200, 200, 200) : Color.FromArgb(200, 200, 255);
                                        break;
                                }
                                
                                panel.BackColor = headerColor;
                                titleLabel.ForeColor = Color.White;
                                subtitleLabel.ForeColor = subtitleColor;
                            }
                        }
                    }
                }
            }
        }

        private void ApplyListViewTheme(ListView listView, bool darkMode)
        {
            if (darkMode)
            {
                listView.BackColor = Color.Black;
                listView.ForeColor = Color.White;
                listView.BorderStyle = BorderStyle.FixedSingle;
                listView.OwnerDraw = true;
                listView.DrawColumnHeader += ListView_DrawColumnHeader;
                listView.DrawItem += ListView_DrawItem;
                listView.DrawSubItem += ListView_DrawSubItem;
            }
            else
            {
                listView.BackColor = Color.White;
                listView.ForeColor = Color.Black;
                listView.BorderStyle = BorderStyle.FixedSingle;
                listView.OwnerDraw = true; // Enable custom drawing for light mode too
                listView.DrawColumnHeader += ListView_DrawColumnHeader;
                listView.DrawItem += ListView_DrawItem;
                listView.DrawSubItem += ListView_DrawSubItem;
            }
        }

        private void ListView_DrawColumnHeader(object sender, DrawListViewColumnHeaderEventArgs e)
        {
            if (isDarkMode)
            {
                // Dark theme header - no borders, darker background for better visibility
                e.Graphics.FillRectangle(new SolidBrush(Color.FromArgb(30, 30, 30)), e.Bounds);
                
                // Add subtle vertical separator line (except for first column)
                if (e.ColumnIndex > 0)
                {
                    e.Graphics.DrawLine(new Pen(Color.FromArgb(60, 60, 60)), 
                        e.Bounds.Left, e.Bounds.Top, e.Bounds.Left, e.Bounds.Bottom);
                }
                
                TextRenderer.DrawText(e.Graphics, e.Header.Text, e.Font, e.Bounds, Color.White, 
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.SingleLine);
            }
            else
            {
                // Light theme header - same improvements as dark mode
                e.Graphics.FillRectangle(new SolidBrush(Color.FromArgb(240, 240, 240)), e.Bounds);
                
                // Add subtle vertical separator line (except for first column)
                if (e.ColumnIndex > 0)
                {
                    e.Graphics.DrawLine(new Pen(Color.FromArgb(200, 200, 200)), 
                        e.Bounds.Left, e.Bounds.Top, e.Bounds.Left, e.Bounds.Bottom);
                }
                
                TextRenderer.DrawText(e.Graphics, e.Header.Text, e.Font, e.Bounds, Color.Black, 
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.SingleLine);
            }
        }

        private void ListView_DrawItem(object sender, DrawListViewItemEventArgs e)
        {
            if (isDarkMode)
            {
                e.DrawDefault = false;
            }
            else
            {
                e.DrawDefault = true;
            }
        }

        private void ListView_DrawSubItem(object sender, DrawListViewSubItemEventArgs e)
        {
            if (isDarkMode)
            {
                // Use the item's background and foreground colors
                e.Graphics.FillRectangle(new SolidBrush(e.Item.BackColor), e.Bounds);
                
                // Add subtle vertical separator line between columns (except for first column)
                if (e.ColumnIndex > 0)
                {
                    e.Graphics.DrawLine(new Pen(Color.FromArgb(60, 60, 60)), 
                        e.Bounds.Left, e.Bounds.Top, e.Bounds.Left, e.Bounds.Bottom);
                }
                
                TextRenderer.DrawText(e.Graphics, e.SubItem.Text, e.Item.Font, e.Bounds, e.Item.ForeColor,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.SingleLine);
            }
            else
            {
                // Light theme - same improvements as dark mode
                e.Graphics.FillRectangle(new SolidBrush(e.Item.BackColor), e.Bounds);
                
                // Add subtle vertical separator line between columns (except for first column)
                if (e.ColumnIndex > 0)
                {
                    e.Graphics.DrawLine(new Pen(Color.FromArgb(200, 200, 200)), 
                        e.Bounds.Left, e.Bounds.Top, e.Bounds.Left, e.Bounds.Bottom);
                }
                
                TextRenderer.DrawText(e.Graphics, e.SubItem.Text, e.Item.Font, e.Bounds, e.Item.ForeColor,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.SingleLine);
            }
        }

        private void ApplyButtonTheme(Button button, bool darkMode)
        {
            if (darkMode)
            {
                button.BackColor = Color.FromArgb(60, 60, 60);
                button.ForeColor = Color.White;
                button.FlatStyle = FlatStyle.Flat;
                button.FlatAppearance.BorderColor = Color.FromArgb(60, 60, 60);
                button.FlatAppearance.BorderSize = 0;
                button.FlatAppearance.MouseOverBackColor = Color.FromArgb(80, 80, 80);
                button.FlatAppearance.MouseDownBackColor = Color.FromArgb(100, 100, 100);
            }
            else
            {
                button.BackColor = Color.FromArgb(240, 240, 240);
                button.ForeColor = Color.Black;
                button.FlatStyle = FlatStyle.Flat;
                button.FlatAppearance.BorderColor = Color.FromArgb(200, 200, 200);
                button.FlatAppearance.BorderSize = 1;
                button.FlatAppearance.MouseOverBackColor = Color.FromArgb(220, 220, 220);
                button.FlatAppearance.MouseDownBackColor = Color.FromArgb(200, 200, 200);
            }
        }

        private void ApplyModernButtonTheme(Button button, Color primaryColor, Color hoverColor, Color pressColor, bool darkMode)
        {
            button.BackColor = primaryColor;
            button.ForeColor = Color.White;
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            button.FlatAppearance.MouseOverBackColor = hoverColor;
            button.FlatAppearance.MouseDownBackColor = pressColor;
            button.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            button.Cursor = Cursors.Hand;
            button.TextAlign = ContentAlignment.MiddleCenter;
            button.Size = new Size(button.Size.Width, 36); // Make buttons slightly taller
            
            // Add subtle shadow effect
            button.Paint += (s, e) =>
            {
                if (button.Enabled)
                {
                    // Draw subtle shadow
                    using (GraphicsPath shadowPath = new GraphicsPath())
                    {
                        Rectangle shadowRect = new Rectangle(2, 2, button.Width - 2, button.Height - 2);
                        int radius = 6;
                        shadowPath.AddArc(shadowRect.X, shadowRect.Y, radius, radius, 180, 90);
                        shadowPath.AddArc(shadowRect.Right - radius, shadowRect.Y, radius, radius, 270, 90);
                        shadowPath.AddArc(shadowRect.Right - radius, shadowRect.Bottom - radius, radius, radius, 0, 90);
                        shadowPath.AddArc(shadowRect.X, shadowRect.Bottom - radius, radius, radius, 90, 90);
                        shadowPath.CloseFigure();
                        
                        using (SolidBrush shadowBrush = new SolidBrush(Color.FromArgb(30, 0, 0, 0)))
                            e.Graphics.FillPath(shadowBrush, shadowPath);
                    }
                }
            };
        }

        private void ApplyLabelTheme(Label label, bool darkMode)
        {
            if (darkMode)
            {
                label.BackColor = Color.Black;
                label.ForeColor = Color.White;
            }
            else
            {
                label.BackColor = Color.White;
                label.ForeColor = Color.Black;
            }
        }

        private void ApplyTextBoxTheme(TextBox textBox, bool darkMode)
        {
            if (darkMode)
            {
                textBox.BackColor = Color.Black;
                textBox.ForeColor = Color.White;
                textBox.BorderStyle = BorderStyle.FixedSingle;
            }
            else
            {
                textBox.BackColor = Color.White;
                textBox.ForeColor = Color.Black;
                textBox.BorderStyle = BorderStyle.FixedSingle;
            }
        }

        private void ApplyListBoxTheme(ListBox listBox, bool darkMode)
        {
            if (darkMode)
            {
                listBox.BackColor = Color.FromArgb(30, 30, 30);
                listBox.ForeColor = Color.White;
                listBox.BorderStyle = BorderStyle.FixedSingle;
            }
            else
            {
                listBox.BackColor = Color.White;
                listBox.ForeColor = Color.Black;
                listBox.BorderStyle = BorderStyle.FixedSingle;
            }
        }

        private void ApplyFormTheme(Form form, bool darkMode)
        {
            if (darkMode)
            {
                form.BackColor = Color.FromArgb(30, 30, 30);
                form.ForeColor = Color.White;
            }
            else
            {
                form.BackColor = Color.White;
                form.ForeColor = Color.Black;
            }
        }

        private void ApplyModernTabTheme(TabPage tab, bool darkMode)
        {
            ApplyControlThemeRecursive(tab, darkMode);
        }

        private void ApplyControlThemeRecursive(Control parent, bool darkMode)
        {
            foreach (Control control in parent.Controls)
            {
                if (control is Panel panel)
                {
                    if (panel.Dock == DockStyle.Top && panel.Height == 80)
                    {
                        // Header panel
                        panel.BackColor = darkMode ? Color.FromArgb(40, 40, 40) : Color.FromArgb(240, 240, 240);
                        foreach (Control child in panel.Controls)
                        {
                            if (child is Label label)
                            {
                                if (darkMode)
                                {
                                    label.ForeColor = Color.White;
                                }
                                else
                                {
                                    if (label.Font.Bold)
                                        label.ForeColor = Color.FromArgb(50, 50, 50);
                                    else
                                        label.ForeColor = Color.FromArgb(100, 100, 100);
                                }
                            }
                        }
                    }
                    else if (panel.Dock == DockStyle.Fill)
                    {
                        // Main content panels
                        panel.BackColor = darkMode ? Color.Black : Color.White;
                    }
                    else
                    {
                        // Other panels (toolbars, etc.)
                        panel.BackColor = darkMode ? Color.FromArgb(30, 30, 30) : Color.FromArgb(248, 248, 248);
                    }
                }
                else if (control is TableLayoutPanel tlp)
                {
                    tlp.BackColor = darkMode ? Color.Black : Color.White;
                }
                else if (control is FlowLayoutPanel flp)
                {
                    flp.BackColor = darkMode ? Color.FromArgb(30, 30, 30) : Color.FromArgb(248, 248, 248);
                }
                else if (control is ListView lv)
                {
                    // Apply proper ListView theming
                    ApplyListViewTheme(lv, darkMode);
                }
                else if (control is Label label)
                {
                    if (darkMode)
                    {
                        label.ForeColor = Color.White;
                    }
                    else
                    {
                        if (label.Font.Bold)
                            label.ForeColor = Color.FromArgb(50, 50, 50);
                        else
                            label.ForeColor = Color.FromArgb(100, 100, 100);
                    }
                }

                // Recursively apply theme to child controls
                ApplyControlThemeRecursive(control, darkMode);
            }
        }

        private void Tabs_DrawItem(object sender, DrawItemEventArgs e)
        {
            TabControl tabControl = sender as TabControl;
            TabPage tabPage = tabControl.TabPages[e.Index];
            
            // Set up colors based on theme and selection
            bool isSelected = tabControl.SelectedIndex == e.Index;
            Color backColor, textColor, borderColor;
            
            if (isDarkMode)
            {
                backColor = isSelected ? Color.FromArgb(63, 81, 181) : Color.FromArgb(30, 30, 30);
                textColor = isSelected ? Color.White : Color.FromArgb(200, 200, 200);
                borderColor = Color.FromArgb(60, 60, 60);
            }
            else
            {
                backColor = isSelected ? Color.FromArgb(63, 81, 181) : Color.FromArgb(248, 248, 248);
                textColor = isSelected ? Color.White : Color.FromArgb(50, 50, 50);
                borderColor = Color.FromArgb(200, 200, 200);
            }
            
            // Draw tab background with rounded corners
            using (GraphicsPath path = new GraphicsPath())
            {
                int radius = 8;
                Rectangle rect = e.Bounds;
                rect.Inflate(-2, -2);
                
                path.AddArc(rect.X, rect.Y, radius, radius, 180, 90);
                path.AddArc(rect.Right - radius, rect.Y, radius, radius, 270, 90);
                path.AddArc(rect.Right - radius, rect.Bottom - radius, radius, radius, 0, 90);
                path.AddArc(rect.X, rect.Bottom - radius, radius, radius, 90, 90);
                path.CloseFigure();
                
                using (SolidBrush brush = new SolidBrush(backColor))
                    e.Graphics.FillPath(brush, path);
                
                // Draw border
                using (Pen pen = new Pen(borderColor, 1))
                    e.Graphics.DrawPath(pen, path);
            }
            
            // Draw tab text with bold font
            using (Font boldFont = new Font("Segoe UI", 10F, FontStyle.Bold))
            using (SolidBrush textBrush = new SolidBrush(textColor))
            {
                StringFormat format = new StringFormat
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center
                };
                e.Graphics.DrawString(tabPage.Text, boldFont, textBrush, e.Bounds, format);
            }
        }

        private Panel Toolbar(params Control[] items)
        {
            var p = new FlowLayoutPanel() { 
                Dock = DockStyle.Top, 
                Height = 50, 
                Padding = new Padding(12, 8, 12, 8),
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                BackColor = Color.FromArgb(250, 250, 250)
            };
            foreach (var c in items) { 
                c.Margin = new Padding(6, 6, 6, 6); 
                p.Controls.Add(c); 
            }
            return p;
        }

        private void BuildHealth()
        {
            lvHealth.Columns.Add("Name", 180);
            lvHealth.Columns.Add("Host", 160);
            lvHealth.Columns.Add("Ping", 80);
            lvHealth.Columns.Add("Ports", 220);
            lvHealth.Columns.Add("TCP Ports", 100);
            lvHealth.Columns.Add("Overall", 100);
            lvHealth.Columns.Add("Time", 150);

            // Create modern header panel with gradient background
            var headerPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 100,
                BackColor = Color.FromArgb(63, 81, 181), // Material Design Indigo
                Padding = new Padding(30, 20, 30, 20)
            };
            
            var titleLabel = new Label
            {
                Text = "Health Check Monitor",
                Font = new Font("Segoe UI", 20F, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = true,
                Location = new Point(30, 15)
            };
            
            var subtitleLabel = new Label
            {
                Text = "Monitor server health, ping status, and port availability",
                Font = new Font("Segoe UI", 11F, FontStyle.Italic),
                ForeColor = Color.FromArgb(200, 200, 255),
                AutoSize = true,
                Location = new Point(30, 50)
            };
            
            headerPanel.Controls.Add(titleLabel);
            headerPanel.Controls.Add(subtitleLabel);

            var toolbar = Toolbar(btnHealthScan, btnExportReport, btnPrintReport, lblHealthTimer);
            
            // Apply modern colorful themes to buttons
            ApplyModernButtonTheme(btnHealthScan, Color.FromArgb(52, 152, 219), Color.FromArgb(41, 128, 185), Color.FromArgb(31, 97, 141), isDarkMode);
            ApplyModernButtonTheme(btnExportReport, Color.FromArgb(46, 204, 113), Color.FromArgb(39, 174, 96), Color.FromArgb(30, 132, 73), isDarkMode);
            ApplyModernButtonTheme(btnPrintReport, Color.FromArgb(155, 89, 182), Color.FromArgb(142, 68, 173), Color.FromArgb(108, 52, 131), isDarkMode);
            
            tabHealth.Controls.Add(lvHealth);
            tabHealth.Controls.Add(toolbar);
            tabHealth.Controls.Add(headerPanel);

            btnHealthScan.Click += async (_, __) => await ScanHealth();
            btnExportReport.Click += (_, __) => ExportReport();
            btnPrintReport.Click += (_, __) => PrintLastReport();
        }

        private async Task ScanHealth()
        {
            try
            {
                lvHealth.BeginUpdate(); lvHealth.Items.Clear(); lvHealth.EndUpdate();
                var tasks = servers.Select(s => NetUtils.CheckServer(s)).ToArray();
                var results = await Task.WhenAll(tasks);

                lvHealth.BeginUpdate();
                foreach (var r in results)
                {
                    CsvLogger.Append(r);
                    Log.Info(string.Format("Health: {0} ping={1} tcp={2} overall={3}", r.Name, (r.PingOk ? "OK" : "Fail"), r.TcpSummary(), r.Overall()));
                    var ports = string.Join(", ", r.PortStatus.Select(kv => kv.Key + ":" + (kv.Value ? "up" : "down")));
                    var it = new ListViewItem(new[]
                    {
                        r.Name,
                        r.Host,
                        r.PingOk ? "OK" : "Fail",
                        ports,
                        r.TcpSummary(),
                        r.Overall(),
                        r.Timestamp.ToString("yyyy-MM-dd HH:mm:ss")
                    });

                    // Determine color based on ping and TCP status
                    bool pingOk = r.PingOk;
                    bool tcpPass = r.TcpSummary() == "Pass";
                    
                    if (pingOk && tcpPass)
                    {
                        // Green: Both ping and TCP are good
                        it.BackColor = isDarkMode ? Color.FromArgb(0, 100, 0) : Color.FromArgb(200, 255, 200);
                        it.ForeColor = isDarkMode ? Color.FromArgb(255, 255, 255) : Color.Black;
                    }
                    else if ((pingOk && !tcpPass) || (!pingOk && tcpPass))
                    {
                        // Yellow: Mixed results (one good, one bad)
                        it.BackColor = isDarkMode ? Color.FromArgb(150, 150, 0) : Color.FromArgb(255, 255, 150);
                        it.ForeColor = isDarkMode ? Color.FromArgb(255, 255, 255) : Color.Black;
                    }
                    else
                    {
                        // Red: Both ping and TCP failed
                        it.BackColor = isDarkMode ? Color.FromArgb(150, 0, 0) : Color.FromArgb(255, 200, 200);
                        it.ForeColor = isDarkMode ? Color.FromArgb(255, 255, 255) : Color.Black;
                    }
                    lvHealth.Items.Add(it);
                }
                lvHealth.EndUpdate();
            }
            catch (Exception ex)
            {
                Log.Error("ScanHealth error: " + ex.Message);
            }

            nextHealth = DateTime.Now.AddSeconds(HealthIntervalSec);
        }

        private void TickHealth()
        {
            var remain = Math.Max(0, (int)(nextHealth - DateTime.Now).TotalSeconds);
            lblHealthTimer.Text = "Auto-scan in " + remain + "s (every " + HealthIntervalSec + "s)";
            if (remain <= 0) _ = ScanHealth();
        }

        private void ExportReport()
        {
            var rows = new List<string> { "name,host,ping_ok,overall,timestamp" };
            foreach (ListViewItem it in lvHealth.Items)
            {
                if (it.SubItems[5].Text != "OK")
                    rows.Add(string.Format("{0},{1},{2},{3},{4}",
                        it.SubItems[0].Text, it.SubItems[1].Text, it.SubItems[2].Text, it.SubItems[5].Text, it.SubItems[6].Text));
            }
            lastReportPath = Log.ExportFailuresCsv(rows);
            Log.Info("Report exported: " + lastReportPath);
            try
            {
                if (!string.IsNullOrWhiteSpace(lastReportPath))
                {
                    var arg = "/select,\"" + lastReportPath + "\"";
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("explorer.exe", arg) { UseShellExecute = true });
                }
            }
            catch { }
        }

        private void PrintLastReport()
        {
            if (string.IsNullOrWhiteSpace(lastReportPath) || !System.IO.File.Exists(lastReportPath))
            {
                MessageBox.Show("No report yet. Export one first.");
                return;
            }
            try
            {
                var psi = new System.Diagnostics.ProcessStartInfo("notepad.exe", "/p \"" + lastReportPath + "\"") { UseShellExecute = true };
                System.Diagnostics.Process.Start(psi);
                Log.Info("Sent report to printer: " + lastReportPath);
            }
            catch (Exception ex) { MessageBox.Show("Print failed: " + ex.Message); }
        }

        private void BtnPrintLogs_Click(object sender, EventArgs e)
        {
            try
            {
                if (!System.IO.File.Exists(Paths.AppLog))
                {
                    MessageBox.Show("No log file found to print.");
                    return;
                }

                // Get all available servers/IPs from the servers list
                var availableServers = servers.Select(s => s.Name).ToList();
                if (availableServers.Count == 0)
                {
                    MessageBox.Show("No servers configured.");
                    return;
                }

                // Show dialog to select which server/IP to print logs for
                var dialog = new Form
                {
                    Text = "Select Server/IP to Print Logs",
                    Size = new Size(400, 300),
                    StartPosition = FormStartPosition.CenterParent,
                    FormBorderStyle = FormBorderStyle.FixedDialog,
                    MaximizeBox = false,
                    MinimizeBox = false
                };

                var lblTitle = new Label
                {
                    Text = "Choose which server/IP logs you want to print:",
                    Location = new Point(20, 20),
                    Size = new Size(350, 30),
                    Font = new Font("Segoe UI", 10F)
                };
                ApplyLabelTheme(lblTitle, isDarkMode);
                dialog.Controls.Add(lblTitle);

                var listBox = new ListBox
                {
                    Location = new Point(20, 60),
                    Size = new Size(340, 150),
                    SelectionMode = SelectionMode.One
                };
                ApplyListBoxTheme(listBox, isDarkMode);
                
                foreach (var server in availableServers)
                {
                    listBox.Items.Add(server);
                }
                if (listBox.Items.Count > 0)
                    listBox.SelectedIndex = 0;
                
                dialog.Controls.Add(listBox);

                var btnOK = new Button
                {
                    Text = "Print Selected",
                    Location = new Point(200, 220),
                    Size = new Size(100, 30),
                    DialogResult = DialogResult.OK
                };
                ApplyButtonTheme(btnOK, isDarkMode);
                dialog.Controls.Add(btnOK);

                var btnCancel = new Button
                {
                    Text = "Cancel",
                    Location = new Point(310, 220),
                    Size = new Size(80, 30),
                    DialogResult = DialogResult.Cancel
                };
                ApplyButtonTheme(btnCancel, isDarkMode);
                dialog.Controls.Add(btnCancel);

                // Apply theme to dialog
                ApplyFormTheme(dialog, isDarkMode);

                if (dialog.ShowDialog() == DialogResult.OK && listBox.SelectedItem != null)
                {
                    var selectedServer = listBox.SelectedItem.ToString();
                    
                    // Now show time range dialog
                    var timeDialog = new Form
                    {
                        Text = "Select Time Range to Print",
                        Size = new Size(450, 200),
                        StartPosition = FormStartPosition.CenterParent,
                        FormBorderStyle = FormBorderStyle.FixedDialog,
                        MaximizeBox = false,
                        MinimizeBox = false
                    };

                    var lblFrom = new Label
                    {
                        Text = "From Time:",
                        Location = new Point(20, 30),
                        Size = new Size(80, 20)
                    };

                    var dtpFrom = new DateTimePicker
                    {
                        Location = new Point(100, 28),
                        Size = new Size(150, 20),
                        Format = DateTimePickerFormat.Custom,
                        CustomFormat = "yyyy-MM-dd HH:mm:ss"
                    };

                    var lblTo = new Label
                    {
                        Text = "To Time:",
                        Location = new Point(20, 60),
                        Size = new Size(80, 20)
                    };

                    var dtpTo = new DateTimePicker
                    {
                        Location = new Point(100, 58),
                        Size = new Size(150, 20),
                        Format = DateTimePickerFormat.Custom,
                        CustomFormat = "yyyy-MM-dd HH:mm:ss"
                    };

                    // Set default times (last 24 hours)
                    dtpTo.Value = DateTime.Now;
                    dtpFrom.Value = DateTime.Now.AddHours(-24);

                    var btnOk = new Button
                    {
                        Text = "Print",
                        Size = new Size(75, 30),
                        Location = new Point(280, 100),
                        DialogResult = DialogResult.OK
                    };

                    var btnCancelTime = new Button
                    {
                        Text = "Cancel",
                        Size = new Size(75, 30),
                        Location = new Point(360, 100),
                        DialogResult = DialogResult.Cancel
                    };

                    timeDialog.Controls.AddRange(new Control[] { lblFrom, dtpFrom, lblTo, dtpTo, btnOk, btnCancelTime });
                    timeDialog.AcceptButton = btnOk;
                    timeDialog.CancelButton = btnCancelTime;

                    ApplyFormTheme(timeDialog, isDarkMode);
                    ApplyLabelTheme(lblFrom, isDarkMode);
                    ApplyLabelTheme(lblTo, isDarkMode);
                    ApplyButtonTheme(btnOk, isDarkMode);
                    ApplyButtonTheme(btnCancelTime, isDarkMode);

                    if (timeDialog.ShowDialog() == DialogResult.OK)
                    {
                        var fromTime = dtpFrom.Value;
                        var toTime = dtpTo.Value;

                        if (fromTime >= toTime)
                        {
                            MessageBox.Show("From time must be earlier than To time.");
                            return;
                        }

                        // Now show log type selection dialog
                        var logTypeDialog = new Form
                        {
                            Text = "Select Log Type to Print",
                            Size = new Size(520, 280),
                            StartPosition = FormStartPosition.CenterParent,
                            FormBorderStyle = FormBorderStyle.FixedDialog,
                            MaximizeBox = false,
                            MinimizeBox = false
                        };

                        var lblLogType = new Label
                        {
                            Text = "Choose which type of logs to print:",
                            Location = new Point(30, 30),
                            Size = new Size(450, 35),
                            Font = new Font("Segoe UI", 11F, FontStyle.Bold)
                        };

                        var radioAll = new RadioButton
                        {
                            Text = "All Logs (Passed + Failed)",
                            Location = new Point(30, 80),
                            Size = new Size(450, 25),
                            Font = new Font("Segoe UI", 10F),
                            Checked = true
                        };

                        var radioPassed = new RadioButton
                        {
                            Text = "Only Passed Logs",
                            Location = new Point(30, 115),
                            Size = new Size(450, 25),
                            Font = new Font("Segoe UI", 10F)
                        };

                        var radioFailed = new RadioButton
                        {
                            Text = "Only Failed Logs",
                            Location = new Point(30, 150),
                            Size = new Size(450, 25),
                            Font = new Font("Segoe UI", 10F)
                        };

                        var btnPrintLogs = new Button
                        {
                            Text = "Print",
                            Size = new Size(100, 35),
                            Location = new Point(200, 200),
                            DialogResult = DialogResult.OK,
                            Font = new Font("Segoe UI", 10F)
                        };

                        var btnCancelLogs = new Button
                        {
                            Text = "Cancel",
                            Size = new Size(100, 35),
                            Location = new Point(310, 200),
                            DialogResult = DialogResult.Cancel,
                            Font = new Font("Segoe UI", 10F)
                        };

                        logTypeDialog.Controls.AddRange(new Control[] { lblLogType, radioAll, radioPassed, radioFailed, btnPrintLogs, btnCancelLogs });
                        logTypeDialog.AcceptButton = btnPrintLogs;
                        logTypeDialog.CancelButton = btnCancelLogs;

                        ApplyFormTheme(logTypeDialog, isDarkMode);
                        ApplyLabelTheme(lblLogType, isDarkMode);
                        ApplyButtonTheme(btnPrintLogs, isDarkMode);
                        ApplyButtonTheme(btnCancelLogs, isDarkMode);

                        // Apply theme to radio buttons
                        if (isDarkMode)
                        {
                            radioAll.BackColor = Color.Black;
                            radioAll.ForeColor = Color.White;
                            radioPassed.BackColor = Color.Black;
                            radioPassed.ForeColor = Color.White;
                            radioFailed.BackColor = Color.Black;
                            radioFailed.ForeColor = Color.White;
                        }
                        else
                        {
                            radioAll.BackColor = Color.White;
                            radioAll.ForeColor = Color.Black;
                            radioPassed.BackColor = Color.White;
                            radioPassed.ForeColor = Color.Black;
                            radioFailed.BackColor = Color.White;
                            radioFailed.ForeColor = Color.Black;
                        }

                        if (logTypeDialog.ShowDialog() == DialogResult.OK)
                        {
                            // Determine log type filter
                            string logTypeFilter = "";
                            if (radioPassed.Checked)
                                logTypeFilter = "OK";
                            else if (radioFailed.Checked)
                                logTypeFilter = "Fail";

                            // Read all logs and filter by server, time range, and log type
                            var allLogs = System.IO.File.ReadAllText(Paths.AppLog);
                            var logLines = allLogs.Split('\n').Where(line => !string.IsNullOrWhiteSpace(line)).ToArray();
                            
                            var filteredLogs = logLines.Where(line => 
                            {
                                // First filter by server
                                bool serverMatch = line.Contains($"Health: {selectedServer}") || 
                                                 line.Contains($"{selectedServer}") ||
                                                 line.Contains("Application started") ||
                                                 line.Contains("Application stopped");
                                
                                if (!serverMatch) return false;
                                
                                // Then filter by time range
                                try
                                {
                                    var parts = line.Split(' ');
                                    if (parts.Length >= 2)
                                    {
                                        var timeStr = parts[0] + " " + parts[1];
                                        if (DateTime.TryParse(timeStr, out DateTime logTime))
                                        {
                                            if (!(logTime >= fromTime && logTime <= toTime))
                                                return false;
                                        }
                                    }
                                }
                                catch { return false; }

                                // Finally filter by log type if specified
                                if (!string.IsNullOrEmpty(logTypeFilter))
                                {
                                    return line.Contains($"Overall: {logTypeFilter}") || 
                                           line.Contains($"Overall: {logTypeFilter.ToUpper()}") ||
                                           line.Contains($"Overall: {logTypeFilter.ToLower()}");
                                }

                                return true;
                            }).ToArray();

                            if (filteredLogs.Length == 0)
                            {
                                string logTypeMsg = radioPassed.Checked ? "passed" : (radioFailed.Checked ? "failed" : "");
                                MessageBox.Show($"No {logTypeMsg} logs found for {selectedServer} between {fromTime:yyyy-MM-dd HH:mm:ss} and {toTime:yyyy-MM-dd HH:mm:ss}.");
                                return;
                            }

                            // Create temporary file with filtered logs
                            var tempFile = System.IO.Path.GetTempFileName() + ".txt";
                            System.IO.File.WriteAllText(tempFile, string.Join("\n", filteredLogs));

                            // Print the filtered logs
                            var psi = new System.Diagnostics.ProcessStartInfo("notepad.exe", "/p \"" + tempFile + "\"") { UseShellExecute = true };
                            System.Diagnostics.Process.Start(psi);
                            
                            string logTypeText = radioPassed.Checked ? "passed" : (radioFailed.Checked ? "failed" : "all");
                            Log.Info($"Sent {logTypeText} logs for {selectedServer} from {fromTime:yyyy-MM-dd HH:mm:ss} to {toTime:yyyy-MM-dd HH:mm:ss} to printer: {tempFile}");
                            
                            // Clean up temp file after a delay
                            var timer = new System.Windows.Forms.Timer { Interval = 5000 };
                            timer.Tick += (_, __) => {
                                try { System.IO.File.Delete(tempFile); } catch { }
                                timer.Stop();
                            };
                            timer.Start();
                        }
                    }
                }
            }
            catch (Exception ex) 
            { 
                MessageBox.Show("Print failed: " + ex.Message); 
            }
        }

        private void BuildServers()
        {
            lvServers.Columns.Add("Name", 200);
            lvServers.Columns.Add("Host", 180);
            lvServers.Columns.Add("Ports", 200);
            lvServers.Columns.Add("VMs (up/total)", 140);

            // Create modern header panel with gradient background
            var headerPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 100,
                BackColor = Color.FromArgb(46, 204, 113), // Material Design Green
                Padding = new Padding(30, 20, 30, 20)
            };
            
            var titleLabel = new Label
            {
                Text = "Server Management",
                Font = new Font("Segoe UI", 20F, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = true,
                Location = new Point(30, 15)
            };
            
            var subtitleLabel = new Label
            {
                Text = "Manage servers, discover hosts, and monitor virtual machines",
                Font = new Font("Segoe UI", 11F, FontStyle.Italic),
                ForeColor = Color.FromArgb(200, 255, 200),
                AutoSize = true,
                Location = new Point(30, 50)
            };
            
            headerPanel.Controls.Add(titleLabel);
            headerPanel.Controls.Add(subtitleLabel);

            var toolbar = Toolbar(btnSrvAutoDiscover, btnSrvAdd, btnSrvDel);
            
            // Apply modern colorful themes to buttons
            ApplyModernButtonTheme(btnSrvAutoDiscover, Color.FromArgb(52, 152, 219), Color.FromArgb(41, 128, 185), Color.FromArgb(31, 97, 141), isDarkMode);
            ApplyModernButtonTheme(btnSrvAdd, Color.FromArgb(46, 204, 113), Color.FromArgb(39, 174, 96), Color.FromArgb(30, 132, 73), isDarkMode);
            ApplyModernButtonTheme(btnSrvDel, Color.FromArgb(231, 76, 60), Color.FromArgb(192, 57, 43), Color.FromArgb(146, 43, 33), isDarkMode);
            
            tabServers.Controls.Add(lvServers);
            tabServers.Controls.Add(toolbar);
            tabServers.Controls.Add(headerPanel);

            btnSrvAutoDiscover.Click += async (_, __) => await AutoDiscoverServers();
            btnSrvAdd.Click += (_, __) => AddOrEditServer(null);
            btnSrvDel.Click += (_, __) =>
            {
                if (lvServers.SelectedItems.Count == 0) return;
                var s = lvServers.SelectedItems[0].Tag as ServerItem;
                if (s != null)
                {
                    servers.Remove(s);
                    ServersStore.Save(servers);
                    RefreshServersUI();
                    _ = RefreshVMsUI();
                }
            };

            lvServers.DoubleClick += (_, __) =>
            {
                if (lvServers.SelectedItems.Count == 0) return;
                AddOrEditServer(lvServers.SelectedItems[0].Tag as ServerItem);
            };
        }

        private async Task AutoDiscoverServers()
        {
            var nic = NetworkInterface.GetAllNetworkInterfaces()
                .Where(n => n.OperationalStatus == OperationalStatus.Up)
                .Select(n => new
                {
                    IPv4 = n.GetIPProperties().UnicastAddresses
                        .FirstOrDefault(a => a.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                        ?.Address?.ToString() ?? string.Empty
                })
                .FirstOrDefault(x => !string.IsNullOrWhiteSpace(x.IPv4));

            if (nic == null) { MessageBox.Show("No active NIC with IPv4 found."); return; }
            var found = await NetUtils.PingSweep24(nic.IPv4, 64, 400);

            foreach (var ip in found.Take(512))
                if (!servers.Any(s => s.Host == ip))
                    servers.Add(new ServerItem { Name = "Host " + ip, Host = ip, Ports = new List<int> { 22, 80, 443 } });

            ServersStore.Save(servers);
            RefreshServersUI();
            Log.Info("Auto-discovered " + found.Count + " hosts on " + nic.IPv4 + "/24.");
        }

        private void AddOrEditServer(ServerItem existing)
        {
            var dlg = new EditForm(existing == null ? "Add Server" : "Edit Server");
            dlg.AddText("Name", existing != null ? existing.Name : string.Empty);
            dlg.AddText("Host", existing != null ? existing.Host : string.Empty);
            dlg.AddText("Ports (comma)", existing == null ? "22,80,443" : string.Join(", ", existing.Ports));
            if (dlg.ShowDialog() == DialogResult.OK)
            {
                var name = dlg.GetText("Name");
                var host = dlg.GetText("Host");
                var ports = (dlg.GetText("Ports (comma)") ?? string.Empty)
                    .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(p => { int v; return int.TryParse(p.Trim(), out v) ? v : -1; })
                    .Where(v => v > 0 && v < 65536).Distinct().ToList();

                if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(host))
                {
                    MessageBox.Show("Name and Host required.");
                    return;
                }

                if (existing == null) servers.Add(new ServerItem { Name = name, Host = host, Ports = ports });
                else { existing.Name = name; existing.Host = host; existing.Ports = ports; }
                ServersStore.Save(servers);
                RefreshServersUI();
                _ = RefreshVMsUI();
            }
        }

        private void RefreshServersUI()
        {
            lvServers.BeginUpdate(); lvServers.Items.Clear();
            foreach (var s in servers)
            {
                var up = s.VMs.Count(vm => vm.Active == true);
                var it = new ListViewItem(new[] { s.Name, s.Host, string.Join(", ", s.Ports), up + "/" + s.VMs.Count });
                it.Tag = s;
                lvServers.Items.Add(it);
            }
            lvServers.EndUpdate();
        }

        private void BuildVMs()
        {
            lvVMs.Columns.Add("Name", 220);
            lvVMs.Columns.Add("IP", 160);
            lvVMs.Columns.Add("Active", 100);
            lvVMs.Columns.Add("Server", 220);
            lvVMs.SelectedIndexChanged += async (_, __) => await OnVmSelected();

            vmDetail.Controls.Add(lblVmName);
            vmDetail.Controls.Add(lblVmCpu); lblVmCpu.Top = 40;
            vmDetail.Controls.Add(lblVmRam); lblVmRam.Top = 60;
            vmDetail.Controls.Add(lblVmDisk); lblVmDisk.Top = 80;
            btnVmEditCreds.Left = 400; btnVmEditCreds.Top = 10;
            vmDetail.Controls.Add(btnVmEditCreds);
            btnVmEditCreds.Click += (_, __) => EditVmCreds();

            // Create modern header panel with gradient background
            var headerPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 100,
                BackColor = Color.FromArgb(155, 89, 182), // Material Design Purple
                Padding = new Padding(30, 20, 30, 20)
            };
            
            var titleLabel = new Label
            {
                Text = "Virtual Machine Monitor",
                Font = new Font("Segoe UI", 20F, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = true,
                Location = new Point(30, 15)
            };
            
            var subtitleLabel = new Label
            {
                Text = "Monitor virtual machines, manage credentials, and track performance metrics",
                Font = new Font("Segoe UI", 11F, FontStyle.Italic),
                ForeColor = Color.FromArgb(255, 200, 255),
                AutoSize = true,
                Location = new Point(30, 50)
            };
            
            headerPanel.Controls.Add(titleLabel);
            headerPanel.Controls.Add(subtitleLabel);

            var toolbar = new FlowLayoutPanel() { 
                Dock = DockStyle.Top, 
                Height = 44, 
                Padding = new Padding(8),
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false
            };
            var btnDiscover = new Button() { Text = "Discover", Size = new Size(100, 30) };
            var btnAdd = new Button() { Text = "Add VM", Size = new Size(80, 30) };
            var btnDel = new Button() { Text = "Delete", Size = new Size(80, 30) };
            btnDiscover.Margin = new Padding(4, 6, 4, 6);
            btnAdd.Margin = new Padding(4, 6, 4, 6);
            btnDel.Margin = new Padding(4, 6, 4, 6);
            
            // Apply modern colorful themes to buttons
            ApplyModernButtonTheme(btnDiscover, Color.FromArgb(52, 152, 219), Color.FromArgb(41, 128, 185), Color.FromArgb(31, 97, 141), isDarkMode);
            ApplyModernButtonTheme(btnAdd, Color.FromArgb(46, 204, 113), Color.FromArgb(39, 174, 96), Color.FromArgb(30, 132, 73), isDarkMode);
            ApplyModernButtonTheme(btnDel, Color.FromArgb(231, 76, 60), Color.FromArgb(192, 57, 43), Color.FromArgb(146, 43, 33), isDarkMode);
            
            toolbar.Controls.Add(btnDiscover); toolbar.Controls.Add(btnAdd); toolbar.Controls.Add(btnDel);

            tabVMs.Controls.Add(lvVMs);
            tabVMs.Controls.Add(vmDetail);
            tabVMs.Controls.Add(toolbar);
            tabVMs.Controls.Add(headerPanel);

            btnDiscover.Click += async (_, __) => await DiscoverVMs();
            btnAdd.Click += (_, __) => AddOrEditVM(null);
            btnDel.Click += (_, __) =>
            {
                if (lvVMs.SelectedItems.Count == 0) return;
                var v = lvVMs.SelectedItems[0].Tag as VMItem;
                if (v == null) return;
                var s = servers.FirstOrDefault(x => x.Name == v.ServerName);
                if (s != null) s.VMs.RemoveAll(x => x.IP == v.IP);
                vms.Remove(v);
                ServersStore.Save(servers);
                _ = RefreshVMsUI();
                RefreshServersUI();
            };
        }

        private async Task DiscoverVMs()
        {
            var nic = NetworkInterface.GetAllNetworkInterfaces()
                .Where(n => n.OperationalStatus == OperationalStatus.Up)
                .Select(n => new
                {
                    IPv4 = n.GetIPProperties().UnicastAddresses
                        .FirstOrDefault(a => a.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                        ?.Address?.ToString() ?? string.Empty
                })
                .FirstOrDefault(x => !string.IsNullOrWhiteSpace(x.IPv4));
            if (nic == null) { MessageBox.Show("No active NIC with IPv4 found."); return; }

            var found = await NetUtils.PingSweep24(nic.IPv4, 64, 400);
            foreach (var ip in found)
                if (!vms.Any(x => x.IP == ip)) vms.Add(new VMItem { Name = "VM " + ip, IP = ip, Active = true });
            foreach (var s in servers) s.VMs = vms.Where(x => x.ServerName == s.Name).ToList();
            ServersStore.Save(servers);
            _ = RefreshVMsUI();
            RefreshServersUI();
            Log.Info("VM discovery found " + found.Count + " responsive hosts.");
        }

        private void AddOrEditVM(VMItem existing)
        {
            var dlg = new EditForm(existing == null ? "Add VM" : "Edit VM");
            dlg.AddText("Name", existing != null ? existing.Name : string.Empty);
            dlg.AddText("IP", existing != null ? existing.IP : string.Empty);
            var names = new List<string> { "(Unassigned)" }; names.AddRange(servers.Select(s => s.Name));
            dlg.AddDropDown("Server", names, existing != null && existing.ServerName != null ? existing.ServerName : "(Unassigned)");
            if (dlg.ShowDialog() == DialogResult.OK)
            {
                var name = dlg.GetText("Name");
                var ip = dlg.GetText("IP");
                var srv = dlg.GetDropDown("Server");
                var serverName = srv == "(Unassigned)" ? null : srv;

                if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(ip))
                {
                    MessageBox.Show("Name and IP required");
                    return;
                }

                if (existing == null) vms.Add(new VMItem { Name = name, IP = ip, ServerName = serverName });
                else { existing.Name = name; existing.IP = ip; existing.ServerName = serverName; }

                foreach (var s in servers) s.VMs = vms.Where(x => x.ServerName == s.Name).ToList();
                ServersStore.Save(servers);
                _ = RefreshVMsUI();
                RefreshServersUI();
            }
        }

        private async Task OnVmSelected()
        {
            if (lvVMs.SelectedItems.Count == 0) { vmDetail.Visible = false; vmMetricTimer.Stop(); selectedVm = null; return; }
            selectedVm = lvVMs.SelectedItems[0].Tag as VMItem;
            if (selectedVm == null) { vmDetail.Visible = false; vmMetricTimer.Stop(); return; }

            lblVmName.Text = "Details: " + selectedVm.Name + " (" + selectedVm.IP + ")";
            vmDetail.Visible = true;

            await SampleSelectedVm();
            vmMetricTimer.Start();
        }

        private async Task SampleSelectedVm()
        {
            if (selectedVm == null) return;
            selectedVm.Active = await NetUtils.PingHost(selectedVm.IP, 600);
            if (selectedVm.Active == true)
                NetUtils.TrySampleVmMetrics(selectedVm);
            UpdateVmDetailPanel(selectedVm);
        }

        private void UpdateSelectedVmMetrics()
        {
            _ = SampleSelectedVm();
        }

        private void UpdateVmDetailPanel(VMItem vm)
        {
            lblVmCpu.Text = "CPU: " + (vm.CpuPercent.HasValue ? vm.CpuPercent.Value + "%" : "Unknown");
            lblVmRam.Text = "RAM: " + (vm.RamUsedMB.HasValue && vm.RamTotalMB.HasValue ? (vm.RamUsedMB + " / " + vm.RamTotalMB + " MB") : "Unknown");
            lblVmDisk.Text = "Storage: " + (vm.StorageUsedGB.HasValue && vm.StorageTotalGB.HasValue ? (vm.StorageUsedGB + " / " + vm.StorageTotalGB + " GB") : "Unknown");
            foreach (ListViewItem it in lvVMs.Items)
                if (it.Tag == vm) 
                {
                    if (vm.Active == true)
                    {
                        it.BackColor = isDarkMode ? Color.FromArgb(60, 60, 60) : Color.FromArgb(240, 240, 240);
                        it.ForeColor = isDarkMode ? Color.White : Color.Black;
                    }
                    else
                    {
                        it.BackColor = isDarkMode ? Color.FromArgb(30, 30, 30) : Color.FromArgb(180, 180, 180);
                        it.ForeColor = isDarkMode ? Color.FromArgb(255, 255, 255) : Color.Black;
                    }
                }
        }

        private void EditVmCreds()
        {
            if (selectedVm == null) return;
            var dlg = new EditForm("WMI Credentials");
            dlg.AddText("Domain (optional)", selectedVm.Domain ?? string.Empty);
            dlg.AddText("Username", selectedVm.Username ?? string.Empty);
            dlg.AddText("Password", selectedVm.Password ?? string.Empty);
            if (dlg.ShowDialog() == DialogResult.OK)
            {
                selectedVm.Domain = dlg.GetText("Domain (optional)");
                selectedVm.Username = dlg.GetText("Username");
                selectedVm.Password = dlg.GetText("Password");
                Log.Info("Updated WMI creds for " + selectedVm.Name + ".");
            }
        }

        private async Task RefreshVMsUI()
        {
            foreach (var vm in vms) vm.Active = await NetUtils.PingHost(vm.IP, 400);

            lvVMs.BeginUpdate(); lvVMs.Items.Clear();
            foreach (var vm in vms.OrderBy(x => x.IP))
            {
                var it = new ListViewItem(new[] { vm.Name, vm.IP, vm.Active == true ? "Active" : "Not Active", vm.ServerName ?? "(Unassigned)" });
                it.Tag = vm;
                if (vm.Active == true)
                {
                    it.BackColor = isDarkMode ? Color.FromArgb(60, 60, 60) : Color.FromArgb(240, 240, 240);
                    it.ForeColor = isDarkMode ? Color.White : Color.Black;
                }
                else
                {
                    it.BackColor = isDarkMode ? Color.FromArgb(30, 30, 30) : Color.FromArgb(180, 180, 180);
                    it.ForeColor = isDarkMode ? Color.FromArgb(200, 200, 200) : Color.Black;
                }
                lvVMs.Items.Add(it);
            }
            lvVMs.EndUpdate();
        }

        private void BuildNetwork()
        {
            lvNics.Columns.Add("Name", 240);
            lvNics.Columns.Add("Type", 140);
            lvNics.Columns.Add("Status", 120);
            lvNics.Columns.Add("IPv4", 220);
            lvNics.Columns.Add("IPv6", 300);

            // Create modern header panel with gradient background
            var headerPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 100,
                BackColor = Color.FromArgb(231, 76, 60), // Material Design Red
                Padding = new Padding(30, 20, 30, 20)
            };
            
            var titleLabel = new Label
            {
                Text = "Network Configuration",
                Font = new Font("Segoe UI", 20F, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = true,
                Location = new Point(30, 15)
            };
            
            var subtitleLabel = new Label
            {
                Text = "Configure network interfaces, bridges, VLANs, and bonding",
                Font = new Font("Segoe UI", 11F, FontStyle.Italic),
                ForeColor = Color.FromArgb(255, 200, 200),
                AutoSize = true,
                Location = new Point(30, 50)
            };
            
            headerPanel.Controls.Add(titleLabel);
            headerPanel.Controls.Add(subtitleLabel);

            var pnl = new TableLayoutPanel() { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2 };
            pnl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            pnl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            pnl.RowStyles.Add(new RowStyle(SizeType.Percent, 55));
            pnl.RowStyles.Add(new RowStyle(SizeType.Percent, 45));

            lvBr.Columns.Add("Name", 180); lvBr.Columns.Add("Members", 480); lvBr.Columns.Add("Notes", 240);
            var brBar = Toolbar(btnBrAdd, btnBrEdit, btnBrDel);
            
            // Apply modern colorful themes to bridge buttons
            ApplyModernButtonTheme(btnBrAdd, Color.FromArgb(46, 204, 113), Color.FromArgb(39, 174, 96), Color.FromArgb(30, 132, 73), isDarkMode);
            ApplyModernButtonTheme(btnBrEdit, Color.FromArgb(52, 152, 219), Color.FromArgb(41, 128, 185), Color.FromArgb(31, 97, 141), isDarkMode);
            ApplyModernButtonTheme(btnBrDel, Color.FromArgb(231, 76, 60), Color.FromArgb(192, 57, 43), Color.FromArgb(146, 43, 33), isDarkMode);

            lvVl.Columns.Add("Name", 160); lvVl.Columns.Add("Tag", 100); lvVl.Columns.Add("Parent Bridge", 200); lvVl.Columns.Add("Notes", 280);
            var vlBar = Toolbar(btnVlAdd, btnVlEdit, btnVlDel);
            
            // Apply modern colorful themes to VLAN buttons
            ApplyModernButtonTheme(btnVlAdd, Color.FromArgb(46, 204, 113), Color.FromArgb(39, 174, 96), Color.FromArgb(30, 132, 73), isDarkMode);
            ApplyModernButtonTheme(btnVlEdit, Color.FromArgb(52, 152, 219), Color.FromArgb(41, 128, 185), Color.FromArgb(31, 97, 141), isDarkMode);
            ApplyModernButtonTheme(btnVlDel, Color.FromArgb(231, 76, 60), Color.FromArgb(192, 57, 43), Color.FromArgb(146, 43, 33), isDarkMode);

            lvBo.Columns.Add("Name", 180); lvBo.Columns.Add("Members", 480); lvBo.Columns.Add("Mode", 120); lvBo.Columns.Add("Notes", 200);
            var boBar = Toolbar(btnBoAdd, btnBoEdit, btnBoDel);
            
            // Apply modern colorful themes to bond buttons
            ApplyModernButtonTheme(btnBoAdd, Color.FromArgb(46, 204, 113), Color.FromArgb(39, 174, 96), Color.FromArgb(30, 132, 73), isDarkMode);
            ApplyModernButtonTheme(btnBoEdit, Color.FromArgb(52, 152, 219), Color.FromArgb(41, 128, 185), Color.FromArgb(31, 97, 141), isDarkMode);
            ApplyModernButtonTheme(btnBoDel, Color.FromArgb(231, 76, 60), Color.FromArgb(192, 57, 43), Color.FromArgb(146, 43, 33), isDarkMode);

            var nicsPanel = new Panel() { Dock = DockStyle.Fill }; nicsPanel.Controls.Add(lvNics);
            var brPanel = new Panel() { Dock = DockStyle.Fill }; brPanel.Controls.Add(lvBr); brPanel.Controls.Add(brBar);
            var vlPanel = new Panel() { Dock = DockStyle.Fill }; vlPanel.Controls.Add(lvVl); vlPanel.Controls.Add(vlBar);
            var boPanel = new Panel() { Dock = DockStyle.Fill }; boPanel.Controls.Add(lvBo); boPanel.Controls.Add(boBar);

            pnl.Controls.Add(nicsPanel, 0, 0); pnl.SetColumnSpan(nicsPanel, 2);
            pnl.Controls.Add(brPanel, 0, 1);
            pnl.Controls.Add(vlPanel, 1, 1);
            tabNet.Controls.Add(pnl);
            tabNet.Controls.Add(headerPanel);

            tabs.SelectedIndexChanged += (_, __) => { if (tabs.SelectedTab == tabNet) RefreshNetworkUI(); };

            btnBrAdd.Click += (_, __) => EditBridge(null);
            btnBrEdit.Click += (_, __) => { if (lvBr.SelectedItems.Count > 0) EditBridge(lvBr.SelectedItems[0].Tag as NetworkBridge); };
            btnBrDel.Click += (_, __) => { if (lvBr.SelectedItems.Count > 0 && lvBr.SelectedItems[0].Tag is NetworkBridge b) { netcfg.Bridges.Remove(b); SaveNetAndRefresh(); } };

            btnVlAdd.Click += (_, __) => EditVlan(null);
            btnVlEdit.Click += (_, __) => { if (lvVl.SelectedItems.Count > 0) EditVlan(lvVl.SelectedItems[0].Tag as NetworkVlan); };
            btnVlDel.Click += (_, __) => { if (lvVl.SelectedItems.Count > 0 && lvVl.SelectedItems[0].Tag is NetworkVlan v) { netcfg.Vlans.Remove(v); SaveNetAndRefresh(); } };

            btnBoAdd.Click += (_, __) => EditBond(null);
            btnBoEdit.Click += (_, __) => { if (lvBo.SelectedItems.Count > 0) EditBond(lvBo.SelectedItems[0].Tag as NetworkBond); };
            btnBoDel.Click += (_, __) => { if (lvBo.SelectedItems.Count > 0 && lvBo.SelectedItems[0].Tag is NetworkBond b) { netcfg.Bonds.Remove(b); SaveNetAndRefresh(); } };
        }

        private void SaveNetAndRefresh() { NetSimStore.Save(netcfg); RefreshNetworkUI(); }

        private void RefreshNetworkUI()
        {
            lvNics.BeginUpdate(); lvNics.Items.Clear();
            foreach (var ni in NetworkInterface.GetAllNetworkInterfaces().OrderBy(n => n.Name))
            {
                var props = ni.GetIPProperties();
                var ipv4 = props.UnicastAddresses.FirstOrDefault(a => a.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)?.Address?.ToString() ?? string.Empty;
                var ipv6 = props.UnicastAddresses.FirstOrDefault(a => a.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetworkV6)?.Address?.ToString() ?? string.Empty;
                lvNics.Items.Add(new ListViewItem(new[] { ni.Name, ni.NetworkInterfaceType.ToString(), ni.OperationalStatus.ToString(), ipv4, ipv6 }));
            }
            lvNics.EndUpdate();

            lvBr.BeginUpdate(); lvBr.Items.Clear();
            foreach (var b in netcfg.Bridges) { var it = new ListViewItem(new[] { b.Name, string.Join(", ", b.Members), b.Notes }); it.Tag = b; lvBr.Items.Add(it); }
            lvBr.EndUpdate();

            lvVl.BeginUpdate(); lvVl.Items.Clear();
            foreach (var v in netcfg.Vlans) { var it = new ListViewItem(new[] { v.Name, v.Tag.ToString(), v.ParentBridge, v.Notes }); it.Tag = v; lvVl.Items.Add(it); }
            lvVl.EndUpdate();

            lvBo.BeginUpdate(); lvBo.Items.Clear();
            foreach (var b in netcfg.Bonds) { var it = new ListViewItem(new[] { b.Name, string.Join(", ", b.Members), b.Mode, b.Notes }); it.Tag = b; lvBo.Items.Add(it); }
            lvBo.EndUpdate();
        }

        private void BuildApps()
        {
            // Create modern header panel with gradient background
            var headerPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 100,
                BackColor = Color.FromArgb(52, 152, 219), // Material Design Blue
                Padding = new Padding(30, 20, 30, 20)
            };
            
            var titleLabel = new Label
            {
                Text = "Network & System Tools",
                Font = new Font("Segoe UI", 20F, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = true,
                Location = new Point(30, 15)
            };
            
            var subtitleLabel = new Label
            {
                Text = "Quick access to essential network diagnostic and administration tools",
                Font = new Font("Segoe UI", 11F, FontStyle.Italic),
                ForeColor = Color.FromArgb(200, 230, 255),
                AutoSize = true,
                Location = new Point(30, 50)
            };
            
            headerPanel.Controls.Add(titleLabel);
            headerPanel.Controls.Add(subtitleLabel);
            
            // Create scrollable panel for apps
            var scrollPanel = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                Padding = new Padding(20, 20, 20, 20)
            };
            
            tabApps.Controls.Add(scrollPanel);
            tabApps.Controls.Add(headerPanel);
            
            LoadApps();
        }

        private void LoadApps()
        {
            // Find the scroll panel in the Apps tab
            Panel scrollPanel = null;
            foreach (Control control in tabApps.Controls)
            {
                if (control is Panel panel && panel.Dock == DockStyle.Fill)
                {
                    scrollPanel = panel;
                    break;
                }
            }
            
            if (scrollPanel == null) return;
            
            scrollPanel.Controls.Clear();
            
            // Create comprehensive list of network and system tools
            var networkTools = new List<AppTile>
            {
                // Network Diagnostic Tools
                new AppTile{ Name="Ping", Path="ping.exe", Args="-t 8.8.8.8" },
                new AppTile{ Name="Tracert", Path="tracert.exe", Args="8.8.8.8" },
                new AppTile{ Name="NSLookup", Path="nslookup.exe" },
                new AppTile{ Name="Netstat", Path="netstat.exe", Args="-an" },
                new AppTile{ Name="ARP Table", Path="arp.exe", Args="-a" },
                new AppTile{ Name="Route Table", Path="route.exe", Args="print" },
                
                // Network Configuration Tools
                new AppTile{ Name="IP Config", Path="ipconfig.exe", Args="/all" },
                new AppTile{ Name="Network Connections", Path="ncpa.cpl" },
                new AppTile{ Name="Firewall", Path="wf.msc" },
                new AppTile{ Name="Netsh", Path="netsh.exe" },
                new AppTile{ Name="Telnet Client", Path="telnet.exe" },
                new AppTile{ Name="FTP Client", Path="ftp.exe" },
                
                // System Administration Tools
                new AppTile{ Name="Task Manager", Path="taskmgr.exe" },
                new AppTile{ Name="Event Viewer", Path="eventvwr.msc" },
                new AppTile{ Name="Services", Path="services.msc" },
                new AppTile{ Name="Device Manager", Path="devmgmt.msc" },
                new AppTile{ Name="Computer Management", Path="compmgmt.msc" },
                new AppTile{ Name="Performance Monitor", Path="perfmon.exe" },
                
                // Remote Access Tools
                new AppTile{ Name="Remote Desktop", Path="mstsc.exe" },
                new AppTile{ Name="Remote Assistance", Path="msra.exe" },
                new AppTile{ Name="Windows PowerShell", Path="powershell.exe" },
                new AppTile{ Name="Command Prompt", Path="cmd.exe", Args="/k title ASE Net Monitoring" },
                
                // Network Monitoring Tools
                new AppTile{ Name="Resource Monitor", Path="resmon.exe" },
                new AppTile{ Name="Network Monitor", Path="netmon.exe" },
                new AppTile{ Name="Wireshark", Path="wireshark.exe" },
                new AppTile{ Name="TCPView", Path="tcpview.exe" },
                
                // Utility Tools
                new AppTile{ Name="Notepad", Path="notepad.exe" },
                new AppTile{ Name="Calculator", Path="calc.exe" },
                new AppTile{ Name="Registry Editor", Path="regedit.exe" },
                new AppTile{ Name="Group Policy", Path="gpedit.msc" },
                new AppTile{ Name="Local Security Policy", Path="secpol.msc" },
                new AppTile{ Name="Disk Management", Path="diskmgmt.msc" }
            };

            // Create FlowLayoutPanel for organized layout
            var appsPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                AutoScroll = true,
                Padding = new Padding(10, 10, 10, 10)
            };
            
            scrollPanel.Controls.Add(appsPanel);

            foreach (var app in networkTools)
            {
                var btn = new Button
                {
                    Text = app.Name,
                    Size = new Size(140, 40),
                    Margin = new Padding(8, 8, 8, 8),
                    Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                    FlatStyle = FlatStyle.Flat,
                    Cursor = Cursors.Hand,
                    TextAlign = ContentAlignment.MiddleCenter
                };
                
                // Enhanced category-based colors with gradients
                if (app.Name.Contains("Ping") || app.Name.Contains("Tracert") || app.Name.Contains("NSLookup") || 
                    app.Name.Contains("Netstat") || app.Name.Contains("ARP") || app.Name.Contains("Route"))
                {
                    // Network Diagnostic Tools - Blue gradient
                    btn.BackColor = Color.FromArgb(52, 152, 219);
                    btn.ForeColor = Color.White;
                    btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(41, 128, 185);
                    btn.FlatAppearance.MouseDownBackColor = Color.FromArgb(31, 97, 141);
                }
                else if (app.Name.Contains("IP Config") || app.Name.Contains("Network") || app.Name.Contains("Firewall"))
                {
                    // Network Configuration Tools - Green gradient
                    btn.BackColor = Color.FromArgb(46, 204, 113);
                    btn.ForeColor = Color.White;
                    btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(39, 174, 96);
                    btn.FlatAppearance.MouseDownBackColor = Color.FromArgb(30, 132, 73);
                }
                else if (app.Name.Contains("Task Manager") || app.Name.Contains("Event Viewer") || 
                         app.Name.Contains("Services") || app.Name.Contains("Device Manager"))
                {
                    // System Administration Tools - Orange gradient
                    btn.BackColor = Color.FromArgb(230, 126, 34);
                    btn.ForeColor = Color.White;
                    btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(211, 84, 0);
                    btn.FlatAppearance.MouseDownBackColor = Color.FromArgb(160, 64, 0);
                }
                else if (app.Name.Contains("Remote Desktop") || app.Name.Contains("Remote Assistance") || 
                         app.Name.Contains("PowerShell") || app.Name.Contains("Command Prompt"))
                {
                    // Remote Access Tools - Purple gradient
                    btn.BackColor = Color.FromArgb(155, 89, 182);
                    btn.ForeColor = Color.White;
                    btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(142, 68, 173);
                    btn.FlatAppearance.MouseDownBackColor = Color.FromArgb(108, 52, 131);
                }
                else if (app.Name.Contains("Resource Monitor") || app.Name.Contains("Network Monitor") || 
                         app.Name.Contains("Wireshark") || app.Name.Contains("TCPView"))
                {
                    // Network Monitoring Tools - Teal gradient
                    btn.BackColor = Color.FromArgb(26, 188, 156);
                    btn.ForeColor = Color.White;
                    btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(22, 160, 133);
                    btn.FlatAppearance.MouseDownBackColor = Color.FromArgb(17, 122, 101);
                }
                else
                {
                    // Utility Tools - Gray gradient
                    btn.BackColor = Color.FromArgb(149, 165, 166);
                    btn.ForeColor = Color.White;
                    btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(127, 140, 141);
                    btn.FlatAppearance.MouseDownBackColor = Color.FromArgb(97, 106, 107);
                }
                
                btn.FlatAppearance.BorderSize = 0;
                
                btn.Click += (_, __) =>
                {
                    try
                    {
                        var psi = new System.Diagnostics.ProcessStartInfo(app.Path);
                        if (!string.IsNullOrWhiteSpace(app.Args)) psi.Arguments = app.Args;
                        psi.UseShellExecute = true;
                        System.Diagnostics.Process.Start(psi);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Failed to launch " + app.Name + ": " + ex.Message);
                    }
                };
                
                appsPanel.Controls.Add(btn);
            }
        }

        private void BuildLogs()
        {
            // Create modern header panel with gradient background
            var headerPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 100,
                BackColor = Color.FromArgb(149, 165, 166), // Material Design Gray
                Padding = new Padding(30, 20, 30, 20)
            };
            
            var titleLabel = new Label
            {
                Text = "System Logs",
                Font = new Font("Segoe UI", 20F, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = true,
                Location = new Point(30, 15)
            };
            
            var subtitleLabel = new Label
            {
                Text = "Real-time monitoring logs with ping, TCP, and overall status",
                Font = new Font("Segoe UI", 11F, FontStyle.Italic),
                ForeColor = Color.FromArgb(220, 220, 220),
                AutoSize = true,
                Location = new Point(30, 50)
            };
            
            headerPanel.Controls.Add(titleLabel);
            headerPanel.Controls.Add(subtitleLabel);

            // Create a panel to hold the log controls
            var logsPanel = new Panel { Dock = DockStyle.Fill };
            
            // Create toolbar with print button
            var toolbar = new FlowLayoutPanel 
            { 
                Dock = DockStyle.Top, 
                Height = 40, 
                Padding = new Padding(8),
                FlowDirection = FlowDirection.LeftToRight
            };
            
            var btnPrintLogs = new Button
            {
                Text = "Print Logs",
                Size = new Size(100, 30),
                Cursor = Cursors.Hand
            };
            btnPrintLogs.Click += BtnPrintLogs_Click_New;
            
            // Apply modern colorful theme to print logs button
            ApplyModernButtonTheme(btnPrintLogs, Color.FromArgb(155, 89, 182), Color.FromArgb(142, 68, 173), Color.FromArgb(108, 52, 131), isDarkMode);
            
            toolbar.Controls.Add(btnPrintLogs);
            
            // Store reference for theming
            this.btnPrintLogs = btnPrintLogs;
            
            // Create ListView for logs
            lvPassedLogs = new ListView
            {
                Dock = DockStyle.Fill,
                View = View.Details,
                FullRowSelect = true,
                GridLines = true,
                Font = new Font("Consolas", 9F)
            };
            
            lvPassedLogs.Columns.Add("Date & Time", 180);
            lvPassedLogs.Columns.Add("Service", 120);
            lvPassedLogs.Columns.Add("Ping", 60);
            lvPassedLogs.Columns.Add("TCP", 60);
            lvPassedLogs.Columns.Add("Overall", 80);
            lvPassedLogs.Columns.Add("Details", 200);
            
            // Add all controls to logs panel
            logsPanel.Controls.Add(lvPassedLogs);
            logsPanel.Controls.Add(toolbar);
            
            tabLogs.Controls.Add(logsPanel);
            tabLogs.Controls.Add(headerPanel);
            
            // Start automatic logging timer (every 10 seconds)
            StartAutoLogging();
        }

        private void StartAutoLogging()
        {
            // Timer for automatic logging every 10 seconds
            var autoLogTimer = new System.Windows.Forms.Timer() { Interval = 10000 }; // 10 seconds
            autoLogTimer.Tick += async (_, __) =>
            {
                try
                {
                    await PerformHealthCheckAndLog();
                    RefreshLogsDisplay();
                }
                catch (Exception ex)
                {
                    Log.Error($"Auto logging error: {ex.Message}");
                }
            };
            autoLogTimer.Start();
            
            // Also start a timer to refresh the display every 5 seconds
            var refreshTimer = new System.Windows.Forms.Timer() { Interval = 5000 }; // 5 seconds
            refreshTimer.Tick += (_, __) => RefreshLogsDisplay();
            refreshTimer.Start();
        }

        private async Task PerformHealthCheckAndLog()
        {
            try
            {
                var tasks = servers.Select(s => NetUtils.CheckServer(s)).ToArray();
                var results = await Task.WhenAll(tasks);

                foreach (var r in results)
                {
                    // Log with proper format: Date Time, Service, Ping Status, TCP Status, Overall Status
                    var logMessage = $"{r.Timestamp:yyyy-MM-dd HH:mm:ss} | {r.Name} | Ping: {(r.PingOk ? "OK" : "FAIL")} | TCP: {r.TcpSummary()} | Overall: {r.Overall()}";
                    Log.Info(logMessage);
                }
            }
            catch (Exception ex)
            {
                Log.Error($"Health check error: {ex.Message}");
            }
        }

        private void RefreshLogsDisplay()
        {
            try
            {
                if (System.IO.File.Exists(Paths.AppLog))
                {
                    var allLogs = System.IO.File.ReadAllText(Paths.AppLog);
                    var logLines = allLogs.Split('\n').Where(line => !string.IsNullOrWhiteSpace(line)).ToArray();
                    
                    lvPassedLogs.BeginUpdate();
                    lvPassedLogs.Items.Clear();
                    
                    // Show only the last 100 log entries to keep performance good
                    var recentLogs = logLines.Skip(Math.Max(0, logLines.Length - 100)).ToArray();
                    
                    foreach (var line in recentLogs)
                    {
                        var logEntry = ParseNewLogLine(line);
                        if (logEntry != null)
                        {
                            var listViewItem = new ListViewItem(new[]
                            {
                                logEntry.DateTime,
                                logEntry.Service,
                                logEntry.Ping,
                                logEntry.Tcp,
                                logEntry.Overall,
                                logEntry.Details
                            });
                            
                            // Color code based on overall status
                            if (logEntry.Overall == "Pass")
                            {
                                // Green for passed logs
                                listViewItem.BackColor = isDarkMode ? Color.FromArgb(0, 100, 0) : Color.FromArgb(200, 255, 200);
                                listViewItem.ForeColor = isDarkMode ? Color.FromArgb(255, 255, 255) : Color.Black;
                            }
                            else if (logEntry.Overall == "Fail")
                            {
                                // Red for failed logs
                                listViewItem.BackColor = isDarkMode ? Color.FromArgb(150, 0, 0) : Color.FromArgb(255, 200, 200);
                                listViewItem.ForeColor = isDarkMode ? Color.FromArgb(255, 255, 255) : Color.Black;
                            }
                            else if (logEntry.Overall == "Partial")
                            {
                                // Yellow for partial logs
                                listViewItem.BackColor = isDarkMode ? Color.FromArgb(150, 150, 0) : Color.FromArgb(255, 255, 150);
                                listViewItem.ForeColor = isDarkMode ? Color.FromArgb(255, 255, 255) : Color.Black;
                            }
                            else
                            {
                                // Gray for unknown logs
                                listViewItem.BackColor = isDarkMode ? Color.FromArgb(80, 80, 80) : Color.FromArgb(220, 220, 220);
                                listViewItem.ForeColor = isDarkMode ? Color.FromArgb(255, 255, 255) : Color.Black;
                            }
                            
                            // Apply colors to all subitems
                            foreach (ListViewItem.ListViewSubItem subItem in listViewItem.SubItems)
                            {
                                subItem.BackColor = listViewItem.BackColor;
                                subItem.ForeColor = listViewItem.ForeColor;
                            }
                            
                            lvPassedLogs.Items.Add(listViewItem);
                        }
                    }
                    
                    lvPassedLogs.EndUpdate();
                    
                    // Auto-scroll to bottom to show latest logs
                    if (lvPassedLogs.Items.Count > 0)
                    {
                        lvPassedLogs.Items[lvPassedLogs.Items.Count - 1].EnsureVisible();
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Error($"Refresh logs display error: {ex.Message}");
            }
        }

        private NewLogEntry ParseNewLogLine(string line)
        {
            try
            {
                // Parse the new format: "2025-10-17 16:15:00 | Google DNS | Ping: OK | TCP: Pass | Overall: Pass"
                if (line.Contains(" | ") && line.Contains("Ping:") && line.Contains("Overall:"))
                {
                    var parts = line.Split(new[] { " | " }, StringSplitOptions.None);
                    if (parts.Length >= 5)
                    {
                        var dateTime = parts[0].Trim();
                        var service = parts[1].Trim();
                        var ping = parts[2].Replace("Ping:", "").Trim();
                        var tcp = parts[3].Replace("TCP:", "").Trim();
                        var overall = parts[4].Replace("Overall:", "").Trim();
                        
                        return new NewLogEntry
                        {
                            DateTime = dateTime,
                            Service = service,
                            Ping = ping,
                            Tcp = tcp,
                            Overall = overall,
                            Details = $"Ping: {ping}, TCP: {tcp}"
                        };
                    }
                }
            }
            catch
            {
                return null;
            }
            return null;
        }

        private void BtnPrintLogs_Click_New(object sender, EventArgs e)
        {
            try
            {
                if (!System.IO.File.Exists(Paths.AppLog))
                {
                    MessageBox.Show("No log file found.", "Print Logs", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // Get all available servers/IPs from the servers list
                var availableServers = servers.Select(s => s.Name).ToList();
                if (availableServers.Count == 0)
                {
                    MessageBox.Show("No servers configured.", "Print Logs", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // Step 1: Show dialog to select which server/IP to print logs for
                var serverDialog = new Form
                {
                    Text = "Select Server/IP to Print Logs",
                    Size = new Size(400, 300),
                    StartPosition = FormStartPosition.CenterParent,
                    FormBorderStyle = FormBorderStyle.FixedDialog,
                    MaximizeBox = false,
                    MinimizeBox = false
                };

                var lblTitle = new Label
                {
                    Text = "Choose which server/IP logs you want to print:",
                    Location = new Point(20, 20),
                    Size = new Size(350, 30),
                    Font = new Font("Segoe UI", 10F)
                };
                ApplyLabelTheme(lblTitle, isDarkMode);
                serverDialog.Controls.Add(lblTitle);

                var listBox = new ListBox
                {
                    Location = new Point(20, 60),
                    Size = new Size(340, 150),
                    Font = new Font("Segoe UI", 9F)
                };
                ApplyListBoxTheme(listBox, isDarkMode);
                
                foreach (var server in availableServers)
                {
                    listBox.Items.Add(server);
                }
                listBox.SelectedIndex = 0;
                serverDialog.Controls.Add(listBox);

                var btnNext = new Button
                {
                    Text = "Next",
                    Size = new Size(75, 30),
                    Location = new Point(200, 220),
                    DialogResult = DialogResult.OK
                };
                ApplyModernButtonTheme(btnNext, Color.FromArgb(52, 152, 219), Color.FromArgb(41, 128, 185), Color.FromArgb(31, 97, 141), isDarkMode);
                serverDialog.Controls.Add(btnNext);

                var btnCancel = new Button
                {
                    Text = "Cancel",
                    Size = new Size(75, 30),
                    Location = new Point(285, 220),
                    DialogResult = DialogResult.Cancel
                };
                ApplyModernButtonTheme(btnCancel, Color.FromArgb(231, 76, 60), Color.FromArgb(192, 57, 43), Color.FromArgb(153, 45, 34), isDarkMode);
                serverDialog.Controls.Add(btnCancel);

                ApplyFormTheme(serverDialog, isDarkMode);
                serverDialog.AcceptButton = btnNext;
                serverDialog.CancelButton = btnCancel;

                if (serverDialog.ShowDialog() == DialogResult.OK)
                {
                    var selectedServer = listBox.SelectedItem?.ToString();
                    if (string.IsNullOrEmpty(selectedServer))
                    {
                        MessageBox.Show("Please select a server/IP.", "Print Logs", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    // Step 2: Show log type selection dialog
                    var logTypeDialog = new Form
                    {
                        Text = "Select Log Type",
                        Size = new Size(400, 250),
                        StartPosition = FormStartPosition.CenterParent,
                        FormBorderStyle = FormBorderStyle.FixedDialog,
                        MaximizeBox = false,
                        MinimizeBox = false
                    };

                    var lblLogType = new Label
                    {
                        Text = "Choose which type of logs to print:",
                        Location = new Point(30, 30),
                        Size = new Size(340, 25),
                        Font = new Font("Segoe UI", 10F, FontStyle.Bold)
                    };
                    ApplyLabelTheme(lblLogType, isDarkMode);
                    logTypeDialog.Controls.Add(lblLogType);

                    var radioBoth = new RadioButton
                    {
                        Text = "Both (Passed + Failed)",
                        Location = new Point(30, 70),
                        Size = new Size(340, 25),
                        Font = new Font("Segoe UI", 9F),
                        Checked = true
                    };

                    var radioPassed = new RadioButton
                    {
                        Text = "Only Passed Logs",
                        Location = new Point(30, 100),
                        Size = new Size(340, 25),
                        Font = new Font("Segoe UI", 9F)
                    };

                    var radioFailed = new RadioButton
                    {
                        Text = "Only Failed Logs",
                        Location = new Point(30, 130),
                        Size = new Size(340, 25),
                        Font = new Font("Segoe UI", 9F)
                    };

                    var btnPrint = new Button
                    {
                        Text = "Print",
                        Size = new Size(100, 35),
                        Location = new Point(150, 170),
                        DialogResult = DialogResult.OK
                    };
                    ApplyModernButtonTheme(btnPrint, Color.FromArgb(46, 204, 113), Color.FromArgb(39, 174, 96), Color.FromArgb(27, 94, 32), isDarkMode);
                    logTypeDialog.Controls.Add(btnPrint);

                    var btnCancelType = new Button
                    {
                        Text = "Cancel",
                        Size = new Size(100, 35),
                        Location = new Point(270, 170),
                        DialogResult = DialogResult.Cancel
                    };
                    ApplyModernButtonTheme(btnCancelType, Color.FromArgb(231, 76, 60), Color.FromArgb(192, 57, 43), Color.FromArgb(153, 45, 34), isDarkMode);
                    logTypeDialog.Controls.Add(btnCancelType);

                    logTypeDialog.Controls.AddRange(new Control[] { radioBoth, radioPassed, radioFailed });
                    logTypeDialog.AcceptButton = btnPrint;
                    logTypeDialog.CancelButton = btnCancelType;

                    ApplyFormTheme(logTypeDialog, isDarkMode);

                    // Apply theme to radio buttons
                    if (isDarkMode)
                    {
                        radioBoth.BackColor = Color.Black;
                        radioBoth.ForeColor = Color.White;
                        radioPassed.BackColor = Color.Black;
                        radioPassed.ForeColor = Color.White;
                        radioFailed.BackColor = Color.Black;
                        radioFailed.ForeColor = Color.White;
                    }
                    else
                    {
                        radioBoth.BackColor = Color.White;
                        radioBoth.ForeColor = Color.Black;
                        radioPassed.BackColor = Color.White;
                        radioPassed.ForeColor = Color.Black;
                        radioFailed.BackColor = Color.White;
                        radioFailed.ForeColor = Color.Black;
                    }

                    if (logTypeDialog.ShowDialog() == DialogResult.OK)
                    {
                        // Determine log type filter
                        string logTypeFilter = "";
                        if (radioPassed.Checked)
                            logTypeFilter = "Pass";
                        else if (radioFailed.Checked)
                            logTypeFilter = "Fail";

                        // Read all logs and filter by server and log type
                        var allLogs = System.IO.File.ReadAllText(Paths.AppLog);
                        var logLines = allLogs.Split('\n').Where(line => !string.IsNullOrWhiteSpace(line)).ToArray();
                        
                        var filteredLogs = logLines.Where(line => 
                        {
                            // Check if line contains the selected server
                            if (!line.Contains(selectedServer))
                                return false;

                            // If no filter specified, return all logs for the server
                            if (string.IsNullOrEmpty(logTypeFilter))
                                return true;

                            // Parse the log line to check overall status
                            var logEntry = ParseNewLogLine(line);
                            if (logEntry != null)
                            {
                                return logEntry.Overall == logTypeFilter;
                            }

                            return false;
                        }).ToArray();

                        if (filteredLogs.Length == 0)
                        {
                            MessageBox.Show($"No {logTypeFilter.ToLower()} logs found for {selectedServer}.", 
                                "Print Logs", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            return;
                        }

                        // Create print content
                        var printContent = new StringBuilder();
                        printContent.AppendLine("=== NETWORK MONITORING LOGS ===");
                        printContent.AppendLine($"Server/IP: {selectedServer}");
                        printContent.AppendLine($"Log Type: {(string.IsNullOrEmpty(logTypeFilter) ? "Both (Passed + Failed)" : logTypeFilter)}");
                        printContent.AppendLine($"Total Logs: {filteredLogs.Length}");
                        printContent.AppendLine($"Generated: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                        printContent.AppendLine();
                        printContent.AppendLine("Date & Time          | Service        | Ping | TCP  | Overall | Details");
                        printContent.AppendLine("---------------------|----------------|------|------|---------|------------------");

                        foreach (var logLine in filteredLogs)
                        {
                            var logEntry = ParseNewLogLine(logLine);
                            if (logEntry != null)
                            {
                                printContent.AppendLine($"{logEntry.DateTime,-20} | {logEntry.Service,-14} | {logEntry.Ping,-4} | {logEntry.Tcp,-4} | {logEntry.Overall,-7} | {logEntry.Details}");
                            }
                        }

                        // Show print preview or save to file
                        var result = MessageBox.Show($"Found {filteredLogs.Length} log entries for {selectedServer}.\n\nWould you like to save to a file?", 
                            "Print Logs", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

                        if (result == DialogResult.Yes)
                        {
                            var saveDialog = new SaveFileDialog
                            {
                                Filter = "Text Files (*.txt)|*.txt|All Files (*.*)|*.*",
                                FileName = $"NetworkLogs_{selectedServer}_{logTypeFilter}_{DateTime.Now:yyyyMMdd_HHmmss}.txt"
                            };

                            if (saveDialog.ShowDialog() == DialogResult.OK)
                            {
                                System.IO.File.WriteAllText(saveDialog.FileName, printContent.ToString());
                                MessageBox.Show($"Logs saved to: {saveDialog.FileName}", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            }
                        }
                        else
                        {
                            // Copy to clipboard for manual printing
                            System.Windows.Forms.Clipboard.SetText(printContent.ToString());
                            MessageBox.Show("Logs copied to clipboard. You can paste them into any text editor to print.", 
                                "Print Logs", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error printing logs: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private LogEntry ParseLogLine(string line)
        {
            try
            {
                // Look for health check log lines with overall status
                if (line.Contains("Health:") && line.Contains("overall="))
                {
                    var parts = line.Split(' ');
                    if (parts.Length >= 6)
                    {
                        // Extract status parts from the line
                        var overallPart = parts.FirstOrDefault(p => p.StartsWith("overall="));
                        var pingPart = parts.FirstOrDefault(p => p.StartsWith("ping="));
                        var tcpPart = parts.FirstOrDefault(p => p.StartsWith("tcp="));
                        
                        if (overallPart != null && pingPart != null)
                        {
                            var overallStatus = overallPart.Split('=')[1];
                            var pingStatus = pingPart.Split('=')[1];
                            var tcpStatus = tcpPart?.Split('=')[1] ?? "N/A";
                            
                            // Extract service name (everything between "Health:" and "ping=")
                            var healthIndex = Array.IndexOf(parts, "Health:");
                            var pingIndex = Array.IndexOf(parts, pingPart);
                            var serviceName = "";
                            
                            if (healthIndex >= 0 && pingIndex > healthIndex + 1)
                            {
                                var serviceParts = new string[pingIndex - healthIndex - 1];
                                Array.Copy(parts, healthIndex + 1, serviceParts, 0, serviceParts.Length);
                                serviceName = string.Join(" ", serviceParts);
                            }
                            
                            return new LogEntry
                            {
                                Time = parts[0],
                                Level = parts[1].Trim('[', ']'),
                                Service = serviceName,
                                Ping = pingStatus,
                                Overall = overallStatus,
                                Details = $"TCP: {tcpStatus}"
                            };
                        }
                    }
                }
            }
            catch
            {
                return null;
            }
            return null;
        }

        private class LogEntry
        {
            public string Time { get; set; }
            public string Level { get; set; }
            public string Service { get; set; }
            public string Ping { get; set; }
            public string Overall { get; set; }
            public string Details { get; set; }
        }

        private class NewLogEntry
        {
            public string DateTime { get; set; }
            public string Service { get; set; }
            public string Ping { get; set; }
            public string Tcp { get; set; }
            public string Overall { get; set; }
            public string Details { get; set; }
        }

        private void LoadAll()
        {
            servers = ServersStore.Load();
            if (servers.Count == 0)
            {
                servers = new List<ServerItem>{
                    new ServerItem{ Name="Google DNS",     Host="8.8.8.8",   Ports=new List<int>{53}},
                    new ServerItem{ Name="Cloudflare DNS", Host="1.1.1.1",   Ports=new List<int>{53}},
                    new ServerItem{ Name="Localhost",      Host="127.0.0.1", Ports=new List<int>{80,443}},
                };
                ServersStore.Save(servers);
            }
            vms = servers.SelectMany(s => s.VMs.Select(vm => { vm.ServerName = s.Name; return vm; })).ToList();
            var loaded = NetSimStore.Load();
            netcfg = loaded != null ? loaded : new NetSimConfig();

            RefreshServersUI();
            _ = RefreshVMsUI();
            RefreshNetworkUI();
            LoadApps();
            
            // Start a health scan to generate some logs
            _ = ScanHealth();
            
            // Start initial logging
            _ = PerformHealthCheckAndLog();
        }

        // ===== Simple generic editor for various dialogs =====
        public class EditForm : Form
        {
            private TableLayoutPanel grid = new TableLayoutPanel() { Dock = DockStyle.Fill, ColumnCount = 2, Padding = new Padding(12), AutoScroll = true };
            private FlowLayoutPanel actions = new FlowLayoutPanel() { Dock = DockStyle.Bottom, FlowDirection = FlowDirection.RightToLeft, Height = 48, Padding = new Padding(12) };
            private Button btnOK = new Button() { Text = "Save", DialogResult = DialogResult.OK };
            private Button btnCancel = new Button() { Text = "Cancel", DialogResult = DialogResult.Cancel };
            private Dictionary<string, Control> fields = new Dictionary<string, Control>();

            public EditForm(string title)
            {
                Text = title; Width = 540; Height = 460; StartPosition = FormStartPosition.CenterParent;
                grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32));
                grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 68));
                actions.Controls.Add(btnOK); actions.Controls.Add(btnCancel);
                Controls.Add(grid); Controls.Add(actions);
            }

            public void AddText(string key, string value)
            {
                var lbl = new Label() { Text = key, AutoSize = true, Anchor = AnchorStyles.Left };
                var tb = new TextBox() { Text = value, Dock = DockStyle.Fill };
                fields[key] = tb; grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                grid.Controls.Add(lbl, 0, grid.RowCount); grid.Controls.Add(tb, 1, grid.RowCount); grid.RowCount++;
            }
            public void AddNumber(string key, int value)
            {
                var lbl = new Label() { Text = key, AutoSize = true, Anchor = AnchorStyles.Left };
                var nud = new NumericUpDown() { Value = value, Minimum = 1, Maximum = 4094, Dock = DockStyle.Left, Width = 120 };
                fields[key] = nud; grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                grid.Controls.Add(lbl, 0, grid.RowCount); grid.Controls.Add(nud, 1, grid.RowCount); grid.RowCount++;
            }
            public void AddDropDown(string key, List<string> options, string current)
            {
                var lbl = new Label() { Text = key, AutoSize = true, Anchor = AnchorStyles.Left };
                var cb = new ComboBox() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Left, Width = 260 };
                cb.Items.AddRange(options.Cast<object>().ToArray());
                if (!string.IsNullOrWhiteSpace(current) && options.Contains(current)) cb.SelectedItem = current;
                else if (options.Count > 0) cb.SelectedIndex = 0;
                fields[key] = cb; grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                grid.Controls.Add(lbl, 0, grid.RowCount); grid.Controls.Add(cb, 1, grid.RowCount); grid.RowCount++;
            }
            public void AddMultiSelect(string key, List<string> options, List<string> selected)
            {
                var lbl = new Label() { Text = key, AutoSize = true, Anchor = AnchorStyles.Left };
                var clb = new CheckedListBox() { Dock = DockStyle.Fill, Height = 150 };
                foreach (var o in options) clb.Items.Add(o, selected.Contains(o));
                fields[key] = clb; grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                grid.Controls.Add(lbl, 0, grid.RowCount); grid.Controls.Add(clb, 1, grid.RowCount); grid.RowCount++;
            }

            public string GetText(string key) { return ((TextBox)fields[key]).Text.Trim(); }
            public int GetNumber(string key) { return (int)((NumericUpDown)fields[key]).Value; }
            public string GetDropDown(string key)
            {
                var sel = ((ComboBox)fields[key]).SelectedItem;
                return sel != null ? sel.ToString() : string.Empty;
            }
            public List<string> GetMulti(string key)
            {
                var clb = (CheckedListBox)fields[key]; var list = new List<string>();
                foreach (var it in clb.CheckedItems) list.Add(it.ToString());
                return list;
            }
        }

        // Network edit helpers (kept simple)
        private void EditBridge(NetworkBridge existing)
        {
            var dlg = new EditForm(existing == null ? "Add Bridge" : "Edit Bridge");
            dlg.AddText("Name", existing != null ? existing.Name : string.Empty);
            dlg.AddText("Members (comma)", existing == null ? string.Empty : string.Join(", ", existing.Members));
            dlg.AddText("Notes", existing != null ? existing.Notes : string.Empty);
            if (dlg.ShowDialog() == DialogResult.OK)
            {
                var name = dlg.GetText("Name");
                var members = (dlg.GetText("Members (comma)") ?? string.Empty)
                    .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Select(s => s.Trim()).ToList();
                var notes = dlg.GetText("Notes");
                if (string.IsNullOrWhiteSpace(name)) return;

                if (existing == null) netcfg.Bridges.Add(new NetworkBridge { Name = name, Members = members, Notes = notes });
                else { existing.Name = name; existing.Members = members; existing.Notes = notes; }
                SaveNetAndRefresh();
            }
        }
        private void EditVlan(NetworkVlan existing)
        {
            var dlg = new EditForm(existing == null ? "Add VLAN" : "Edit VLAN");
            dlg.AddText("Name", existing != null ? existing.Name : string.Empty);
            dlg.AddNumber("Tag", existing != null ? existing.Tag : 10);
            dlg.AddText("Parent Bridge", existing != null ? existing.ParentBridge : string.Empty);
            dlg.AddText("Notes", existing != null ? existing.Notes : string.Empty);
            if (dlg.ShowDialog() == DialogResult.OK)
            {
                var name = dlg.GetText("Name");
                var tag = dlg.GetNumber("Tag");
                var parent = dlg.GetText("Parent Bridge");
                var notes = dlg.GetText("Notes");
                if (string.IsNullOrWhiteSpace(name)) return;

                if (existing == null) netcfg.Vlans.Add(new NetworkVlan { Name = name, Tag = tag, ParentBridge = parent, Notes = notes });
                else { existing.Name = name; existing.Tag = tag; existing.ParentBridge = parent; existing.Notes = notes; }
                SaveNetAndRefresh();
            }
        }
        private void EditBond(NetworkBond existing)
        {
            var dlg = new EditForm(existing == null ? "Add Bond" : "Edit Bond");
            dlg.AddText("Name", existing != null ? existing.Name : string.Empty);
            dlg.AddText("Members (comma)", existing == null ? string.Empty : string.Join(", ", existing.Members));
            dlg.AddText("Mode", existing != null ? existing.Mode : "active-backup");
            dlg.AddText("Notes", existing != null ? existing.Notes : string.Empty);
            if (dlg.ShowDialog() == DialogResult.OK)
            {
                var name = dlg.GetText("Name");
                var members = (dlg.GetText("Members (comma)") ?? string.Empty)
                    .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Select(s => s.Trim()).ToList();
                var mode = dlg.GetText("Mode");
                var notes = dlg.GetText("Notes");
                if (string.IsNullOrWhiteSpace(name)) return;

                if (existing == null) netcfg.Bonds.Add(new NetworkBond { Name = name, Members = members, Mode = mode, Notes = notes });
                else { existing.Name = name; existing.Members = members; existing.Mode = mode; existing.Notes = notes; }
                SaveNetAndRefresh();
            }
        }
    }

    // Custom rounded controls for modern UI
    public class RoundedButton : Button
    {
        private int borderRadius = 8;
        private Color hoverColor = Color.FromArgb(200, 200, 200);
        private Color pressedColor = Color.FromArgb(150, 150, 150);
        private bool isHovered = false;
        private bool isPressed = false;

        public int BorderRadius
        {
            get { return borderRadius; }
            set { borderRadius = value; Invalidate(); }
        }

        public Color HoverColor
        {
            get { return hoverColor; }
            set { hoverColor = value; }
        }

        public Color PressedColor
        {
            get { return pressedColor; }
            set { pressedColor = value; }
        }

        public RoundedButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.DoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Cursor = Cursors.Hand;
            BackColor = Color.Transparent;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.CompositingQuality = CompositingQuality.HighQuality;
            
            // Create a bitmap to draw on to prevent leaks
            using (Bitmap bmp = new Bitmap(Width, Height))
            using (Graphics bmpGraphics = Graphics.FromImage(bmp))
            {
                bmpGraphics.SmoothingMode = SmoothingMode.AntiAlias;
                bmpGraphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                bmpGraphics.CompositingQuality = CompositingQuality.HighQuality;
                
                // Fill entire bitmap with transparent color first
                bmpGraphics.Clear(Color.Transparent);
                
                // Create rounded rectangle path
                Rectangle rect = new Rectangle(1, 1, Width - 2, Height - 2);
                GraphicsPath path = GetRoundedRectangle(rect, borderRadius);

                // Fill background
                Color fillColor = isPressed ? pressedColor : (isHovered ? hoverColor : BackColor);
                using (SolidBrush brush = new SolidBrush(fillColor))
                {
                    bmpGraphics.FillPath(brush, path);
                }

                // Draw text
                TextRenderer.DrawText(bmpGraphics, Text, Font, rect, ForeColor, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

                // Draw the bitmap to the screen
                g.DrawImage(bmp, 0, 0);
                
                path.Dispose();
            }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            isHovered = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            isHovered = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            isPressed = true;
            Invalidate();
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            isPressed = false;
            Invalidate();
            base.OnMouseUp(e);
        }

        private GraphicsPath GetRoundedRectangle(Rectangle rect, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            path.AddArc(rect.X, rect.Y, radius, radius, 180, 90);
            path.AddArc(rect.X + rect.Width - radius, rect.Y, radius, radius, 270, 90);
            path.AddArc(rect.X + rect.Width - radius, rect.Y + rect.Height - radius, radius, radius, 0, 90);
            path.AddArc(rect.X, rect.Y + rect.Height - radius, radius, radius, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    public class RoundedPanel : Panel
    {
        private int borderRadius = 8;

        public int BorderRadius
        {
            get { return borderRadius; }
            set { borderRadius = value; Invalidate(); }
        }

        public RoundedPanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.DoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);
            GraphicsPath path = GetRoundedRectangle(rect, borderRadius);

            // Fill background
            using (SolidBrush brush = new SolidBrush(BackColor))
            {
                g.FillPath(brush, path);
            }

            // Draw border
            using (Pen pen = new Pen(Color.FromArgb(200, 200, 200), 1))
            {
                g.DrawPath(pen, path);
            }

            path.Dispose();
        }

        private GraphicsPath GetRoundedRectangle(Rectangle rect, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            path.AddArc(rect.X, rect.Y, radius, radius, 180, 90);
            path.AddArc(rect.X + rect.Width - radius, rect.Y, radius, radius, 270, 90);
            path.AddArc(rect.X + rect.Width - radius, rect.Y + rect.Height - radius, radius, radius, 0, 90);
            path.AddArc(rect.X, rect.Y + rect.Height - radius, radius, radius, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    public class RoundedTextBox : TextBox
    {
        private int borderRadius = 8;

        public int BorderRadius
        {
            get { return borderRadius; }
            set { borderRadius = value; Invalidate(); }
        }

        public RoundedTextBox()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.DoubleBuffer | ControlStyles.ResizeRedraw, true);
            BorderStyle = BorderStyle.None;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);
            GraphicsPath path = GetRoundedRectangle(rect, borderRadius);

            // Fill background
            using (SolidBrush brush = new SolidBrush(BackColor))
            {
                g.FillPath(brush, path);
            }

            // Draw border
            using (Pen pen = new Pen(Color.FromArgb(200, 200, 200), 1))
            {
                g.DrawPath(pen, path);
            }

            // Draw text
            TextRenderer.DrawText(g, Text, Font, new Rectangle(5, 0, Width - 10, Height), ForeColor, TextFormatFlags.VerticalCenter);

            path.Dispose();
        }

        private GraphicsPath GetRoundedRectangle(Rectangle rect, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            path.AddArc(rect.X, rect.Y, radius, radius, 180, 90);
            path.AddArc(rect.X + rect.Width - radius, rect.Y, radius, radius, 270, 90);
            path.AddArc(rect.X + rect.Width - radius, rect.Y + rect.Height - radius, radius, radius, 0, 90);
            path.AddArc(rect.X, rect.Y + rect.Height - radius, radius, radius, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}

