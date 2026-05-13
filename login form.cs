using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ASE_Net_Monitoring
{
    public class LoginForm : Form
    {
        private TextBox tbEmail;
        private TextBox tbPassword;
        private Label lblMsg;
        private MaterialButton btnLogin;
        private Button btnThemeToggle;
        private Panel emailUnderline;
        private Panel passwordUnderline;
        private bool isDarkMode = false;

        public string Username { get; private set; }

        public LoginForm()
        {
            // Window setup
            Text = "Login";
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(450, 650);
            BackColor = Color.White;

            // Create main container for centering
            var mainContainer = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(50)
            };
            Controls.Add(mainContainer);

            // Theme toggle button
            btnThemeToggle = new Button
            {
                Text = "🌙 Dark",
                Size = new Size(80, 30),
                Location = new Point(320, 20),
                Font = new Font("Segoe UI", 9F),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(240, 240, 240),
                ForeColor = Color.Black,
                Cursor = Cursors.Hand
            };
            btnThemeToggle.FlatAppearance.BorderSize = 1;
            btnThemeToggle.FlatAppearance.BorderColor = Color.FromArgb(200, 200, 200);
            btnThemeToggle.Click += BtnThemeToggle_Click;
            mainContainer.Controls.Add(btnThemeToggle);

            // Welcome message
            var welcomeLabel = new Label
            {
                Text = "Welcome to ACE.NET MONITORING SYSTEM",
                Font = new Font("Segoe UI", 16F, FontStyle.Bold),
                ForeColor = Color.FromArgb(63, 81, 181), // Material Design Indigo
                TextAlign = ContentAlignment.MiddleCenter,
                AutoSize = false,
                Size = new Size(350, 30),
                Location = new Point(50, 60)
            };
            mainContainer.Controls.Add(welcomeLabel);

            // Subtitle
            var subtitleLabel = new Label
            {
                Text = "WHERE Network Excellence Meets Innovation",
                Font = new Font("Segoe UI", 12F, FontStyle.Italic),
                ForeColor = Color.FromArgb(100, 100, 100),
                TextAlign = ContentAlignment.MiddleCenter,
                AutoSize = false,
                Size = new Size(350, 25),
                Location = new Point(50, 90)
            };
            mainContainer.Controls.Add(subtitleLabel);

            // Title
            var title = new Label
            {
                Text = "LOGIN",
                Font = new Font("Segoe UI", 24F, FontStyle.Bold),
                ForeColor = Color.Black,
                TextAlign = ContentAlignment.MiddleCenter,
                AutoSize = false,
                Size = new Size(350, 50),
                Location = new Point(50, 130)
            };
            mainContainer.Controls.Add(title);

            // Username field
            tbEmail = new TextBox
            {
                Size = new Size(350, 30),
                Location = new Point(50, 200),
                Font = new Font("Segoe UI", 12F),
                BorderStyle = BorderStyle.None,
                BackColor = Color.White,
                ForeColor = Color.FromArgb(158, 158, 158),
                Text = "Username"
            };
            tbEmail.Enter += (s, e) => {
                if (tbEmail.Text == "Username") {
                    tbEmail.Text = "";
                    tbEmail.ForeColor = isDarkMode ? Color.White : Color.Black;
                }
            };
            tbEmail.Leave += (s, e) => {
                if (string.IsNullOrWhiteSpace(tbEmail.Text)) {
                    tbEmail.Text = "Username";
                    tbEmail.ForeColor = isDarkMode ? Color.FromArgb(150, 150, 150) : Color.FromArgb(158, 158, 158);
                }
            };
            tbEmail.TextChanged += (s, e) => {
                if (tbEmail.Text != "Username" && !string.IsNullOrEmpty(tbEmail.Text)) {
                    tbEmail.ForeColor = isDarkMode ? Color.White : Color.Black;
                }
            };
            mainContainer.Controls.Add(tbEmail);

            // Username underline
            emailUnderline = new Panel
            {
                Size = new Size(350, 2),
                Location = new Point(50, 230),
                BackColor = Color.FromArgb(158, 158, 158)
            };
            mainContainer.Controls.Add(emailUnderline);

            // Password field
            tbPassword = new TextBox
            {
                Size = new Size(350, 30),
                Location = new Point(50, 280),
                Font = new Font("Segoe UI", 12F),
                BorderStyle = BorderStyle.None,
                BackColor = Color.White,
                ForeColor = Color.FromArgb(158, 158, 158),
                Text = "Password",
                UseSystemPasswordChar = false
            };
            tbPassword.Enter += (s, e) => {
                if (tbPassword.Text == "Password") {
                    tbPassword.Text = "";
                    tbPassword.ForeColor = isDarkMode ? Color.White : Color.Black;
                    tbPassword.UseSystemPasswordChar = true;
                }
            };
            tbPassword.Leave += (s, e) => {
                if (string.IsNullOrWhiteSpace(tbPassword.Text)) {
                    tbPassword.Text = "Password";
                    tbPassword.ForeColor = isDarkMode ? Color.FromArgb(150, 150, 150) : Color.FromArgb(158, 158, 158);
                    tbPassword.UseSystemPasswordChar = false;
                }
            };
            tbPassword.TextChanged += (s, e) => {
                if (tbPassword.Text != "Password" && !string.IsNullOrEmpty(tbPassword.Text)) {
                    tbPassword.ForeColor = isDarkMode ? Color.White : Color.Black;
                }
            };
            mainContainer.Controls.Add(tbPassword);

            // Password underline
            passwordUnderline = new Panel
            {
                Size = new Size(350, 2),
                Location = new Point(50, 310),
                BackColor = Color.FromArgb(158, 158, 158)
            };
            mainContainer.Controls.Add(passwordUnderline);

            // Login button
            btnLogin = new MaterialButton
            {
                Text = "LOGIN",
                Size = new Size(350, 48),
                Location = new Point(50, 360),
                Font = new Font("Segoe UI", 12F, FontStyle.Bold)
            };
            mainContainer.Controls.Add(btnLogin);

            // Error message
            lblMsg = new Label
            {
                AutoSize = true,
                ForeColor = Color.FromArgb(244, 67, 54), // Material Design Red 500
                Font = new Font("Segoe UI", 10F),
                Location = new Point(50, 430),
                Size = new Size(350, 20),
                TextAlign = ContentAlignment.MiddleCenter,
                Visible = false
            };
            mainContainer.Controls.Add(lblMsg);

            AcceptButton = btnLogin;
            btnLogin.Click += BtnLogin_Click;
            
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
                Controls[0].BackColor = Color.Black; // mainContainer
                
                // Welcome message
                Controls[0].Controls[1].ForeColor = Color.FromArgb(100, 150, 255); // welcomeLabel
                
                // Subtitle
                Controls[0].Controls[2].ForeColor = Color.FromArgb(150, 150, 150); // subtitleLabel
                
                // Title
                Controls[0].Controls[3].ForeColor = Color.White; // title
                
                // Theme toggle button
                btnThemeToggle.Text = "☀️ Light";
                btnThemeToggle.BackColor = Color.FromArgb(60, 60, 60);
                btnThemeToggle.ForeColor = Color.White;
                btnThemeToggle.FlatAppearance.BorderColor = Color.FromArgb(100, 100, 100);
                
                // Text fields
                tbEmail.BackColor = Color.Black;
                tbEmail.ForeColor = Color.White;
                tbPassword.BackColor = Color.Black;
                tbPassword.ForeColor = Color.White;
                
                // Underlines
                emailUnderline.BackColor = Color.FromArgb(100, 100, 100);
                passwordUnderline.BackColor = Color.FromArgb(100, 100, 100);
                
                // Login button
                btnLogin.BackColor = Color.White;
                btnLogin.ForeColor = Color.Black;
                
                // Error message
                lblMsg.ForeColor = Color.FromArgb(255, 100, 100);
            }
            else
            {
                // Light theme colors
                BackColor = Color.White;
                Controls[0].BackColor = Color.White; // mainContainer
                
                // Welcome message
                Controls[0].Controls[1].ForeColor = Color.FromArgb(63, 81, 181); // welcomeLabel
                
                // Subtitle
                Controls[0].Controls[2].ForeColor = Color.FromArgb(100, 100, 100); // subtitleLabel
                
                // Title
                Controls[0].Controls[3].ForeColor = Color.Black; // title
                
                // Theme toggle button
                btnThemeToggle.Text = "🌙 Dark";
                btnThemeToggle.BackColor = Color.FromArgb(240, 240, 240);
                btnThemeToggle.ForeColor = Color.Black;
                btnThemeToggle.FlatAppearance.BorderColor = Color.FromArgb(200, 200, 200);
                
                // Text fields
                tbEmail.BackColor = Color.White;
                tbEmail.ForeColor = Color.Black;
                tbPassword.BackColor = Color.White;
                tbPassword.ForeColor = Color.Black;
                
                // Underlines
                emailUnderline.BackColor = Color.FromArgb(158, 158, 158);
                passwordUnderline.BackColor = Color.FromArgb(158, 158, 158);
                
                // Login button
                btnLogin.BackColor = Color.Black;
                btnLogin.ForeColor = Color.White;
                
                // Error message
                lblMsg.ForeColor = Color.FromArgb(244, 67, 54);
            }
            
            // Update text colors based on content and theme
            if (tbEmail.Text == "Username" || string.IsNullOrEmpty(tbEmail.Text))
                tbEmail.ForeColor = darkMode ? Color.FromArgb(150, 150, 150) : Color.FromArgb(158, 158, 158);
            else
                tbEmail.ForeColor = darkMode ? Color.White : Color.Black;
                
            if (tbPassword.Text == "Password" || string.IsNullOrEmpty(tbPassword.Text))
                tbPassword.ForeColor = darkMode ? Color.FromArgb(150, 150, 150) : Color.FromArgb(158, 158, 158);
            else
                tbPassword.ForeColor = darkMode ? Color.White : Color.Black;
        }

        private void BtnLogin_Click(object sender, EventArgs e)
        {
            string email = (tbEmail.Text ?? string.Empty).Trim();
            string pass = tbPassword.Text ?? string.Empty;

            // Handle placeholder text
            if (email == "Username") email = "";
            if (pass == "Password") pass = "";

            if (ValidateCredentials(email, pass))
            {
                Username = email;
                DialogResult = DialogResult.OK;
                Close();
            }
            else
            {
                lblMsg.Text = "Invalid username or password.";
                lblMsg.Visible = true;
                tbPassword.SelectAll();
                tbPassword.Focus();
            }
        }

        private static bool ValidateCredentials(string user, string pass)
        {
            var users = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            users["admin"] = "password123";
            users["ops"] = "ops123";

            string expected;
            return users.TryGetValue(user, out expected) && pass == expected;
        }
    }

    // --- Material Design Controls ---
    public class MaterialTextBox : TextBox
    {
        private bool isFocused = false;
        private Color underlineColor = Color.FromArgb(158, 158, 158); // #9E9E9E
        private Color focusedUnderlineColor = Color.FromArgb(63, 81, 181); // #3F51B5

        public string PlaceholderText { get; set; }

        public MaterialTextBox()
        {
            BorderStyle = BorderStyle.None;
            BackColor = Color.White;
            ForeColor = Color.Black;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            
            GotFocus += (s, e) => { isFocused = true; Invalidate(); };
            LostFocus += (s, e) => { isFocused = false; Invalidate(); };
            TextChanged += (s, e) => Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            
            // Draw background
            using (SolidBrush brush = new SolidBrush(BackColor))
                e.Graphics.FillRectangle(brush, ClientRectangle);

            // Draw underline
            Color currentUnderlineColor = isFocused ? focusedUnderlineColor : underlineColor;
            int underlineHeight = isFocused ? 2 : 1;
            using (SolidBrush brush = new SolidBrush(currentUnderlineColor))
                e.Graphics.FillRectangle(brush, 0, Height - underlineHeight, Width, underlineHeight);

            // Draw text or placeholder
            string textToDraw = string.IsNullOrEmpty(Text) ? PlaceholderText : Text;
            Color textColor = string.IsNullOrEmpty(Text) ? Color.FromArgb(158, 158, 158) : ForeColor;
            
            if (!string.IsNullOrEmpty(textToDraw))
            {
                using (SolidBrush brush = new SolidBrush(textColor))
                {
                    StringFormat format = new StringFormat
                    {
                        Alignment = StringAlignment.Near,
                        LineAlignment = StringAlignment.Center
                    };
                    Rectangle textRect = new Rectangle(0, 0, Width, Height);
                    e.Graphics.DrawString(textToDraw, Font, brush, textRect, format);
                }
            }
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg == 0x000F) // WM_PAINT
                Invalidate();
        }
    }

    public class MaterialButton : Button
    {
        private bool isHover = false;
        private bool isPressed = false;
        private Color backgroundColor = Color.Black;
        private Color hoverColor = Color.FromArgb(50, 50, 50);
        private Color pressedColor = Color.FromArgb(30, 30, 30);

        public MaterialButton()
        {
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            ForeColor = Color.White;
            BackColor = backgroundColor;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);

            MouseEnter += (s, e) => { isHover = true; Invalidate(); };
            MouseLeave += (s, e) => { isHover = false; Invalidate(); };
            MouseDown += (s, e) => { isPressed = true; Invalidate(); };
            MouseUp += (s, e) => { isPressed = false; Invalidate(); };
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle rect = ClientRectangle;

            // Determine background color based on current BackColor
            Color bgColor = BackColor;
            if (isPressed) 
            {
                // Darken the current background color
                bgColor = Color.FromArgb(
                    Math.Max(0, BackColor.R - 30),
                    Math.Max(0, BackColor.G - 30),
                    Math.Max(0, BackColor.B - 30)
                );
            }
            else if (isHover) 
            {
                // Lighten/darken based on current color
                if (BackColor == Color.Black)
                    bgColor = Color.FromArgb(50, 50, 50);
                else if (BackColor == Color.White)
                    bgColor = Color.FromArgb(240, 240, 240);
                else
                    bgColor = BackColor;
            }

            // Draw background with rounded corners
            using (GraphicsPath path = new GraphicsPath())
            {
                int radius = 4; // Slightly rounded corners
                path.AddArc(rect.X, rect.Y, radius, radius, 180, 90);
                path.AddArc(rect.Right - radius, rect.Y, radius, radius, 270, 90);
                path.AddArc(rect.Right - radius, rect.Bottom - radius, radius, radius, 0, 90);
                path.AddArc(rect.X, rect.Bottom - radius, radius, radius, 90, 90);
                path.CloseFigure();

                using (SolidBrush brush = new SolidBrush(bgColor))
                    e.Graphics.FillPath(brush, path);
            }

            // Draw subtle border
            using (Pen borderPen = new Pen(Color.FromArgb(200, 200, 200), 1))
            {
                using (GraphicsPath path = new GraphicsPath())
                {
                    int radius = 4;
                    path.AddArc(rect.X, rect.Y, radius, radius, 180, 90);
                    path.AddArc(rect.Right - radius, rect.Y, radius, radius, 270, 90);
                    path.AddArc(rect.Right - radius, rect.Bottom - radius, radius, radius, 0, 90);
                    path.AddArc(rect.X, rect.Bottom - radius, radius, radius, 90, 90);
                    path.CloseFigure();
                    e.Graphics.DrawPath(borderPen, path);
                }
            }

            // Draw text
            SizeF textSize = e.Graphics.MeasureString(Text, Font);
            PointF textLoc = new PointF(
                (rect.Width - textSize.Width) / 2,
                (rect.Height - textSize.Height) / 2);
            using (SolidBrush brush = new SolidBrush(ForeColor))
                e.Graphics.DrawString(Text, Font, brush, textLoc);
        }
    }
}
