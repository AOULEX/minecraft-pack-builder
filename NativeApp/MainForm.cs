using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Windows.Forms;

namespace MinecraftPackStudio {
    public class BlockDef {
        public string Id { get; set; }
        public string Name { get; set; }
        public string FaName { get; set; }
        public string Category { get; set; }
        public bool IsItem { get; set; }
        public Dictionary<string, string> Faces { get; set; }

        public BlockDef(string id, string name, string faName, string category, Dictionary<string, string> faces, bool isItem = false) {
            Id = id;
            Name = name;
            FaName = faName;
            Category = category;
            Faces = faces;
            IsItem = isItem;
        }
    }

    public class MainForm : Form {
        // مسیر پویا و قابل تنظیم ریسورس‌پک‌ها برای هر سیستم
        private string phoenixPacksDir;
        private TextBox txtCurrentPacksDir;
        private Label lblExportDirInfo;

        // اطلاعات پک
        private TextBox txtPackName;
        private TextBox txtPackDesc;
        private ComboBox cmbVersion;
        private PictureBox picPackLogo;
        private Bitmap bmpPackLogo;
        private string loadedPackSourcePath = null;

        // کاتالوگ و بافت‌ها
        private List<BlockDef> blocksList = new List<BlockDef>();
        private Dictionary<string, Bitmap> textures = new Dictionary<string, Bitmap>();
        private HashSet<string> modifiedKeys = new HashSet<string>();
        private BlockDef activeBlock;
        private string activeFace = "all";

        // مسیردهی هوشمند، ذخیره تنظیمات و تشخیص خودکار پوشه ریسورس‌پک هر سیستم
        private string GetDefaultPacksDirectory() {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);

            // ۱. اولویت اول: فینیکس لانچر ۱.۸.۹ سیستم کاربر
            string phoenix189 = Path.Combine(appData, @"PhoenixLauncher\instances\Phoenix 1.8.9\minecraft\resourcepacks");
            if (Directory.Exists(phoenix189)) return phoenix189;

            // ۲. اولویت دوم: سایر اینستنس‌های فینیکس لانچر
            string phoenixBase = Path.Combine(appData, @"PhoenixLauncher\instances");
            if (Directory.Exists(phoenixBase)) {
                try {
                    foreach (var inst in Directory.GetDirectories(phoenixBase)) {
                        string p = Path.Combine(inst, @"minecraft\resourcepacks");
                        if (Directory.Exists(p)) return p;
                    }
                } catch { }
            }

            // ۳. اولویت سوم: ماینکرفت رسمی (.minecraft)
            string defaultMinecraft = Path.Combine(appData, @".minecraft\resourcepacks");
            if (Directory.Exists(defaultMinecraft)) return defaultMinecraft;

            // در صورت عدم وجود هیچ‌کدام، مسیر استاندارد ماینکرفت برمی‌گردد
            return defaultMinecraft;
        }

        private string GetSettingsFilePath() {
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "pico rec");
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            return Path.Combine(dir, "packs_path.txt");
        }

        private void LoadSavedPacksPath() {
            try {
                string file = GetSettingsFilePath();
                if (File.Exists(file)) {
                    string saved = File.ReadAllText(file, Encoding.UTF8).Trim();
                    if (!string.IsNullOrEmpty(saved)) {
                        phoenixPacksDir = saved;
                        return;
                    }
                }
            } catch { }
            phoenixPacksDir = GetDefaultPacksDirectory();
        }

        private void SavePacksPath(string path) {
            try {
                if (!string.IsNullOrEmpty(path)) {
                    phoenixPacksDir = path.Trim();
                    string file = GetSettingsFilePath();
                    File.WriteAllText(file, phoenixPacksDir, Encoding.UTF8);
                }
            } catch { }
        }

        private void ApplyNewPacksPath(string newPath) {
            if (string.IsNullOrEmpty(newPath)) return;
            newPath = newPath.Trim();
            try {
                if (!Directory.Exists(newPath)) {
                    DialogResult dr = MessageBox.Show(
                        "پوشه وارد شده وجود ندارد:\n" + newPath + "\n\nآیا مایلید این پوشه ایجاد شود؟",
                        "ایجاد پوشه ریسورس‌پک",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Question
                    );
                    if (dr == DialogResult.Yes) {
                        Directory.CreateDirectory(newPath);
                    } else {
                        return;
                    }
                }

                SavePacksPath(newPath);
                if (txtCurrentPacksDir != null) txtCurrentPacksDir.Text = phoenixPacksDir;
                LoadPhoenixPacksList();
                UpdateExportTabPaths();
                MessageBox.Show("مسیر ریسورس‌پک‌ها با موفقیت روی این سیستم تنظیم و ذخیره شد:\n" + phoenixPacksDir, "مسیر ذخیره شد ✔", MessageBoxButtons.OK, MessageBoxIcon.Information);
            } catch (Exception ex) {
                MessageBox.Show("خطا در تنظیم مسیر پوشه:\n" + ex.Message, "خطا", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OpenPacksFolderInExplorer() {
            try {
                if (!Directory.Exists(phoenixPacksDir)) Directory.CreateDirectory(phoenixPacksDir);
                System.Diagnostics.Process.Start("explorer.exe", phoenixPacksDir);
            } catch (Exception ex) {
                MessageBox.Show("خطا در باز کردن پوشه:\n" + ex.Message, "خطا", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void UpdateExportTabPaths() {
            if (lblExportDirInfo != null) {
                lblExportDirInfo.Text = "مسیر فعال ذخیره در این سیستم:\n" + phoenixPacksDir;
            }
        }

        // تب‌ها و شبکه بلاک‌ها
        private TabControl tabControl;
        private Panel pnlNavBar;
        private Button[] navButtons;
        private FlowLayoutPanel flowBlocksGrid;
        private FlowLayoutPanel flowPhoenixPacks;
        private FlowLayoutPanel flowCategories;
        private string currentFilterCategory = "all";
        private TextBox txtSearchBlocks;

        // صفحه‌بندی هوشمند کاتالوگ بلاک‌ها برای جلوگیری از مصرف حافظه و هندل در پک‌های حجیم ۳۲x
        private int currentBlockPage = 0;
        private const int BlocksPerPage = 48;
        private List<BlockDef> filteredBlocks = new List<BlockDef>();
        private Label lblPageInfo;
        private Button btnPrevPage;
        private Button btnNextPage;
        private Button btnFirstPage;
        private Button btnLastPage;

        // استودیو طراحی
        private PictureBox picPixelCanvas;
        private PictureBox pic3DCubePreview;
        private Bitmap currentEditingBitmap;
        private int editResolution = 16;
        private Color currentDrawColor = Color.FromArgb(16, 185, 129);
        private string currentTool = "pencil"; // pencil, eraser, picker, bucket, spray
        private int brushSize = 1;
        private bool isMouseDownOnCanvas = false;
        private Stack<Bitmap> undoStack = new Stack<Bitmap>();
        private FlowLayoutPanel flowPalette;
        private FlowLayoutPanel flowFaceButtons;
        private Label lblActiveStudioBlock;

        // ابزارهای عکس
        private Bitmap originalPhoto;
        private Bitmap convertedPhoto;
        private PictureBox picPhotoPreview;
        private TrackBar trkBrightness;
        private TrackBar trkContrast;
        private Label lblBrightnessVal;
        private Label lblContrastVal;
        private RadioButton rdo16;
        private RadioButton rdo32;

        // خروجی
        private Label lblSummaryCount;
        private Label lblSummaryName;
        private Label lblSummaryVer;
        private ListBox lstSummaryModified;

        [STAThread]
        public static void Main() {
            try {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.ThreadException += (s, e) => {
                    try {
                        File.AppendAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "crash.log"), DateTime.Now.ToString() + ": " + e.Exception.ToString() + "\n---\n");
                    } catch { }
                    MessageBox.Show("هشدار در پردازش عملیات:\n" + e.Exception.Message, "پیام سیستم", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                };
                AppDomain.CurrentDomain.UnhandledException += (s, e) => {
                    try {
                        File.AppendAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "crash.log"), DateTime.Now.ToString() + ": " + e.ExceptionObject.ToString() + "\n---\n");
                    } catch { }
                };
                Application.Run(new MainForm());
            } catch (Exception ex) {
                try {
                    File.AppendAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "crash.log"), DateTime.Now.ToString() + ": " + ex.ToString() + "\n---\n");
                } catch { }
                MessageBox.Show("خطا در اجرای برنامه:\n" + ex.Message, "خطا", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        public MainForm() {
            LoadSavedPacksPath();
            InitializeComponent();
            InitComprehensiveBlocksDatabase();
            GenerateDefaultTextures();
            GenerateDefaultLogo();
            PopulateBlocksUI();
            SelectBlock("grass_block");
            LoadPhoenixPacksList();
        }

        private void InitializeComponent() {
            this.Text = "pico rec v2.1 - استودیوی ساخت و ادیت ریسورس‌پک ماینکرفت | play.picomine.com";
            this.Size = new Size(1240, 840);
            this.MinimumSize = new Size(1060, 720);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.FromArgb(15, 20, 32);
            this.ForeColor = Color.White;
            this.RightToLeft = RightToLeft.Yes;
            this.RightToLeftLayout = false;
            this.Font = new Font("Tahoma", 9.5f, FontStyle.Regular);

            string iconPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "app.ico");
            if (File.Exists(iconPath)) {
                try { this.Icon = new Icon(iconPath); } catch { }
            }

            Panel pnlHeader = new Panel {
                Dock = DockStyle.Top,
                Height = 65,
                BackColor = Color.FromArgb(12, 16, 26),
                Padding = new Padding(20, 10, 20, 10)
            };

            Label lblTitle = new Label {
                Text = "⛏️ pico rec v2.1 (استودیوی ساخت و ادیت ریسورس‌پک ماینکرفت)",
                Font = new Font("Tahoma", 12f, FontStyle.Bold),
                ForeColor = Color.FromArgb(16, 185, 129),
                AutoSize = true,
                Location = new Point(15, 8)
            };

            Label lblSubtitle = new Label {
                Text = "لود خودکار تمام بافت‌های هر ریسورس‌پک • ۱۶ رنگ پشم، شیشه و سفال • ابزارهای پیشرفته طراحی • سرور ما: play.picomine.com",
                Font = new Font("Tahoma", 8.5f),
                ForeColor = Color.FromArgb(148, 163, 184),
                AutoSize = true,
                Location = new Point(15, 35)
            };

            Button btnOpenPhoenixDir = new Button {
                Text = "📂 پوشه ریسورس‌پک‌ها",
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(1040, 14),
                Size = new Size(170, 36),
                BackColor = Color.FromArgb(30, 41, 59),
                ForeColor = Color.FromArgb(6, 182, 212),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Tahoma", 8.5f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnOpenPhoenixDir.Click += (s, e) => {
                OpenPacksFolderInExplorer();
            };

            pnlHeader.Controls.AddRange(new Control[] { lblTitle, lblSubtitle, btnOpenPhoenixDir });

            // نوار ناوبری دکمه‌های تب مدرن (حل قطعی باگ ناپدید شدن تب‌ها)
            pnlNavBar = new Panel {
                Dock = DockStyle.Top,
                Height = 48,
                BackColor = Color.FromArgb(20, 27, 43),
                Padding = new Padding(10, 4, 10, 4)
            };

            // نوار پایینی دائمی نمایش سرور (با قابلیت انتخاب و کپی متن)
            Panel pnlFooter = new Panel {
                Dock = DockStyle.Bottom,
                Height = 44,
                BackColor = Color.FromArgb(10, 14, 24),
                Padding = new Padding(15, 6, 15, 6)
            };

            Label lblServerFooter = new Label {
                Text = "🌐 سرور ماینکرفت ما:",
                Font = new Font("Tahoma", 10f, FontStyle.Bold),
                ForeColor = Color.FromArgb(52, 211, 153),
                AutoSize = true,
                Location = new Point(15, 11)
            };

            TextBox txtServerSelectable = new TextBox {
                Text = "play.picomine.com",
                ReadOnly = true,
                BorderStyle = BorderStyle.None,
                BackColor = Color.FromArgb(10, 14, 24),
                ForeColor = Color.FromArgb(250, 204, 21),
                Font = new Font("Consolas", 11.5f, FontStyle.Bold),
                Location = new Point(160, 11),
                Width = 170,
                Cursor = Cursors.IBeam
            };

            Button btnCopyServer = new Button {
                Text = "📋 کپی آدرس سرور",
                Font = new Font("Tahoma", 8.5f, FontStyle.Bold),
                BackColor = Color.FromArgb(30, 41, 59),
                ForeColor = Color.FromArgb(6, 182, 212),
                FlatStyle = FlatStyle.Flat,
                Size = new Size(130, 28),
                Location = new Point(340, 7),
                Cursor = Cursors.Hand
            };
            btnCopyServer.Click += (s, e) => {
                Clipboard.SetText("play.picomine.com");
                MessageBox.Show("آدرس سرور play.picomine.com در کلیپ‌بورد کپی شد!\nمی‌توانید در ماینکرفت در قسمت Multiplayer > Direct Connect یا Add Server وارد کنید.", "کپی شد", MessageBoxButtons.OK, MessageBoxIcon.Information);
            };

            Label lblAppBrand = new Label {
                Text = "⚡ pico rec v2.2 • سرور: play.picomine.com",
                Font = new Font("Tahoma", 9f),
                ForeColor = Color.FromArgb(148, 163, 184),
                AutoSize = true,
                Location = new Point(850, 12)
            };

            pnlFooter.Controls.AddRange(new Control[] { lblServerFooter, txtServerSelectable, btnCopyServer, lblAppBrand });

            tabControl = new TabControl {
                Dock = DockStyle.Fill,
                Font = new Font("Tahoma", 9.5f),
                Appearance = TabAppearance.FlatButtons,
                ItemSize = new Size(0, 1),
                SizeMode = TabSizeMode.Fixed
            };
            tabControl.SelectedIndexChanged += (s, e) => {
                UpdateNavButtonHighlights();
            };

            TabPage tabPhoenix = new TabPage(" 📂 پک‌های فینیکس لانچر (ادیت پک) ");
            TabPage tabStudio = new TabPage(" 🎨 استودیوی طراحی و عکس بلاک ");
            TabPage tabBlocks = new TabPage(" 🧱 کاتالوگ تمام بلاک‌ها و بافت‌ها ");
            TabPage tabInfo = new TabPage(" 🏷️ مشخصات و لوگوی پک ");
            TabPage tabExport = new TabPage(" 📦 خروجی و ذخیره در بازی ");
            TabPage tabAbout = new TabPage(" ℹ️ درباره ما (About Us) ");

            Color tabBg = Color.FromArgb(18, 24, 38);
            tabPhoenix.BackColor = tabBg;
            tabStudio.BackColor = tabBg;
            tabBlocks.BackColor = tabBg;
            tabInfo.BackColor = tabBg;
            tabExport.BackColor = tabBg;
            tabAbout.BackColor = tabBg;

            BuildTabPhoenix(tabPhoenix);
            BuildTabStudio(tabStudio);
            BuildTabBlocks(tabBlocks);
            BuildTabInfo(tabInfo);
            BuildTabExport(tabExport);
            BuildTabAbout(tabAbout);

            tabControl.TabPages.Add(tabPhoenix);
            tabControl.TabPages.Add(tabStudio);
            tabControl.TabPages.Add(tabBlocks);
            tabControl.TabPages.Add(tabInfo);
            tabControl.TabPages.Add(tabExport);
            tabControl.TabPages.Add(tabAbout);

            BuildNavigationBar(pnlNavBar);

            this.Controls.Add(tabControl);
            this.Controls.Add(pnlFooter);
            this.Controls.Add(pnlNavBar);
            this.Controls.Add(pnlHeader);
        }

        private void BuildNavigationBar(Panel pnlNav) {
            pnlNav.Controls.Clear();
            string[] titles = new string[] {
                "📂 پک‌های فینیکس (ادیت)",
                "🎨 استودیوی طراحی",
                "🧱 کاتالوگ تمام بافت‌ها",
                "🏷️ مشخصات و لوگو",
                "📦 ذخیره و خروجی",
                "ℹ️ درباره ما"
            };

            navButtons = new Button[titles.Length];
            FlowLayoutPanel flow = new FlowLayoutPanel {
                Dock = DockStyle.Fill,
                WrapContents = false,
                AutoScroll = false,
                Padding = new Padding(5, 3, 5, 3),
                RightToLeft = RightToLeft.Yes
            };

            for (int i = 0; i < titles.Length; i++) {
                int index = i;
                Button btn = new Button {
                    Text = titles[i],
                    Size = new Size(185, 38),
                    Font = new Font("Tahoma", 9.5f, FontStyle.Bold),
                    FlatStyle = FlatStyle.Flat,
                    Margin = new Padding(4, 2, 4, 2),
                    Cursor = Cursors.Hand,
                    Tag = index
                };
                btn.FlatAppearance.BorderSize = 0;
                btn.Click += (s, e) => {
                    tabControl.SelectedIndex = index;
                };
                navButtons[i] = btn;
                flow.Controls.Add(btn);
            }

            pnlNav.Controls.Add(flow);
            UpdateNavButtonHighlights();
        }

        private void UpdateNavButtonHighlights() {
            if (navButtons == null || tabControl == null) return;
            int current = tabControl.SelectedIndex;
            for (int i = 0; i < navButtons.Length; i++) {
                if (i == current) {
                    navButtons[i].BackColor = Color.FromArgb(16, 185, 129); // سبز زمردی درخشان
                    navButtons[i].ForeColor = Color.Black;
                } else {
                    navButtons[i].BackColor = Color.FromArgb(30, 41, 59); // تیره استاندارد
                    navButtons[i].ForeColor = Color.White;
                }
            }
        }

        // ========================================================
        // تب ۱: لود خودکار ۱۰۰٪ تمام بافت‌های هر ریسورس‌پک
        // ========================================================
        private void BuildTabPhoenix(TabPage tab) {
            Panel pnlTop = new Panel {
                Dock = DockStyle.Top,
                Height = 135,
                Padding = new Padding(15, 8, 15, 8),
                BackColor = Color.FromArgb(12, 16, 26)
            };

            // سطر اول: راهنما و دکمه‌های انتخاب سریع لانچرها
            FlowLayoutPanel flowRow1 = new FlowLayoutPanel {
                Dock = DockStyle.Top,
                Height = 36,
                WrapContents = false,
                BackColor = Color.Transparent,
                RightToLeft = RightToLeft.Yes
            };

            Label lblInfo = new Label {
                Text = "📁 پوشه ریسورس‌پک‌ها (انتخاب سریع یا پوشه دلخواه):",
                Font = new Font("Tahoma", 9f, FontStyle.Bold),
                ForeColor = Color.FromArgb(6, 182, 212),
                AutoSize = true,
                Margin = new Padding(0, 7, 10, 0)
            };

            Button btnPresetPhoenix = new Button {
                Text = "🎮 فینیکس لانچر 1.8.9",
                Size = new Size(160, 28),
                BackColor = Color.FromArgb(30, 41, 59),
                ForeColor = Color.White,
                Font = new Font("Tahoma", 8f, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Margin = new Padding(3, 1, 3, 1)
            };
            btnPresetPhoenix.FlatAppearance.BorderSize = 0;
            btnPresetPhoenix.Click += (s, e) => {
                string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                string p = Path.Combine(appData, @"PhoenixLauncher\instances\Phoenix 1.8.9\minecraft\resourcepacks");
                ApplyNewPacksPath(p);
            };

            Button btnPresetDefault = new Button {
                Text = "⛏️ ماینکرفت اصلی (.minecraft)",
                Size = new Size(190, 28),
                BackColor = Color.FromArgb(30, 41, 59),
                ForeColor = Color.White,
                Font = new Font("Tahoma", 8f, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Margin = new Padding(3, 1, 3, 1)
            };
            btnPresetDefault.FlatAppearance.BorderSize = 0;
            btnPresetDefault.Click += (s, e) => {
                string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                string p = Path.Combine(appData, @".minecraft\resourcepacks");
                ApplyNewPacksPath(p);
            };

            Button btnBrowseDir = new Button {
                Text = "📂 انتخاب پوشه دلخواه...",
                Size = new Size(160, 28),
                BackColor = Color.FromArgb(30, 41, 59),
                ForeColor = Color.FromArgb(52, 211, 153),
                Font = new Font("Tahoma", 8f, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Margin = new Padding(3, 1, 3, 1)
            };
            btnBrowseDir.FlatAppearance.BorderSize = 0;
            btnBrowseDir.Click += (s, e) => {
                using (FolderBrowserDialog fbd = new FolderBrowserDialog {
                    Description = "پوشه resourcepacks ماینکرفت یا لانچر خود را انتخاب کنید:",
                    SelectedPath = Directory.Exists(phoenixPacksDir) ? phoenixPacksDir : Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData)
                }) {
                    if (fbd.ShowDialog() == DialogResult.OK) {
                        ApplyNewPacksPath(fbd.SelectedPath);
                    }
                }
            };

            flowRow1.Controls.AddRange(new Control[] { lblInfo, btnPresetPhoenix, btnPresetDefault, btnBrowseDir });

            // سطر دوم: فیلد متنی مسیر (قابل ویرایش و پیست کردن) + دکمه‌های ذخیره و بازکردن
            FlowLayoutPanel flowRow2 = new FlowLayoutPanel {
                Dock = DockStyle.Top,
                Height = 42,
                WrapContents = false,
                BackColor = Color.Transparent,
                RightToLeft = RightToLeft.Yes,
                Padding = new Padding(0, 4, 0, 4)
            };

            txtCurrentPacksDir = new TextBox {
                Text = phoenixPacksDir,
                ReadOnly = false,
                BackColor = Color.FromArgb(20, 27, 43),
                ForeColor = Color.FromArgb(250, 204, 21),
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Consolas", 9f),
                Width = 560,
                Margin = new Padding(0, 4, 10, 0)
            };
            txtCurrentPacksDir.KeyDown += (s, e) => {
                if (e.KeyCode == Keys.Enter) {
                    e.SuppressKeyPress = true;
                    ApplyNewPacksPath(txtCurrentPacksDir.Text);
                }
            };

            Button btnSavePath = new Button {
                Text = "💾 ثبت و ذخیره مسیر",
                Size = new Size(140, 28),
                BackColor = Color.FromArgb(16, 185, 129),
                ForeColor = Color.Black,
                Font = new Font("Tahoma", 8f, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Margin = new Padding(3, 2, 3, 2)
            };
            btnSavePath.FlatAppearance.BorderSize = 0;
            btnSavePath.Click += (s, e) => {
                ApplyNewPacksPath(txtCurrentPacksDir.Text);
            };

            Button btnOpenInWin = new Button {
                Text = "↗️ باز کردن در ویندوز",
                Size = new Size(150, 28),
                BackColor = Color.FromArgb(30, 41, 59),
                ForeColor = Color.White,
                Font = new Font("Tahoma", 8f),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Margin = new Padding(3, 2, 3, 2)
            };
            btnOpenInWin.FlatAppearance.BorderSize = 0;
            btnOpenInWin.Click += (s, e) => {
                OpenPacksFolderInExplorer();
            };

            flowRow2.Controls.AddRange(new Control[] { txtCurrentPacksDir, btnSavePath, btnOpenInWin });

            // سطر سوم: عملیات افزودن پک آماده و رفرش
            FlowLayoutPanel flowRow3 = new FlowLayoutPanel {
                Dock = DockStyle.Top,
                Height = 44,
                WrapContents = false,
                BackColor = Color.Transparent,
                RightToLeft = RightToLeft.Yes,
                Padding = new Padding(0, 4, 0, 4)
            };

            Button btnAddReadyZip = new Button {
                Text = "➕ افزودن پک آماده (ZIP)...",
                Size = new Size(190, 32),
                BackColor = Color.FromArgb(30, 41, 59),
                ForeColor = Color.FromArgb(6, 182, 212),
                Font = new Font("Tahoma", 8.5f, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Margin = new Padding(3, 1, 3, 1)
            };
            btnAddReadyZip.FlatAppearance.BorderSize = 0;
            btnAddReadyZip.Click += (s, e) => { AddReadyMadePackZip(); };

            Button btnAddReadyFolder = new Button {
                Text = "📁 افزودن پوشه پک...",
                Size = new Size(160, 32),
                BackColor = Color.FromArgb(30, 41, 59),
                ForeColor = Color.FromArgb(6, 182, 212),
                Font = new Font("Tahoma", 8.5f, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Margin = new Padding(3, 1, 3, 1)
            };
            btnAddReadyFolder.FlatAppearance.BorderSize = 0;
            btnAddReadyFolder.Click += (s, e) => { AddReadyMadePackFolder(); };

            Button btnRefresh = new Button {
                Text = "🔄 رفرش لیست",
                Size = new Size(110, 32),
                BackColor = Color.FromArgb(30, 41, 59),
                ForeColor = Color.White,
                Font = new Font("Tahoma", 8.5f),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Margin = new Padding(3, 1, 3, 1)
            };
            btnRefresh.FlatAppearance.BorderSize = 0;
            btnRefresh.Click += (s, e) => { LoadPhoenixPacksList(); };

            flowRow3.Controls.AddRange(new Control[] { btnAddReadyZip, btnAddReadyFolder, btnRefresh });

            pnlTop.Controls.Add(flowRow3);
            pnlTop.Controls.Add(flowRow2);
            pnlTop.Controls.Add(flowRow1);

            flowPhoenixPacks = new FlowLayoutPanel {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                Padding = new Padding(20),
                BackColor = Color.FromArgb(15, 21, 35)
            };

            tab.Controls.Add(flowPhoenixPacks);
            tab.Controls.Add(pnlTop);
        }

        private void AddReadyMadePackZip() {
            using (OpenFileDialog ofd = new OpenFileDialog {
                Filter = "Minecraft Resource Pack (*.zip)|*.zip",
                Title = "انتخاب فایل ZIP ریسورس‌پک آماده"
            }) {
                if (ofd.ShowDialog() == DialogResult.OK) {
                    try {
                        if (!Directory.Exists(phoenixPacksDir)) Directory.CreateDirectory(phoenixPacksDir);
                        string fileName = Path.GetFileName(ofd.FileName);
                        string destPath = Path.Combine(phoenixPacksDir, fileName);
                        if (!ofd.FileName.Equals(destPath, StringComparison.OrdinalIgnoreCase)) {
                            File.Copy(ofd.FileName, destPath, true);
                        }
                        LoadPhoenixPacksList();
                        ImportAndEditExistingPack(new FileInfo(destPath));
                    } catch (Exception ex) {
                        MessageBox.Show("خطا در افزودن پک آماده:\n" + ex.Message, "خطا", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void AddReadyMadePackFolder() {
            using (FolderBrowserDialog fbd = new FolderBrowserDialog {
                Description = "پوشه ریسورس‌پک آماده را انتخاب کنید:"
            }) {
                if (fbd.ShowDialog() == DialogResult.OK) {
                    try {
                        if (!Directory.Exists(phoenixPacksDir)) Directory.CreateDirectory(phoenixPacksDir);
                        DirectoryInfo sourceDi = new DirectoryInfo(fbd.SelectedPath);
                        string destDir = Path.Combine(phoenixPacksDir, sourceDi.Name);
                        if (!sourceDi.FullName.Equals(destDir, StringComparison.OrdinalIgnoreCase)) {
                            CopyDirectory(sourceDi.FullName, destDir);
                        }
                        LoadPhoenixPacksList();
                        ImportAndEditExistingPack(new DirectoryInfo(destDir));
                    } catch (Exception ex) {
                        MessageBox.Show("خطا در افزودن پوشه پک:\n" + ex.Message, "خطا", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void CopyDirectory(string sourceDir, string targetDir) {
            if (!Directory.Exists(targetDir)) Directory.CreateDirectory(targetDir);
            foreach (string file in Directory.GetFiles(sourceDir)) {
                string dest = Path.Combine(targetDir, Path.GetFileName(file));
                File.Copy(file, dest, true);
            }
            foreach (string sub in Directory.GetDirectories(sourceDir)) {
                string dest = Path.Combine(targetDir, Path.GetFileName(sub));
                CopyDirectory(sub, dest);
            }
        }

        private string CleanMinecraftCodes(string raw) {
            if (string.IsNullOrEmpty(raw)) return "";
            string res = System.Text.RegularExpressions.Regex.Replace(raw, @"§[0-9a-fk-orA-FK-OR]", "");
            return res.Trim();
        }

        private void LoadPhoenixPacksList() {
            flowPhoenixPacks.Controls.Clear();
            if (!Directory.Exists(phoenixPacksDir)) {
                Label lblEmpty = new Label {
                    Text = "پوشه ریسورس‌پک‌ها در این سیستم یافت نشد:\n" + phoenixPacksDir + "\n\n" +
                           "راهنمایی:\n" +
                           "• اگر ماینکرفت یا فینیکس لانچر را نصب دارید، از دکمه‌های «🎮 فینیکس لانچر» یا «⛏️ ماینکرفت اصلی» در بالای صفحه استفاده کنید.\n" +
                           "• یا دکمه «📂 انتخاب پوشه دلخواه» را بزنید و پوشه resourcepacks بازی خود را انتخاب کنید.\n" +
                           "• یا مسیر دلخواه خود را در کادر متنی بالا پیست کرده و دکمه «💾 ثبت و ذخیره مسیر» را بزنید.",
                    AutoSize = true,
                    ForeColor = Color.FromArgb(239, 68, 68),
                    Font = new Font("Tahoma", 9.5f),
                    Margin = new Padding(15)
                };
                flowPhoenixPacks.Controls.Add(lblEmpty);
                return;
            }

            DirectoryInfo dir = new DirectoryInfo(phoenixPacksDir);
            var entries = new List<FileSystemInfo>();
            entries.AddRange(dir.GetDirectories());
            entries.AddRange(dir.GetFiles("*.zip"));

            if (entries.Count == 0) {
                Label lblEmpty = new Label {
                    Text = "هیچ ریسورس‌پکی در این پوشه یافت نشد!\n" +
                           "مسیر پوشه فعال: " + phoenixPacksDir + "\n\n" +
                           "• با دکمه «➕ افزودن پک آماده» می‌توانید فایل ZIP یا پوشه پک اضافه کنید.\n" +
                           "• یا با دکمه‌های بالا مسیر پوشه ماینکرفت سیستم خود را تغییر دهید.",
                    AutoSize = true,
                    ForeColor = Color.FromArgb(203, 213, 225),
                    Font = new Font("Tahoma", 10f),
                    Margin = new Padding(15)
                };
                flowPhoenixPacks.Controls.Add(lblEmpty);
                return;
            }

            foreach (var item in entries) {
                Panel card = new Panel {
                    Size = new Size(275, 120),
                    BackColor = Color.FromArgb(25, 33, 50),
                    Margin = new Padding(8),
                    BorderStyle = BorderStyle.FixedSingle,
                    Cursor = Cursors.Hand
                };

                PictureBox picLogo = new PictureBox {
                    Location = new Point(10, 12),
                    Size = new Size(64, 64),
                    SizeMode = PictureBoxSizeMode.StretchImage,
                    BorderStyle = BorderStyle.FixedSingle,
                    BackColor = Color.Black,
                    Cursor = Cursors.Hand
                };

                Bitmap logo = ExtractPackIcon(item);
                if (logo != null) picLogo.Image = logo;
                else picLogo.Image = bmpPackLogo;

                string cleanName = CleanMinecraftCodes(item.Name);
                if (string.IsNullOrEmpty(cleanName)) cleanName = item.Name;

                Label lblName = new Label {
                    Text = cleanName,
                    Location = new Point(85, 10),
                    Size = new Size(175, 36),
                    ForeColor = Color.White,
                    Font = new Font("Tahoma", 8.5f, FontStyle.Bold),
                    Cursor = Cursors.Hand
                };

                FileInfo fiItem = item as FileInfo;
                string sizeText = (fiItem != null) ? ((fiItem.Length / 1024 / 1024.0).ToString("0.0") + " MB") : "پوشه (Unpacked)";
                Label lblSize = new Label {
                    Text = sizeText,
                    Location = new Point(85, 50),
                    Size = new Size(175, 18),
                    ForeColor = Color.FromArgb(148, 163, 184),
                    Font = new Font("Tahoma", 7.5f),
                    Cursor = Cursors.Hand
                };

                Button btnEditThis = new Button {
                    Text = "✏️ ادیت این پک",
                    Location = new Point(85, 74),
                    Size = new Size(175, 34),
                    BackColor = Color.FromArgb(16, 185, 129),
                    ForeColor = Color.Black,
                    Font = new Font("Tahoma", 8.5f, FontStyle.Bold),
                    FlatStyle = FlatStyle.Flat,
                    Cursor = Cursors.Hand
                };

                FileSystemInfo capturedItem = item;
                EventHandler loadHandler = (s, e) => {
                    ImportAndEditExistingPack(capturedItem);
                };

                card.Click += loadHandler;
                picLogo.Click += loadHandler;
                lblName.Click += loadHandler;
                lblSize.Click += loadHandler;
                btnEditThis.Click += loadHandler;

                card.Controls.AddRange(new Control[] { picLogo, lblName, lblSize, btnEditThis });
                flowPhoenixPacks.Controls.Add(card);
            }
        }

        private Bitmap ExtractPackIcon(FileSystemInfo item) {
            try {
                FileInfo fi = item as FileInfo;
                DirectoryInfo di = item as DirectoryInfo;

                if (fi != null && fi.Extension.ToLowerInvariant() == ".zip") {
                    using (ZipArchive zip = ZipFile.OpenRead(fi.FullName)) {
                        ZipArchiveEntry entry = zip.GetEntry("pack.png");
                        if (entry != null) {
                            using (Stream s = entry.Open()) {
                                using (MemoryStream ms = new MemoryStream()) {
                                    s.CopyTo(ms);
                                    ms.Position = 0;
                                    using (Bitmap raw = new Bitmap(ms)) {
                                        return new Bitmap(raw);
                                    }
                                }
                            }
                        }
                    }
                } else if (di != null) {
                    string logoPath = Path.Combine(di.FullName, "pack.png");
                    if (File.Exists(logoPath)) {
                        using (Bitmap raw = new Bitmap(logoPath)) {
                            return new Bitmap(raw);
                        }
                    }
                }
            } catch { }
            return null;
        }

        // استخراج ۱۰۰٪ تمام بافت‌های هر ریسورس‌پک (با پشتیبانی کامل از پک‌های ۳۲x و ۶۴x بدون کرش)
        private void ImportAndEditExistingPack(FileSystemInfo item) {
            try {
                int countLoaded = 0;
                string cleanPackName = Path.GetFileNameWithoutExtension(item.Name);
                txtPackName.Text = cleanPackName;
                loadedPackSourcePath = item.FullName;

                // تنظیم نسخه روی 1.8.x
                for (int i = 0; i < cmbVersion.Items.Count; i++) {
                    if (cmbVersion.Items[i].ToString().Contains("1.8.x")) {
                        cmbVersion.SelectedIndex = i;
                        break;
                    }
                }

                // استخراج لوگو
                Bitmap logo = ExtractPackIcon(item);
                if (logo != null) {
                    if (bmpPackLogo != null) bmpPackLogo.Dispose();
                    bmpPackLogo = new Bitmap(logo);
                    picPackLogo.Image = bmpPackLogo;
                }

                FileInfo fi = item as FileInfo;
                DirectoryInfo di = item as DirectoryInfo;

                if (fi != null && fi.Extension.ToLowerInvariant() == ".zip") {
                    using (ZipArchive zip = ZipFile.OpenRead(fi.FullName)) {
                        ZipArchiveEntry meta = zip.GetEntry("pack.mcmeta");
                        if (meta != null) {
                            using (StreamReader sr = new StreamReader(meta.Open(), Encoding.UTF8)) {
                                txtPackDesc.Text = sr.ReadToEnd();
                            }
                        }

                        // خواندن تمام بافت‌ها از تمام پوشه‌ها (blocks, items, block, item)
                        foreach (ZipArchiveEntry entry in zip.Entries) {
                            string fn = entry.FullName.ToLowerInvariant().Replace('\\', '/');
                            if (!fn.EndsWith(".png")) continue;

                            bool isBlock = fn.Contains("/blocks/") || fn.Contains("/block/");
                            bool isItem = fn.Contains("/items/") || fn.Contains("/item/");
                            if (!isBlock && !isItem) continue;

                            string key = Path.GetFileNameWithoutExtension(entry.Name);
                            if (string.IsNullOrEmpty(key)) continue;

                            try {
                                using (Stream s = entry.Open()) {
                                    using (MemoryStream ms = new MemoryStream()) {
                                        s.CopyTo(ms);
                                        ms.Position = 0;
                                        using (Bitmap raw = new Bitmap(ms)) {
                                            Bitmap cropped;
                                            if (raw.Height > raw.Width) {
                                                cropped = new Bitmap(raw.Width, raw.Width, PixelFormat.Format32bppArgb);
                                                using (Graphics g = Graphics.FromImage(cropped)) {
                                                    g.InterpolationMode = InterpolationMode.NearestNeighbor;
                                                    g.PixelOffsetMode = PixelOffsetMode.Half;
                                                    g.DrawImage(raw, new Rectangle(0, 0, raw.Width, raw.Width), new Rectangle(0, 0, raw.Width, raw.Width), GraphicsUnit.Pixel);
                                                }
                                            } else {
                                                cropped = new Bitmap(raw);
                                            }

                                            if (textures.ContainsKey(key)) {
                                                textures[key].Dispose();
                                            }
                                            textures[key] = cropped;
                                            modifiedKeys.Add(key);
                                            EnsureBlockDefExists(key, isItem);
                                            countLoaded++;
                                        }
                                    }
                                }
                            } catch { }
                        }
                    }
                } else if (di != null) {
                    string metaPath = Path.Combine(di.FullName, "pack.mcmeta");
                    if (File.Exists(metaPath)) {
                        txtPackDesc.Text = File.ReadAllText(metaPath, Encoding.UTF8);
                    }

                    string texDir = Path.Combine(di.FullName, "assets", "minecraft", "textures");
                    if (Directory.Exists(texDir)) {
                        string[] files = Directory.GetFiles(texDir, "*.png", SearchOption.AllDirectories);
                        foreach (string f in files) {
                            string lower = f.ToLowerInvariant().Replace('\\', '/');
                            bool isBlock = lower.Contains("/blocks/") || lower.Contains("/block/");
                            bool isItem = lower.Contains("/items/") || lower.Contains("/item/");
                            if (!isBlock && !isItem) continue;

                            string key = Path.GetFileNameWithoutExtension(f);
                            if (string.IsNullOrEmpty(key)) continue;

                            try {
                                using (Bitmap raw = new Bitmap(f)) {
                                    Bitmap cropped;
                                    if (raw.Height > raw.Width) {
                                        cropped = new Bitmap(raw.Width, raw.Width, PixelFormat.Format32bppArgb);
                                        using (Graphics g = Graphics.FromImage(cropped)) {
                                            g.InterpolationMode = InterpolationMode.NearestNeighbor;
                                            g.PixelOffsetMode = PixelOffsetMode.Half;
                                            g.DrawImage(raw, new Rectangle(0, 0, raw.Width, raw.Width), new Rectangle(0, 0, raw.Width, raw.Width), GraphicsUnit.Pixel);
                                        }
                                    } else {
                                        cropped = new Bitmap(raw);
                                    }

                                    if (textures.ContainsKey(key)) {
                                        textures[key].Dispose();
                                    }
                                    textures[key] = cropped;
                                    modifiedKeys.Add(key);
                                    EnsureBlockDefExists(key, isItem);
                                    countLoaded++;
                                }
                            } catch { }
                        }
                    }
                }

                // به‌روزرسانی دسته‌بندی‌ها و گرید بافت‌ها
                UpdateCategoriesUI();
                PopulateBlocksUI();
                SelectBlock(blocksList[0].Id);
                tabControl.SelectedIndex = 1; // هدایت به استودیو

                MessageBox.Show(
                    "پک «" + item.Name + "» با موفقیت لود شد!\n" +
                    "تعداد " + countLoaded + " بافت واقعی از این پک در استودیو بارگذاری شد.\n\n" +
                    "اکنون تمام بافت‌های این پک در کاتالوگ و استودیو قابل مشاهده، ادیت و نقاشی هستند!",
                    "لود ۱۰۰٪ بافت‌های پک 🎉",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information
                );
            } catch (Exception ex) {
                MessageBox.Show("خطا در بارگذاری پک: " + ex.Message, "خطا", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void EnsureBlockDefExists(string key, bool isItem) {
            bool exists = false;
            foreach (var b in blocksList) {
                if (b.Faces.ContainsValue(key) || b.Id == key) {
                    exists = true;
                    break;
                }
            }

            if (!exists) {
                string faName = FormatTextureName(key);
                string cat = isItem ? "آیتم‌های پک لودشده" : "بلاک‌های پک لودشده";
                BlockDef nb = new BlockDef(key, key, faName, cat, new Dictionary<string, string> { { "all", key } }, isItem);
                blocksList.Add(nb);
            }
        }

        private string FormatTextureName(string key) {
            string name = key.Replace('_', ' ');
            if (key.Contains("wool")) return "پشم " + name;
            if (key.Contains("sword")) return "شمشیر " + name;
            if (key.Contains("ore")) return "سنگ معدن " + name;
            if (key.Contains("glass")) return "شیشه " + name;
            if (key.Contains("clay")) return "سفال " + name;
            return name;
        }

        // ========================================================
        // تب ۲: استودیو طراحی ساده، سریع با فیلترها و پیش‌نمایش ۳D
        // ========================================================
        private void BuildTabStudio(TabPage tab) {
            Panel pnlStudioTop = new Panel {
                Dock = DockStyle.Top,
                Height = 65,
                BackColor = Color.FromArgb(12, 16, 26),
                Padding = new Padding(15, 8, 15, 8)
            };

            lblActiveStudioBlock = new Label {
                Text = "بلاک فعال: بلاک چمن (grass_block)",
                Font = new Font("Tahoma", 10.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(16, 185, 129),
                Location = new Point(15, 12),
                AutoSize = true
            };

            Label lblFacePrompt = new Label {
                Text = "وجه در حال ویرایش:",
                Font = new Font("Tahoma", 8.5f),
                ForeColor = Color.FromArgb(148, 163, 184),
                Location = new Point(15, 36),
                AutoSize = true
            };

            flowFaceButtons = new FlowLayoutPanel {
                Location = new Point(140, 26),
                Size = new Size(580, 32),
                BackColor = Color.Transparent
            };

            Button btnSwitchBlock = new Button {
                Text = "🧱 انتخاب بلاک دیگر...",
                Location = new Point(900, 14),
                Size = new Size(170, 36),
                BackColor = Color.FromArgb(30, 41, 59),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Tahoma", 8.5f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnSwitchBlock.Click += (s, e) => { tabControl.SelectedIndex = 2; };

            pnlStudioTop.Controls.AddRange(new Control[] { lblActiveStudioBlock, lblFacePrompt, flowFaceButtons, btnSwitchBlock });

            TableLayoutPanel mainGrid = new TableLayoutPanel {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 1,
                Padding = new Padding(15)
            };
            mainGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 270f));
            mainGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55f));
            mainGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45f));

            // ستون ۱: ابزارها و فیلترهای تک‌کلیکی
            Panel pnlToolsCol = new Panel {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(14, 19, 31),
                Padding = new Padding(12),
                AutoScroll = true
            };

            Label lblToolsHead = new Label { Text = "🖌️ ابزارهای نقاشی:", Font = new Font("Tahoma", 9.5f, FontStyle.Bold), ForeColor = Color.FromArgb(16, 185, 129), Location = new Point(5, 5), AutoSize = true };

            FlowLayoutPanel flowTools = new FlowLayoutPanel { Location = new Point(5, 28), Size = new Size(240, 75) };
            Button btnPencil = CreateModernToolBtn("✏️ مداد", "pencil");
            Button btnEraser = CreateModernToolBtn("🧹 پاک‌کن", "eraser");
            Button btnBucket = CreateModernToolBtn("🪣 سطل رنگ", "bucket");
            Button btnPicker = CreateModernToolBtn("🧪 قطره‌چکان", "picker");
            Button btnSpray = CreateModernToolBtn("✨ اسپری نویز", "spray");
            flowTools.Controls.AddRange(new Control[] { btnPencil, btnEraser, btnBucket, btnPicker, btnSpray });

            Label lblSize = new Label { Text = "ضخامت قلم:", ForeColor = Color.FromArgb(148, 163, 184), Location = new Point(5, 110), AutoSize = true, Font = new Font("Tahoma", 8f) };
            FlowLayoutPanel flowSizes = new FlowLayoutPanel { Location = new Point(5, 128), Size = new Size(240, 30) };
            Button btnSz1 = CreateSizeBtn("۱ پیکسل", 1);
            Button btnSz2 = CreateSizeBtn("۲ پیکسل", 2);
            Button btnSz3 = CreateSizeBtn("۳ پیکسل", 3);
            flowSizes.Controls.AddRange(new Control[] { btnSz1, btnSz2, btnSz3 });

            Label lblPal = new Label { Text = "🎨 پالت رنگ‌های ماینکرفت:", ForeColor = Color.FromArgb(16, 185, 129), Location = new Point(5, 165), AutoSize = true, Font = new Font("Tahoma", 9f, FontStyle.Bold) };
            flowPalette = new FlowLayoutPanel { Location = new Point(5, 188), Size = new Size(240, 60), BackColor = Color.FromArgb(10, 14, 23), Padding = new Padding(3) };
            Color[] mcColors = new Color[] {
                Color.FromArgb(76, 133, 36), Color.FromArgb(89, 152, 47), Color.FromArgb(134, 96, 67),
                Color.FromArgb(92, 61, 38), Color.FromArgb(115, 115, 115), Color.FromArgb(69, 69, 69),
                Color.FromArgb(41, 206, 185), Color.FromArgb(245, 197, 44), Color.FromArgb(189, 51, 36),
                Color.FromArgb(23, 152, 68), Color.FromArgb(25, 18, 38), Color.White, Color.Black,
                Color.FromArgb(239, 68, 68), Color.FromArgb(59, 130, 246), Color.FromArgb(217, 119, 6)
            };
            foreach (Color c in mcColors) {
                Panel p = new Panel { Size = new Size(18, 18), BackColor = c, Margin = new Padding(2), Cursor = Cursors.Hand };
                p.Click += (s, e) => { currentDrawColor = c; };
                flowPalette.Controls.Add(p);
            }

            Button btnCustomColor = new Button { Text = "🌈 انتخاب هر رنگ دلخواه...", Location = new Point(5, 252), Size = new Size(240, 28), BackColor = Color.FromArgb(30, 41, 59), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Tahoma", 8f) };
            btnCustomColor.Click += (s, e) => {
                using (ColorDialog cd = new ColorDialog()) {
                    if (cd.ShowDialog() == DialogResult.OK) currentDrawColor = cd.Color;
                }
            };

            Label lblFx = new Label { Text = "✨ افکت‌های بافت ماینکرفتی:", ForeColor = Color.FromArgb(6, 182, 212), Location = new Point(5, 290), AutoSize = true, Font = new Font("Tahoma", 9f, FontStyle.Bold) };
            Button btnFxNoise = CreateFxBtn("🎲 نویز طبیعی سنگ/خاک", (s, e) => { ApplyEffectNoise(15); });
            Button btnFxBorder = CreateFxBtn("🧱 ایجاد کادر دور بلاک", (s, e) => { ApplyEffectBorder(); });
            Button btnFxLight = CreateFxBtn("☀️ روشن‌تر کردن بافت", (s, e) => { ApplyEffectLightness(15); });
            Button btnFxDark = CreateFxBtn("🌙 تیره‌تر کردن بافت", (s, e) => { ApplyEffectLightness(-15); });
            Button btnFxInvert = CreateFxBtn("🔄 وارونه کردن رنگ‌ها", (s, e) => { ApplyEffectInvert(); });

            Panel pnlFxList = new Panel { Location = new Point(5, 312), Size = new Size(240, 150) };
            btnFxNoise.Location = new Point(0, 0);
            btnFxBorder.Location = new Point(0, 30);
            btnFxLight.Location = new Point(0, 60);
            btnFxDark.Location = new Point(0, 90);
            btnFxInvert.Location = new Point(0, 120);
            pnlFxList.Controls.AddRange(new Control[] { btnFxNoise, btnFxBorder, btnFxLight, btnFxDark, btnFxInvert });

            pnlToolsCol.Controls.AddRange(new Control[] {
                lblToolsHead, flowTools, lblSize, flowSizes,
                lblPal, flowPalette, btnCustomColor,
                lblFx, pnlFxList
            });

            // ستون ۲: بوم نقاشی بزرگ
            Panel pnlCanvasCol = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(14, 19, 31), Padding = new Padding(15) };
            Label lblCanvasTitle = new Label { Text = "بوم طراحی پیکسلی (با ماوس روی بوم بکشید):", Font = new Font("Tahoma", 9.5f, FontStyle.Bold), ForeColor = Color.White, Location = new Point(15, 10), AutoSize = true };

            picPixelCanvas = new PictureBox {
                Location = new Point(15, 35),
                Size = new Size(336, 336),
                BorderStyle = BorderStyle.Fixed3D,
                BackColor = Color.FromArgb(20, 20, 20),
                Cursor = Cursors.Cross
            };
            picPixelCanvas.Paint += PicPixelCanvas_Paint;
            picPixelCanvas.MouseDown += PicPixelCanvas_MouseDown;
            picPixelCanvas.MouseMove += PicPixelCanvas_MouseMove;
            picPixelCanvas.MouseUp += PicPixelCanvas_MouseUp;

            Panel pnlCanvasActions = new Panel { Location = new Point(15, 380), Size = new Size(336, 36) };
            Button btnUndo = new Button { Text = "↩️ بازگشت (Undo)", Location = new Point(0, 0), Size = new Size(160, 34), BackColor = Color.FromArgb(30, 41, 59), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
            btnUndo.Click += (s, e) => { Undo(); };

            Button btnClear = new Button { Text = "🗑️ پاک کردن بوم", Location = new Point(170, 0), Size = new Size(166, 34), BackColor = Color.FromArgb(30, 41, 59), ForeColor = Color.FromArgb(239, 68, 68), FlatStyle = FlatStyle.Flat };
            btnClear.Click += (s, e) => { ClearCanvas(); };
            pnlCanvasActions.Controls.AddRange(new Control[] { btnUndo, btnClear });

            Button btnSaveDesign = new Button {
                Text = "💾 ذخیره این طرح روی بافت بلاک",
                Location = new Point(15, 425),
                Size = new Size(336, 48),
                BackColor = Color.FromArgb(16, 185, 129),
                ForeColor = Color.Black,
                Font = new Font("Tahoma", 11f, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnSaveDesign.Click += (s, e) => { SaveCanvasToActiveBlock(); };

            pnlCanvasCol.Controls.AddRange(new Control[] { lblCanvasTitle, picPixelCanvas, pnlCanvasActions, btnSaveDesign });

            // ستون ۳: انداختن عکس روی بلاک + پیش‌نمایش مکعب ۳D
            Panel pnlPhotoCol = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(14, 19, 31), Padding = new Padding(15), AutoScroll = true };

            Label lbl3DTitle = new Label { Text = "🧊 پیش‌نمایش سه‌بعدی بلاک در بازی:", Font = new Font("Tahoma", 9.5f, FontStyle.Bold), ForeColor = Color.FromArgb(6, 182, 212), Location = new Point(15, 5), AutoSize = true };
            pic3DCubePreview = new PictureBox { Location = new Point(15, 28), Size = new Size(160, 160), BorderStyle = BorderStyle.FixedSingle, BackColor = Color.FromArgb(8, 12, 20) };
            pic3DCubePreview.Paint += Pic3DCubePreview_Paint;

            Label lblPhotoHead = new Label { Text = "📸 انداختن هر عکس دلخواه روی بلاک:", Font = new Font("Tahoma", 9.5f, FontStyle.Bold), ForeColor = Color.FromArgb(16, 185, 129), Location = new Point(15, 198), AutoSize = true };
            Button btnSelectPhoto = new Button { Text = "📁 انتخاب عکس (JPG, PNG)...", Location = new Point(15, 222), Size = new Size(230, 34), BackColor = Color.FromArgb(59, 130, 246), ForeColor = Color.White, Font = new Font("Tahoma", 9f, FontStyle.Bold), FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand };
            btnSelectPhoto.Click += (s, e) => { LoadUserPhoto(); };

            picPhotoPreview = new PictureBox { Location = new Point(15, 262), Size = new Size(70, 70), BorderStyle = BorderStyle.FixedSingle, SizeMode = PictureBoxSizeMode.StretchImage, BackColor = Color.Black };

            Label lblB = new Label { Text = "روشنایی:", ForeColor = Color.White, Location = new Point(95, 262), AutoSize = true, Font = new Font("Tahoma", 8f) };
            lblBrightnessVal = new Label { Text = "0%", ForeColor = Color.FromArgb(6, 182, 212), Location = new Point(180, 262), AutoSize = true, Font = new Font("Tahoma", 8f) };
            trkBrightness = new TrackBar { Location = new Point(95, 280), Width = 150, Minimum = -100, Maximum = 100, Value = 0, TickFrequency = 25, Height = 25 };
            trkBrightness.Scroll += (s, e) => { lblBrightnessVal.Text = trkBrightness.Value.ToString() + "%"; ProcessPhoto(); };

            Label lblC = new Label { Text = "کنتراست:", ForeColor = Color.White, Location = new Point(95, 308), AutoSize = true, Font = new Font("Tahoma", 8f) };
            lblContrastVal = new Label { Text = "0%", ForeColor = Color.FromArgb(6, 182, 212), Location = new Point(180, 308), AutoSize = true, Font = new Font("Tahoma", 8f) };
            trkContrast = new TrackBar { Location = new Point(95, 325), Width = 150, Minimum = -100, Maximum = 100, Value = 0, TickFrequency = 25, Height = 25 };
            trkContrast.Scroll += (s, e) => { lblContrastVal.Text = trkContrast.Value.ToString() + "%"; ProcessPhoto(); };

            rdo16 = new RadioButton { Text = "۱۶×۱۶", ForeColor = Color.White, Location = new Point(15, 350), Checked = true, AutoSize = true, Font = new Font("Tahoma", 8f) };
            rdo32 = new RadioButton { Text = "۳۲×۳۲ HD", ForeColor = Color.White, Location = new Point(90, 350), AutoSize = true, Font = new Font("Tahoma", 8f) };
            rdo16.CheckedChanged += (s, e) => { if (rdo16.Checked) { editResolution = 16; ProcessPhoto(); } };
            rdo32.CheckedChanged += (s, e) => { if (rdo32.Checked) { editResolution = 32; ProcessPhoto(); } };

            Button btnApplyPhoto = new Button { Text = "🎯 اعمال عکس روی بلاک!", Location = new Point(15, 385), Size = new Size(230, 42), BackColor = Color.FromArgb(16, 185, 129), ForeColor = Color.Black, Font = new Font("Tahoma", 10f, FontStyle.Bold), FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand };
            btnApplyPhoto.Click += (s, e) => { ApplyConvertedPhotoToActiveBlock(); };

            Button btnSendToCanvas = new Button { Text = "✏️ انتقال عکس به بوم نقاشی", Location = new Point(15, 435), Size = new Size(230, 32), BackColor = Color.FromArgb(30, 41, 59), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Tahoma", 8.5f) };
            btnSendToCanvas.Click += (s, e) => { SendPhotoToDrawingCanvas(); };

            pnlPhotoCol.Controls.AddRange(new Control[] {
                lbl3DTitle, pic3DCubePreview,
                lblPhotoHead, btnSelectPhoto, picPhotoPreview,
                lblB, lblBrightnessVal, trkBrightness,
                lblC, lblContrastVal, trkContrast,
                rdo16, rdo32, btnApplyPhoto, btnSendToCanvas
            });

            mainGrid.Controls.Add(pnlToolsCol, 0, 0);
            mainGrid.Controls.Add(pnlCanvasCol, 1, 0);
            mainGrid.Controls.Add(pnlPhotoCol, 2, 0);

            tab.Controls.Add(mainGrid);
            tab.Controls.Add(pnlStudioTop);
        }

        private Button CreateModernToolBtn(string title, string toolName) {
            Button btn = new Button { Text = title, Size = new Size(74, 32), BackColor = (currentTool == toolName) ? Color.FromArgb(16, 185, 129) : Color.FromArgb(30, 41, 59), ForeColor = (currentTool == toolName) ? Color.Black : Color.White, FlatStyle = FlatStyle.Flat, Margin = new Padding(2), Font = new Font("Tahoma", 8f, FontStyle.Bold) };
            btn.Click += (s, e) => {
                currentTool = toolName;
                foreach (Control c in btn.Parent.Controls) {
                    Button b = c as Button;
                    if (b != null) { b.BackColor = Color.FromArgb(30, 41, 59); b.ForeColor = Color.White; }
                }
                btn.BackColor = Color.FromArgb(16, 185, 129);
                btn.ForeColor = Color.Black;
            };
            return btn;
        }

        private Button CreateSizeBtn(string label, int sz) {
            Button btn = new Button { Text = label, Size = new Size(74, 26), BackColor = (brushSize == sz) ? Color.FromArgb(6, 182, 212) : Color.FromArgb(30, 41, 59), ForeColor = (brushSize == sz) ? Color.Black : Color.White, FlatStyle = FlatStyle.Flat, Margin = new Padding(2), Font = new Font("Tahoma", 7.5f) };
            btn.Click += (s, e) => {
                brushSize = sz;
                foreach (Control c in btn.Parent.Controls) {
                    Button b = c as Button;
                    if (b != null) { b.BackColor = Color.FromArgb(30, 41, 59); b.ForeColor = Color.White; }
                }
                btn.BackColor = Color.FromArgb(6, 182, 212);
                btn.ForeColor = Color.Black;
            };
            return btn;
        }

        private Button CreateFxBtn(string text, EventHandler handler) {
            Button btn = new Button { Text = text, Size = new Size(240, 26), BackColor = Color.FromArgb(24, 32, 48), ForeColor = Color.FromArgb(226, 232, 240), FlatStyle = FlatStyle.Flat, Font = new Font("Tahoma", 8f), Cursor = Cursors.Hand };
            btn.Click += handler;
            return btn;
        }

        private void ApplyEffectNoise(int variance) {
            if (currentEditingBitmap == null) return;
            SaveUndo();
            Random rnd = new Random();
            int w = currentEditingBitmap.Width;
            int h = currentEditingBitmap.Height;

            for (int x = 0; x < w; x++) {
                for (int y = 0; y < h; y++) {
                    Color px = currentEditingBitmap.GetPixel(x, y);
                    if (px.A == 0) continue;
                    int delta = rnd.Next(-variance, variance + 1);
                    int r = Math.Min(255, Math.Max(0, px.R + delta));
                    int g = Math.Min(255, Math.Max(0, px.G + delta));
                    int b = Math.Min(255, Math.Max(0, px.B + delta));
                    currentEditingBitmap.SetPixel(x, y, Color.FromArgb(px.A, r, g, b));
                }
            }
            picPixelCanvas.Invalidate();
            if (pic3DCubePreview != null) pic3DCubePreview.Invalidate();
        }

        private void ApplyEffectBorder() {
            if (currentEditingBitmap == null) return;
            SaveUndo();
            int w = currentEditingBitmap.Width;
            int h = currentEditingBitmap.Height;
            Color darkBorder = Color.FromArgb(20, 20, 20);

            for (int i = 0; i < w; i++) {
                currentEditingBitmap.SetPixel(i, 0, darkBorder);
                currentEditingBitmap.SetPixel(i, h - 1, darkBorder);
            }
            for (int j = 0; j < h; j++) {
                currentEditingBitmap.SetPixel(0, j, darkBorder);
                currentEditingBitmap.SetPixel(w - 1, j, darkBorder);
            }
            picPixelCanvas.Invalidate();
            if (pic3DCubePreview != null) pic3DCubePreview.Invalidate();
        }

        private void ApplyEffectLightness(int delta) {
            if (currentEditingBitmap == null) return;
            SaveUndo();
            int w = currentEditingBitmap.Width;
            int h = currentEditingBitmap.Height;

            for (int x = 0; x < w; x++) {
                for (int y = 0; y < h; y++) {
                    Color px = currentEditingBitmap.GetPixel(x, y);
                    if (px.A == 0) continue;
                    int r = Math.Min(255, Math.Max(0, px.R + delta));
                    int g = Math.Min(255, Math.Max(0, px.G + delta));
                    int b = Math.Min(255, Math.Max(0, px.B + delta));
                    currentEditingBitmap.SetPixel(x, y, Color.FromArgb(px.A, r, g, b));
                }
            }
            picPixelCanvas.Invalidate();
            if (pic3DCubePreview != null) pic3DCubePreview.Invalidate();
        }

        private void ApplyEffectInvert() {
            if (currentEditingBitmap == null) return;
            SaveUndo();
            int w = currentEditingBitmap.Width;
            int h = currentEditingBitmap.Height;

            for (int x = 0; x < w; x++) {
                for (int y = 0; y < h; y++) {
                    Color px = currentEditingBitmap.GetPixel(x, y);
                    if (px.A == 0) continue;
                    currentEditingBitmap.SetPixel(x, y, Color.FromArgb(px.A, 255 - px.R, 255 - px.G, 255 - px.B));
                }
            }
            picPixelCanvas.Invalidate();
            if (pic3DCubePreview != null) pic3DCubePreview.Invalidate();
        }

        private void Pic3DCubePreview_Paint(object sender, PaintEventArgs e) {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.None;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;

            int w = pic3DCubePreview.Width;
            int h = pic3DCubePreview.Height;
            g.Clear(Color.FromArgb(8, 12, 20));

            int cx = w / 2;
            int cy = h / 2 - 5;
            int r = 45;

            Bitmap topTex = GetBlockFaceTexture("top");
            Bitmap sideTex = GetBlockFaceTexture("side");
            Bitmap frontTex = GetBlockFaceTexture("front");

            Point[] topPts = new Point[] {
                new Point(cx, cy - r),
                new Point((int)(cx + r * 0.86), (int)(cy - r * 0.5)),
                new Point(cx, cy),
                new Point((int)(cx - r * 0.86), (int)(cy - r * 0.5))
            };
            DrawCubeFace(g, topPts, topTex, 1.0f);

            Point[] rightPts = new Point[] {
                new Point(cx, cy),
                new Point((int)(cx + r * 0.86), (int)(cy - r * 0.5)),
                new Point((int)(cx + r * 0.86), (int)(cy + r * 0.5)),
                new Point(cx, cy + r)
            };
            DrawCubeFace(g, rightPts, frontTex, 0.75f);

            Point[] leftPts = new Point[] {
                new Point((int)(cx - r * 0.86), (int)(cy - r * 0.5)),
                new Point(cx, cy),
                new Point(cx, cy + r),
                new Point((int)(cx - r * 0.86), (int)(cy + r * 0.5))
            };
            DrawCubeFace(g, leftPts, sideTex, 0.55f);

            using (Pen borderPen = new Pen(Color.FromArgb(50, 255, 255, 255), 1)) {
                g.DrawPolygon(borderPen, topPts);
                g.DrawPolygon(borderPen, rightPts);
                g.DrawPolygon(borderPen, leftPts);
            }
        }

        private Bitmap GetBlockFaceTexture(string face) {
            if (activeBlock == null) return currentEditingBitmap;
            string key = "stone";
            if (activeBlock.Faces.ContainsKey(face)) key = activeBlock.Faces[face];
            else if (activeBlock.Faces.ContainsKey("all")) key = activeBlock.Faces["all"];
            else if (activeBlock.Faces.ContainsKey("side")) key = activeBlock.Faces["side"];

            if (textures.ContainsKey(key)) return textures[key];
            return currentEditingBitmap;
        }

        private void DrawCubeFace(Graphics g, Point[] pts, Bitmap tex, float brightness) {
            Color baseColor = Color.FromArgb(120, 120, 120);
            if (tex != null && tex.Width > 0 && tex.Height > 0) {
                baseColor = tex.GetPixel(tex.Width / 2, tex.Height / 2);
            }
            int r = Math.Min(255, Math.Max(0, (int)(baseColor.R * brightness)));
            int gr = Math.Min(255, Math.Max(0, (int)(baseColor.G * brightness)));
            int b = Math.Min(255, Math.Max(0, (int)(baseColor.B * brightness)));

            using (Brush brush = new SolidBrush(Color.FromArgb(r, gr, b))) {
                g.FillPolygon(brush, pts);
            }
        }

        // ========================================================
        // تب ۳: کاتالوگ تمام بلاک‌ها و بافت‌ها
        // ========================================================
        private void BuildTabBlocks(TabPage tab) {
            Panel pnlTop = new Panel {
                Dock = DockStyle.Top,
                Height = 110,
                Padding = new Padding(15, 6, 15, 6),
                BackColor = Color.FromArgb(12, 16, 26)
            };

            flowCategories = new FlowLayoutPanel {
                Dock = DockStyle.Top,
                Height = 52,
                BackColor = Color.Transparent,
                AutoScroll = true,
                WrapContents = false,
                RightToLeft = RightToLeft.Yes,
                Padding = new Padding(5, 4, 5, 4)
            };

            UpdateCategoriesUI();

            FlowLayoutPanel flowToolbar = new FlowLayoutPanel {
                Dock = DockStyle.Bottom,
                Height = 44,
                BackColor = Color.Transparent,
                RightToLeft = RightToLeft.Yes,
                WrapContents = false,
                Padding = new Padding(0, 4, 0, 4)
            };

            txtSearchBlocks = new TextBox {
                Width = 280,
                BackColor = Color.FromArgb(30, 41, 59),
                ForeColor = Color.White,
                Font = new Font("Tahoma", 9.5f),
                Margin = new Padding(0, 4, 15, 0)
            };
            txtSearchBlocks.Text = "🔍 جستجو در تمام بافت‌ها...";
            txtSearchBlocks.GotFocus += (s, e) => { if (txtSearchBlocks.Text.Contains("جستجو")) txtSearchBlocks.Text = ""; };
            txtSearchBlocks.TextChanged += (s, e) => { FilterBlocks(); };

            Button btnAddCustom = new Button {
                Text = "➕ افزودن بافت جدید",
                Size = new Size(180, 34),
                BackColor = Color.FromArgb(30, 41, 59),
                ForeColor = Color.FromArgb(6, 182, 212),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Tahoma", 8.5f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Margin = new Padding(0, 1, 10, 0)
            };
            btnAddCustom.FlatAppearance.BorderSize = 0;
            btnAddCustom.Click += (s, e) => { PromptAddCustomBlock(); };

            Button btnGoStudio = new Button {
                Text = "🎨 رفتن به بوم طراحی",
                Size = new Size(200, 34),
                BackColor = Color.FromArgb(16, 185, 129),
                ForeColor = Color.Black,
                Font = new Font("Tahoma", 9f, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Margin = new Padding(0, 1, 10, 0)
            };
            btnGoStudio.FlatAppearance.BorderSize = 0;
            btnGoStudio.Click += (s, e) => { tabControl.SelectedIndex = 1; };

            flowToolbar.Controls.AddRange(new Control[] { txtSearchBlocks, btnAddCustom, btnGoStudio });
            pnlTop.Controls.AddRange(new Control[] { flowToolbar, flowCategories });

            // پنل صفحه‌بندی هوشمند پایین صفحه
            Panel pnlPagination = new Panel {
                Dock = DockStyle.Bottom,
                Height = 46,
                BackColor = Color.FromArgb(12, 16, 26),
                Padding = new Padding(15, 6, 15, 6)
            };

            FlowLayoutPanel flowPagination = new FlowLayoutPanel {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                RightToLeft = RightToLeft.Yes
            };

            btnFirstPage = new Button {
                Text = "⏮ اول",
                Size = new Size(70, 32),
                BackColor = Color.FromArgb(30, 41, 59),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Tahoma", 8.5f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Margin = new Padding(3, 0, 3, 0)
            };
            btnFirstPage.FlatAppearance.BorderSize = 0;
            btnFirstPage.Click += (s, e) => {
                currentBlockPage = 0;
                RenderCurrentPage();
            };

            btnPrevPage = new Button {
                Text = "◀ صفحه قبل",
                Size = new Size(110, 32),
                BackColor = Color.FromArgb(30, 41, 59),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Tahoma", 8.5f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Margin = new Padding(3, 0, 3, 0)
            };
            btnPrevPage.FlatAppearance.BorderSize = 0;
            btnPrevPage.Click += (s, e) => {
                if (currentBlockPage > 0) {
                    currentBlockPage--;
                    RenderCurrentPage();
                }
            };

            lblPageInfo = new Label {
                Text = "صفحه ۱ از ۱ (مجموع ۰ بافت)",
                AutoSize = false,
                Size = new Size(250, 32),
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Color.FromArgb(52, 211, 153),
                Font = new Font("Tahoma", 9f, FontStyle.Bold),
                Margin = new Padding(5, 0, 5, 0)
            };

            btnNextPage = new Button {
                Text = "صفحه بعد ▶",
                Size = new Size(110, 32),
                BackColor = Color.FromArgb(30, 41, 59),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Tahoma", 8.5f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Margin = new Padding(3, 0, 3, 0)
            };
            btnNextPage.FlatAppearance.BorderSize = 0;
            btnNextPage.Click += (s, e) => {
                int totalPages = Math.Max(1, (int)Math.Ceiling((double)filteredBlocks.Count / BlocksPerPage));
                if (currentBlockPage < totalPages - 1) {
                    currentBlockPage++;
                    RenderCurrentPage();
                }
            };

            btnLastPage = new Button {
                Text = "آخر ⏭",
                Size = new Size(70, 32),
                BackColor = Color.FromArgb(30, 41, 59),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Tahoma", 8.5f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Margin = new Padding(3, 0, 3, 0)
            };
            btnLastPage.FlatAppearance.BorderSize = 0;
            btnLastPage.Click += (s, e) => {
                int totalPages = Math.Max(1, (int)Math.Ceiling((double)filteredBlocks.Count / BlocksPerPage));
                currentBlockPage = totalPages - 1;
                RenderCurrentPage();
            };

            flowPagination.Controls.AddRange(new Control[] { btnFirstPage, btnPrevPage, lblPageInfo, btnNextPage, btnLastPage });
            pnlPagination.Controls.Add(flowPagination);

            flowBlocksGrid = new FlowLayoutPanel {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                Padding = new Padding(15),
                BackColor = Color.FromArgb(15, 21, 35)
            };

            tab.Controls.Add(flowBlocksGrid); // Fill
            tab.Controls.Add(pnlPagination);  // Bottom
            tab.Controls.Add(pnlTop);         // Top
        }

        private void UpdateCategoriesUI() {
            if (flowCategories == null) return;
            flowCategories.Controls.Clear();

            var distinctCats = new HashSet<string>();
            distinctCats.Add("همه");
            distinctCats.Add("پک لودشده");
            distinctCats.Add("پشم‌ها (۱۶ رنگ)");
            distinctCats.Add("شیشه‌ها (۱۶ رنگ)");
            distinctCats.Add("سفال / تراکوتا (۱۶ رنگ)");
            distinctCats.Add("زمین و سنگ");
            distinctCats.Add("چوب‌ها");
            distinctCats.Add("سنگ‌های معدنی");
            distinctCats.Add("کاربردی و TNT");
            distinctCats.Add("آیتم‌های PvP");

            foreach (var b in blocksList) {
                if (!string.IsNullOrEmpty(b.Category)) distinctCats.Add(b.Category);
            }

            foreach (string c in distinctCats) {
                bool isSelected = (c == currentFilterCategory || (c == "همه" && currentFilterCategory == "all"));
                Button btnCat = new Button {
                    Text = c,
                    AutoSize = true,
                    MinimumSize = new Size(110, 34),
                    Height = 34,
                    BackColor = isSelected ? Color.FromArgb(16, 185, 129) : Color.FromArgb(30, 41, 59),
                    ForeColor = isSelected ? Color.Black : Color.FromArgb(226, 232, 240),
                    FlatStyle = FlatStyle.Flat,
                    Margin = new Padding(3, 2, 3, 2),
                    Padding = new Padding(8, 0, 8, 0),
                    Font = new Font("Tahoma", 8f, FontStyle.Bold),
                    TextAlign = ContentAlignment.MiddleCenter,
                    Cursor = Cursors.Hand
                };
                btnCat.FlatAppearance.BorderSize = 1;
                btnCat.FlatAppearance.BorderColor = isSelected ? Color.FromArgb(52, 211, 153) : Color.FromArgb(51, 65, 85);

                string capturedCat = c;
                btnCat.Click += (s, e) => {
                    currentFilterCategory = (capturedCat == "همه") ? "all" : capturedCat;
                    foreach (Control ctrl in flowCategories.Controls) {
                        Button b = ctrl as Button;
                        if (b != null) {
                            b.BackColor = Color.FromArgb(30, 41, 59);
                            b.ForeColor = Color.FromArgb(226, 232, 240);
                            b.FlatAppearance.BorderColor = Color.FromArgb(51, 65, 85);
                        }
                    }
                    btnCat.BackColor = Color.FromArgb(16, 185, 129);
                    btnCat.ForeColor = Color.Black;
                    btnCat.FlatAppearance.BorderColor = Color.FromArgb(52, 211, 153);
                    FilterBlocks();
                };
                flowCategories.Controls.Add(btnCat);
            }
        }

        private void FilterBlocks() {
            string q = (txtSearchBlocks != null) ? txtSearchBlocks.Text.Trim().ToLowerInvariant() : "";
            if (q.Contains("جستجو")) q = "";

            filteredBlocks.Clear();
            for (int i = 0; i < blocksList.Count; i++) {
                var b = blocksList[i];
                bool matchCat = (currentFilterCategory == "all" ||
                                (currentFilterCategory == "پک لودشده" && (b.Category.Contains("پک") || modifiedKeys.Contains(b.Id))) ||
                                b.Category == currentFilterCategory);

                bool matchQ = string.IsNullOrEmpty(q) || b.Name.ToLowerInvariant().Contains(q) || b.FaName.Contains(q) || b.Id.Contains(q);

                if (matchCat && matchQ) {
                    filteredBlocks.Add(b);
                }
            }
            currentBlockPage = 0;
            RenderCurrentPage();
        }

        // ========================================================
        // تب ۴: مشخصات و لوگوی پک
        // ========================================================
        private void BuildTabInfo(TabPage tab) {
            TableLayoutPanel layout = new TableLayoutPanel {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Padding = new Padding(25)
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55f));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45f));

            Panel pnlForm = new Panel { Dock = DockStyle.Fill, AutoScroll = true };

            Label lblName = new Label { Text = "نام ریسورس‌پک (Pack Name):", ForeColor = Color.White, Location = new Point(10, 15), AutoSize = true };
            txtPackName = new TextBox { Text = "pico_rec_Pack", Location = new Point(10, 40), Width = 380, BackColor = Color.FromArgb(15, 21, 35), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle };

            Label lblDesc = new Label { Text = "توضیحات پک (Description):", ForeColor = Color.White, Location = new Point(10, 80), AutoSize = true };
            txtPackDesc = new TextBox { Text = "ساخته شده با pico rec ⚔️ | سرور ماینکرفت: play.picomine.com", Location = new Point(10, 105), Width = 380, Height = 60, Multiline = true, BackColor = Color.FromArgb(15, 21, 35), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle };

            Label lblVer = new Label { Text = "نسخه ماینکرفت هدف (Game Version):", ForeColor = Color.White, Location = new Point(10, 180), AutoSize = true };
            cmbVersion = new ComboBox { Location = new Point(10, 205), Width = 380, DropDownStyle = ComboBoxStyle.DropDownList, BackColor = Color.FromArgb(15, 21, 35), ForeColor = Color.White };
            cmbVersion.Items.AddRange(new object[] {
                "Minecraft 1.8.x (Pack Format 1 - ویژه Phoenix Launcher)",
                "Minecraft 1.21.x (Pack Format 34 - جدیدترین)",
                "Minecraft 1.20.x (Pack Format 15)",
                "Minecraft 1.16.x (Pack Format 6)",
                "Minecraft 1.12.x (Pack Format 3)"
            });
            cmbVersion.SelectedIndex = 0;

            Label lblLogo = new Label { Text = "لوگوی پک (pack.png):", ForeColor = Color.White, Location = new Point(10, 250), AutoSize = true };
            picPackLogo = new PictureBox { Location = new Point(10, 275), Size = new Size(80, 80), BorderStyle = BorderStyle.FixedSingle, SizeMode = PictureBoxSizeMode.StretchImage, BackColor = Color.Black };

            Button btnSelectLogo = new Button { Text = "📁 انتخاب لوگو...", Location = new Point(105, 280), Size = new Size(130, 32), BackColor = Color.FromArgb(30, 41, 59), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
            btnSelectLogo.Click += (s, e) => {
                using (OpenFileDialog ofd = new OpenFileDialog { Filter = "عکس (*.png;*.jpg;*.bmp)|*.png;*.jpg;*.bmp" }) {
                    if (ofd.ShowDialog() == DialogResult.OK) {
                        try {
                            Bitmap loaded = new Bitmap(ofd.FileName);
                            bmpPackLogo = ResizeNearest(loaded, 64, 64);
                            picPackLogo.Image = bmpPackLogo;
                        } catch (Exception ex) { MessageBox.Show("خطا در بارگذاری تصویر: " + ex.Message); }
                    }
                }
            };

            Button btnRandomLogo = new Button { Text = "🎲 ساخت لوگوی رندوم", Location = new Point(105, 320), Size = new Size(130, 32), BackColor = Color.FromArgb(30, 41, 59), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
            btnRandomLogo.Click += (s, e) => { GenerateDefaultLogo(); };

            pnlForm.Controls.AddRange(new Control[] { lblName, txtPackName, lblDesc, txtPackDesc, lblVer, cmbVersion, lblLogo, picPackLogo, btnSelectLogo, btnRandomLogo });

            Panel pnlGuide = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(15, 21, 35), Padding = new Padding(20) };
            Label lblGTitle = new Label { Text = "💡 راهنمای pico rec:", Font = new Font("Tahoma", 11f, FontStyle.Bold), ForeColor = Color.FromArgb(16, 185, 129), AutoSize = true, Location = new Point(20, 20) };
            Label lblGText = new Label {
                Text = "• برنامه اختصاصی pico rec\n\n" +
                       "• سرور ماینکرفت ما: play.picomine.com\n\n" +
                       "• تمام بافت‌های هر پک لودشده در کاتالوگ قرار می‌گیرند.\n\n" +
                       "• نسخه پیش‌فرض روی 1.8.x برای فینیکس لانچر تنظیم است.\n\n" +
                       "• در تب خروجی می‌توانید مستقیماً پک را با یک کلیک در فینیکس لانچر ذخیره کنید.",
                Font = new Font("Tahoma", 9f),
                ForeColor = Color.FromArgb(203, 213, 225),
                Location = new Point(20, 60),
                Size = new Size(400, 250)
            };
            pnlGuide.Controls.AddRange(new Control[] { lblGTitle, lblGText });

            layout.Controls.Add(pnlForm, 0, 0);
            layout.Controls.Add(pnlGuide, 1, 0);
            tab.Controls.Add(layout);
        }

        // ========================================================
        // تب ۵: خروجی و ذخیره در فینیکس لانچر
        // ========================================================
        private void BuildTabExport(TabPage tab) {
            TableLayoutPanel split = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(25) };
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));

            Panel pnlLeft = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(15, 21, 35), Padding = new Padding(20) };

            Label lblHead = new Label { Text = "📦 ذخیره و خروجی ریسورس‌پک pico rec:", Font = new Font("Tahoma", 12f, FontStyle.Bold), ForeColor = Color.FromArgb(16, 185, 129), AutoSize = true, Location = new Point(20, 15) };
            lblSummaryName = new Label { Text = "نام پک: pico_rec_Pack", ForeColor = Color.White, Location = new Point(20, 50), AutoSize = true, Font = new Font("Tahoma", 10f, FontStyle.Bold) };
            lblSummaryVer = new Label { Text = "نسخه هدف: Minecraft 1.8.x", ForeColor = Color.FromArgb(148, 163, 184), Location = new Point(20, 75), AutoSize = true };
            lblSummaryCount = new Label { Text = "تعداد بافت‌های سفارشی: ۰ بافت", ForeColor = Color.FromArgb(6, 182, 212), Location = new Point(20, 100), AutoSize = true };

            Label lblLstTitle = new Label { Text = "لیست فایل‌های بافت سفارشی در این پک:", ForeColor = Color.White, Location = new Point(20, 130), AutoSize = true };
            lstSummaryModified = new ListBox { Location = new Point(20, 155), Size = new Size(360, 140), BackColor = Color.FromArgb(25, 33, 50), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle };

            Button btnSaveToPhoenix = new Button {
                Text = "🚀 ذخیره مستقیم در Phoenix Launcher 1.8.9!",
                Location = new Point(20, 310),
                Size = new Size(360, 50),
                BackColor = Color.FromArgb(16, 185, 129),
                ForeColor = Color.Black,
                Font = new Font("Tahoma", 11f, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnSaveToPhoenix.Click += (s, e) => { ExportDirectToPhoenixLauncher(); };

            Button btnExportCustom = new Button { Text = "💾 ذخیره در مسیر دلخواه (.zip)...", Location = new Point(20, 370), Size = new Size(360, 38), BackColor = Color.FromArgb(30, 41, 59), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand };
            btnExportCustom.Click += (s, e) => { ExportZipFileCustom(); };

            pnlLeft.Controls.AddRange(new Control[] { lblHead, lblSummaryName, lblSummaryVer, lblSummaryCount, lblLstTitle, lstSummaryModified, btnSaveToPhoenix, btnExportCustom });

            Panel pnlRight = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(15, 21, 35), Padding = new Padding(20) };
            Label lblInstTitle = new Label { Text = "🎮 ذخیره و فعال‌سازی در بازی / لانچر:", Font = new Font("Tahoma", 11.5f, FontStyle.Bold), ForeColor = Color.FromArgb(6, 182, 212), AutoSize = true, Location = new Point(20, 15) };
            Label lblInstText = new Label {
                Text = "۱. دکمه «ذخیره مستقیم در بازی / لانچر» را بزنید.\n\n" +
                       "۲. وارد بازی یا لانچر خود (فینیکس، رسمی و...) شوید.\n\n" +
                       "۳. به Options > Resource Packs بروید و پک را فعال کنید!\n\n" +
                       "🌐 سرور ماینکرفت ما: play.picomine.com",
                Font = new Font("Tahoma", 9f),
                ForeColor = Color.FromArgb(203, 213, 225),
                Location = new Point(20, 50),
                Size = new Size(380, 140)
            };

            lblExportDirInfo = new Label {
                Text = "مسیر فعال ذخیره در این سیستم:\n" + phoenixPacksDir,
                Font = new Font("Consolas", 8.5f),
                ForeColor = Color.FromArgb(250, 204, 21),
                Location = new Point(20, 200),
                Size = new Size(380, 70)
            };

            Button btnOpenFolder = new Button { Text = "📂 باز کردن پوشه ریسورس‌پک‌ها در ویندوز", Location = new Point(20, 290), Size = new Size(360, 45), BackColor = Color.FromArgb(30, 41, 59), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand };
            btnOpenFolder.Click += (s, e) => {
                OpenPacksFolderInExplorer();
            };

            pnlRight.Controls.AddRange(new Control[] { lblInstTitle, lblInstText, lblExportDirInfo, btnOpenFolder });

            split.Controls.Add(pnlLeft, 0, 0);
            split.Controls.Add(pnlRight, 1, 0);
            tab.Controls.Add(split);

            tab.Enter += (s, e) => {
                lblSummaryName.Text = "نام پک: " + txtPackName.Text;
                lblSummaryVer.Text = "نسخه هدف: " + cmbVersion.SelectedItem.ToString();
                lblSummaryCount.Text = "تعداد کل بافت‌های پک: " + textures.Count + " بافت (" + modifiedKeys.Count + " بافت ویرایش‌شده)";
                if (lblExportDirInfo != null) lblExportDirInfo.Text = "مسیر فعال ذخیره در این سیستم:\n" + phoenixPacksDir;
                lstSummaryModified.Items.Clear();
                foreach (string k in textures.Keys) {
                    bool isMod = modifiedKeys.Contains(k);
                    lstSummaryModified.Items.Add((isMod ? "★ " : "  ") + k + ".png");
                }
            };

            lstSummaryModified.DoubleClick += (s, e) => {
                if (lstSummaryModified.SelectedItem == null) return;
                string itemStr = lstSummaryModified.SelectedItem.ToString().Replace("★ ", "").Replace("  ", "").Replace(".png", "").Trim();
                var found = blocksList.Find(x => x.Faces.ContainsValue(itemStr) || x.Id == itemStr);
                if (found != null) {
                    SelectBlock(found.Id);
                    tabControl.SelectedIndex = 1;
                }
            };
        }

        // ========================================================
        // تب ۶: درباره ما (About Us)
        // ========================================================
        private void BuildTabAbout(TabPage tab) {
            Panel pnlMain = new Panel {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                Padding = new Padding(25)
            };

            FlowLayoutPanel flow = new FlowLayoutPanel {
                Dock = DockStyle.Top,
                AutoSize = true,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Width = 920
            };

            // Card 1: عنوان برنامه
            Panel cardHeader = new Panel {
                Size = new Size(880, 100),
                BackColor = Color.FromArgb(20, 27, 43),
                Padding = new Padding(20),
                Margin = new Padding(0, 0, 0, 15)
            };
            Label lblTitle = new Label {
                Text = "⛏️ برنامه pico rec",
                Font = new Font("Tahoma", 18f, FontStyle.Bold),
                ForeColor = Color.FromArgb(16, 185, 129),
                AutoSize = true,
                Location = new Point(20, 15)
            };
            Label lblSub = new Label {
                Text = "استودیوی ساخت و ادیت ریسورس‌پک ماینکرفت برای ویندوز",
                Font = new Font("Tahoma", 10.5f),
                ForeColor = Color.FromArgb(148, 163, 184),
                AutoSize = true,
                Location = new Point(20, 55)
            };
            cardHeader.Controls.AddRange(new Control[] { lblTitle, lblSub });

            // Card 2: درباره ما (همینطوری ساختم)
            Panel cardAbout = new Panel {
                Size = new Size(880, 130),
                BackColor = Color.FromArgb(20, 27, 43),
                Padding = new Padding(20),
                Margin = new Padding(0, 0, 0, 15)
            };
            Label lblAboutHead = new Label {
                Text = "💬 درباره ما:",
                Font = new Font("Tahoma", 13f, FontStyle.Bold),
                ForeColor = Color.FromArgb(6, 182, 212),
                AutoSize = true,
                Location = new Point(20, 15)
            };
            Label lblAboutBody = new Label {
                Text = "همینطوری ساختم!\nخواستی به سرور play.picomine.com سر بزن",
                Font = new Font("Tahoma", 13.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(250, 204, 21),
                AutoSize = true,
                Location = new Point(20, 50)
            };
            cardAbout.Controls.AddRange(new Control[] { lblAboutHead, lblAboutBody });

            // Card 3: کارت اختصاصی سرور ماینکرفت
            Panel cardServer = new Panel {
                Size = new Size(880, 155),
                BackColor = Color.FromArgb(15, 35, 50),
                BorderStyle = BorderStyle.FixedSingle,
                Padding = new Padding(20),
                Margin = new Padding(0, 0, 0, 15)
            };
            Label lblServerTitle = new Label {
                Text = "🌐 سرور ماینکرفت ما (Minecraft Server IP):",
                Font = new Font("Tahoma", 12f, FontStyle.Bold),
                ForeColor = Color.FromArgb(52, 211, 153),
                AutoSize = true,
                Location = new Point(20, 15)
            };
            Label lblServerIp = new Label {
                Text = "play.picomine.com",
                Font = new Font("Consolas", 22f, FontStyle.Bold),
                ForeColor = Color.FromArgb(34, 211, 238),
                AutoSize = true,
                Location = new Point(20, 48)
            };
            Button btnCopy = new Button {
                Text = "📋 کپی آدرس سرور (play.picomine.com)",
                Font = new Font("Tahoma", 10f, FontStyle.Bold),
                BackColor = Color.FromArgb(16, 185, 129),
                ForeColor = Color.Black,
                Size = new Size(310, 38),
                Location = new Point(20, 95),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnCopy.Click += (s, e) => {
                Clipboard.SetText("play.picomine.com");
                MessageBox.Show("آدرس سرور play.picomine.com کپی شد!\nدر ماینکرفت در بخش Multiplayer وارد Direct Connect یا Add Server شوید و این آدرس را پیست کنید.", "کپی شد", MessageBoxButtons.OK, MessageBoxIcon.Information);
            };
            cardServer.Controls.AddRange(new Control[] { lblServerTitle, lblServerIp, btnCopy });

            // Card 4: امکانات
            Panel cardFeatures = new Panel {
                Size = new Size(880, 175),
                BackColor = Color.FromArgb(20, 27, 43),
                Padding = new Padding(20),
                Margin = new Padding(0, 0, 0, 15)
            };
            Label lblFeatTitle = new Label {
                Text = "✨ امکانات برنامه pico rec:",
                Font = new Font("Tahoma", 12f, FontStyle.Bold),
                ForeColor = Color.FromArgb(16, 185, 129),
                AutoSize = true,
                Location = new Point(20, 15)
            };
            Label lblFeatText = new Label {
                Text = "• ۱۰۰٪ آفلاین و رایگان - بدون نیاز به اینترنت و بدون هزینه هاستینگ\n" +
                       "• لود خودکار ۱۰۰٪ بافت‌های ریسورس‌پک‌های فینیکس لانچر ۱.۸.۹ (بیش از ۱۰۰۰ بافت)\n" +
                       "• کاتالوگ جامع شامل تمامی ۱۶ رنگ پشم، ۱۶ رنگ شیشه و ۱۶ رنگ سفال ماینکرفت\n" +
                       "• ابزار انداختن خودکار هر تصویر و عکسی روی بلاک‌ها با کیفیت پیکسلی ماینکرفت\n" +
                       "• ذخیره مستقیم با یک کلیک در پوشه resourcepacks فینیکس لانچر ۱.۸.۹\n" +
                       "• سرور ماینکرفت ما: play.picomine.com",
                Font = new Font("Tahoma", 9.5f),
                ForeColor = Color.FromArgb(203, 213, 225),
                AutoSize = true,
                Location = new Point(20, 45)
            };
            cardFeatures.Controls.AddRange(new Control[] { lblFeatTitle, lblFeatText });

            // Card 5: وضعیت نسخه و به‌روزرسانی
            Panel cardUpdate = new Panel {
                Size = new Size(880, 110),
                BackColor = Color.FromArgb(20, 27, 43),
                Padding = new Padding(20),
                Margin = new Padding(0, 0, 0, 15)
            };
            Label lblUpdTitle = new Label {
                Text = "🔄 نسخه و به‌روزرسانی (v2.1):",
                Font = new Font("Tahoma", 12f, FontStyle.Bold),
                ForeColor = Color.FromArgb(6, 182, 212),
                AutoSize = true,
                Location = new Point(20, 15)
            };
            Label lblUpdText = new Label {
                Text = "• نسخه فعلی: v2.1\n" +
                       "• سیستم جایگزینی خودکار: هر زمان فایل Setup جدید را اجرا کنید، مستقیماً روی همین نسخه جایگزین و آپدیت می‌شود و فایل یا میانبر تکراری ساخته نمی‌شود.",
                Font = new Font("Tahoma", 9.5f),
                ForeColor = Color.FromArgb(203, 213, 225),
                AutoSize = true,
                Location = new Point(20, 45)
            };
            cardUpdate.Controls.AddRange(new Control[] { lblUpdTitle, lblUpdText });

            flow.Controls.AddRange(new Control[] { cardHeader, cardAbout, cardServer, cardFeatures, cardUpdate });
            pnlMain.Controls.Add(flow);
            tab.Controls.Add(pnlMain);
        }

        // ========================================================
        // پایگاه داده جامع تمام بلاک‌ها شامل ۱۶ رنگ پشم، شیشه و سفال
        // ========================================================
        private void InitComprehensiveBlocksDatabase() {
            blocksList.Clear();

            // ۱. پشم‌ها (تمام ۱۶ رنگ رسمی ماینکرفت)
            string[] woolColorsEn = new string[] { "white", "orange", "magenta", "light_blue", "yellow", "lime", "pink", "gray", "silver", "cyan", "purple", "blue", "brown", "green", "red", "black" };
            string[] woolColorsFa = new string[] { "سفید", "نارنجی", "سرخابی", "آبی روشن", "زرد", "لیمویی", "صورتی", "خاکستری", "نقره‌ای", "سایان / فیروزه‌ای", "بنفش", "آبی", "قهوه‌ای", "سبز تیره", "قرمز", "سیاه" };
            for (int i = 0; i < woolColorsEn.Length; i++) {
                string key = "wool_colored_" + woolColorsEn[i];
                AddBlock(key, "Wool " + woolColorsEn[i], "پشم " + woolColorsFa[i], "پشم‌ها (۱۶ رنگ)", new Dictionary<string, string> { { "all", key } });
            }

            // ۲. شیشه‌های رنگی (تمام ۱۶ رنگ رسمی)
            for (int i = 0; i < woolColorsEn.Length; i++) {
                string key = "glass_" + woolColorsEn[i];
                AddBlock(key, "Glass " + woolColorsEn[i], "شیشه " + woolColorsFa[i], "شیشه‌ها (۱۶ رنگ)", new Dictionary<string, string> { { "all", key } });
            }
            AddBlock("glass", "Glass Clear", "شیشه شفاف ساده", "شیشه‌ها (۱۶ رنگ)", new Dictionary<string, string> { { "all", "glass" } });

            // ۳. سفال / تراکوتا رنگی (تمام ۱۶ رنگ رسمی)
            for (int i = 0; i < woolColorsEn.Length; i++) {
                string key = "hardened_clay_stained_" + woolColorsEn[i];
                AddBlock(key, "Terracotta " + woolColorsEn[i], "سفال " + woolColorsFa[i], "سفال / تراکوتا (۱۶ رنگ)", new Dictionary<string, string> { { "all", key } });
            }
            AddBlock("hardened_clay", "Hardened Clay", "سفال معمولی", "سفال / تراکوتا (۱۶ رنگ)", new Dictionary<string, string> { { "all", "hardened_clay" } });

            // ۴. زمین و سنگ‌ها
            AddBlock("grass_block", "Grass Block", "بلاک چمن", "زمین و سنگ", new Dictionary<string, string> { { "top", "grass_block_top" }, { "side", "grass_block_side" }, { "bottom", "dirt" } });
            AddBlock("dirt", "Dirt", "خاک معمولی", "زمین و سنگ", new Dictionary<string, string> { { "all", "dirt" } });
            AddBlock("coarse_dirt", "Coarse Dirt", "خاک درشت", "زمین و سنگ", new Dictionary<string, string> { { "all", "coarse_dirt" } });
            AddBlock("podzol", "Podzol", "پودزول", "زمین و سنگ", new Dictionary<string, string> { { "top", "podzol_top" }, { "side", "podzol_side" }, { "bottom", "dirt" } });
            AddBlock("stone", "Stone", "سنگ معمولی", "زمین و سنگ", new Dictionary<string, string> { { "all", "stone" } });
            AddBlock("granite", "Granite", "گرانیت", "زمین و سنگ", new Dictionary<string, string> { { "all", "stone_granite" } });
            AddBlock("granite_smooth", "Smooth Granite", "گرانیت صیقلی", "زمین و سنگ", new Dictionary<string, string> { { "all", "stone_granite_smooth" } });
            AddBlock("diorite", "Diorite", "دیوریت", "زمین و سنگ", new Dictionary<string, string> { { "all", "stone_diorite" } });
            AddBlock("diorite_smooth", "Smooth Diorite", "دیوریت صیقلی", "زمین و سنگ", new Dictionary<string, string> { { "all", "stone_diorite_smooth" } });
            AddBlock("andesite", "Andesite", "آندزیت", "زمین و سنگ", new Dictionary<string, string> { { "all", "stone_andesite" } });
            AddBlock("andesite_smooth", "Smooth Andesite", "آندزیت صیقلی", "زمین و سنگ", new Dictionary<string, string> { { "all", "stone_andesite_smooth" } });
            AddBlock("cobblestone", "Cobblestone", "قلوه‌سنگ", "زمین و سنگ", new Dictionary<string, string> { { "all", "cobblestone" } });
            AddBlock("mossy_cobblestone", "Mossy Cobblestone", "قلوه‌سنگ خزه‌دار", "زمین و سنگ", new Dictionary<string, string> { { "all", "cobblestone_mossy" } });
            AddBlock("bedrock", "Bedrock", "سنگ بستر (بدراک)", "زمین و سنگ", new Dictionary<string, string> { { "all", "bedrock" } });
            AddBlock("sand", "Sand", "شن کویر", "زمین و سنگ", new Dictionary<string, string> { { "all", "sand" } });
            AddBlock("red_sand", "Red Sand", "شن سرخ", "زمین و سنگ", new Dictionary<string, string> { { "all", "red_sand" } });
            AddBlock("gravel", "Gravel", "گراول / شن‌ریزه", "زمین و سنگ", new Dictionary<string, string> { { "all", "gravel" } });
            AddBlock("clay", "Clay", "خاک رس", "زمین و سنگ", new Dictionary<string, string> { { "all", "clay" } });
            AddBlock("ice", "Ice", "یخ", "زمین و سنگ", new Dictionary<string, string> { { "all", "ice" } });
            AddBlock("packed_ice", "Packed Ice", "یخ فشرده", "زمین و سنگ", new Dictionary<string, string> { { "all", "ice_packed" } });
            AddBlock("snow", "Snow", "برف", "زمین و سنگ", new Dictionary<string, string> { { "all", "snow" } });

            // ۵. چوب‌ها
            AddBlock("oak_planks", "Oak Planks", "تخته چوب بلوط", "چوب‌ها", new Dictionary<string, string> { { "all", "planks_oak" } });
            AddBlock("spruce_planks", "Spruce Planks", "تخته چوب کاج", "چوب‌ها", new Dictionary<string, string> { { "all", "planks_spruce" } });
            AddBlock("birch_planks", "Birch Planks", "تخته چوب توس", "چوب‌ها", new Dictionary<string, string> { { "all", "planks_birch" } });
            AddBlock("jungle_planks", "Jungle Planks", "تخته چوب جنگلی", "چوب‌ها", new Dictionary<string, string> { { "all", "planks_jungle" } });
            AddBlock("acacia_planks", "Acacia Planks", "تخته چوب اقاقیا", "چوب‌ها", new Dictionary<string, string> { { "all", "planks_acacia" } });
            AddBlock("dark_oak_planks", "Dark Oak Planks", "تخته چوب بلوط تیره", "چوب‌ها", new Dictionary<string, string> { { "all", "planks_big_oak" } });
            AddBlock("oak_log", "Oak Log", "کنده درخت بلوط", "چوب‌ها", new Dictionary<string, string> { { "top", "log_oak_top" }, { "side", "log_oak" }, { "bottom", "log_oak_top" } });
            AddBlock("spruce_log", "Spruce Log", "کنده درخت کاج", "چوب‌ها", new Dictionary<string, string> { { "top", "log_spruce_top" }, { "side", "log_spruce" }, { "bottom", "log_spruce_top" } });
            AddBlock("birch_log", "Birch Log", "کنده درخت توس", "چوب‌ها", new Dictionary<string, string> { { "top", "log_birch_top" }, { "side", "log_birch" }, { "bottom", "log_birch_top" } });
            AddBlock("oak_leaves", "Oak Leaves", "برگ درخت بلوط", "چوب‌ها", new Dictionary<string, string> { { "all", "leaves_oak" } });

            // ۶. سنگ‌های معدنی
            AddBlock("diamond_ore", "Diamond Ore", "سنگ معدن الماس", "سنگ‌های معدنی", new Dictionary<string, string> { { "all", "diamond_ore" } });
            AddBlock("diamond_block", "Diamond Block", "بلاک الماس", "سنگ‌های معدنی", new Dictionary<string, string> { { "all", "diamond_block" } });
            AddBlock("gold_ore", "Gold Ore", "سنگ معدن طلا", "سنگ‌های معدنی", new Dictionary<string, string> { { "all", "gold_ore" } });
            AddBlock("gold_block", "Gold Block", "بلاک طلا", "سنگ‌های معدنی", new Dictionary<string, string> { { "all", "gold_block" } });
            AddBlock("iron_ore", "Iron Ore", "سنگ معدن آهن", "سنگ‌های معدنی", new Dictionary<string, string> { { "all", "iron_ore" } });
            AddBlock("iron_block", "Iron Block", "بلاک آهن", "سنگ‌های معدنی", new Dictionary<string, string> { { "all", "iron_block" } });
            AddBlock("coal_ore", "Coal Ore", "سنگ معدن زغال‌سنگ", "سنگ‌های معدنی", new Dictionary<string, string> { { "all", "coal_ore" } });
            AddBlock("coal_block", "Coal Block", "بلاک زغال‌سنگ", "سنگ‌های معدنی", new Dictionary<string, string> { { "all", "coal_block" } });
            AddBlock("emerald_ore", "Emerald Ore", "سنگ معدن زمرد", "سنگ‌های معدنی", new Dictionary<string, string> { { "all", "emerald_ore" } });
            AddBlock("emerald_block", "Emerald Block", "بلاک زمرد", "سنگ‌های معدنی", new Dictionary<string, string> { { "all", "emerald_block" } });
            AddBlock("lapis_ore", "Lapis Ore", "سنگ لاجورد", "سنگ‌های معدنی", new Dictionary<string, string> { { "all", "lapis_ore" } });
            AddBlock("lapis_block", "Lapis Block", "بلاک لاجورد", "سنگ‌های معدنی", new Dictionary<string, string> { { "all", "lapis_block" } });
            AddBlock("redstone_ore", "Redstone Ore", "سنگ رداستون", "سنگ‌های معدنی", new Dictionary<string, string> { { "all", "redstone_ore" } });
            AddBlock("redstone_block", "Redstone Block", "بلاک رداستون", "سنگ‌های معدنی", new Dictionary<string, string> { { "all", "redstone_block" } });
            AddBlock("quartz_block", "Quartz Block", "بلاک کوارتز", "سنگ‌های معدنی", new Dictionary<string, string> { { "all", "quartz_block_side" } });
            AddBlock("obsidian", "Obsidian", "آبسیدین", "سنگ‌های معدنی", new Dictionary<string, string> { { "all", "obsidian" } });

            // ۷. ساختمانی و آجرها
            AddBlock("bricks", "Bricks", "آجر سرخ", "ساختمانی و سنگ", new Dictionary<string, string> { { "all", "brick" } });
            AddBlock("stonebrick", "Stone Bricks", "آجر سنگی", "ساختمانی و سنگ", new Dictionary<string, string> { { "all", "stonebrick" } });
            AddBlock("mossy_stonebrick", "Mossy Stone Bricks", "آجر سنگی خزه‌دار", "ساختمانی و سنگ", new Dictionary<string, string> { { "all", "stonebrick_mossy" } });
            AddBlock("cracked_stonebrick", "Cracked Stone Bricks", "آجر سنگی ترک‌خورده", "ساختمانی و سنگ", new Dictionary<string, string> { { "all", "stonebrick_cracked" } });
            AddBlock("bookshelf", "Bookshelf", "قفسه کتاب", "ساختمانی و سنگ", new Dictionary<string, string> { { "top", "planks_oak" }, { "side", "bookshelf" }, { "bottom", "planks_oak" } });
            AddBlock("sandstone", "Sandstone", "ماسه سنگ", "ساختمانی و سنگ", new Dictionary<string, string> { { "top", "sandstone_top" }, { "side", "sandstone_normal" }, { "bottom", "sandstone_bottom" } });
            AddBlock("sponge", "Sponge", "اسفنج", "ساختمانی و سنگ", new Dictionary<string, string> { { "all", "sponge" } });
            AddBlock("prismarine", "Prismarine", "پریسمارین", "ساختمانی و سنگ", new Dictionary<string, string> { { "all", "prismarine_rough" } });
            AddBlock("sea_lantern", "Sea Lantern", "فانوس دریایی", "ساختمانی و سنگ", new Dictionary<string, string> { { "all", "sea_lantern" } });

            // ۸. کاربردی و TNT
            AddBlock("crafting_table", "Crafting Table", "میز کار", "کاربردی و TNT", new Dictionary<string, string> { { "top", "crafting_table_top" }, { "side", "crafting_table_side" }, { "front", "crafting_table_front" }, { "bottom", "planks_oak" } });
            AddBlock("furnace", "Furnace", "کوره", "کاربردی و TNT", new Dictionary<string, string> { { "top", "furnace_top" }, { "side", "furnace_side" }, { "front", "furnace_front_off" }, { "bottom", "furnace_top" } });
            AddBlock("tnt", "TNT", "تی‌ان‌تی", "کاربردی و TNT", new Dictionary<string, string> { { "top", "tnt_top" }, { "side", "tnt_side" }, { "bottom", "tnt_bottom" } });
            AddBlock("anvil", "Anvil", "سندان", "کاربردی و TNT", new Dictionary<string, string> { { "top", "anvil_top_damaged_0" }, { "side", "anvil_base" }, { "bottom", "anvil_base" } });
            AddBlock("enchanting_table", "Enchanting Table", "میز اینچنت", "کاربردی و TNT", new Dictionary<string, string> { { "top", "enchanting_table_top" }, { "side", "enchanting_table_side" }, { "bottom", "enchanting_table_bottom" } });
            AddBlock("web", "Cobweb", "تار عنکبوت", "کاربردی و TNT", new Dictionary<string, string> { { "all", "web" } });

            // ۹. ندر و اند
            AddBlock("netherrack", "Netherrack", "ندرک", "ندر و اند", new Dictionary<string, string> { { "all", "netherrack" } });
            AddBlock("soul_sand", "Soul Sand", "شن ارواح", "ندر و اند", new Dictionary<string, string> { { "all", "soul_sand" } });
            AddBlock("glowstone", "Glowstone", "گلوستون نورانی", "ندر و اند", new Dictionary<string, string> { { "all", "glowstone" } });
            AddBlock("nether_brick", "Nether Bricks", "آجر ندر", "ندر و اند", new Dictionary<string, string> { { "all", "nether_brick" } });
            AddBlock("end_stone", "End Stone", "سنگ اِند", "ندر و اند", new Dictionary<string, string> { { "all", "end_stone" } });

            // ۱۰. آیتم‌های محبوب PvP
            AddBlock("diamond_sword", "Diamond Sword", "شمشیر الماسی", "آیتم‌های PvP", new Dictionary<string, string> { { "all", "diamond_sword" } }, true);
            AddBlock("iron_sword", "Iron Sword", "شمشیر آهنی", "آیتم‌های PvP", new Dictionary<string, string> { { "all", "iron_sword" } }, true);
            AddBlock("gold_sword", "Golden Sword", "شمشیر طلایی", "آیتم‌های PvP", new Dictionary<string, string> { { "all", "gold_sword" } }, true);
            AddBlock("golden_apple", "Golden Apple", "سیب طلایی (Gapple)", "آیتم‌های PvP", new Dictionary<string, string> { { "all", "apple_golden" } }, true);
            AddBlock("ender_pearl", "Ender Pearl", "اندر پرل", "آیتم‌های PvP", new Dictionary<string, string> { { "all", "ender_pearl" } }, true);
            AddBlock("bow", "Bow", "کمان", "آیتم‌های PvP", new Dictionary<string, string> { { "all", "bow_standby" } }, true);
            AddBlock("arrow", "Arrow", "تیر کمان", "آیتم‌های PvP", new Dictionary<string, string> { { "all", "arrow" } }, true);
            AddBlock("diamond_helmet", "Diamond Helmet", "کلاه‌خود الماس", "آیتم‌های PvP", new Dictionary<string, string> { { "all", "diamond_helmet" } }, true);
            AddBlock("diamond_chestplate", "Diamond Chestplate", "زره الماسی", "آیتم‌های PvP", new Dictionary<string, string> { { "all", "diamond_chestplate" } }, true);
            AddBlock("diamond_pickaxe", "Diamond Pickaxe", "کلنگ الماسی", "آیتم‌های PvP", new Dictionary<string, string> { { "all", "diamond_pickaxe" } }, true);
        }

        private void AddBlock(string id, string name, string faName, string cat, Dictionary<string, string> faces, bool isItem = false) {
            blocksList.Add(new BlockDef(id, name, faName, cat, faces, isItem));
        }

        private void GenerateDefaultTextures() {
            Random rnd = new Random(42);
            foreach (var b in blocksList) {
                foreach (var k in b.Faces.Values) {
                    if (!textures.ContainsKey(k)) {
                        textures[k] = CreateProceduralTexture(k, rnd);
                    }
                }
            }
        }

        private Bitmap CreateProceduralTexture(string key, Random rnd) {
            Bitmap bmp = new Bitmap(16, 16);
            Color baseColor = Color.FromArgb(120, 120, 120);

            if (key.Contains("grass_block_top")) baseColor = Color.FromArgb(85, 155, 45);
            else if (key.Contains("dirt") || key.Contains("podzol")) baseColor = Color.FromArgb(134, 96, 67);
            else if (key.Contains("sand")) baseColor = Color.FromArgb(219, 207, 163);
            else if (key.Contains("planks")) baseColor = Color.FromArgb(162, 130, 78);
            else if (key.Contains("diamond")) baseColor = Color.FromArgb(66, 192, 199);
            else if (key.Contains("gold") || key.Contains("apple_golden")) baseColor = Color.FromArgb(229, 185, 43);
            else if (key.Contains("iron")) baseColor = Color.FromArgb(220, 220, 220);
            else if (key.Contains("obsidian")) baseColor = Color.FromArgb(25, 18, 38);
            else if (key.Contains("tnt")) baseColor = Color.FromArgb(189, 51, 36);
            else if (key.Contains("brick")) baseColor = Color.FromArgb(150, 60, 45);
            else if (key.Contains("netherrack")) baseColor = Color.FromArgb(112, 38, 38);
            else if (key.Contains("glowstone")) baseColor = Color.FromArgb(176, 140, 68);
            else if (key.Contains("redstone")) baseColor = Color.FromArgb(239, 68, 68);
            else if (key.Contains("lapis")) baseColor = Color.FromArgb(37, 99, 235);
            else if (key.Contains("emerald")) baseColor = Color.FromArgb(16, 185, 129);
            else if (key.Contains("wool_colored_orange")) baseColor = Color.FromArgb(234, 88, 12);
            else if (key.Contains("wool_colored_magenta")) baseColor = Color.FromArgb(192, 38, 211);
            else if (key.Contains("wool_colored_light_blue")) baseColor = Color.FromArgb(56, 189, 248);
            else if (key.Contains("wool_colored_yellow")) baseColor = Color.FromArgb(250, 204, 21);
            else if (key.Contains("wool_colored_lime")) baseColor = Color.FromArgb(132, 204, 22);
            else if (key.Contains("wool_colored_pink")) baseColor = Color.FromArgb(244, 114, 182);
            else if (key.Contains("wool_colored_cyan")) baseColor = Color.FromArgb(6, 182, 212);
            else if (key.Contains("wool_colored_purple")) baseColor = Color.FromArgb(147, 51, 234);
            else if (key.Contains("wool_colored_blue")) baseColor = Color.FromArgb(29, 78, 216);
            else if (key.Contains("wool_colored_green")) baseColor = Color.FromArgb(22, 101, 52);
            else if (key.Contains("wool_colored_red")) baseColor = Color.FromArgb(185, 28, 28);
            else if (key.Contains("wool_colored_black")) baseColor = Color.FromArgb(20, 20, 20);
            else if (key.Contains("wool")) baseColor = Color.FromArgb(220, 220, 220);

            for (int x = 0; x < 16; x++) {
                for (int y = 0; y < 16; y++) {
                    int var = rnd.Next(-18, 19);
                    int r = Math.Min(255, Math.Max(0, baseColor.R + var));
                    int g = Math.Min(255, Math.Max(0, baseColor.G + var));
                    int bCol = Math.Min(255, Math.Max(0, baseColor.B + var));
                    bmp.SetPixel(x, y, Color.FromArgb(r, g, bCol));
                }
            }

            if (key == "grass_block_side") {
                for (int x = 0; x < 16; x++) {
                    int hang = 2 + (x % 3 == 0 ? 2 : 1);
                    for (int y = 0; y < hang; y++) bmp.SetPixel(x, y, Color.FromArgb(85, 155, 45));
                }
            }

            return bmp;
        }

        private void GenerateDefaultLogo() {
            bmpPackLogo = new Bitmap(64, 64);
            using (Graphics g = Graphics.FromImage(bmpPackLogo)) {
                g.Clear(Color.FromArgb(15, 23, 42));
                using (Pen p = new Pen(Color.FromArgb(16, 185, 129), 2)) {
                    g.DrawRectangle(p, 2, 2, 60, 60);
                }
                using (Brush bGreen = new SolidBrush(Color.FromArgb(16, 185, 129))) {
                    g.FillRectangle(bGreen, 16, 16, 32, 10);
                }
                using (Brush bBrown = new SolidBrush(Color.FromArgb(134, 96, 67))) {
                    g.FillRectangle(bBrown, 16, 26, 32, 22);
                }
            }
            if (picPackLogo != null) picPackLogo.Image = bmpPackLogo;
        }

        private void PopulateBlocksUI() {
            FilterBlocks();
        }

        private void RenderCurrentPage() {
            if (flowBlocksGrid == null) return;

            int totalItems = filteredBlocks.Count;
            int totalPages = Math.Max(1, (int)Math.Ceiling((double)totalItems / BlocksPerPage));
            if (currentBlockPage >= totalPages) currentBlockPage = totalPages - 1;
            if (currentBlockPage < 0) currentBlockPage = 0;

            if (lblPageInfo != null) {
                lblPageInfo.Text = string.Format("صفحه {0} از {1} (مجموع {2} بافت)", currentBlockPage + 1, totalPages, totalItems);
            }
            if (btnPrevPage != null) btnPrevPage.Enabled = (currentBlockPage > 0);
            if (btnFirstPage != null) btnFirstPage.Enabled = (currentBlockPage > 0);
            if (btnNextPage != null) btnNextPage.Enabled = (currentBlockPage < totalPages - 1);
            if (btnLastPage != null) btnLastPage.Enabled = (currentBlockPage < totalPages - 1);

            flowBlocksGrid.SuspendLayout();

            // آزادسازی کامل هندل‌های کنترل‌های قبلی جهت جلوگیری قطعی از کمبود هندل Win32
            while (flowBlocksGrid.Controls.Count > 0) {
                Control c = flowBlocksGrid.Controls[0];
                flowBlocksGrid.Controls.RemoveAt(0);
                c.Dispose();
            }

            int startIndex = currentBlockPage * BlocksPerPage;
            int count = Math.Min(BlocksPerPage, totalItems - startIndex);

            for (int idx = 0; idx < count; idx++) {
                var b = filteredBlocks[startIndex + idx];
                Panel card = new Panel {
                    Size = new Size(130, 175),
                    BackColor = (activeBlock != null && activeBlock.Id == b.Id) ? Color.FromArgb(30, 58, 85) : Color.FromArgb(25, 33, 50),
                    Margin = new Padding(6),
                    BorderStyle = BorderStyle.FixedSingle,
                    Cursor = Cursors.Hand
                };

                string mainKey = b.Faces.ContainsKey("top") ? b.Faces["top"] : (b.Faces.ContainsKey("all") ? b.Faces["all"] : (b.Faces.ContainsKey("side") ? b.Faces["side"] : b.Id));
                PictureBox pic = new PictureBox {
                    Location = new Point(33, 8),
                    Size = new Size(64, 64),
                    SizeMode = PictureBoxSizeMode.StretchImage,
                    Image = textures.ContainsKey(mainKey) ? textures[mainKey] : null,
                    Cursor = Cursors.Hand
                };

                Label lblName = new Label {
                    Text = b.FaName,
                    Location = new Point(5, 76),
                    Size = new Size(120, 20),
                    TextAlign = ContentAlignment.MiddleCenter,
                    ForeColor = Color.White,
                    Font = new Font("Tahoma", 8f, FontStyle.Bold),
                    Cursor = Cursors.Hand
                };

                Label lblEn = new Label {
                    Text = b.Name,
                    Location = new Point(5, 96),
                    Size = new Size(120, 16),
                    TextAlign = ContentAlignment.MiddleCenter,
                    ForeColor = Color.FromArgb(148, 163, 184),
                    Font = new Font("Tahoma", 7f),
                    Cursor = Cursors.Hand
                };

                Label lblBadge = new Label {
                    Text = IsBlockModified(b) ? "✔ ادیت شده" : "پیش‌فرض",
                    Location = new Point(5, 114),
                    Size = new Size(120, 18),
                    TextAlign = ContentAlignment.MiddleCenter,
                    ForeColor = IsBlockModified(b) ? Color.FromArgb(6, 182, 212) : Color.Gray,
                    Font = new Font("Tahoma", 7.5f),
                    Cursor = Cursors.Hand
                };

                Button btnSelectBlock = new Button {
                    Text = "🎨 ادیت این بافت",
                    Location = new Point(5, 136),
                    Size = new Size(120, 28),
                    BackColor = (activeBlock != null && activeBlock.Id == b.Id) ? Color.FromArgb(16, 185, 129) : Color.FromArgb(30, 41, 59),
                    ForeColor = (activeBlock != null && activeBlock.Id == b.Id) ? Color.Black : Color.White,
                    FlatStyle = FlatStyle.Flat,
                    Font = new Font("Tahoma", 7.5f, FontStyle.Bold),
                    Cursor = Cursors.Hand
                };
                btnSelectBlock.FlatAppearance.BorderSize = 0;

                BlockDef capturedBlock = b;
                EventHandler selectHandler = (s, e) => {
                    SelectBlock(capturedBlock.Id);
                    RenderCurrentPage();
                    tabControl.SelectedIndex = 1;
                };

                card.Click += selectHandler;
                pic.Click += selectHandler;
                lblName.Click += selectHandler;
                lblEn.Click += selectHandler;
                lblBadge.Click += selectHandler;
                btnSelectBlock.Click += selectHandler;

                card.Controls.AddRange(new Control[] { pic, lblName, lblEn, lblBadge, btnSelectBlock });
                flowBlocksGrid.Controls.Add(card);
            }
            flowBlocksGrid.ResumeLayout();
        }

        private bool IsBlockModified(BlockDef b) {
            foreach (var k in b.Faces.Values) {
                if (modifiedKeys.Contains(k)) return true;
            }
            return false;
        }

        private void SelectBlock(string id) {
            activeBlock = blocksList.Find(x => x.Id == id);
            if (activeBlock == null) return;

            if (lblActiveStudioBlock != null) {
                lblActiveStudioBlock.Text = "بلاک فعال: " + activeBlock.FaName + " (" + activeBlock.Id + ")";
            }

            activeFace = "all";
            UpdateFaceSelectorButtons();

            string key = GetActiveTextureKey();
            if (textures.ContainsKey(key)) {
                currentEditingBitmap = new Bitmap(textures[key]);
                editResolution = currentEditingBitmap.Width;
                picPixelCanvas.Invalidate();
            }
            if (pic3DCubePreview != null) pic3DCubePreview.Invalidate();
        }

        private void UpdateFaceSelectorButtons() {
            if (flowFaceButtons == null || activeBlock == null) return;
            flowFaceButtons.Controls.Clear();

            var faceOptions = new List<KeyValuePair<string, string>>();
            if (activeBlock.Faces.ContainsKey("all")) {
                faceOptions.Add(new KeyValuePair<string, string>("all", "تمام وجه‌ها (یکپارچه)"));
            } else {
                faceOptions.Add(new KeyValuePair<string, string>("all", "تمام وجه‌ها"));
                if (activeBlock.Faces.ContainsKey("top")) faceOptions.Add(new KeyValuePair<string, string>("top", "وجه بالا (Top)"));
                if (activeBlock.Faces.ContainsKey("side")) faceOptions.Add(new KeyValuePair<string, string>("side", "وجه کناره (Side)"));
                if (activeBlock.Faces.ContainsKey("front")) faceOptions.Add(new KeyValuePair<string, string>("front", "وجه روبرو (Front)"));
                if (activeBlock.Faces.ContainsKey("bottom")) faceOptions.Add(new KeyValuePair<string, string>("bottom", "وجه پایین (Bottom)"));
            }

            foreach (var opt in faceOptions) {
                Button btn = new Button {
                    Text = opt.Value,
                    Size = new Size(130, 28),
                    BackColor = (activeFace == opt.Key) ? Color.FromArgb(6, 182, 212) : Color.FromArgb(30, 41, 59),
                    ForeColor = (activeFace == opt.Key) ? Color.Black : Color.White,
                    FlatStyle = FlatStyle.Flat,
                    Margin = new Padding(2),
                    Font = new Font("Tahoma", 8f, FontStyle.Bold),
                    Cursor = Cursors.Hand
                };
                string capturedKey = opt.Key;
                btn.Click += (s, e) => {
                    activeFace = capturedKey;
                    foreach (Control c in flowFaceButtons.Controls) {
                        Button b = c as Button;
                        if (b != null) { b.BackColor = Color.FromArgb(30, 41, 59); b.ForeColor = Color.White; }
                    }
                    btn.BackColor = Color.FromArgb(6, 182, 212);
                    btn.ForeColor = Color.Black;

                    string key = GetActiveTextureKey();
                    if (textures.ContainsKey(key)) {
                        currentEditingBitmap = new Bitmap(textures[key]);
                        editResolution = currentEditingBitmap.Width;
                        picPixelCanvas.Invalidate();
                    }
                };
                flowFaceButtons.Controls.Add(btn);
            }
        }

        private string GetActiveTextureKey() {
            if (activeBlock == null) return "stone";
            if (activeFace == "all") {
                if (activeBlock.Faces.ContainsKey("all")) return activeBlock.Faces["all"];
                if (activeBlock.Faces.ContainsKey("top")) return activeBlock.Faces["top"];
                if (activeBlock.Faces.ContainsKey("side")) return activeBlock.Faces["side"];
            }
            if (activeBlock.Faces.ContainsKey(activeFace)) return activeBlock.Faces[activeFace];
            return "stone";
        }

        private void PromptAddCustomBlock() {
            string name = Microsoft.VisualBasic.Interaction.InputBox("نام بافت سفارشی را وارد کنید:\n(مثال: diamond_sword یا ruby_block)", "افزودن بافت سفارشی", "custom_block");
            if (!string.IsNullOrEmpty(name)) {
                string clean = name.Trim().ToLowerInvariant().Replace(' ', '_');
                BlockDef nb = new BlockDef(clean, clean, "سفارشی (" + clean + ")", "سفارشی", new Dictionary<string, string> { { "all", clean } });
                blocksList.Insert(0, nb);
                textures[clean] = new Bitmap(16, 16);
                modifiedKeys.Add(clean);
                UpdateCategoriesUI();
                PopulateBlocksUI();
                SelectBlock(clean);
                tabControl.SelectedIndex = 1;
            }
        }

        // ========================================================
        // عکس و بوم نقاشی
        // ========================================================
        private void LoadUserPhoto() {
            using (OpenFileDialog ofd = new OpenFileDialog { Filter = "عکس (*.jpg;*.jpeg;*.png;*.bmp;*.webp)|*.jpg;*.jpeg;*.png;*.bmp;*.webp" }) {
                if (ofd.ShowDialog() == DialogResult.OK) {
                    try {
                        originalPhoto = new Bitmap(ofd.FileName);
                        picPhotoPreview.Image = originalPhoto;
                        ProcessPhoto();
                    } catch (Exception ex) { MessageBox.Show("خطا در باز کردن عکس: " + ex.Message); }
                }
            }
        }

        private void ProcessPhoto() {
            if (originalPhoto == null) return;
            int size = rdo32.Checked ? 32 : 16;

            int minDim = Math.Min(originalPhoto.Width, originalPhoto.Height);
            int sx = (originalPhoto.Width - minDim) / 2;
            int sy = (originalPhoto.Height - minDim) / 2;

            Bitmap cropped = new Bitmap(minDim, minDim);
            using (Graphics g = Graphics.FromImage(cropped)) {
                g.DrawImage(originalPhoto, new Rectangle(0, 0, minDim, minDim), new Rectangle(sx, sy, minDim, minDim), GraphicsUnit.Pixel);
            }

            convertedPhoto = ResizeNearest(cropped, size, size);

            int b = trkBrightness.Value;
            int c = trkContrast.Value;
            float factor = (259f * (c + 255f)) / (255f * (259f - c));

            for (int x = 0; x < size; x++) {
                for (int y = 0; y < size; y++) {
                    Color px = convertedPhoto.GetPixel(x, y);
                    int r = px.R + b;
                    int g = px.G + b;
                    int bl = px.B + b;

                    r = (int)(factor * (r - 128) + 128);
                    g = (int)(factor * (g - 128) + 128);
                    bl = (int)(factor * (bl - 128) + 128);

                    r = Math.Min(255, Math.Max(0, r));
                    g = Math.Min(255, Math.Max(0, g));
                    bl = Math.Min(255, Math.Max(0, bl));

                    convertedPhoto.SetPixel(x, y, Color.FromArgb(r, g, bl));
                }
            }

            picPhotoPreview.Image = convertedPhoto;
        }

        private Bitmap ResizeNearest(Bitmap src, int w, int h) {
            Bitmap result = new Bitmap(w, h);
            using (Graphics g = Graphics.FromImage(result)) {
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.DrawImage(src, 0, 0, w, h);
            }
            return result;
        }

        private void ApplyConvertedPhotoToActiveBlock() {
            if (convertedPhoto == null) { MessageBox.Show("لطفاً ابتدا یک عکس انتخاب کنید!"); return; }
            if (activeBlock == null) return;

            if (activeFace == "all") {
                foreach (var k in activeBlock.Faces.Values) {
                    textures[k] = new Bitmap(convertedPhoto);
                    modifiedKeys.Add(k);
                }
            } else if (activeBlock.Faces.ContainsKey(activeFace)) {
                string k = activeBlock.Faces[activeFace];
                textures[k] = new Bitmap(convertedPhoto);
                modifiedKeys.Add(k);
            }

            currentEditingBitmap = new Bitmap(convertedPhoto);
            editResolution = currentEditingBitmap.Width;
            picPixelCanvas.Invalidate();
            if (pic3DCubePreview != null) pic3DCubePreview.Invalidate();
            PopulateBlocksUI();

            MessageBox.Show("عکس با موفقیت روی «" + activeBlock.FaName + "» اعمال شد! 🎯");
        }

        private void SendPhotoToDrawingCanvas() {
            if (convertedPhoto == null) { MessageBox.Show("لطفاً ابتدا یک عکس انتخاب کنید!"); return; }
            SaveUndo();
            currentEditingBitmap = new Bitmap(convertedPhoto);
            editResolution = currentEditingBitmap.Width;
            picPixelCanvas.Invalidate();
            if (pic3DCubePreview != null) pic3DCubePreview.Invalidate();
        }

        private void PicPixelCanvas_Paint(object sender, PaintEventArgs e) {
            e.Graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
            e.Graphics.PixelOffsetMode = PixelOffsetMode.Half;

            int cw = picPixelCanvas.Width;
            int ch = picPixelCanvas.Height;

            if (currentEditingBitmap != null) {
                e.Graphics.DrawImage(currentEditingBitmap, 0, 0, cw, ch);
            }

            int res = editResolution > 0 ? editResolution : 16;
            float stepX = (float)cw / res;
            float stepY = (float)ch / res;

            using (Pen gridPen = new Pen(Color.FromArgb(35, 255, 255, 255), 1)) {
                for (int i = 0; i <= res; i++) {
                    e.Graphics.DrawLine(gridPen, i * stepX, 0, i * stepX, ch);
                    e.Graphics.DrawLine(gridPen, 0, i * stepY, cw, i * stepY);
                }
            }
        }

        private void PicPixelCanvas_MouseDown(object sender, MouseEventArgs e) {
            if (currentEditingBitmap == null) return;
            SaveUndo();
            isMouseDownOnCanvas = true;
            ApplyDrawTool(e.X, e.Y);
        }

        private void PicPixelCanvas_MouseMove(object sender, MouseEventArgs e) {
            if (isMouseDownOnCanvas) ApplyDrawTool(e.X, e.Y);
        }

        private void PicPixelCanvas_MouseUp(object sender, MouseEventArgs e) {
            isMouseDownOnCanvas = false;
        }

        private void ApplyDrawTool(int mouseX, int mouseY) {
            if (currentEditingBitmap == null) return;
            int res = editResolution;
            int px = (int)((float)mouseX / picPixelCanvas.Width * res);
            int py = (int)((float)mouseY / picPixelCanvas.Height * res);

            if (px < 0 || px >= res || py < 0 || py >= res) return;

            if (currentTool == "pencil") SetPixelsWithBrushSize(px, py, currentDrawColor);
            else if (currentTool == "eraser") SetPixelsWithBrushSize(px, py, Color.Transparent);
            else if (currentTool == "picker") { currentDrawColor = currentEditingBitmap.GetPixel(px, py); currentTool = "pencil"; }
            else if (currentTool == "bucket") FloodFill(currentEditingBitmap, px, py, currentDrawColor);
            else if (currentTool == "spray") ApplySprayBrush(px, py, currentDrawColor);

            picPixelCanvas.Invalidate();
            if (pic3DCubePreview != null) pic3DCubePreview.Invalidate();
        }

        private void SetPixelsWithBrushSize(int cx, int cy, Color col) {
            int res = editResolution;
            int r = brushSize - 1;
            for (int x = cx; x <= cx + r; x++) {
                for (int y = cy; y <= cy + r; y++) {
                    if (x >= 0 && x < res && y >= 0 && y < res) {
                        currentEditingBitmap.SetPixel(x, y, col);
                    }
                }
            }
        }

        private void ApplySprayBrush(int cx, int cy, Color col) {
            int res = editResolution;
            Random rnd = new Random();
            for (int i = 0; i < 4; i++) {
                int ox = rnd.Next(-2, 3);
                int oy = rnd.Next(-2, 3);
                int x = cx + ox;
                int y = cy + oy;
                if (x >= 0 && x < res && y >= 0 && y < res) {
                    currentEditingBitmap.SetPixel(x, y, col);
                }
            }
        }

        private void FloodFill(Bitmap bmp, int startX, int startY, Color fillCol) {
            Color targetCol = bmp.GetPixel(startX, startY);
            if (targetCol.ToArgb() == fillCol.ToArgb()) return;

            int w = bmp.Width;
            int h = bmp.Height;
            Queue<Point> q = new Queue<Point>();
            q.Enqueue(new Point(startX, startY));
            bool[,] visited = new bool[w, h];

            while (q.Count > 0) {
                Point p = q.Dequeue();
                int x = p.X;
                int y = p.Y;

                if (x < 0 || x >= w || y < 0 || y >= h) continue;
                if (visited[x, y]) continue;
                visited[x, y] = true;

                if (bmp.GetPixel(x, y).ToArgb() == targetCol.ToArgb()) {
                    bmp.SetPixel(x, y, fillCol);
                    q.Enqueue(new Point(x + 1, y));
                    q.Enqueue(new Point(x - 1, y));
                    q.Enqueue(new Point(x, y + 1));
                    q.Enqueue(new Point(x, y - 1));
                }
            }
        }

        private void SaveUndo() {
            if (currentEditingBitmap != null) {
                undoStack.Push(new Bitmap(currentEditingBitmap));
                if (undoStack.Count > 25) {
                    var list = new List<Bitmap>(undoStack);
                    list.RemoveAt(list.Count - 1);
                    undoStack = new Stack<Bitmap>(list);
                }
            }
        }

        private void Undo() {
            if (undoStack.Count > 0) {
                currentEditingBitmap = undoStack.Pop();
                editResolution = currentEditingBitmap.Width;
                picPixelCanvas.Invalidate();
                if (pic3DCubePreview != null) pic3DCubePreview.Invalidate();
            }
        }

        private void ClearCanvas() {
            if (currentEditingBitmap == null) return;
            SaveUndo();
            using (Graphics g = Graphics.FromImage(currentEditingBitmap)) {
                g.Clear(Color.FromArgb(120, 120, 120));
            }
            picPixelCanvas.Invalidate();
            if (pic3DCubePreview != null) pic3DCubePreview.Invalidate();
        }

        private void SaveCanvasToActiveBlock() {
            if (currentEditingBitmap == null || activeBlock == null) return;
            string key = GetActiveTextureKey();
            textures[key] = new Bitmap(currentEditingBitmap);
            modifiedKeys.Add(key);
            PopulateBlocksUI();
            if (pic3DCubePreview != null) pic3DCubePreview.Invalidate();
            MessageBox.Show("طرح شما روی بافت «" + key + "» ذخیره شد! ✔");
        }

        // ========================================================
        // ذخیره خروجی مستقیم در فینیکس لانچر
        // ========================================================
        private void ExportDirectToPhoenixLauncher() {
            try {
                if (!Directory.Exists(phoenixPacksDir)) Directory.CreateDirectory(phoenixPacksDir);

                string safeName = txtPackName.Text.Trim().Replace(' ', '_');
                string targetZip = Path.Combine(phoenixPacksDir, safeName + ".zip");

                BuildAndSaveZip(targetZip);

                DialogResult dr = MessageBox.Show(
                    "پک شما با موفقیت مستقیماً در پوشه ریسورس‌پک‌ها ذخیره شد!\n\n" +
                    "مسیر فایل:\n" + targetZip + "\n\n" +
                    "آیا مایلید پوشه ریسورس‌پک‌ها باز شود؟",
                    "ذخیره مستقیم در بازی 🎉",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Information
                );

                if (dr == DialogResult.Yes) {
                    OpenPacksFolderInExplorer();
                }

                LoadPhoenixPacksList();
            } catch (Exception ex) {
                MessageBox.Show("خطا در ذخیره پک در پوشه بازی:\n" + ex.Message, "خطا", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ExportZipFileCustom() {
            using (SaveFileDialog sfd = new SaveFileDialog {
                Filter = "Minecraft Resource Pack (*.zip)|*.zip",
                FileName = txtPackName.Text.Trim().Replace(' ', '_') + ".zip"
            }) {
                if (sfd.ShowDialog() == DialogResult.OK) {
                    try {
                        BuildAndSaveZip(sfd.FileName);
                        MessageBox.Show("پک با موفقیت ذخیره شد:\n" + sfd.FileName, "عملیات موفق", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    } catch (Exception ex) {
                        MessageBox.Show("خطا در ایجاد فایل ZIP:\n" + ex.Message, "خطا", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void BuildAndSaveZip(string zipPath) {
            if (File.Exists(zipPath)) File.Delete(zipPath);

            int packFormat = 1;
            int idx = cmbVersion.SelectedIndex;
            int[] formats = new int[] { 1, 34, 15, 6, 3 };
            if (idx >= 0 && idx < formats.Length) packFormat = formats[idx];

            using (ZipArchive zip = ZipFile.Open(zipPath, ZipArchiveMode.Create)) {
                string packDesc = txtPackDesc.Text.Trim();
                if (!packDesc.Contains("play.picomine.com")) {
                    packDesc += " §8| §aServer: §eplay.picomine.com";
                }
                string mcmetaJson = "{\n  \"pack\": {\n    \"pack_format\": " + packFormat + ",\n    \"description\": \"" + packDesc.Replace("\"", "\\\"").Replace("\r\n", " ") + "\"\n  }\n}";
                ZipArchiveEntry metaEntry = zip.CreateEntry("pack.mcmeta");
                using (StreamWriter sw = new StreamWriter(metaEntry.Open(), Encoding.UTF8)) {
                    sw.Write(mcmetaJson);
                }

                if (bmpPackLogo != null) {
                    ZipArchiveEntry logoEntry = zip.CreateEntry("pack.png");
                    using (Stream s = logoEntry.Open()) {
                        bmpPackLogo.Save(s, ImageFormat.Png);
                    }
                }

                // همیشه تمام بافت‌ها ذخیره می‌شوند تا هیچ بافتی در پک از قلم نیفتد
                IEnumerable<string> exportKeys = textures.Keys;

                foreach (string k in exportKeys) {
                    if (textures.ContainsKey(k)) {
                        var foundBlock = blocksList.Find(x => x.Faces.ContainsValue(k));
                        bool isItem = (foundBlock != null && foundBlock.IsItem);

                        byte[] imgBytes;
                        using (MemoryStream ms = new MemoryStream()) {
                            textures[k].Save(ms, ImageFormat.Png);
                            imgBytes = ms.ToArray();
                        }

                        if (isItem) {
                            ZipArchiveEntry e1 = zip.CreateEntry("assets/minecraft/textures/items/" + k + ".png");
                            using (Stream s = e1.Open()) s.Write(imgBytes, 0, imgBytes.Length);

                            ZipArchiveEntry e2 = zip.CreateEntry("assets/minecraft/textures/item/" + k + ".png");
                            using (Stream s = e2.Open()) s.Write(imgBytes, 0, imgBytes.Length);
                        } else {
                            ZipArchiveEntry e1 = zip.CreateEntry("assets/minecraft/textures/blocks/" + k + ".png");
                            using (Stream s = e1.Open()) s.Write(imgBytes, 0, imgBytes.Length);

                            ZipArchiveEntry e2 = zip.CreateEntry("assets/minecraft/textures/block/" + k + ".png");
                            using (Stream s = e2.Open()) s.Write(imgBytes, 0, imgBytes.Length);
                        }
                    }
                }
            }
        }
    }
}
