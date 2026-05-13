using System;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace ASE_Net_Monitoring
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // Ensure working folders exist
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            CreateSafeDir(Path.Combine(baseDir, "config"));
            CreateSafeDir(Path.Combine(baseDir, "logs"));
            CreateSafeDir(Path.Combine(baseDir, "logs", "reports"));

            try
            {
                using (var login = new LoginForm())
                {
                    var result = login.ShowDialog();
                    if (result != DialogResult.OK) return;

                    string user = string.IsNullOrWhiteSpace(login.Username) ? "User" : login.Username;

                    // Try MainForm(string). If not found, fall back to MainForm() and
                    // optionally set a property like CurrentUser/Username if it exists.
                    Form main;
                    var mfType = typeof(MainForm);

                    var ctorWithString = mfType.GetConstructor(new[] { typeof(string) });
                    if (ctorWithString != null)
                    {
                        main = (Form)ctorWithString.Invoke(new object[] { user });
                    }
                    else
                    {
                        main = new MainForm();

                        // Best-effort: set a user property if the form has one.
                        var prop = mfType.GetProperty("CurrentUser", BindingFlags.Instance | BindingFlags.Public)
                                   ?? mfType.GetProperty("Username", BindingFlags.Instance | BindingFlags.Public);
                        if (prop != null && prop.CanWrite && prop.PropertyType == typeof(string))
                        {
                            prop.SetValue(main, user, null);
                        }
                    }

                    Application.Run(main);
                    return;
                }
            }
            catch
            {
                // If LoginForm doesn't exist or throws, just run the app.
                Application.Run(new MainForm());
            }
        }

        private static void CreateSafeDir(string path)
        {
            try
            {
                if (!Directory.Exists(path)) Directory.CreateDirectory(path);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Error creating folder:\n" + path + "\n\n" + ex.Message,
                    "Startup Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
        }
    }
}

