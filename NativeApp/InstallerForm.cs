using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace PicoRecInstaller {
    public class InstallerForm : Form {
        private TextBox txtPath;
        private CheckBox chkDesktop;
        private CheckBox chkStartMenu;
        private CheckBox chkLaunch;
        private ProgressBar prgInstall;
        private Label lblStatus;
        private Button btnInstall;
        private Button btnCancel;
        private Label lblTitle;
        private Label lblSubtitle;
        private bool isUpdateMode = false;

        [STAThread]
        public static void Main() {
            try {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new InstallerForm());
            } catch (Exception ex) {
                MessageBox.Show("خطا در اجرای نصاب:\n" + ex.Message, "خطا", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        public InstallerForm() {
            InitializeComponent();
        }

        private void InitializeComponent() {
            string defaultDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "pico rec");
            string existingExe = Path.Combine(defaultDir, "pico rec.exe");
            isUpdateMode = File.Exists(existingExe);

            this.Text = isUpdateMode 
                ? "به‌روزرسانی برنامه pico rec (جایگزینی نسخه جدید) | play.picomine.com"
                : "نصاب برنامه pico rec - ساخت و ادیت ریسورس‌پک ماینکرفت | play.picomine.com";
            this.Size = new Size(640, 600);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.FromArgb(15, 20, 32);
            this.ForeColor = Color.White;
            this.RightToLeft = RightToLeft.Yes;
            this.RightToLeftLayout = false;
            this.Font = new Font("Tahoma", 9.5f, FontStyle.Regular);

            // هدر بالا
            Panel pnlHeader = new Panel {
                Dock = DockStyle.Top,
                Height = 80,
                BackColor = Color.FromArgb(12, 16, 26),
                Padding = new Padding(20, 12, 20, 10)
            };

            lblTitle = new Label {
                Text = isUpdateMode ? "🔄 به‌روزرسانی و جایگزینی برنامه pico rec (v2.1)" : "⛏️ نصاب برنامه pico rec",
                Font = new Font("Tahoma", 13.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(16, 185, 129),
                AutoSize = true,
                Location = new Point(15, 12)
            };

            lblSubtitle = new Label {
                Text = isUpdateMode 
                    ? "نسخه قبلی پیدا شد • نسخه جدید مستقیماً روی نسخه قبلی جایگزین می‌شود (بدون فایل تکراری)"
                    : "استودیوی ساخت و ادیت ریسورس‌پک ماینکرفت • 100% آفلاین و بدون هزینه هاستینگ",
                Font = new Font("Tahoma", 8.5f),
                ForeColor = Color.FromArgb(148, 163, 184),
                AutoSize = true,
                Location = new Point(15, 45)
            };

            pnlHeader.Controls.AddRange(new Control[] { lblTitle, lblSubtitle });
            this.Controls.Add(pnlHeader);

            // فوتر پایین (دائمی نمایش آدرس سرور)
            Panel pnlFooter = new Panel {
                Dock = DockStyle.Bottom,
                Height = 40,
                BackColor = Color.FromArgb(10, 14, 24),
                Padding = new Padding(15, 8, 15, 8)
            };

            Label lblServerFooter = new Label {
                Text = "🌐 سرور ماینکرفت ما: play.picomine.com",
                Font = new Font("Tahoma", 10f, FontStyle.Bold),
                ForeColor = Color.FromArgb(52, 211, 153),
                AutoSize = true,
                Cursor = Cursors.Hand,
                Location = new Point(15, 10)
            };
            lblServerFooter.Click += (s, e) => {
                Clipboard.SetText("play.picomine.com");
                MessageBox.Show("آدرس سرور play.picomine.com کپی شد!", "کپی شد", MessageBoxButtons.OK, MessageBoxIcon.Information);
            };

            Label lblCopyHint = new Label {
                Text = "(برای کپی کلیک کنید)",
                Font = new Font("Tahoma", 8.5f),
                ForeColor = Color.FromArgb(148, 163, 184),
                AutoSize = true,
                Location = new Point(320, 11)
            };

            pnlFooter.Controls.AddRange(new Control[] { lblServerFooter, lblCopyHint });
            this.Controls.Add(pnlFooter);

            // پنل محتوای اصلی
            Panel pnlContent = new Panel {
                Dock = DockStyle.Fill,
                Padding = new Padding(20, 15, 20, 15),
                AutoScroll = true
            };

            // کارت پیام سازنده (درباره ما)
            Panel cardAbout = new Panel {
                Location = new Point(20, 15),
                Size = new Size(580, 85),
                BackColor = Color.FromArgb(20, 27, 43),
                BorderStyle = BorderStyle.FixedSingle,
                Padding = new Padding(15)
            };

            Label lblAboutHead = new Label {
                Text = "💬 درباره ما:",
                Font = new Font("Tahoma", 10f, FontStyle.Bold),
                ForeColor = Color.FromArgb(6, 182, 212),
                AutoSize = true,
                Location = new Point(15, 10)
            };

            Label lblAboutBody = new Label {
                Text = "همینطوری ساختم!\nخواستی به سرور play.picomine.com سر بزن",
                Font = new Font("Tahoma", 11.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(250, 204, 21),
                AutoSize = true,
                Location = new Point(15, 32)
            };

            cardAbout.Controls.AddRange(new Control[] { lblAboutHead, lblAboutBody });
            pnlContent.Controls.Add(cardAbout);

            // کارت سرور اختصاصی
            Panel cardServer = new Panel {
                Location = new Point(20, 110),
                Size = new Size(580, 65),
                BackColor = Color.FromArgb(15, 35, 50),
                BorderStyle = BorderStyle.FixedSingle,
                Padding = new Padding(12)
            };

            Label lblServerName = new Label {
                Text = "🎮 سرور اختصاصی ما: play.picomine.com",
                Font = new Font("Tahoma", 11f, FontStyle.Bold),
                ForeColor = Color.FromArgb(52, 211, 153),
                AutoSize = true,
                Location = new Point(15, 18)
            };

            Button btnCopyServer = new Button {
                Text = "📋 کپی آدرس",
                Location = new Point(440, 14),
                Size = new Size(120, 32),
                BackColor = Color.FromArgb(16, 185, 129),
                ForeColor = Color.Black,
                Font = new Font("Tahoma", 9f, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnCopyServer.Click += (s, e) => {
                Clipboard.SetText("play.picomine.com");
                MessageBox.Show("آدرس سرور play.picomine.com با موفقیت کپی شد!", "کپی شد", MessageBoxButtons.OK, MessageBoxIcon.Information);
            };

            cardServer.Controls.AddRange(new Control[] { lblServerName, btnCopyServer });
            pnlContent.Controls.Add(cardServer);

            // مسیر نصب
            Label lblPathTitle = new Label {
                Text = isUpdateMode ? "مسیر نصب و جایگزینی فایل‌ها:" : "مسیر نصب برنامه در ویندوز:",
                Font = new Font("Tahoma", 9.5f, FontStyle.Bold),
                ForeColor = Color.White,
                Location = new Point(20, 190),
                AutoSize = true
            };
            pnlContent.Controls.Add(lblPathTitle);

            txtPath = new TextBox {
                Text = defaultDir,
                Location = new Point(20, 215),
                Size = new Size(460, 27),
                BackColor = Color.FromArgb(30, 41, 59),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Tahoma", 9f)
            };
            pnlContent.Controls.Add(txtPath);

            Button btnBrowse = new Button {
                Text = "📁 انتخاب...",
                Location = new Point(490, 214),
                Size = new Size(110, 29),
                BackColor = Color.FromArgb(30, 41, 59),
                ForeColor = Color.FromArgb(6, 182, 212),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnBrowse.Click += (s, e) => {
                using (FolderBrowserDialog fbd = new FolderBrowserDialog { SelectedPath = txtPath.Text }) {
                    if (fbd.ShowDialog() == DialogResult.OK) {
                        txtPath.Text = fbd.SelectedPath;
                    }
                }
            };
            pnlContent.Controls.Add(btnBrowse);

            // گزینه‌های نصب
            chkDesktop = new CheckBox {
                Text = isUpdateMode ? "به‌روزرسانی میانبر روی دسکتاپ (Desktop Shortcut)" : "ایجاد آیکون میانبر روی دسکتاپ (Desktop Shortcut)",
                Checked = true,
                Location = new Point(25, 255),
                AutoSize = true,
                ForeColor = Color.FromArgb(226, 232, 240)
            };

            chkStartMenu = new CheckBox {
                Text = isUpdateMode ? "به‌روزرسانی میانبر در منوی استارت ویندوز (Start Menu)" : "ایجاد میانبر در منوی استارت ویندوز (Start Menu)",
                Checked = true,
                Location = new Point(25, 285),
                AutoSize = true,
                ForeColor = Color.FromArgb(226, 232, 240)
            };

            chkLaunch = new CheckBox {
                Text = isUpdateMode ? "اجرای نسخه جدید pico rec بلافاصله پس از به‌روزرسانی" : "اجرای برنامه pico rec بلافاصله پس از پایان نصب",
                Checked = true,
                Location = new Point(25, 315),
                AutoSize = true,
                ForeColor = Color.FromArgb(52, 211, 153),
                Font = new Font("Tahoma", 9.5f, FontStyle.Bold)
            };

            pnlContent.Controls.AddRange(new Control[] { chkDesktop, chkStartMenu, chkLaunch });

            // نوار پیشرفت و وضعیت
            lblStatus = new Label {
                Text = isUpdateMode ? "نسخه قبلی شناسایی شد. آماده برای به‌روزرسانی و جایگزینی..." : "آماده برای نصب...",
                Location = new Point(20, 350),
                AutoSize = true,
                ForeColor = isUpdateMode ? Color.FromArgb(52, 211, 153) : Color.FromArgb(148, 163, 184)
            };
            pnlContent.Controls.Add(lblStatus);

            prgInstall = new ProgressBar {
                Location = new Point(20, 375),
                Size = new Size(580, 18),
                Style = ProgressBarStyle.Continuous,
                Value = 0
            };
            pnlContent.Controls.Add(prgInstall);

            // دکمه‌های پایین
            btnInstall = new Button {
                Text = isUpdateMode ? "🔄 به‌روزرسانی و جایگزینی نسخه جدید (Update)" : "🚀 نصب برنامه pico rec",
                Location = new Point(20, 405),
                Size = new Size(420, 45),
                BackColor = Color.FromArgb(16, 185, 129),
                ForeColor = Color.Black,
                Font = new Font("Tahoma", 11f, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnInstall.Click += (s, e) => { PerformInstall(); };

            btnCancel = new Button {
                Text = "انصراف (خروج)",
                Location = new Point(450, 405),
                Size = new Size(150, 45),
                BackColor = Color.FromArgb(30, 41, 59),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnCancel.Click += (s, e) => { this.Close(); };

            pnlContent.Controls.AddRange(new Control[] { btnInstall, btnCancel });
            this.Controls.Add(pnlContent);

            pnlHeader.BringToFront();
            pnlFooter.BringToFront();
            pnlContent.BringToFront();
        }

        private void PerformInstall() {
            btnInstall.Enabled = false;
            btnCancel.Enabled = false;
            prgInstall.Value = 10;
            lblStatus.Text = isUpdateMode ? "در حال بستن پردازه‌های قبلی جهت جایگزینی فایل‌ها..." : "در حال آماده‌سازی فایل‌ها...";
            Application.DoEvents();

            try {
                string targetDir = txtPath.Text.Trim();
                if (!Directory.Exists(targetDir)) Directory.CreateDirectory(targetDir);

                prgInstall.Value = 30;
                Application.DoEvents();

                // بستن کامل پروسه‌های قبلی
                try {
                    foreach (var p in System.Diagnostics.Process.GetProcessesByName("pico rec")) {
                        try { p.Kill(); p.WaitForExit(2000); } catch { }
                    }
                    foreach (var p in System.Diagnostics.Process.GetProcessesByName("MinecraftPackStudio")) {
                        try { p.Kill(); p.WaitForExit(2000); } catch { }
                    }
                } catch { }

                prgInstall.Value = 50;
                lblStatus.Text = isUpdateMode ? "در حال جایگزینی مستقیم فایل‌های نسخه جدید..." : "در حال استخراج و نصب فایل‌های برنامه pico rec...";
                Application.DoEvents();

                string targetExe = Path.Combine(targetDir, "pico rec.exe");
                string targetIco = Path.Combine(targetDir, "app.ico");

                // استخراج و جایگزینی مستقیم فایل‌ها (Overwrite In-Place)
                byte[] exeBytes = Convert.FromBase64String(Payload.ExeData);
                File.WriteAllBytes(targetExe, exeBytes);

                byte[] icoBytes = Convert.FromBase64String(Payload.IcoData);
                File.WriteAllBytes(targetIco, icoBytes);

                prgInstall.Value = 75;
                lblStatus.Text = "در حال به‌روزرسانی میانبرها...";
                Application.DoEvents();

                // پاکسازی شورتکات قدیمی در صورت وجود
                try {
                    string dDesktop = @"D:\Desktop";
                    string oldLnk = Path.Combine(dDesktop, "Minecraft Resource Pack Studio.lnk");
                    if (File.Exists(oldLnk)) File.Delete(oldLnk);
                } catch { }

                // میانبر دسکتاپ
                if (chkDesktop.Checked) {
                    string dDesktop = @"D:\Desktop";
                    if (Directory.Exists(dDesktop)) {
                        CreateShortcut(Path.Combine(dDesktop, "pico rec.lnk"), targetExe, targetIco);
                    }
                    string userDesktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                    if (Directory.Exists(userDesktop) && !userDesktop.Equals(dDesktop, StringComparison.OrdinalIgnoreCase)) {
                        CreateShortcut(Path.Combine(userDesktop, "pico rec.lnk"), targetExe, targetIco);
                    }
                }

                // میانبر منوی استارت
                if (chkStartMenu.Checked) {
                    string startMenuDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "pico rec");
                    if (!Directory.Exists(startMenuDir)) Directory.CreateDirectory(startMenuDir);
                    CreateShortcut(Path.Combine(startMenuDir, "pico rec.lnk"), targetExe, targetIco);
                }

                prgInstall.Value = 100;
                lblStatus.Text = isUpdateMode ? "به‌روزرسانی با موفقیت جایگزین شد! سرور ما: play.picomine.com" : "نصب با موفقیت کامل شد! سرور ما: play.picomine.com";
                Application.DoEvents();

                if (chkLaunch.Checked && File.Exists(targetExe)) {
                    System.Diagnostics.Process.Start(targetExe);
                }

                string msg = isUpdateMode
                    ? "نسخه جدید برنامه pico rec با موفقیت جایگزین نسخه قبلی شد!\n\n" +
                      "✅ فایل‌ها در همان مسیر قبلی آپدیت شدند و نسخه تکراری ساخته نشد.\n\n" +
                      "💬 همینطوری ساختم!\n" +
                      "🌐 خواستی به سرور play.picomine.com سر بزن!"
                    : "برنامه pico rec با موفقیت روی سیستم شما نصب شد!\n\n" +
                      "💬 همینطوری ساختم!\n" +
                      "🌐 خواستی به سرور play.picomine.com سر بزن!\n\n" +
                      "میانبر برنامه روی دسکتاپ شما قرار گرفت.";

                MessageBox.Show(
                    msg,
                    isUpdateMode ? "به‌روزرسانی موفق - pico rec" : "نصب موفق - pico rec",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information
                );

                this.Close();
            } catch (Exception ex) {
                lblStatus.Text = "خطا در عملیات: " + ex.Message;
                lblStatus.ForeColor = Color.FromArgb(239, 68, 68);
                btnInstall.Enabled = true;
                btnCancel.Enabled = true;
                MessageBox.Show("خطا در هنگام نصب یا به‌روزرسانی برنامه:\n" + ex.Message, "خطا", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void CreateShortcut(string shortcutPath, string targetExePath, string iconPath) {
            try {
                Type shellType = Type.GetTypeFromProgID("WScript.Shell");
                if (shellType == null) return;
                dynamic shell = Activator.CreateInstance(shellType);
                dynamic shortcut = shell.CreateShortcut(shortcutPath);
                shortcut.TargetPath = targetExePath;
                shortcut.WorkingDirectory = Path.GetDirectoryName(targetExePath);
                shortcut.Description = "pico rec - استودیوی ساخت و ادیت ریسورس‌پک ماینکرفت | play.picomine.com";
                if (File.Exists(iconPath)) {
                    shortcut.IconLocation = iconPath + ",0";
                }
                shortcut.Save();
            } catch { }
        }
    }
}
