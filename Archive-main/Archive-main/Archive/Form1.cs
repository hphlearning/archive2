using IWshRuntimeLibrary; // 必须添加这一句
using PaddleOCRSharp;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using static Archive.DriverManageForm;
using File = System.IO.File; // 防止和 IWshRuntimeLibrary 里的 File 冲突


namespace Archive
{
    public partial class Form1 : Form
    {
        // ================= 变量定义 =================
        private List<DriverInfo> allDrivers = new List<DriverInfo>();
        private Queue<string> pendingImages = new Queue<string>();
        private string currentImagePath = "";
        private string currentDetectedPlate = "";
        // ... 以前的变量 ...
        private string _cachedName = ""; // ★ 新增：用来暂存阿姨复制的名字
        // CSV 配置
        private const int PLATE_COL_INDEX = 1;
        private const int NAME_COL_INDEX = 17;
        // ================= 变量定义 =================
        // 移除 const，改为变量
        private string currentTownName = "未命名镇区";
        private string targetCsvName = "";
        // ... 其他变量保持不变
        // ... 原有的变量 ...

        // 🧠 新增：后悔药变量
        private string _lastSavedFilePath = "";   // 上次保存生成的文件的路径 (比如 D:\...\司机-张三.jpg)
        private string _lastSourceImagePath = ""; // 上次那张原始图片的路径 (比如 C:\...\temp.jpg)

        public Form1()
        {
            InitializeComponent();
            this.KeyPreview = true;
            this.KeyDown += new KeyEventHandler(Form1_KeyDown);

            // 🔥 新增：开启拖拽大门
            this.AllowDrop = true;
            // 🔥 新增：绑定拖拽事件
            this.DragEnter += new DragEventHandler(Form1_DragEnter);
            this.DragDrop += new DragEventHandler(Form1_DragDrop);

            // 🔥 新增：绑定关闭事件 (埋下一颗定时炸弹，关窗即爆)
            this.FormClosed += new FormClosedEventHandler(Form1_FormClosed);
            // 👇👇👇 加上这一句！！绑定输入框的按键事件 👇👇👇
            this.txtEditName.KeyDown += new KeyEventHandler(txtEditName_KeyDown);
        }




        private void CreateDesktopShortcut()
        {
            try
            {
                // 1. 获取桌面路径
                string desktopPath = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);

                // 2. 核心修改：直接提取当前窗口的标题作为快捷方式的文件名
                // this.Text 此时的值就是 "校车归档助手 - 道滘专用版" 这种格式
                string cleanTitle = this.Text;

                // 过滤掉 Windows 文件名不允许的特殊字符（以防万一）
                foreach (char c in Path.GetInvalidFileNameChars())
                {
                    cleanTitle = cleanTitle.Replace(c, '_');
                }

                string shortcutPath = Path.Combine(desktopPath, $"{cleanTitle}.lnk");

                // 3. 创建快捷方式
                WshShell shell = new WshShell();
                IWshShortcut shortcut = (IWshShortcut)shell.CreateShortcut(shortcutPath);

                shortcut.TargetPath = Application.ExecutablePath; // 指向现在的 Archive.exe
                shortcut.WorkingDirectory = AppDomain.CurrentDomain.BaseDirectory; // 设置起始位置为当前文件夹
                shortcut.Description = cleanTitle;
                shortcut.IconLocation = Application.ExecutablePath; // 使用程序自带的蓝色小图标

                shortcut.Save();

                MessageBox.Show($"✅ 桌面快捷方式已生成：\n【{cleanTitle}】", "操作成功");
            }
            catch (Exception ex)
            {
                MessageBox.Show("创建快捷方式失败：" + ex.Message);
            }
        }


        private void Form1_Load(object sender, EventArgs e)
        {
            // =================================================================
            // 🔒 智能时间锁 + 🛠️ 上帝模式 (支持现场续费)
            // =================================================================

            string masterPassword = "admin888"; // 你的后门密码
            string licensePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "license.key");
            bool isAuthorized = false;

            // ================= 1. 读取配置文件 (核心修改) =================
            string configPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "config.txt");

            // 🧹 启动时先清理上次可能残留的垃圾
            try { if (Directory.Exists("Temp_Clipboard")) Directory.Delete("Temp_Clipboard", true); } catch { }

            if (File.Exists(configPath))
            {
                try
                {
                    var lines = File.ReadAllLines(configPath);
                    foreach (var line in lines)
                    {
                        if (line.StartsWith("TownName="))
                            currentTownName = line.Split('=')[1].Trim();
                        if (line.StartsWith("CsvFileName="))
                            targetCsvName = line.Split('=')[1].Trim();
                    }
                }
                catch { MessageBox.Show("配置文件读取失败，将使用默认设置。"); }
            }
            else
            {
                // 如果没有配置文件，给个默认值或者报错
                MessageBox.Show("缺少 config.txt 配置文件！");
                targetCsvName = "默认表格.csv";
            }

            // 更新一下窗口标题，让用户知道自己在哪个镇的软件里
            this.Text = $"校车归档助手 - {currentTownName}专用版";


            // =================================================================
            // 🟢 缺失的拼图：读取并验证 license.key
            // =================================================================
            if (File.Exists(licensePath))
            {
                try
                {
                    // 1. 读取文件里的乱码
                    string encryptedDate = File.ReadAllText(licensePath);

                    // 2. 解密 (Base64 -> 字符串)
                    byte[] bytes = Convert.FromBase64String(encryptedDate);
                    string decryptedDate = Encoding.UTF8.GetString(bytes);

                    // 3. 转换成日期进行比对
                    DateTime expireDate = DateTime.Parse(decryptedDate);

                    // 4. 如果还没过期，就授权通过
                    if (DateTime.Now <= expireDate)
                    {
                        isAuthorized = true;
                    }
                }
                catch
                {
                    // 如果文件被篡改或格式不对，保持 isAuthorized = false
                }
            }
            // =================================================================

            // --- 2. 验证失败，召唤上帝 ---
            if (!isAuthorized)
            {
                string input = ShowInputDialog("🔴 软件授权已过期！\n\n请输入管理员密码强制进入：", "安全拦截");

                if (input == masterPassword)
                {
                    // --- 密码正确！询问是否顺便“续费” ---
                    DialogResult result = MessageBox.Show(
                        "管理员身份确认！\n\n【是否要更新授权文件？】\n\n点“是” -> 输入新日期，永久修复过期问题。\n点“否” -> 仅本次临时进入，下次还得输密码。",
                        "上帝模式", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

                    if (result == DialogResult.Yes)
                    {
                        // 弹窗让输入新日期
                        string newDateStr = ShowInputDialog("请输入新的截止日期 (格式: 2026-12-31)：", "延长有效期");

                        // 尝试保存新日期
                        try
                        {
                            DateTime newDate = DateTime.Parse(newDateStr); // 检查格式对不对

                            // 加密 (日期 -> Base64)
                            byte[] bytes = Encoding.UTF8.GetBytes(newDate.ToString("yyyy-MM-dd"));
                            string newLicenseCode = Convert.ToBase64String(bytes);

                            // 写入文件
                            File.WriteAllText(licensePath, newLicenseCode);

                            MessageBox.Show($"✅ 续费成功！\n有效期已延长至：{newDate:yyyy-MM-dd}", "操作完成");
                        }
                        catch
                        {
                            MessageBox.Show("❌ 日期格式不对！(请输入如 2026-12-31)\n本次将仅临时进入。", "设置失败");
                        }
                    }
                    else
                    {
                        MessageBox.Show("已进入临时维护模式。", "上帝模式");
                    }
                }
                else
                {
                    MessageBox.Show("密码错误，系统退出。", "拒绝访问");
                    Application.Exit();
                    return;
                }
            }
            // =================================================================

            LoadCsvData();

            

        }


       

        // 放到 Form1 类里面，当作辅助工具
        private class ImageAnalysisResult
        {
            public bool IsConfident { get; set; } // 是否可以自动保存
            public string FinalPlate { get; set; }
            public string FinalName { get; set; }
            public bool IsDriver { get; set; } // 是司机还是照管员
        }

        // 🧠 核心大脑：只负责分析，不负责显示
        // =================================================================
        // 🧠 核心大脑修正版：名字提取优先级 (文件名 > Excel)
        // =================================================================
        // =================================================================
        // 🧠 核心大脑修复版：修复“字符串长度为零”的报错
        // =================================================================
        // =================================================================
        // 🧠 核心大脑最终版：严禁 Excel 覆盖照管员名字
        // =================================================================
        private ImageAnalysisResult AnalyzeImageFile(string filePath)
        {
            string fileName = Path.GetFileNameWithoutExtension(filePath);
            string detectedPlate = "";
            string extractedNameFromText = ""; // 只存从文件名里扣出来的名字
            string finalName = "";
            string timeSuffix = "";

            // 1. 预判身份：文件名里有没有写“照管员”？
            string[] caretakerKeywords = { "照管员", "照管人", "管人", "跟车", "阿姨", "老师" };
            bool isCaretakerFile = caretakerKeywords.Any(k => fileName.Contains(k));

            // 默认是司机，除非发现了照管员关键词
            bool isDriverRole = !isCaretakerFile;

            // --- A. 抓车牌 ---
            int indexYue = fileName.IndexOf("粤");
            if (indexYue != -1 && fileName.Length >= indexYue + 7)
            {
                detectedPlate = fileName.Substring(indexYue, 7);
                if (fileName.Length >= indexYue + 8)
                {
                    char c = fileName[indexYue + 7];
                    if ((c >= '0' && c <= '9') || (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z'))
                    {
                        detectedPlate = fileName.Substring(indexYue, 8);
                    }
                }
            }

            // --- B. 抓时间后缀 ---
            string[] times = { "上午", "下午", "早上", "中午", "晚上" };
            foreach (var t in times)
            {
                if (fileName.Contains(t))
                {
                    timeSuffix = t;
                    break;
                }
            }

            // --- C. 强力扣字 (只从文件名里找名字) ---
            // 只有当找到了车牌，我们才能通过“剔除法”找到名字
            if (!string.IsNullOrEmpty(detectedPlate))
            {
                string temp = fileName;

                // 1. 剔除车牌
                temp = temp.Replace(detectedPlate, "");

                // 2. 剔除时间 (加了非空判断，修复 oldValue 报错)
                if (!string.IsNullOrEmpty(timeSuffix)) temp = temp.Replace(timeSuffix, "");

                // 3. 剔除所有干扰词 (冒号、关键词、空格、副本、测试)
                foreach (var kw in caretakerKeywords) temp = temp.Replace(kw, ""); // 剔除照管员关键词
                temp = temp.Replace("司机", "").Replace(":", "").Replace("：", "")
                           .Replace("test", "").Replace("测试", "").Replace("副本", "")
                           .Replace(" ", "").Replace("(", "").Replace(")", "").Replace("（", "").Replace("）", "")
                           .Trim();

                // 4. 剩下的如果长度合适，那就是名字！
                if (temp.Length >= 2 && temp.Length <= 4)
                {
                    extractedNameFromText = temp;
                }
            }

            // --- D. 最终裁决 (最关键的一步) ---

            if (isCaretakerFile)
            {
                // 💎 情况一：这是照管员的文件
                // 铁律：绝对不去查 Excel！

                if (!string.IsNullOrEmpty(extractedNameFromText))
                {
                    finalName = extractedNameFromText; // 用文件名里的名字 (比如 江嘉炜)
                }
                else
                {
                    finalName = "未知照管员"; // 没提取到名字，也不能用司机的名字顶替
                }
            }
            else
            {
                // 💎 情况二：这是司机的文件 (或者没写身份)

                if (!string.IsNullOrEmpty(extractedNameFromText))
                {
                    finalName = extractedNameFromText; // 优先信赖文件名
                }
                else
                {
                    // 只有在这时候，才允许去查 Excel
                    var matchedDriver = allDrivers.FirstOrDefault(d => fileName.Contains(d.Plate));
                    if (matchedDriver != null)
                    {
                        detectedPlate = matchedDriver.Plate; // 修正车牌
                        finalName = matchedDriver.Name;      // 使用表格里的司机名 (丁志森)
                    }
                }
            }

            // --- E. 返回结果 ---
            // 只有当【车牌】和【名字】都有了，且名字不是"未知照管员"，才算自信
            bool isConfident = !string.IsNullOrEmpty(detectedPlate) &&
                               !string.IsNullOrEmpty(finalName) &&
                               finalName != "未知照管员";

            return new ImageAnalysisResult
            {
                IsConfident = isConfident,
                FinalPlate = detectedPlate,
                FinalName = finalName + timeSuffix, // 把时间加回去
                IsDriver = isDriverRole
            };
        }

        // 🔍 辅助函数：根据车牌查学校
        private string GetSchoolByPlate(string plate)
        {
            if (string.IsNullOrEmpty(plate)) return "";

            // 去 allDrivers 列表里找，只要车牌对得上就行
            // (注意：LoadCsvData 必须已经把学校读进去了)
            var driver = allDrivers.FirstOrDefault(d => d.Plate == plate);

            if (driver != null && !string.IsNullOrEmpty(driver.School))
            {
                return driver.School;
            }

            return ""; // 找不到或是没填学校，就返回空
        }





        // =================================================================
        // 🚀 升级版：自动归档 + 自动补充名单
        // =================================================================
        // =================================================================
        // 🚀 修复版：自动归档 + 自动补充名单 + 关键词增强防误判
        // =================================================================
        // =================================================================
        // 🚀 最终逻辑修正版：文件名关键词 > Excel 身份
        // =================================================================
        // =================================================================
        // 🚀 逻辑完美修复版：关键词拥有最高解释权
        // =================================================================
        private void AutoBatchProcess(string dirPath)
        {
            var files = Directory.GetFiles(dirPath, "*.*", SearchOption.AllDirectories)
                        .Where(s => s.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) ||
                                    s.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                        .ToList();

            int successCount = 0;
            int newEntryCount = 0;
            pendingImages.Clear();

            // ⛔ 照管员关键词 (只要文件名有这些，绝对按照管员处理)
            string[] caretakerKeywords = { "照管员", "照管人", "管人", "跟车", "阿姨", "老师" };

            foreach (var file in files)
            {
                string fileNameOnly = Path.GetFileName(file);
                var result = AnalyzeImageFile(file); // 初步分析

                if (result.IsConfident)
                {
                    // 1. 准备纯净的名字
                    string rawName = result.FinalName.Replace("上午", "").Replace("下午", "")
                                                     .Replace("早上", "").Replace("中午", "").Replace("晚上", "");

                    // 2. 查 Excel 是否存在
                    bool exists = allDrivers.Any(d => d.Plate == result.FinalPlate);

                    // 3. 如果是陌生人，先加到系统 (GB2312写入)
                    if (!exists)
                    {
                        AddNewDriverToSystem(result.FinalPlate, rawName);
                        newEntryCount++;
                    }

                    // ============================================================
                    // 🔥 身份判定核心 (Fix: 这里的逻辑优先级做了重大调整)
                    // ============================================================

                    bool finalIsDriver = true; // 默认先假设是司机

                    // 检查文件名是否有“照管员”铁证
                    bool fileSaysCaretaker = caretakerKeywords.Any(k => fileNameOnly.Contains(k));

                    if (fileSaysCaretaker)
                    {
                        // 💎 情况A：文件名里写了“照管人”
                        // 动作：直接强制为照管员 (忽略 Excel 的记录，忽略一切)
                        finalIsDriver = false;
                    }
                    else
                    {
                        // 💎 情况B：文件名没写身份
                        if (exists)
                        {
                            // 如果 Excel 里有他，就按 CSV 匹配的结果 (AnalyzeImageFile 里的判断)
                            // 通常 CSV 没标记身份，但我们假设 CSV 里的主要是司机
                            // 除非 AnalyzeImageFile 本身发现了“司机”关键词
                            finalIsDriver = result.IsDriver;

                            // 补丁：如果文件名既没写司机也没写照管员，但他在 Excel 里，默认当司机处理
                            if (!fileNameOnly.Contains("司机")) finalIsDriver = true;
                        }
                        else
                        {
                            // 如果是新人，且没写“照管人”，默认当司机
                            finalIsDriver = true;
                        }
                    }

                    // 4. 执行保存
                    SaveImage(result.FinalPlate, result.FinalName, file, finalIsDriver);
                    successCount++;
                }
                else
                {
                    pendingImages.Enqueue(file);
                }
            }

            RefreshDriverStatus(); // 刷新进度

            string msg = $"⚡ 处理完成！\n\n" +
                         $"✅ 自动归档：{successCount} 张\n" +
                         $"🆕 新增名单：{newEntryCount} 人\n" +
                         $"❓ 需人工确认：{pendingImages.Count} 张";

            MessageBox.Show(msg, "智能分流结果");
            ShowNextImage();
        }

        // =================================================================
        // 🔧 新增功能：发现新面孔，自动写入 CSV 表格
        // =================================================================
        // =================================================================
        // 🔧 乱码终极修复版：强制使用 GB2312 编码写入，讨好 Excel
        // =================================================================
        private void AddNewDriverToSystem(string plate, string name)
        {
            try
            {
                // 1. 防止重复添加 (内存去重)
                if (allDrivers.Any(d => d.Plate == plate)) return;

                // 2. 更新内存列表 (让进度条立马能看到)
                var newDriver = new DriverInfo
                {
                    Plate = plate,
                    Name = name,
                    IsDone = true // 刚处理完，直接打钩
                };
                allDrivers.Add(newDriver);

                // 3. 构造 CSV 数据行
                int maxCols = 20;
                string[] cols = new string[maxCols];
                for (int i = 0; i < maxCols; i++) cols[i] = "";

                cols[PLATE_COL_INDEX] = plate; // 车牌
                cols[NAME_COL_INDEX] = name;   // 名字
                string line = string.Join(",", cols);

                // 4. 写入文件 (核心修复：GB2312)
                string csvPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, targetCsvName);

                // 🔥 使用 GB2312 编码追加写入
                // System.Text.Encoding.GetEncoding("GB2312") 是解决乱码的关键
                using (StreamWriter sw = new StreamWriter(csvPath, true, System.Text.Encoding.GetEncoding("GB2312")))
                {
                    sw.WriteLine(line);
                }

                Console.WriteLine($"已自动收录新司机：{plate} - {name}");
            }
            catch (Exception ex)
            {
                Console.WriteLine("写入表格失败：" + ex.Message);
            }
        }

        // =================================================================
        // 📦 缺失的零件：用来制造“输入框”的辅助工具
        // (请把它放在 Form1_Load 的大括号外面，但在 class Form1 里面)
        // =================================================================
        public static string ShowInputDialog(string text, string caption)
        {
            Form prompt = new Form()
            {
                Width = 400,
                Height = 200,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                Text = caption,
                StartPosition = FormStartPosition.CenterScreen,
                MaximizeBox = false,
                MinimizeBox = false
            };

            Label textLabel = new Label() { Left = 30, Top = 20, Width = 320, Text = text, Height = 50 };
            TextBox textBox = new TextBox() { Left = 30, Top = 80, Width = 320, PasswordChar = '*' }; // 密码显示为星号
            Button confirmation = new Button() { Text = "确定", Left = 250, Width = 100, Top = 120, DialogResult = DialogResult.OK };

            prompt.Controls.Add(textBox);
            prompt.Controls.Add(confirmation);
            prompt.Controls.Add(textLabel);
            prompt.AcceptButton = confirmation;

            return prompt.ShowDialog() == DialogResult.OK ? textBox.Text : "";
        }

        // 1. 读取 CSV
        // 1. 读取 CSV (支持一车多人、一人多车)
        private void LoadCsvData()
        {
            string csvPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, targetCsvName);

            if (!File.Exists(csvPath))
            {
                MessageBox.Show($"未找到表格文件！\n请确保【{targetCsvName}】在软件目录下。");
                return;
            }
            try
            {
                var lines = File.ReadAllLines(csvPath, Encoding.Default);
                allDrivers.Clear();

                string lastSchoolName = "";

                // ✅ 修正点 1：学校在 E 列，所以索引是 4
                int colIndexPlate = 1;  // B列
                int colIndexSchool = 4; // E列 (之前是3，改为4)
                int colIndexName = 17;  // R列

                for (int i = 1; i < lines.Length; i++)
                {
                    var line = lines[i];
                    if (string.IsNullOrWhiteSpace(line)) continue;

                    var cols = line.Split(',');

                    // ✅ 修正点 2：确保这一行够长，能读到第4列
                    if (cols.Length > colIndexName && cols.Length > colIndexSchool)
                    {
                        // 获取学校 (E列)
                        string currentSchool = cols[colIndexSchool].Trim();
                        if (!string.IsNullOrEmpty(currentSchool))
                        {
                            lastSchoolName = currentSchool;
                        }

                        string rawPlate = cols[colIndexPlate].Trim().Replace("\"", "");
                        string rawName = cols[colIndexName].Trim();

                        if (string.IsNullOrEmpty(rawName)) continue;

                        // 裂变逻辑 (保持不变)
                        char[] separators = new char[] { '、', '/', ' ' };
                        if (rawName.IndexOfAny(separators) != -1)
                        {
                            string[] multipleNames = rawName.Split(separators, StringSplitOptions.RemoveEmptyEntries);
                            foreach (var singleName in multipleNames)
                            {
                                allDrivers.Add(new DriverInfo
                                {
                                    School = lastSchoolName,
                                    Name = singleName.Trim(),
                                    Plate = rawPlate,
                                    IsDone = false
                                });
                            }
                        }
                        else
                        {
                            allDrivers.Add(new DriverInfo
                            {
                                School = lastSchoolName,
                                Name = rawName,
                                Plate = rawPlate,
                                IsDone = false
                            });
                        }
                    }
                }

                listBoxDrivers.DataSource = null;
                listBoxDrivers.DataSource = allDrivers;
                RefreshDriverStatus();
                this.Text = $"校车归档助手 ({currentTownName}) - 已加载 {allDrivers.Count} 人";
            }
            catch (Exception ex)
            {
                MessageBox.Show("表格读取错误：" + ex.Message);
            }
        }

        // 2. 加载文件夹
        private void btnLoadFolder_Click(object sender, EventArgs e)
        {
            FolderBrowserDialog dialog = new FolderBrowserDialog();
            if (dialog.ShowDialog() == DialogResult.OK) LoadImagesFromDirectory(dialog.SelectedPath);
        }

        // 3. 加载压缩包
        // =================================================================
        // 🚀 新增功能：微信压缩包拖拽直连
        // =================================================================

        // 1. 鼠标拖着东西进来了：先看看是不是文件？
        private void Form1_DragEnter(object sender, DragEventArgs e)
        {
            // 如果拖进来的是“文件”，鼠标变成“复制”图标；否则变成“禁止”图标
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                e.Effect = DragDropEffects.Copy;
            }
            else
            {
                e.Effect = DragDropEffects.None;
            }
        }

        // 2. 鼠标松手了：吞掉文件，开始处理
        // =================================================================
        // 🖱️ 拖拽事件修复：支持 压缩包、文件夹、以及 单张图片！
        // =================================================================
        private void Form1_DragDrop(object sender, DragEventArgs e)
        {
            try
            {
                // 拿到拖进来的所有文件路径
                string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);

                if (files.Length > 0)
                {
                    // 如果拖进来多个，我们优先处理第一个，或者把它们都加进去
                    // 这里为了简单，支持一次拖进来的一堆图片

                    // 1. 先判断第一个文件是什么类型
                    string firstFile = files[0];

                    if (firstFile.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                    {
                        // A. 如果是压缩包 -> 解压
                        ProcessZipFile(firstFile);
                    }
                    else if (Directory.Exists(firstFile))
                    {
                        // B. 如果是文件夹 -> 加载文件夹
                        LoadImagesFromDirectory(firstFile);
                    }
                    else
                    {
                        // C. 🔥 新增：如果是图片文件 (jpg, png, bmp...)
                        // 先检查一下是不是支持的图片格式
                        var validExtensions = new[] { ".jpg", ".jpeg", ".png", ".bmp" };

                        // 筛选出所有有效的图片 (防止阿姨混进去一个 excel 文件)
                        var imageFiles = files.Where(f => validExtensions.Any(ext => f.EndsWith(ext, StringComparison.OrdinalIgnoreCase))).ToList();

                        if (imageFiles.Count > 0)
                        {
                            // 1. 清空之前的队列 (专心处理新拖进来的)
                            pendingImages.Clear();

                            // 2. 把拖进来的图片都加进去
                            foreach (var img in imageFiles)
                            {
                                pendingImages.Enqueue(img);
                            }

                            // 3. 马上显示第一张！
                            ShowNextImage();

                            // 4. 给个声音反馈
                            System.Media.SystemSounds.Asterisk.Play();
                            if (lblStatus != null) lblStatus.Text = $"已加载 {imageFiles.Count} 张图片";
                        }
                        else
                        {
                            MessageBox.Show("不支持该文件格式！\n请拖入 图片(.jpg/.png)、压缩包(.zip) 或 文件夹。");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("拖拽识别失败：" + ex.Message);
            }
        }

        // 3. 重构：把解压逻辑提取出来，大家一起用
        // =================================================================
        // 🔇 改造点 2：拖入压缩包，自动刷新，不需要确认
        // =================================================================
        private void ProcessZipFile(string zipPath)
        {
            try
            {
                if (lblStatus != null) lblStatus.Text = "正在解压...";
                Application.DoEvents();

                string tempDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Temp_Unzip");
                if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
                Directory.CreateDirectory(tempDir);

                ZipFile.ExtractToDirectory(zipPath, tempDir, Encoding.GetEncoding("GB2312"));

                // =========================================================
                // 🔥 改造点：弹窗询问阿姨是否要“一键起飞”
                // =========================================================
                DialogResult result = MessageBox.Show(
                    "解压完成！是否启用【全自动归档】模式？\n\n" +
                    "✅ 点击“是”：系统会自动处理能识别的照片，您只需处理剩下的。\n" +
                    "❌ 点击“否”：按老规矩，一张张人工过目。",
                    "极速模式", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

                if (result == DialogResult.Yes)
                {
                    // 🚀 启动自动引擎
                    if (lblStatus != null) lblStatus.Text = "正在进行AI智能归档...";
                    Application.DoEvents(); // 防止界面卡死
                    AutoBatchProcess(tempDir);
                }
                else
                {
                    // 🐢 老模式
                    LoadImagesFromDirectory(tempDir);
                    System.Media.SystemSounds.Asterisk.Play();
                    if (lblStatus != null) lblStatus.Text = "✅ 准备就绪";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("解压/处理失败：" + ex.Message);
            }
        }

        // 4. 原来的按钮点击事件 (现在只需要调用上面那个函数)
        private void btnLoadArchive_Click(object sender, EventArgs e)
        {
            OpenFileDialog dialog = new OpenFileDialog();
            dialog.Filter = "压缩包|*.zip|所有文件|*.*"; // 暂时屏蔽rar，免得报错
            if (dialog.ShowDialog() == DialogResult.OK)
            {
                ProcessZipFile(dialog.FileName);
            }
        }

        private void LoadImagesFromDirectory(string path)
        {
            var files = Directory.GetFiles(path, "*.*", SearchOption.AllDirectories)
                                    .Where(s => s.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) ||
                                                s.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                                    .OrderBy(f => f).ToList();
            pendingImages.Clear();
            foreach (var f in files) pendingImages.Enqueue(f);
            ShowNextImage();
        }

        // =========================================================
        // 🔥 4. 核心：显示图片 (智能提取 + 自动勾选司机)
        // =========================================================
        // =========================================================
        // 🔥 核心：显示图片 (修改版：保持身份勾选状态)
        // =========================================================
        // 修复版：显示图片 (去除结束弹窗)
        // =================================================================
        // 🔥 5. 核心：显示图片 (已修复报错 + 防空逻辑)
        // =================================================================
        private void ShowNextImage()
        {
            // A. 如果队列里有图
            if (pendingImages.Count > 0)
            {
                currentImagePath = pendingImages.Dequeue();

                // 尝试读取图片流 (防止文件占用)
                try
                {
                    using (var fs = new FileStream(currentImagePath, FileMode.Open, FileAccess.Read))
                    {
                        pictureBoxPreview.Image = Image.FromStream(fs);
                    }
                }
                catch { }

                string fileName = Path.GetFileNameWithoutExtension(currentImagePath);
                if (lblStatus != null) lblStatus.Text = $"当前: {fileName}\n剩余: {pendingImages.Count} 张";

                // 重置 UI
                txtEditName.Text = "";

                // 重置左侧列表 (必须先断开再连上)
                listBoxDrivers.DataSource = null;
                listBoxDrivers.DataSource = allDrivers;
                listBoxDrivers.ClearSelected();
                currentDetectedPlate = "";

                // B. 智能抓取车牌 (过滤汉字)
                int indexYue = fileName.IndexOf("粤");
                if (indexYue != -1 && fileName.Length >= indexYue + 7)
                {
                    currentDetectedPlate = fileName.Substring(indexYue, 7);
                    if (fileName.Length >= indexYue + 8)
                    {
                        char c = fileName[indexYue + 7];
                        if ((c >= '0' && c <= '9') || (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z'))
                        {
                            currentDetectedPlate = fileName.Substring(indexYue, 8);
                        }
                    }
                }

                // C. 匹配表格
                foreach (var driver in allDrivers)
                {
                    if (fileName.Contains(driver.Plate))
                    {
                        listBoxDrivers.SelectedItem = driver;
                        currentDetectedPlate = driver.Plate;
                        break;
                    }
                }

                // D. 抓时间后缀
                string timeSuffix = "";
                string[] times = { "上午", "下午", "早上", "中午", "晚上" };
                foreach (var t in times) { if (fileName.Contains(t)) { timeSuffix = t; break; } }

                // E. 填入名字
                if (listBoxDrivers.SelectedItem != null)
                {
                    var d = listBoxDrivers.SelectedItem as DriverInfo;
                    txtEditName.Text = d.Name + timeSuffix;
                }
                else
                {
                    txtEditName.Text = timeSuffix;
                }

                UpdateFileNamePreview();
            }
            // 🛑 B. 如果队列空了 (Count == 0)
            else
            {
                // 1. 彻底清空状态
                currentImagePath = null;
                pictureBoxPreview.Image = null;
                txtEditName.Text = "";

                // 2. 根据模式显示不同提示
                if (chkAutoClipboard != null && chkAutoClipboard.Checked)
                {
                    // 模式 A：正在连续复制 -> 提示继续
                    if (lblStatus != null) lblStatus.Text = "⏳ 队列已空，请去微信复制下一张图片...";
                }
                else
                {
                    // 模式 B：普通模式 -> 提示结束
                    if (lblStatus != null) lblStatus.Text = "🎉 全部完成！已无剩余图片。";
                    System.Media.SystemSounds.Asterisk.Play();
                }
            }

            // 尝试读取图片流...
            try
            {
                using (var fs = new FileStream(currentImagePath, FileMode.Open, FileAccess.Read))
                {
                    pictureBoxPreview.Image = Image.FromStream(fs);
                }
            }
            catch { }

            // ... (中间更新状态栏文字的代码不变) ...

            // 👇👇👇【在这里插入】自动 OCR 逻辑 👇👇👇
            // 如果勾选了“自动OCR”，并且当前没有自动匹配到车牌 (currentDetectedPlate 为空)
            // 或者是想强制每张都识别，就调用它
            if (chkAutoOCR != null && chkAutoOCR.Checked)
            {
                // 稍微延时一点点让界面先画出来，不然会感觉卡
                Application.DoEvents();
                PerformOCR(); // 直接自动识别！
            }
            // 👆👆👆 插入结束 👆👆👆

        }

        // =========================================================
        // 🔥 5. 实时预览 (支持身份切换)
        // =========================================================
        // 5. 实时预览 (支持识别手打车牌)
        // 修复版：预览逻辑 (严防汉字混入车牌)
        // 5. 实时预览 (修复版：确保黄江模式也能看到蓝色预览字)
        private void UpdateFileNamePreview()
        {
            string finalPlate = "";

            // ... (保持原有的获取车牌逻辑不变) ...
            // A. 列表选中
            var selectedDriver = listBoxDrivers.SelectedItem as DriverInfo;
            if (selectedDriver != null) finalPlate = selectedDriver.Plate;
            else if (!string.IsNullOrEmpty(currentDetectedPlate)) finalPlate = currentDetectedPlate;
            else
            {
                // ... (手写识别车牌逻辑) ...
                string text = txtEditName.Text;
                int idx = text.IndexOf("粤");
                if (idx != -1 && text.Length >= idx + 7)
                {
                    finalPlate = text.Substring(idx, 7);
                    if (text.Length >= idx + 8)
                    {
                        char c = text[idx + 7];
                        if ((c >= '0' && c <= '9') || (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z'))
                            finalPlate = text.Substring(idx, 8);
                    }
                }
            }

            string finalName = txtEditName.Text.Trim();
            if (!string.IsNullOrEmpty(finalPlate)) finalName = finalName.Replace(finalPlate, "").Trim();

            if (lblFileNamePreview != null)
            {
                if (string.IsNullOrEmpty(finalPlate))
                {
                    lblFileNamePreview.Text = "❌ 缺车牌";
                    lblFileNamePreview.ForeColor = Color.Red;
                }
                else
                {
                    string ext = Path.GetExtension(currentImagePath);
                    if (string.IsNullOrEmpty(ext)) ext = ".jpg";

                    // 🔥🔥🔥 核心修改开始 🔥🔥🔥

                    // 1. 准备前缀变量
                    string schoolPrefix = "";

                    // 2. 如果勾选了“带学校前缀”，就去查学校
                    if (chkAddSchoolPrefix.Checked)
                    {
                        string school = GetSchoolByPlate(finalPlate);
                        if (!string.IsNullOrEmpty(school))
                        {
                            schoolPrefix = school;
                        }
                    }

                    string preview = "";

                    // 3. 组合文件名 (支持 黄江极简模式 和 普通模式)
                    if (chkSimpleMode.Checked)
                    {
                        // 极简模式：[学校][车牌][姓名]
                        preview = $"{schoolPrefix}{finalPlate}{finalName}{ext}";
                    }
                    else
                    {
                        // 普通模式：[学校][身份]-[车牌]-[姓名]
                        string rolePrefix = (chkIsDriver != null && chkIsDriver.Checked) ? "司机-" : "照管员-";
                        preview = $"{schoolPrefix}{rolePrefix}{finalPlate}-{finalName}{ext}";
                    }
                    // 🔥🔥🔥 核心修改结束 🔥🔥🔥

                    lblFileNamePreview.Text = "将保存为: " + preview;

                    lblFileNamePreview.ForeColor = Color.Blue;
                    lblFileNamePreview.Visible = true;

                    // 👇👇👇【在这里加上这一句】👇👇👇
                    //TryLoadAvatar(finalName
                    //// 现在改成：
                    TryLoadAvatar(finalPlate, finalName);

                }
            }
        }


        // =================================================================
        // 👤 核心功能：根据名字找照片 (自动过滤时间后缀)
        // =================================================================
        // =================================================================
        // 👤 核心功能：智能模糊查找照片 (支持长文件名)
        // =================================================================
        private void TryLoadAvatar(string plate, string name)
        {
            // 1. 基础检查
            if (picAvatar == null) return;
            picAvatar.Visible = false; // 先默认隐藏，找到了再显示

            string appDir = AppDomain.CurrentDomain.BaseDirectory;
            string avatarDir = Path.Combine(appDir, "司机头像库");

            if (!Directory.Exists(avatarDir)) return;

            // 2. 获取文件夹里所有的图片文件
            // (虽然每次读目录稍微慢点，但几十几百张图完全没感觉，这样能保证你新加图后不用重启)
            var allFiles = Directory.GetFiles(avatarDir, "*.*");

            string foundFile = null;

            // ---------------------------------------------------------
            // 🔍 策略 A：【王牌】按车牌找 (最准确，因为车牌唯一)
            // ---------------------------------------------------------
            if (!string.IsNullOrEmpty(plate) && plate.Length > 5)
            {
                // 只要文件名里包含这个车牌 (例如 "黄江...粤SK1702...jpg")
                foundFile = allFiles.FirstOrDefault(f =>
                    Path.GetFileName(f).ToUpper().Contains(plate.ToUpper()));
            }

            // ---------------------------------------------------------
            // 🔍 策略 B：【替补】按名字找 (如果车牌没找到)
            // ---------------------------------------------------------
            if (string.IsNullOrEmpty(foundFile) && !string.IsNullOrEmpty(name) && name.Length >= 2)
            {
                // 先把名字弄干净 (去掉上午/下午)
                string cleanName = name.Replace("上午", "").Replace("下午", "")
                                       .Replace("早上", "").Replace("晚上", "").Trim();

                // 只要文件名里包含这个名字 (例如 "...杨富泽1.jpg")
                if (cleanName.Length >= 2)
                {
                    foundFile = allFiles.FirstOrDefault(f =>
                        Path.GetFileName(f).Contains(cleanName));
                }
            }

            // 3. 显示图片
            if (!string.IsNullOrEmpty(foundFile))
            {
                try
                {
                    // 释放旧图 (防止内存泄露)
                    if (picAvatar.Image != null)
                    {
                        picAvatar.Image.Dispose();
                        picAvatar.Image = null;
                    }

                    // 加载新图 (用流读取，不占用文件)
                    using (var fs = new FileStream(foundFile, FileMode.Open, FileAccess.Read))
                    {
                        picAvatar.Image = Image.FromStream(fs);
                    }
                    picAvatar.Visible = true; // 找到了，显示！
                }
                catch
                {
                    // 如果图片损坏读不出来，就拉倒
                }
            }
        }


        // 勾选“我是司机” -> 更新预览
        private void chkIsDriver_CheckedChanged(object sender, EventArgs e)
        {
            UpdateFileNamePreview();
        }

        // 2. 列表选中事件：逻辑微调
        private void listBoxDrivers_SelectedIndexChanged(object sender, EventArgs e)
        {
            // 🔥 关键修改：如果你正在输入框里打字，列表的变动就不要回填给输入框了！
            // 否则你刚打一个字，它就自动把你剩下的字覆盖了，非常难受。
            if (txtEditName.Focused)
            {
                // 仅更新预览文字，不干扰你打字
                UpdateFileNamePreview();
                return;
            }

            // 如果不是在打字（比如你是用鼠标点的列表），那就照旧填入
            var selectedDriver = listBoxDrivers.SelectedItem as DriverInfo;
            if (selectedDriver != null)
            {
                string currentText = txtEditName.Text;
                string timeSuffix = "";
                // 保留时间后缀 (如果有的话)
                if (currentText.Contains("下午")) timeSuffix = "下午";
                else if (currentText.Contains("上午")) timeSuffix = "上午";
                else if (currentText.Contains("早上")) timeSuffix = "早上";

                txtEditName.Text = selectedDriver.Name + timeSuffix;
                // 传入车牌和名字
                TryLoadAvatar(selectedDriver.Plate, selectedDriver.Name);
            }

            UpdateFileNamePreview();
        }

        // 1. 输入框打字事件：实现“搜索过滤”功能
        private void txtEditName_TextChanged(object sender, EventArgs e)
        {
            // 只有当你亲手打字的时候才过滤 (防止代码自动填入时列表乱跳)
            if (txtEditName.Focused)
            {
                string text = txtEditName.Text.Trim().ToUpper(); // 转大写，方便匹配

                if (string.IsNullOrEmpty(text))
                {
                    // 如果删光了 -> 显示全部司机
                    listBoxDrivers.DataSource = null;
                    listBoxDrivers.DataSource = allDrivers;
                }
                else
                {
                    // 开始筛选：车牌包含 OR 名字包含 (模糊搜索)
                    var filtered = allDrivers.Where(d =>
                        d.Plate.ToUpper().Contains(text) ||
                        d.Name.Contains(text)
                    ).ToList();

                    // 更新左侧列表
                    listBoxDrivers.DataSource = null;
                    listBoxDrivers.DataSource = filtered;

                    // 💡 智能体验：如果搜到了结果，默认帮你选中第一个
                    // 这样你输完 "2078" 直接按回车就行了，不用再按向下键
                    if (filtered.Count > 0)
                    {
                        listBoxDrivers.SelectedIndex = 0;
                    }
                }
            }

            // 更新预览文字
            UpdateFileNamePreview();
        }

        // 3. 键盘操控事件：上下键选人，回车键保存
        // =================================================================
        // ⌨️ 输入框按键：Enter 选人，Shift+Enter 归档
        // =================================================================
        private void txtEditName_KeyDown(object sender, KeyEventArgs e)
        {
            // ⬇️ 向下键：选中列表下一个
            if (e.KeyCode == Keys.Down)
            {
                e.Handled = true;
                if (listBoxDrivers.Items.Count > 0)
                {
                    int nextIndex = listBoxDrivers.SelectedIndex + 1;
                    if (nextIndex < listBoxDrivers.Items.Count)
                        listBoxDrivers.SelectedIndex = nextIndex;
                }
            }
            // ⬆️ 向上键：选中列表上一个
            else if (e.KeyCode == Keys.Up)
            {
                e.Handled = true;
                if (listBoxDrivers.Items.Count > 0)
                {
                    int prevIndex = listBoxDrivers.SelectedIndex - 1;
                    if (prevIndex >= 0)
                        listBoxDrivers.SelectedIndex = prevIndex;
                }
            }
            // ↩️ 回车键 (关键分流逻辑)
            else if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true; // 静音

                // 情况 A：按了 Shift + Enter -> 🚀 直接归档
                if (e.Shift)
                {
                    btnConfirm.PerformClick();
                }
                // 情况 B：只按了 Enter -> ✍️ 只是选中名字，不保存！
                else
                {
                    var selectedDriver = listBoxDrivers.SelectedItem as DriverInfo;
                    if (selectedDriver != null)
                    {
                        // 1. 保留时间后缀 (例如：上午/下午)
                        string currentText = txtEditName.Text;
                        string timeSuffix = "";
                        if (currentText.Contains("下午")) timeSuffix = "下午";
                        else if (currentText.Contains("上午")) timeSuffix = "上午";
                        else if (currentText.Contains("早上")) timeSuffix = "早上";
                        else if (currentText.Contains("中午")) timeSuffix = "中午";
                        else if (currentText.Contains("晚上")) timeSuffix = "晚上";

                        // 2. 填入名字 + 时间
                        txtEditName.Text = selectedDriver.Name + timeSuffix;

                        // 3. 把光标移到最后，方便你继续微调
                        txtEditName.SelectionStart = txtEditName.Text.Length;
                    }
                }
            }
        }


        private void listBoxDrivers_DoubleClick(object sender, EventArgs e)
        {
            btnConfirm.PerformClick();
        }

        // 8. 按钮：确认归档
        // 8. 按钮：确认归档 (终极版：支持手打车牌)
        // 修复版：确认保存 (逻辑同步修复)
        private void btnConfirm_Click(object sender, EventArgs e)
        {
            string finalPlate = "";

            // A. 列表选中
            var selectedDriver = listBoxDrivers.SelectedItem as DriverInfo;
            if (selectedDriver != null)
            {
                finalPlate = selectedDriver.Plate;
            }
            // B. 文件名自动抓取
            else if (!string.IsNullOrEmpty(currentDetectedPlate))
            {
                finalPlate = currentDetectedPlate;
            }
            // C. 手打输入 (核心修复点)
            else
            {
                string text = txtEditName.Text.Trim();
                int idx = text.IndexOf("粤");
                if (idx != -1 && text.Length >= idx + 7)
                {
                    finalPlate = text.Substring(idx, 7);
                    // 严查第8位
                    if (text.Length >= idx + 8)
                    {
                        char c = text[idx + 7];
                        if ((c >= '0' && c <= '9') || (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z'))
                        {
                            finalPlate = text.Substring(idx, 8);
                        }
                    }
                }
            }

            string customName = txtEditName.Text.Trim();
            if (!string.IsNullOrEmpty(finalPlate))
            {
                customName = customName.Replace(finalPlate, "").Trim();
            }

            if (string.IsNullOrEmpty(finalPlate))
            {
                MessageBox.Show("找不到车牌！请检查输入。");
                return;
            }

            // 保存
            SaveImage(finalPlate, customName);
        }

        // 9. 保存逻辑 (支持 CheckBox 决定前缀)
        // 修改原来的 SaveImage，增加可选参数
        private void SaveImage(string plate, string name, string specificPath = null, bool? forceIsDriver = null)
        {
            string srcPath = specificPath ?? currentImagePath;
            if (string.IsNullOrEmpty(srcPath)) return;

            try
            {
                string appDir = AppDomain.CurrentDomain.BaseDirectory;
                string dateStr = DateTime.Now.ToString("yyyy-MM-dd");
                string folderName = $"{dateStr}-{currentTownName}-校车酒精与血压仪打卡照片";
                string doneDir = Path.Combine(appDir, folderName);
                if (!Directory.Exists(doneDir)) Directory.CreateDirectory(doneDir);

                string ext = Path.GetExtension(srcPath);
                string cleanName = name.Replace(".jpg", "").Replace(".png", "").Trim();

                // 🔥🔥🔥 核心修改：决定文件名 🔥🔥🔥

                // 1. 查学校
                string schoolPrefix = "";
                if (chkAddSchoolPrefix.Checked)
                {
                    string school = GetSchoolByPlate(plate);
                    if (!string.IsNullOrEmpty(school)) schoolPrefix = school;
                }

                string newName = "";

                // 2. 拼凑名字
                if (chkSimpleMode.Checked)
                {
                    // 黄江极简: 黄江实验小学粤S12345张三.jpg
                    newName = $"{schoolPrefix}{plate}{cleanName}{ext}";
                }
                else
                {
                    // 普通模式: 黄江实验小学司机-粤S12345-张三.jpg
                    bool isDriver = forceIsDriver ?? (chkIsDriver != null && chkIsDriver.Checked);
                    string rolePrefix = isDriver ? "司机-" : "照管员-";
                    newName = $"{schoolPrefix}{rolePrefix}{plate}-{cleanName}{ext}";
                }
                // 🔥🔥🔥 修改结束 🔥🔥🔥

                string destPath = Path.Combine(doneDir, newName);

                // 防重名逻辑 (保持格式一致)
                int count = 1;
                while (File.Exists(destPath))
                {
                    if (chkSimpleMode.Checked)
                        newName = $"{schoolPrefix}{plate}{cleanName}_{count++}{ext}";
                    else
                    {
                        bool isDriver = forceIsDriver ?? (chkIsDriver != null && chkIsDriver.Checked);
                        string rolePrefix = isDriver ? "司机-" : "照管员-";
                        newName = $"{schoolPrefix}{rolePrefix}{plate}-{cleanName}_{count++}{ext}";
                    }
                    destPath = Path.Combine(doneDir, newName);
                }

                File.Copy(srcPath, destPath, true);

                _lastSavedFilePath = destPath;
                _lastSourceImagePath = currentImagePath;
                RefreshDriverStatus();
                if (specificPath == null) ShowNextImage();
            }
            catch (Exception ex)
            {
                if (specificPath == null) MessageBox.Show("保存失败：" + ex.Message);
            }
        }

        // =================================================================
        // 🗑️ 功能 1：丢弃当前图片 (跳过不保存)
        // =================================================================
        private void SkipCurrentImage()
        {
            if (string.IsNullOrEmpty(currentImagePath)) return;

            // 简单的逻辑：不调用 Save，直接调 ShowNextImage
            // 这样当前图片就被丢弃了，直接看下一张
            ShowNextImage();

            // 给个声音反馈
            System.Media.SystemSounds.Asterisk.Play();
        }

        // =================================================================
        // ⏪ 功能 2：撤销上一步 (后悔药 / Ctrl+Z)
        // =================================================================
        // =================================================================
        // ⏪ 功能 2：撤销上一步 (后悔药 / Ctrl+Z) - 修复版
        // =================================================================
        private void PerformUndo()
        {
            // 1. 检查有没有“上一步”
            if (string.IsNullOrEmpty(_lastSavedFilePath) || !File.Exists(_lastSavedFilePath))
            {
                MessageBox.Show("没有可以撤销的操作，或者文件已经被删除了！");
                return;
            }

            try
            {
                // A. 删掉刚才生成的错误文件
                File.Delete(_lastSavedFilePath);

                // B. 先把当前队列里的东西备份出来
                List<string> backup = pendingImages.ToList();
                pendingImages.Clear(); // 清空队列，准备重新排队

                // C. 开始重组队列：顺序是 [刚才的老图] -> [现在的图] -> [剩下的图]

                // 1. 老图归位 (这是我们要重做的，放在第一位)
                if (File.Exists(_lastSourceImagePath))
                {
                    pendingImages.Enqueue(_lastSourceImagePath);
                }

                // 2. 当前图后移 (刚才屏幕上显示的那张，排在老图后面)
                if (!string.IsNullOrEmpty(currentImagePath))
                {
                    pendingImages.Enqueue(currentImagePath);
                }

                // 3. 把剩下的图排在最后
                foreach (var item in backup)
                {
                    pendingImages.Enqueue(item);
                }

                // D. 刷新显示 (这时候 ShowNextImage 会取出第一张，也就是刚才的老图)
                ShowNextImage();

                // E. 刷新列表状态 (刚才打的 ✅ 会变回 ❌)
                RefreshDriverStatus();

                // F. 清空记忆 (只能撤销一次，防止逻辑乱套)
                _lastSavedFilePath = "";
                _lastSourceImagePath = "";

                // G. 提示成功
                new ToastForm("⏪ 撤销成功！\n文件已删，请重新命名。").Show();
            }
            catch (Exception ex)
            {
                MessageBox.Show("撤销出错：" + ex.Message);
            }
        }

        // =================================================================
        // 🔧 修改点 2：新增“刷新进度”函数（扫描文件夹，自动打勾）
        // =================================================================
        // =================================================================
        // 🔧 修改点 2：刷新进度（扫描文件夹，自动计算每个人有几张照片）
        // =================================================================
        private void RefreshDriverStatus()
        {
            string dateStr = DateTime.Now.ToString("yyyy-MM-dd");
            string folderName = $"{dateStr}-{currentTownName}-校车酒精与血压仪打卡照片";
            string dirPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, folderName);

            // 1. 先把所有人的“照片数量”清零
            foreach (var d in allDrivers) d.PhotoCount = 0;

            // 2. 如果文件夹存在，就开始点名数照片
            if (Directory.Exists(dirPath))
            {
                var files = Directory.GetFiles(dirPath);

                foreach (var file in files)
                {
                    string fname = Path.GetFileName(file);

                    // 核心逻辑：只要文件名里包含这个司机的车牌，他的照片总数就 +1
                    var target = allDrivers.FirstOrDefault(d => fname.Contains(d.Plate));
                    if (target != null)
                    {
                        target.PhotoCount++;
                    }
                }
            }

            // 3. 刷新左侧列表的显示效果
            int savedIndex = listBoxDrivers.SelectedIndex; // 记住刚才选的位置
            listBoxDrivers.DataSource = null;
            listBoxDrivers.DataSource = allDrivers;

            if (savedIndex >= 0 && savedIndex < allDrivers.Count)
            {
                listBoxDrivers.SelectedIndex = savedIndex;
            }

            // 4. 更新窗口顶部的标题 (把进度拆分成：收齐 / 缺一张)
            int finishedCount = allDrivers.Count(d => d.PhotoCount >= 2);
            int partialCount = allDrivers.Count(d => d.PhotoCount == 1);
            int total = allDrivers.Count;
            this.Text = $"校车归档助手 - {currentTownName} (已收齐两张: {finishedCount} | 缺一张: {partialCount} | 总: {total})";
        }


        // =================================================================
        // ⌨️ 全局按键：Shift + Enter 才是归档！
        // =================================================================
        // =================================================================
        // ⌨️ 全局按键监听：Ctrl+Q, Ctrl+S, Ctrl+Z, Shift+Enter
        // =================================================================
        private void Form1_KeyDown(object sender, KeyEventArgs e)
        {
            // 1. [Shift + Enter] 强制归档 (保持不变)
            if (e.Shift && e.KeyCode == Keys.Enter)
            {
                if (btnConfirm.Enabled)
                {
                    e.SuppressKeyPress = true; // 静音
                    btnConfirm.PerformClick();
                }
                return;
            }

            // 2. [Ctrl + S] 保存 (新增)
            // 逻辑：和点击“确认归档”按钮效果一样
            if (e.Control && e.KeyCode == Keys.S)
            {
                if (btnConfirm.Enabled)
                {
                    e.SuppressKeyPress = true; // 静音
                    btnConfirm.PerformClick();
                }
                return;
            }

            // 3. [Ctrl + Q] 搜索 (新增)
            // 逻辑：光标直接跳到输入框，并全选文字，方便直接打字
            if (e.Control && e.KeyCode == Keys.Q)
            {
                e.SuppressKeyPress = true;
                txtEditName.Focus();      // 光标飞过去
                txtEditName.SelectAll();  // 选中现有文字
                return;
            }

            // 4. [Ctrl + Z] 撤销 (保持不变)
            if (e.Control && e.KeyCode == Keys.Z)
            {
                PerformUndo();
                return;
            }
            // 🆕 新增：[Ctrl + 右键] -> 跳过当前，扔到队尾 (下一个)
            if (e.Control && e.KeyCode == Keys.Right)
            {
                e.SuppressKeyPress = true; // 防止系统提示音
                DeferCurrentImage(); // 调用刚才写的函数
                return;
            }

            // 🆕 新增：[Ctrl + 左键] -> 撤销上一张 (上一个)
            // 逻辑上，“上一个”其实就是把刚才归档的撤销回来
            if (e.Control && e.KeyCode == Keys.Left)
            {
                e.SuppressKeyPress = true;
                PerformUndo(); // 调用你的撤销函数
                return;
            }

            // 🆕 新增：[Ctrl + D] -> 触发 OCR 识别 (Detect)
            if (e.Control && e.KeyCode == Keys.D)
            {
                e.SuppressKeyPress = true; // 防止系统提示音
                btnOCR.PerformClick();     // 假装点了一下按钮
                return;
            }

        }


        // 空函数防止报错
        private void lblStatus_Click(object sender, EventArgs e) { }
        private void lblFileNamePreview_Click(object sender, EventArgs e) { }

        private void chkIsDriver_CheckedChanged_1(object sender, EventArgs e)
        {
            UpdateFileNamePreview();
        }

        private void button1_Click(object sender, EventArgs e)
        {

        }

        private void btnOpenFolder_Click(object sender, EventArgs e)
        {
            // 1. 重新生成文件夹路径（逻辑必须和 SaveImage 里的一模一样！）
            string dateStr = DateTime.Now.ToString("yyyy-MM-dd");

            // ⚠️ 注意：这里必须和你之前改过的 SaveImage 里的格式完全一致
            // 也就是：日期-镇名-后缀
            string folderName = $"{dateStr}-{currentTownName}-校车酒精与血压仪打卡照片";

            string fullPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, folderName);

            // 2. 智能判断：如果文件夹还没生成（比如今天还没开始干活），就先建一个
            if (!Directory.Exists(fullPath))
            {
                Directory.CreateDirectory(fullPath);
            }

            // 3. 调用 Windows 资源管理器打开它
            System.Diagnostics.Process.Start("explorer.exe", fullPath);
        }

        // =================================================================
        // 🚀 新增功能：微信截图监听逻辑
        // =================================================================

        // 1. 复选框勾选事件：开关监听器
        private void chkMonitor_CheckedChanged(object sender, EventArgs e)
        {
            if (chkMonitor.Checked)
            {
                timerClipboard.Start(); // 1. 启动

                // 2. 播放一个极短的声音，代表“系统已启动” (可选，不喜欢可以注释掉)
                System.Media.SystemSounds.Beep.Play();

                // 3. 直接最小化，不给阿姨反应的时间
                //this.WindowState = FormWindowState.Minimized;

                // ❌ 以前的废话删掉：
                // MessageBox.Show("监听已开启！...", "准备就绪"); 

                // ✅ 改成：在状态栏偷偷写一句就行了（虽然最小化了看不见，但逻辑上得完整）
                if (lblStatus != null) lblStatus.Text = "状态：暗中观察中...";
            }
            else
            {
                timerClipboard.Stop();
                if (lblStatus != null) lblStatus.Text = "状态：休息中";
            }
        }

        // 2. 定时器滴答事件：每秒检查一次剪贴板
        // (请确保在设计器里双击 timerClipboard 生成了这个事件绑定，或者手动绑定)
        // =================================================================
        // 🔥 核心逻辑：剪贴板接龙 (Clipboard Chaining)
        // =================================================================
        // =================================================================
        // 🚀 全能剪贴板监听器 (融合了“简单导入”和“微信自动归档”)
        // =================================================================
        // =================================================================
        // 🚀 最终版 Timer：同时支持【复制即导入】和【微信监听】
        // =================================================================
        private void timerClipboard_Tick(object sender, EventArgs e)
        {
            // 获取开关状态
            bool isSimpleImport = chkAutoClipboard.Checked; // 新功能
            bool isWeChatMonitor = chkMonitor.Checked;      // 旧功能

            // 两个都没开，就啥也不干
            if (!isSimpleImport && !isWeChatMonitor) return;

            try
            {
                // 1. 处理图片
                if (Clipboard.ContainsImage())
                {
                    Image img = Clipboard.GetImage();
                    if (img != null)
                    {
                        // 🔥 优先级 A：如果是“复制即导入”，直接进队列，不自动保存
                        if (isSimpleImport)
                        {
                            Clipboard.Clear(); // 必须清空
                            ProcessClipboardImageToQueue(img); // 调用存临时文件的函数
                            return;
                        }

                        // 🔥 优先级 B：如果是“微信监听”，走原来的自动归档逻辑
                        if (isWeChatMonitor)
                        {
                            Clipboard.Clear(); // 清空

                            // --- 原来的微信监听逻辑 ---
                            string dateStr = DateTime.Now.ToString("yyyy-MM-dd");
                            string folderName = $"{dateStr}-{currentTownName}-校车酒精与血压仪打卡照片";
                            string savePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, folderName);
                            if (!Directory.Exists(savePath)) Directory.CreateDirectory(savePath);

                            if (!string.IsNullOrEmpty(_cachedName))
                            {
                                // 手里有名字 -> 直接保存
                                string safeName = _cachedName.Replace("\\", "").Replace("/", "").Replace(":", "");
                                string fileName = "";

                                if (chkSimpleMode != null && chkSimpleMode.Checked)
                                    fileName = $"{safeName}.jpg";
                                else
                                {
                                    string prefix = (chkIsDriver != null && chkIsDriver.Checked) ? "司机-" : "照管员-";
                                    fileName = $"{prefix}{safeName}.jpg";
                                }

                                string fullPath = Path.Combine(savePath, fileName);
                                int count = 1;
                                while (File.Exists(fullPath))
                                {
                                    string nameNoExt = Path.GetFileNameWithoutExtension(fileName);
                                    fullPath = Path.Combine(savePath, $"{nameNoExt}_{count}.jpg");
                                    count++;
                                }

                                img.Save(fullPath, System.Drawing.Imaging.ImageFormat.Jpeg);
                                System.Media.SystemSounds.Hand.Play();
                                _cachedName = ""; // 忘掉名字
                            }
                            else
                            {
                                // 手里没名字 -> 弹窗补救
                                List<string> simpleList = allDrivers.Select(d => d.Plate + " " + d.Name).ToList();
                                System.Media.SystemSounds.Beep.Play();
                                using (QuickSaveForm quickForm = new QuickSaveForm(img, simpleList, savePath))
                                {
                                    quickForm.ShowDialog();
                                }
                            }
                        }
                    }
                }
                // 2. 处理文字 (只有微信监听模式需要)
                else if (Clipboard.ContainsText())
                {
                    if (isWeChatMonitor)
                    {
                        string text = Clipboard.GetText().Trim();
                        if (text.Length > 0 && text.Length < 20 && text != _cachedName)
                        {
                            _cachedName = text;
                            System.Media.SystemSounds.Asterisk.Play(); // 滴一声
                            Console.WriteLine($"已捕获名字: {_cachedName}");
                        }
                    }
                }
            }
            catch { /* 忽略错误 */ }
        }

        // 🔧 辅助函数 1：把内存图片转存为临时文件 (给简单导入用的)
        private void ProcessClipboardImageToQueue(Image img)
        {
            try
            {
                string tempDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Temp_Clipboard");
                if (!Directory.Exists(tempDir)) Directory.CreateDirectory(tempDir);

                string fileName = $"微信截图_{DateTime.Now:yyyyMMdd_HHmmss}_{Guid.NewGuid().ToString().Substring(0, 4)}.jpg";
                string savePath = Path.Combine(tempDir, fileName);

                img.Save(savePath, System.Drawing.Imaging.ImageFormat.Jpeg);
                pendingImages.Enqueue(savePath);
                System.Media.SystemSounds.Asterisk.Play();

                // 尝试显示
                if (string.IsNullOrEmpty(currentImagePath))
                {
                    ShowNextImage();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("导入失败：" + ex.Message);
            }
        }

        // 🔧 辅助函数 2：开关控制 (把两个复选框的 CheckedChanged 都绑定到这里)
        private void chkAutoClipboard_CheckedChanged(object sender, EventArgs e)
        {
            bool anyOn = chkAutoClipboard.Checked || chkMonitor.Checked;

            if (anyOn && !timerClipboard.Enabled)
            {
                timerClipboard.Start();
                if (lblStatus != null) lblStatus.Text = "监听已启动...";
            }
            else if (!anyOn)
            {
                timerClipboard.Stop();
                if (lblStatus != null) lblStatus.Text = "监听已停止";
            }
        }


        // =================================================================
        // ⏭️ 暂缓处理：这张不会，扔到队尾，稍后再弄
        // =================================================================
        private void DeferCurrentImage()
        {
            if (string.IsNullOrEmpty(currentImagePath)) return;

            // 1. 把当前图片路径，重新加入队列末尾
            pendingImages.Enqueue(currentImagePath);

            // 2. 提示一下
            if (lblStatus != null) lblStatus.Text = "⏭️ 已跳过，稍后处理...";

            // 3. 显示下一张 (ShowNextImage 会自动把 currentImagePath 更新为新图)
            // 注意：这里不用把 currentImagePath 设为 null，ShowNextImage 会覆盖它
            ShowNextImage();
        }




        // 统一管理 Timer 的开关
        // (请确保把 chkMonitor_CheckedChanged 里的代码也改成类似的逻辑，或者直接共用这个逻辑)





        // 🔧 必须添加这个辅助函数：用于“复制即导入”模式
        // 它的作用是把内存里的图片存成临时文件，然后扔进队列

        // =================================================================
        // 🧹 离场清理：打扫战场，不留垃圾
        // =================================================================
        // =================================================================
        // 🧹 离场清理：打扫战场，不留垃圾
        // =================================================================
        private void Form1_FormClosed(object sender, FormClosedEventArgs e)
        {
            try
            {
                // 1. 先把手里拿着的图片扔掉 (关键！否则文件被占用，删不掉)
                if (pictureBoxPreview.Image != null)
                {
                    pictureBoxPreview.Image.Dispose();
                    pictureBoxPreview.Image = null;
                }

                // 2. 清理【解压临时文件夹】
                string unzipDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Temp_Unzip");
                if (Directory.Exists(unzipDir))
                {
                    Directory.Delete(unzipDir, true); // true 表示强行删除里面的所有东西
                }

                // 👇👇👇【新增】清理【剪贴板临时文件夹】👇👇👇
                string clipDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Temp_Clipboard");
                if (Directory.Exists(clipDir))
                {
                    Directory.Delete(clipDir, true); // 彻底粉碎
                }
                // 👆👆👆 新增结束 👆👆👆
            }
            catch
            {
                // 关都关了，如果因为某些文件被系统锁定删不掉，就别报错吓唬阿姨了
                // 保持沉默，下次启动再删也行
            }
        }

        private void btnManage_Click(object sender, EventArgs e)
        {
            string csvPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, targetCsvName);

            // 打开管理窗口
            DriverManageForm form = new DriverManageForm(csvPath, () =>
            {
                // 🔄 当管理窗口保存关闭后，执行这里：

                // 1. 重新读取最新的 CSV 数据到内存
                LoadCsvData();

                // 2. 重新扫描文件夹，刷新“状态列表” (✅/❌)
                RefreshDriverStatus();

                // 3. 刷新一下文件名预览
                UpdateFileNamePreview();
            });

            form.ShowDialog();
        }

        private void button1_Click_1(object sender, EventArgs e)
        {

        }

        private void btnUndo_Click(object sender, EventArgs e)
        {
            PerformUndo();
        }

        private void btnSkip_Click(object sender, EventArgs e)
        {
            SkipCurrentImage();
        }

        private void chkSimpleMode_CheckedChanged(object sender, EventArgs e)
        {
            UpdateFileNamePreview(); // 点一下开关，预览立马刷新
        }

        private void btnManageSchool_Click(object sender, EventArgs e)
        {
            string csvPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, targetCsvName);

            // 打开刚才写的那个新窗口
            SchoolManageForm form = new SchoolManageForm(csvPath);

            // 如果用户保存了，就刷新主界面的数据
            if (form.ShowDialog() == DialogResult.OK)
            {
                LoadCsvData(); // 重新读取，这样“一键改名”的时候就能用到最新的学校了
            }
        }

        // =================================================================
        // 📋 一键生成汇报文案 (点一下，直接去微信粘贴)
        // =================================================================
        // =================================================================
        // 📋 一键生成汇报文案 (升级版：区分交齐、交一半、没交)
        // =================================================================
        private void btnCopyReport_Click(object sender, EventArgs e)
        {
            // 1. 刷新状态
            RefreshDriverStatus();

            // 2. 分类：收齐的(>=2张)、交一半的(1张)、完全没交的(0张)
            var doneList = allDrivers.Where(d => d.PhotoCount >= 2).ToList();
            var partialList = allDrivers.Where(d => d.PhotoCount == 1).ToList();
            var missingList = allDrivers.Where(d => d.PhotoCount == 0).ToList();

            // 3. 开始拼凑文案
            StringBuilder sb = new StringBuilder();
            string dateStr = DateTime.Now.ToString("yyyy年MM月dd日");

            sb.AppendLine($"【今日校车归档统计】 {dateStr}");
            sb.AppendLine("--------------------------------");

            // --- 已收齐部分 ---
            sb.AppendLine($"✅ 已交齐早下两趟 ({doneList.Count}人)：");
            if (doneList.Count > 0)
            {
                for (int i = 0; i < doneList.Count; i++)
                {
                    sb.Append($"{doneList[i].Name}");
                    if (i < doneList.Count - 1) sb.Append("，");
                }
                sb.AppendLine();
            }
            else sb.AppendLine("(暂无)");
            sb.AppendLine();

            // --- 只交了单趟 (重点催缴) ---
            sb.AppendLine($"⚠️ 仅交一趟，还差一张 ({partialList.Count}人)：");
            if (partialList.Count > 0)
            {
                foreach (var driver in partialList)
                {
                    sb.AppendLine($"- {driver.Plate} {driver.Name}");
                }
            }
            else sb.AppendLine("(无)");
            sb.AppendLine();

            // --- 完全没交 ---
            sb.AppendLine($"❌ 完全未交 ({missingList.Count}人)：");
            if (missingList.Count > 0)
            {
                int index = 1;
                foreach (var driver in missingList)
                {
                    sb.AppendLine($"{index}. {driver.Plate} {driver.Name}");
                    index++;
                }
            }
            else sb.AppendLine("🎉 全员均已收齐两张！大家辛苦了！");

            sb.AppendLine("--------------------------------");
            sb.AppendLine($"统计时间：{DateTime.Now.ToString("HH:mm")}");

            // 4. 复制到剪贴板并提示
            Clipboard.SetText(sb.ToString());
            MessageBox.Show("✅ 统计结果已复制！\n\n名单已经帮您把“只交了一张”的司机单独列出来了，请直接去微信对话框【粘贴】。", "复制成功");
        }

        private void label1_Click(object sender, EventArgs e)
        {

        }

        // 👇👇👇 将 PerformOCR 函数粘贴在这里 👇👇👇
        // =================================================================
        // 👁️ OCR 智能识别核心 (基于 PaddleOCR)
        // =================================================================
        private void PerformOCR()
        {
            // 1. 检查当前有没有图片
            //if (string.IsNullOrEmpty(currentImagePath) || !File.Exists(currentImagePath))
            //{
            //    MessageBox.Show("请先加载一张图片！");
            //    return;
            //}
            // ✅ 修改后：变成静默提示，不挡视野
            if (string.IsNullOrEmpty(currentImagePath) || !File.Exists(currentImagePath))
            {
                // 只在状态栏写个字，告诉你是空的就行了
                if (lblStatus != null) lblStatus.Text = "⚠️ 当前没有图片，无法识别";

                // 发个小声音提示一下（可选）
                 System.Media.SystemSounds.Beep.Play(); 

                return; // 直接退出，啥也不干
            }

            try
            {
                if (lblStatus != null) lblStatus.Text = "👁️ 正在识别图片文字...";
                Application.DoEvents(); // 防止界面卡死

                // 2. 初始化 OCR 引擎 (第一次运行会慢一点，因为它要加载模型)
                // 建议把 engine 定义为类的静态变量，不要每次都 new，这里为了演示方便写在里面
                OCRModelConfig config = null;
                OCRParameter parameter = new OCRParameter();
                PaddleOCREngine engine = new PaddleOCREngine(config, parameter);

                // 3. 开始识别
                OCRResult result = engine.DetectText(currentImagePath);

                if (result != null && result.TextBlocks.Count > 0)
                {
                    string allText = "";
                    string foundPlate = "";
                    string foundName = "";

                    // 4. 分析识别到的每一行文字
                    foreach (var block in result.TextBlocks)
                    {
                        string text = block.Text.Trim();
                        allText += text + "\r\n"; // 记录所有文字，方便调试

                        // --- A. 抓车牌 (正则：粤+字母数字) ---
                        // 你的图片里是 "粤SV1238" 或 "粤SW6806"
                        Regex plateRegex = new Regex(@"粤[A-Z0-9]{5,7}");
                        Match plateMatch = plateRegex.Match(text.ToUpper());
                        if (plateMatch.Success)
                        {
                            foundPlate = plateMatch.Value;
                        }

                        // --- B. 抓名字 ---
                        // 策略1：水印相机通常写着 "司机姓名: 杨金润"
                        if (text.Contains("姓名") || text.Contains("司机"))
                        {
                            // 把 "司机姓名:" 这种前缀去掉，剩下的就是名字
                            string tempName = text.Replace("司机", "").Replace("姓名", "").Replace(":", "").Replace("：", "").Trim();
                            if (tempName.Length >= 2 && tempName.Length <= 4)
                            {
                                foundName = tempName;
                            }
                        }
                        // 策略2：有些图片是 "李植强 粤SW6806" (名字和车牌在一行)
                        else if (plateMatch.Success)
                        {
                            // 如果这一行有车牌，把车牌挖掉，剩下的可能就是名字
                            string tempName = text.Replace(plateMatch.Value, "").Trim();
                            // 去掉多余的空格和杂质
                            tempName = Regex.Replace(tempName, @"[^\u4e00-\u9fa5]", ""); // 只保留汉字

                            if (tempName.Length >= 2 && tempName.Length <= 4)
                            {
                                foundName = tempName;
                            }
                        }
                    }

                    // 5. 填入结果
                    bool success = false;

                    // 填车牌 (如果找到了)
                    if (!string.IsNullOrEmpty(foundPlate))
                    {
                        currentDetectedPlate = foundPlate; // 更新全局变量
                        // 尝试去 Excel 列表里匹配一下，这样能把完整的司机信息调出来
                        var matchedDriver = allDrivers.FirstOrDefault(d => d.Plate == foundPlate);
                        if (matchedDriver != null)
                        {
                            listBoxDrivers.SelectedItem = matchedDriver;
                            success = true;
                        }
                    }

                    // 填名字 (如果找到了，且列表没匹配上)
                    if (!string.IsNullOrEmpty(foundName))
                    {
                        // 如果车牌匹配失败，至少把名字填进去
                        if (txtEditName.Text == "" || txtEditName.Text.Contains("上午") || txtEditName.Text.Contains("下午"))
                        {
                            string timeSuffix = ""; // 保留时间后缀
                            if (txtEditName.Text.Contains("下午")) timeSuffix = "下午";
                            else if (txtEditName.Text.Contains("上午")) timeSuffix = "上午";

                            txtEditName.Text = foundName + timeSuffix;
                        }
                        success = true;
                    }

                    UpdateFileNamePreview();

                    if (success)
                    {
                        if (lblStatus != null) lblStatus.Text = $"✅ 识别成功：{foundPlate} {foundName}";
                        // 播放成功音效
                        System.Media.SystemSounds.Asterisk.Play();
                    }
                    else
                    {
                        MessageBox.Show($"识别到了文字，但没找到车牌或名字。\n\n识别内容如下：\n{allText}", "识别结果");
                    }
                }
                else
                {
                    MessageBox.Show("图片太模糊，没认出字来！");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("OCR 引擎出错（可能是缺少DLL文件）：" + ex.Message);
            }
            // 👇👇👇【加上这一句】核心修复 👇👇👇
            // 识别完后，不管成不成功，立刻把光标移回名字输入框
            // 这样你的 Shift+Enter 快捷键就能立马生效了！
            txtEditName.Focus();
            // 顺便把光标放在文字最后，方便你接着打字
            txtEditName.Select(txtEditName.Text.Length, 0);

        }
        // 👆👆👆 粘贴结束 👆👆👆




        private void btnOCR_Click(object sender, EventArgs e)
        {
            PerformOCR();
        }

        // 📦 新功能：一键压缩并发送到桌面
        // =================================================================
        private void btnCreateZip_Click(object sender, EventArgs e)
        {
            try
            {
                // 1. 找到源文件夹 (在软件目录下的乱七八糟文件夹里)
                string dateStr = DateTime.Now.ToString("yyyy-MM-dd");
                string folderName = $"{dateStr}-{currentTownName}-校车酒精与血压仪打卡照片";
                string sourceDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, folderName);

                // 检查有没有东西可打包
                if (!Directory.Exists(sourceDir) || Directory.GetFiles(sourceDir).Length == 0)
                {
                    MessageBox.Show("今天还没归档任何照片呢！\n先去干活吧。", "空空如也");
                    return;
                }

                // 2. 设定目标路径 (直接存到【桌面】，显眼！不乱！)
                string desktopPath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
                string zipFileName = $"{folderName}.zip"; // 名字叫：2026-02-06-黄江... .zip
                string zipPath = Path.Combine(desktopPath, zipFileName);

                // 3. 准备打包
                if (lblStatus != null) lblStatus.Text = "📦 正在压缩打包...";
                Application.DoEvents(); // 防止界面卡死

                // 如果桌面上已经有一个同名的 (比如刚才打过一次包)，先删掉旧的
                if (File.Exists(zipPath))
                {
                    try { File.Delete(zipPath); }
                    catch
                    {
                        MessageBox.Show("桌面上的压缩包被占用了，删不掉！\n请先关掉正在查看压缩包的窗口。");
                        return;
                    }
                }

                // 4. 开始压缩 (核心代码)
                // System.IO.Compression.FileSystem 需要引用 (你之前已经引用过了)
                ZipFile.CreateFromDirectory(sourceDir, zipPath);

                // 5. 成功后的操作
                if (lblStatus != null) lblStatus.Text = "✅ 打包完成！";
                System.Media.SystemSounds.Asterisk.Play();

                // 弹窗提示
                MessageBox.Show($"✅ 压缩包已生成到桌面！\n\n文件名：{zipFileName}\n\n点确定后，会自动帮你选中它。", "打包成功");

                // 6. 打开桌面并自动选中这个文件 (最贴心的功能)
                System.Diagnostics.Process.Start("explorer.exe", "/select," + zipPath);
            }
            catch (Exception ex)
            {
                MessageBox.Show("打包失败：" + ex.Message + "\n\n(可能是文件正在被打开，请关闭相关文件夹重试)");
            }
        }

        private void btnShortcut_Click_Click(object sender, EventArgs e)
        {

        }

        private void btnShortcut_Click(object sender, EventArgs e)
        {
            CreateDesktopShortcut();
        }

        // =================================================================
        // ❓ 按钮：打开使用说明 (非阻塞模式)
        // =================================================================
        private void btnHelp_Click(object sender, EventArgs e)
        {
            // 1. 先检查一下说明书是不是已经打开了？
            HelpForm existingForm = Application.OpenForms.OfType<HelpForm>().FirstOrDefault();

            if (existingForm != null)
            {
                // 如果已经打开了，就把它拉到屏幕最前面来
                existingForm.BringToFront();
            }
            else
            {
                // 2. 如果没打开，就新建一个，并且用 Show() 🌟
                HelpForm helpForm = new HelpForm();
                helpForm.Show(); // 👈 核心修改：不用 ShowDialog()，主窗口就不会卡住了！
            }
        }
    }




    // =================================================================
    // 🏫 学校管理窗口 (专心管学校和车牌，不看司机)
    // =================================================================
    public class SchoolManageForm : Form
    {
        private DataGridView dgv;
        private Button btnSave;
        private string _csvPath;

        // 用来存原始数据，方便保存回文件
        private List<string> _allLines = new List<string>();

        public SchoolManageForm(string csvPath)
        {
            _csvPath = csvPath;
            this.Text = "🏫 学校归属管理 (修改后请点保存)";
            this.Size = new Size(600, 700);
            this.StartPosition = FormStartPosition.CenterParent;

            InitializeUI();
            LoadData();
        }

        private void InitializeUI()
        {
            // 1. 表格控件
            dgv = new DataGridView();
            dgv.Dock = DockStyle.Fill; // 填满中间
            dgv.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgv.AllowUserToAddRows = false; // 不准在这里加人，去隔壁加
            this.Controls.Add(dgv);

            // 2. 底部保存按钮
            btnSave = new Button();
            btnSave.Text = "💾 保存修改";
            btnSave.Dock = DockStyle.Bottom;
            btnSave.Height = 60;
            btnSave.BackColor = Color.LightGreen;
            btnSave.Font = new Font("微软雅黑", 12, FontStyle.Bold);
            btnSave.Click += BtnSave_Click;
            this.Controls.Add(btnSave);
        }

        // 1. 修改读取数据的方法
        private void LoadData()
        {
            if (!File.Exists(_csvPath)) return;

            try
            {
                string[] lines = File.ReadAllLines(_csvPath, Encoding.Default);
                _allLines = lines.ToList();

                DataTable dt = new DataTable();
                dt.Columns.Add("行号", typeof(int));
                dt.Columns.Add("车牌号码 (B列)", typeof(string));
                dt.Columns.Add("使用单位/学校 (E列)", typeof(string)); // 提示改为E列

                // ✅ 修正点：索引改为 1 和 4
                int colPlate = 1;  // B列
                int colSchool = 4; // E列

                for (int i = 1; i < lines.Length; i++)
                {
                    var line = lines[i];
                    if (string.IsNullOrWhiteSpace(line)) continue;

                    // 防止逗号混淆，如果有引号包裹的复杂CSV可能需要更强的解析，
                    // 但对于简单表格，Split(',') 够用了
                    var cols = line.Split(',');

                    // ✅ 检查长度是否包含 E 列
                    if (cols.Length > colSchool)
                    {
                        string plate = cols[colPlate].Replace("\"", "").Trim();
                        string school = cols[colSchool].Trim();

                        // 只要有车牌就显示出来让你可以改学校
                        if (!string.IsNullOrEmpty(plate))
                        {
                            dt.Rows.Add(i, plate, school);
                        }
                    }
                }

                dgv.DataSource = dt;
                dgv.Columns[0].Visible = false; // 隐藏行号
                dgv.Columns[1].ReadOnly = true; // 锁住车牌
            }
            catch (Exception ex)
            {
                MessageBox.Show("加载失败：" + ex.Message);
            }
        }

        // 2. 修改保存数据的方法
        private void BtnSave_Click(object sender, EventArgs e)
        {
            try
            {
                foreach (DataGridViewRow row in dgv.Rows)
                {
                    int lineIndex = (int)row.Cells[0].Value;
                    string newSchool = row.Cells[2].Value?.ToString().Trim() ?? "";

                    string originalLine = _allLines[lineIndex];
                    string[] cols = originalLine.Split(',');

                    // ✅ 修正点：保存时也要写入第 4 个索引 (E列)
                    // 如果原始行太短（比如E列是空的导致Split数组不够长），必须补齐
                    List<string> temp = cols.ToList();
                    while (temp.Count <= 4) // 补齐到至少5列 (索引0-4)
                    {
                        temp.Add("");
                    }
                    cols = temp.ToArray();

                    // 写入 E 列
                    cols[4] = newSchool;

                    _allLines[lineIndex] = string.Join(",", cols);
                }

                File.WriteAllLines(_csvPath, _allLines, Encoding.Default);

                MessageBox.Show("✅ 保存成功！\n列表已更新 E 列 (学校信息)。");
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("保存失败：" + ex.Message);
            }
        }
    }


    // =================================================================
    // 🍞 吐司弹窗类：显示 3 秒后自动消失
    // =================================================================

    public class ToastForm : Form
    {
        public ToastForm(string message)
        {
            // --- 1. 窗口外观设置 ---
            this.FormBorderStyle = FormBorderStyle.None; // 无边框
            this.StartPosition = FormStartPosition.CenterScreen; // 屏幕居中
            this.Size = new Size(800, 200); // 搞大点，阿姨老花眼
            this.BackColor = Color.LightGreen; // 🟢 绿色背景，代表成功
            this.TopMost = true; // 永远最前
            this.ShowInTaskbar = false; // 不在任务栏显示

            // --- 2. 显示文字 ---
            Label lbl = new Label();
            lbl.Text = "✅ " + message; // 加个对号
            lbl.Dock = DockStyle.Fill;
            lbl.TextAlign = ContentAlignment.MiddleCenter;
            lbl.Font = new Font("微软雅黑", 24, FontStyle.Bold); // 字号调大到 24！
            lbl.ForeColor = Color.DarkGreen; // 深绿色文字
            this.Controls.Add(lbl);

            // --- 3. 点击即关闭 (如果她嫌挡视线，点一下就没了) ---
            lbl.Click += (s, e) => { this.Close(); };
            this.Click += (s, e) => { this.Close(); };

            // --- 4. 定时自毁装置 ---
            System.Windows.Forms.Timer t = new System.Windows.Forms.Timer();
            t.Interval = 3000; // 3000毫秒 = 3秒
            t.Tick += (s, e) =>
            {
                t.Stop();
                this.Close(); // 时间到，自己关掉
            };
            t.Start();
        }

        // 加上这个是为了让窗体显示时不要抢走焦点（也就是不打断阿姨连续按 Ctrl+C）
        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }
    }
    // =================================================================
    // 🔧 修改点 1：给司机类增加一个“完成状态”，并修改显示文字
    // =================================================================
    // =================================================================
    // 🔧 修改点 1：给司机类增加“照片数量”统计，并区分 1张 和 2张 的显示状态
    // =================================================================
    public class DriverInfo
    {
        public string Name { get; set; }
        public string Plate { get; set; }
        public string School { get; set; }

        // 🌟 新增：记录这辆车今天交了多少张照片
        public int PhotoCount { get; set; }

        // 保持原有的 IsDone 属性不报错，但让它自动根据照片数量判断（收齐2张才算全部完成）
        public bool IsDone { get { return PhotoCount >= 2; } set { /* 保持兼容，不报错 */ } }

        public override string ToString()
        {
            // 根据照片数量显示不同状态
            if (PhotoCount >= 2)
                return $"✅ {Plate} ({Name})";              // 收齐了2张（或更多）
            else if (PhotoCount == 1)
                return $"🌗 {Plate} ({Name}) [缺1张]";      // 只交了1张（用个月亮图标提示）
            else
                return $"❌ {Plate} ({Name})";              // 1张都没交
        }
    }

    // =================================================================
    // 📦 附赠：微型悬浮窗类 (自动生成界面，无需手动画图)
    // 请把这个类放在 Form1 类的外面，但要在 namespace 里面
    // =================================================================
    // =================================================================
    // 📦 升级版：微型悬浮窗类 (支持点击填入 + 实时文件名预览)
    // =================================================================
    // =================================================================
    // 📦 最终版：微型悬浮窗 (支持鼠标拖拽调整大小 + 布局自动适应)
    // =================================================================
    public class QuickSaveForm : Form
    {
        // 定义控件
        private Panel pnlTopInput; // 🆕 加个容器，把输入框那一堆包起来
        private PictureBox picPreview;
        private TextBox txtInput;
        private Label lblHint;
        private Label lblMatchResult;
        private Label lblFilenamePreview;
        private Button btnSave;

        private Image _img;
        private List<string> _drivers;
        private string _savePath;

        public QuickSaveForm(Image img, List<string> drivers, string savePath)
        {
            _img = img;
            _drivers = drivers;
            _savePath = savePath;

            // --- 1. 设置窗口属性 (关键修改) ---
            // --- 1. 设置窗口属性 ---
            this.Text = "截图快速归档 (可拖拽调整大小)";

            // 🔴 修改点：尝试用 SizableToolWindow，这个样式既保留了小窗口的感觉，又允许拖动
            this.FormBorderStyle = FormBorderStyle.SizableToolWindow;

            this.Size = new Size(350, 520);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.TopMost = true;

            // 确保没有被最大/最小尺寸卡死
            this.MinimumSize = new Size(300, 400);
            this.MaximumSize = new Size(0, 0); // 0,0 代表不限制最大尺寸

            // --- 2. 创建控件 ---

            // A. 顶部容器 (把输入框、文字提示都放进这个盒子里)
            pnlTopInput = new Panel();
            pnlTopInput.Dock = DockStyle.Top;
            pnlTopInput.AutoSize = true; // 盒子高度随内容自动撑开
            pnlTopInput.Padding = new Padding(0, 0, 0, 10); // 底部留点空隙

            // B. 各种文字和输入框 (和之前一样，但现在是往 pnlTopInput 里放)

            // 提示语
            lblHint = new Label();
            lblHint.Text = "输入尾号或姓名 (点击绿字可采纳):";
            lblHint.Dock = DockStyle.Top;
            lblHint.TextAlign = ContentAlignment.MiddleCenter;
            lblHint.Height = 30;

            // 输入框
            txtInput = new TextBox();
            txtInput.Font = new Font("微软雅黑", 14, FontStyle.Bold);
            txtInput.Dock = DockStyle.Top;
            txtInput.TextAlign = HorizontalAlignment.Center;
            txtInput.TextChanged += TxtInput_TextChanged;

            // 匹配结果
            lblMatchResult = new Label();
            lblMatchResult.Text = "等待输入...";
            lblMatchResult.Font = new Font("微软雅黑", 10);
            lblMatchResult.ForeColor = Color.Gray;
            lblMatchResult.Dock = DockStyle.Top;
            lblMatchResult.Height = 35;
            lblMatchResult.TextAlign = ContentAlignment.MiddleCenter;
            lblMatchResult.Cursor = Cursors.Hand;
            lblMatchResult.Click += (s, e) =>
            {
                if (lblMatchResult.Text.StartsWith("✅"))
                {
                    string name = lblMatchResult.Text.Replace("✅ 匹配到: ", "").Trim();
                    txtInput.Text = name;
                    txtInput.Focus();
                    txtInput.Select(txtInput.Text.Length, 0);
                }
            };

            // 文件名预览
            lblFilenamePreview = new Label();
            lblFilenamePreview.Text = "即将保存为: ...";
            lblFilenamePreview.Font = new Font("微软雅黑", 9, FontStyle.Italic);
            lblFilenamePreview.ForeColor = Color.Blue;
            lblFilenamePreview.Dock = DockStyle.Top;
            lblFilenamePreview.Height = 45;
            lblFilenamePreview.TextAlign = ContentAlignment.TopCenter;

            // 把上面这些塞进顶部盒子 (注意顺序：从下往上堆)
            // 我们希望顺序是：提示 -> 输入 -> 结果 -> 预览 (从上到下)
            // 所以添加顺序要是反的，或者用 BringToFront 调整，最简单是按 Dock 逻辑反着加
            pnlTopInput.Controls.Add(lblFilenamePreview); // 最底下
            pnlTopInput.Controls.Add(lblMatchResult);
            pnlTopInput.Controls.Add(txtInput);
            pnlTopInput.Controls.Add(lblHint);            // 最上面

            // C. 底部按钮
            btnSave = new Button();
            btnSave.Text = "确认归档 (Enter)";
            btnSave.Dock = DockStyle.Bottom;
            btnSave.Height = 50;
            btnSave.BackColor = Color.LightGreen;
            btnSave.Click += (s, e) => SaveAndClose();

            // D. 图片预览 (填满剩下的空间)
            picPreview = new PictureBox();
            picPreview.Image = _img;
            picPreview.SizeMode = PictureBoxSizeMode.Zoom;
            // 🔴 关键点：改成 Fill，意味着它会填满 顶部盒子 和 底部按钮 之间的所有空间
            picPreview.Dock = DockStyle.Fill;
            picPreview.BackColor = Color.Black;

            // --- 3. 把三大块加入窗口 ---
            // WinForms Dock 布局有个潜规则：最后添加的控件优先级最高(Z-order)
            // 所以为了让 Fill 生效且不遮挡 Top/Bottom，通常的顺序是：

            this.Controls.Add(picPreview);  // 中间 (先加，做背景底)
            this.Controls.Add(pnlTopInput); // 顶部 (覆盖在图片上面一点，占据顶部空间)
            this.Controls.Add(btnSave);     // 底部 (占据底部空间)

            // 绑定事件
            this.KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) this.Close(); };
            txtInput.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) SaveAndClose(); };
            this.Load += (s, e) => { txtInput.Focus(); };
        }

        private void TxtInput_TextChanged(object sender, EventArgs e)
        {
            string text = txtInput.Text.Trim();
            string finalNameForSave = text;

            if (string.IsNullOrEmpty(text))
            {
                lblMatchResult.Text = "";
                lblFilenamePreview.Text = "请输入内容...";
                return;
            }

            string match = _drivers.Find(d => d.Contains(text));
            if (match != null)
            {
                lblMatchResult.Text = "✅ 匹配到: " + match;
                lblMatchResult.ForeColor = Color.Green;
                finalNameForSave = match.Replace(" ", "-");
            }
            else
            {
                lblMatchResult.Text = "❌ 未找到对应司机";
                lblMatchResult.ForeColor = Color.Red;
            }

            string previewName = $"司机-{finalNameForSave}.jpg";
            lblFilenamePreview.Text = $"即将保存为:\n{previewName}";
        }

        private void SaveAndClose()
        {
            try
            {
                string namePart = txtInput.Text.Trim();
                if (lblMatchResult.Text.StartsWith("✅"))
                {
                    string matchRaw = lblMatchResult.Text.Replace("✅ 匹配到: ", "");
                    namePart = matchRaw.Replace(" ", "-");
                }

                if (string.IsNullOrEmpty(namePart)) return;

                string fileName = $"司机-{namePart}.jpg";
                string fullPath = Path.Combine(_savePath, fileName);

                if (File.Exists(fullPath))
                {
                    fileName = $"司机-{namePart}_{DateTime.Now.Ticks}.jpg";
                    fullPath = Path.Combine(_savePath, fileName);
                }

                _img.Save(fullPath, System.Drawing.Imaging.ImageFormat.Jpeg);
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("保存出错: " + ex.Message);
            }
        }
    }
    // =================================================================
    // 📋 强大的名单管理器 (支持智能导入 + 无损保存)
    // =================================================================

    // =================================================================
    // 📋 名单管理器 (手动输入增强版)
    // =================================================================


    // =================================================================
    // 📋 名单管理器 (主界面：手动添加 + 列表管理)
    // =================================================================
    public class DriverManageForm : Form
    {
        private class DriverRow
        {
            public string Plate { get; set; }
            public string Name { get; set; }
            public string OriginalLine { get; set; }
            public bool IsNew { get; set; }
        }

        private List<DriverRow> _rows = new List<DriverRow>();
        private string _csvPath;
        private DataGridView dgv;
        private Action _onSave;

        private TextBox txtManualPlate;
        private TextBox txtManualName;

        public DriverManageForm(string csvPath, Action onSave)
        {
            _csvPath = csvPath;
            _onSave = onSave;

            this.Text = "名单管理系统";
            this.Size = new Size(1000, 700);
            this.StartPosition = FormStartPosition.CenterParent;

            InitializeUI();
            LoadOriginalCsv();
        }

        private void InitializeUI()
        {
            // --- 左侧表格 ---
            dgv = new DataGridView();
            dgv.Dock = DockStyle.Left;
            dgv.Width = 550;
            dgv.AllowUserToAddRows = false;
            dgv.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgv.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgv.ReadOnly = true;
            this.Controls.Add(dgv);

            // --- 右侧面板 ---
            Panel pnlRight = new Panel();
            pnlRight.Dock = DockStyle.Fill;
            pnlRight.Padding = new Padding(15);
            this.Controls.Add(pnlRight);

            // 1. 🔵 手动添加区
            GroupBox grpManual = new GroupBox();
            grpManual.Text = "🔵 手动精准添加 (推荐)";
            grpManual.Dock = DockStyle.Top;
            grpManual.Height = 180;
            grpManual.Font = new Font("微软雅黑", 10, FontStyle.Bold);
            pnlRight.Controls.Add(grpManual);

            Label lblP = new Label { Text = "车牌号:", Left = 20, Top = 40, AutoSize = true };
            txtManualPlate = new TextBox { Left = 90, Top = 35, Width = 200, Font = new Font("微软雅黑", 12), CharacterCasing = CharacterCasing.Upper };
            grpManual.Controls.Add(lblP);
            grpManual.Controls.Add(txtManualPlate);

            Label lblN = new Label { Text = "姓  名:", Left = 20, Top = 80, AutoSize = true };
            txtManualName = new TextBox { Left = 90, Top = 75, Width = 200, Font = new Font("微软雅黑", 12) };
            grpManual.Controls.Add(lblN);
            grpManual.Controls.Add(txtManualName);

            Button btnManualAdd = new Button { Text = "➕ 确认添加 (Enter)", Left = 90, Top = 120, Width = 200, Height = 40, BackColor = Color.LightSkyBlue };
            btnManualAdd.Click += (s, e) => AddManualEntry();
            grpManual.Controls.Add(btnManualAdd);

            // 绑定回车
            txtManualName.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) btnManualAdd.PerformClick(); };
            txtManualPlate.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) txtManualName.Focus(); };

            // 间隔
            pnlRight.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 20 });

            // 2. 🚀 批量导入按钮 (点击弹窗)
            Button btnOpenImport = new Button();
            btnOpenImport.Text = "🚀 批量粘贴识别 (微信文字导入)";
            btnOpenImport.Dock = DockStyle.Top;
            btnOpenImport.Height = 50;
            btnOpenImport.BackColor = Color.LightGoldenrodYellow;
            btnOpenImport.Font = new Font("微软雅黑", 11, FontStyle.Bold);
            btnOpenImport.Click += (s, e) =>
            {
                // 打开新做的弹窗
                using (SmartImportDialog dialog = new SmartImportDialog())
                {
                    if (dialog.ShowDialog() == DialogResult.OK)
                    {
                        // 拿到弹窗里的文字，开始干活
                        DoSmartImport(dialog.ImportedText);
                    }
                }
            };
            pnlRight.Controls.Add(btnOpenImport);

            // 间隔
            pnlRight.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 20 });

            // 3. 🗑️ 删除按钮
            Button btnDelete = new Button { Text = "🗑️ 删除左侧选中的行", Dock = DockStyle.Top, Height = 50, BackColor = Color.LightPink, Font = new Font("微软雅黑", 10) };
            btnDelete.Click += (s, e) => DeleteSelected();
            pnlRight.Controls.Add(btnDelete);

            // 👇👇👇【请在这里插入新代码】👇👇👇

            // 5. 📤 导出 Excel 按钮 (新增)
            Button btnExport = new Button();
            btnExport.Text = "📤 导出 Excel (修复乱码)";
            btnExport.Dock = DockStyle.Bottom; // 放在底部
            btnExport.Height = 50;
            btnExport.BackColor = Color.LightCyan; // 浅青色，好认
            btnExport.Font = new Font("微软雅黑", 10, FontStyle.Bold);
            // 这一句是核心：点击时执行 ExportForExcel 方法
            //btnExport.Click += (s, e) => ExportForExcel();
            // ... 样式代码 ...
            // 👇 改成调用 ExportFullData 👇
            btnExport.Click += (s, e) => ExportFullData();

            // 加个分割线，稍微好看点
            pnlRight.Controls.Add(new Panel { Dock = DockStyle.Bottom, Height = 10 });

            // 把按钮加到界面上
            pnlRight.Controls.Add(btnExport);
            // 👆👆👆【插入结束】👆👆👆


            // 4. 💾 保存按钮
            Button btnSave = new Button { Text = "💾 保存全部修改 (写入表格)", Dock = DockStyle.Bottom, Height = 60, BackColor = Color.LightGreen, Font = new Font("微软雅黑", 14, FontStyle.Bold) };
            btnSave.Click += (s, e) => SaveToCsv();
            pnlRight.Controls.Add(btnSave);
        }

        // ... (LoadOriginalCsv, RefreshGrid, AddManualEntry 等逻辑保持不变) ...
        private void LoadOriginalCsv()
        {
            _rows.Clear();
            if (File.Exists(_csvPath))
            {
                try
                {
                    var lines = File.ReadAllLines(_csvPath, Encoding.GetEncoding("GB2312"));
                    for (int i = 0; i < lines.Length; i++)
                    {
                        string line = lines[i];
                        if (string.IsNullOrWhiteSpace(line) || i == 0) continue;

                        string[] cols = line.Split(',');
                        string plate = "";
                        string name = "";
                        if (cols.Length > 1) plate = cols[1].Replace("\"", "").Trim();
                        if (cols.Length > 17) name = cols[17].Trim();

                        _rows.Add(new DriverRow { Plate = plate, Name = name, OriginalLine = line, IsNew = false });
                    }
                }
                catch (Exception ex) { MessageBox.Show("读取失败：" + ex.Message); }
            }
            RefreshGrid();
        }

        private void RefreshGrid()
        {
            dgv.DataSource = null;
            dgv.DataSource = _rows.Select(r => new { 车牌 = r.Plate, 姓名 = r.Name, 状态 = r.IsNew ? "🆕 新增" : "已存在" }).ToList();
            if (dgv.Rows.Count > 0) dgv.FirstDisplayedScrollingRowIndex = dgv.Rows.Count - 1;
        }

        // 修改后的手动添加方法
        private void AddManualEntry()
        {
            string plate = txtManualPlate.Text.Trim();
            string name = txtManualName.Text.Trim();

            if (string.IsNullOrEmpty(plate) || string.IsNullOrEmpty(name))
            {
                MessageBox.Show("请填写完整！");
                return;
            }

            // ❌ 删除这一句！不要拦截相同车牌！
            // if (_rows.Any(r => r.Plate == plate)) { MessageBox.Show("车牌已存在！"); return; }

            // ✅ 改为：检查【车牌+姓名】这对组合是否完全一样
            // 如果已经有一行是 "粤SG1920 - 张进青"，你再加这个就拦截；
            // 但如果你加 "粤SG1920 - 张友苟"，因为名字不一样，就不会拦截。
            if (_rows.Any(r => r.Plate == plate && r.Name == name))
            {
                MessageBox.Show("这个司机和车牌的组合已经存在了！");
                return;
            }

            string[] cols = new string[25];
            for (int k = 0; k < 25; k++) cols[k] = "";
            cols[1] = plate;
            cols[17] = name;

            // 直接新增一行
            _rows.Add(new DriverRow
            {
                Plate = plate,
                Name = name,
                OriginalLine = string.Join(",", cols),
                IsNew = true
            });

            RefreshGrid();
            txtManualPlate.Text = "";
            txtManualName.Text = "";
            txtManualPlate.Focus();
            System.Media.SystemSounds.Beep.Play();
        }

        private void DeleteSelected()
        {
            if (dgv.SelectedRows.Count > 0)
            {
                if (MessageBox.Show("确定删除吗？", "确认", MessageBoxButtons.YesNo) == DialogResult.Yes)
                {
                    List<DriverRow> toRemove = new List<DriverRow>();
                    foreach (DataGridViewRow row in dgv.SelectedRows)
                    {
                        string plate = row.Cells["车牌"].Value.ToString();
                        var target = _rows.FirstOrDefault(r => r.Plate == plate);
                        if (target != null) toRemove.Add(target);
                    }
                    foreach (var item in toRemove) _rows.Remove(item);
                    RefreshGrid();
                }
            }
        }

        private void SaveToCsv()
        {
            try
            {
                List<string> finalLines = new List<string>();
                if (File.Exists(_csvPath))
                {
                    var originalLines = File.ReadAllLines(_csvPath, Encoding.GetEncoding("GB2312"));
                    if (originalLines.Length > 0) finalLines.Add(originalLines[0]);
                }
                else { finalLines.Add("序号,车牌号码,,,,,,,,,,,,,,,,照管员姓名,,,"); }

                foreach (var row in _rows) finalLines.Add(row.OriginalLine);
                File.WriteAllLines(_csvPath, finalLines, Encoding.GetEncoding("GB2312"));
                MessageBox.Show("✅ 保存成功！");
                _onSave?.Invoke();
                this.Close();
            }
            catch (Exception ex) { MessageBox.Show("保存失败：" + ex.Message); }
        }
        // =================================================================
        // 📤 导出 Excel 功能 (专治乱码)
        // =================================================================
        // =================================================================
        // 📤 终极导出：保留所有列 + 修复乱码 + Excel 直读
        // =================================================================
        // =================================================================
        // 📤 终极导出 v2：万能格式 (UTF-8 BOM)
        // 解决 Excel 打开全是问号"????"的问题
        // =================================================================
        // =================================================================
        // 📤 终极导出 v3：文件名自动同步，实现闭环覆盖
        // =================================================================
        // =================================================================
        // 📤 终极导出 v4：自动备份旧文件 + 闭环覆盖更新
        // =================================================================
        private void ExportFullData()
        {
            SaveFileDialog sfd = new SaveFileDialog();
            sfd.Filter = "Excel 表格文件 (*.csv)|*.csv";
            sfd.Title = "导出表格 (系统将自动备份旧文件)";

            // 1. 自动填入当前文件名
            if (!string.IsNullOrEmpty(_csvPath))
            {
                sfd.FileName = Path.GetFileName(_csvPath);
                try { sfd.InitialDirectory = Path.GetDirectoryName(_csvPath); } catch { }
            }
            else
            {
                sfd.FileName = "所有校车信息一览表.csv";
            }

            if (sfd.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    // =========================================================
                    // 🛡️ 安全气囊：自动备份旧文件逻辑 (新增)
                    // =========================================================
                    string targetPath = sfd.FileName;
                    string backupMsg = ""; // 用来最后提示用户

                    // 只有当文件已经存在（也就是你要覆盖它）的时候，才备份
                    if (File.Exists(targetPath))
                    {
                        try
                        {
                            // A. 在当前目录下建一个叫 "表格历史备份" 的文件夹
                            string currentDir = Path.GetDirectoryName(targetPath);
                            string backupDir = Path.Combine(currentDir, "表格历史备份");
                            if (!Directory.Exists(backupDir)) Directory.CreateDirectory(backupDir);

                            // B. 给备份文件起个名：原名_备份_20231027_153001.csv
                            string fileNameNoExt = Path.GetFileNameWithoutExtension(targetPath);
                            string ext = Path.GetExtension(targetPath);
                            string timeStamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");

                            string backupFileName = $"{fileNameNoExt}_备份_{timeStamp}{ext}";
                            string backupPath = Path.Combine(backupDir, backupFileName);

                            // C. 复制过去！
                            File.Copy(targetPath, backupPath, true);

                            backupMsg = $"\n\n🛡️ 安全提示：\n旧文件已自动备份到【表格历史备份】文件夹。\n备份名为：{backupFileName}";
                        }
                        catch (Exception ex)
                        {
                            // 备份失败不应该阻挡主流程，但要告诉用户
                            backupMsg = $"\n\n⚠️ 警告：自动备份旧文件失败 ({ex.Message})，但新文件将继续保存。";
                        }
                    }
                    // =========================================================

                    List<string> linesToSave = new List<string>();

                    // --- A. 读取表头 ---
                    string header = "";
                    if (File.Exists(_csvPath))
                    {
                        try
                        {
                            var allOriginLines = File.ReadAllLines(_csvPath, Encoding.GetEncoding("GB2312"));
                            if (allOriginLines.Length > 0) header = allOriginLines[0];
                        }
                        catch
                        {
                            header = "序号,车牌号码,租金,使用单位,标牌镇街,租期,座位数,车型,注册日期,品牌型号,车架号,发动机号,交强险载客,商业险载客,承运险载客,审验月份,实际开平车,司机姓名,电话";
                        }
                    }
                    linesToSave.Add(header);

                    // --- B. 遍历数据 ---
                    int index = 1;
                    foreach (var row in _rows)
                    {
                        string line = row.OriginalLine;
                        string[] cols = line.Split(',');

                        List<string> temp = cols.ToList();
                        while (temp.Count < 20) temp.Add("");
                        cols = temp.ToArray();

                        if (cols.Length > 0) cols[0] = index.ToString();       // 序号
                        if (cols.Length > 1) cols[1] = row.Plate;             // 车牌
                        if (cols.Length > 17) cols[17] = row.Name;            // 姓名

                        linesToSave.Add(string.Join(",", cols));
                        index++;
                    }

                    // --- C. 写入新文件 (覆盖) ---
                    File.WriteAllLines(targetPath, linesToSave, new UTF8Encoding(true));

                    // 显示成功提示，并告诉用户备份在哪
                    MessageBox.Show($"✅ 导出并覆盖成功！{backupMsg}", "操作完成");

                    // 自动选中新文件
                    System.Diagnostics.Process.Start("explorer.exe", "/select," + targetPath);
                }
                catch (IOException)
                {
                    MessageBox.Show("❌ 保存失败！文件被占用了。\n请【关闭 Excel】后再试一次！", "文件被占用");
                }
                catch (Exception ex)
                {
                    MessageBox.Show("导出出错：" + ex.Message);
                }
            }
        }



        // ✅ 智能导入逻辑 (被弹窗调用)
        // ✅ 修复版：支持更新已存在的名字，支持小写车牌
        // =================================================================
        // 🚀 修复版：智能导入 (支持一车多人 + 修复空格识别Bug)
        // =================================================================
        // =================================================================
        // 🚀 最终版：批量导入 (一车多人 = 多行数据)
        // =================================================================
        private void DoSmartImport(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return;

            string cleanText = text.Replace("，", ",").Replace("\r\n", ",").Replace("\n", ",");
            string[] parts = cleanText.Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries);

            int addCount = 0;

            // 正则：匹配车牌
            Regex plateRegex = new Regex(@"粤[A-Z0-9]{5,7}");

            foreach (var part in parts)
            {
                string current = part.Trim();
                string upperCurrent = current.ToUpper();

                Match match = plateRegex.Match(upperCurrent);
                if (match.Success)
                {
                    string plate = match.Value;

                    // 提取名字
                    string name = Regex.Replace(current, plate, "", RegexOptions.IgnoreCase)
                                       .Replace(".", "").Replace("。", "").Trim();

                    if (!string.IsNullOrEmpty(plate) && !string.IsNullOrEmpty(name))
                    {
                        // 🔥 核心修改：检查是否存在完全一样的【车牌+姓名】组合
                        // 只有当车牌和名字都完全一样时，我们才认为是重复，否则都视为新司机
                        bool exists = _rows.Any(r => r.Plate == plate && r.Name == name);

                        if (!exists)
                        {
                            // 只要组合不一样，就直接加新行！
                            // 例如：原本有 SG1920-张进青，现在来了 SG1920-张友苟 -> 直接加，变成两行。
                            string[] cols = new string[25];
                            for (int k = 0; k < 25; k++) cols[k] = "";
                            cols[1] = plate;
                            cols[17] = name;

                            _rows.Add(new DriverRow
                            {
                                Plate = plate,
                                Name = name,
                                OriginalLine = string.Join(",", cols),
                                IsNew = true
                            });
                            addCount++;
                        }
                        // 如果 exists == true，说明这行完全一样，直接跳过，不提示
                    }
                }
            }

            RefreshGrid();

            if (addCount > 0)
            {
                MessageBox.Show($"🎉 成功添加：{addCount} 条记录！\n\n现在同车牌的不同司机将显示为多行数据。\n别忘了点底部的【保存】哦！");
            }
            else
            {
                MessageBox.Show("🤔 没发现新内容...\n这些司机可能已经都在列表里了。");
            }
        }









        // =================================================================
        // 🏫 学校管理窗口 (专心管学校和车牌，不看司机)
        // =================================================================
        public class SchoolManageForm : Form
        {
            private DataGridView dgv;
            private Button btnSave;
            private string _csvPath;

            // 用来存原始数据，方便保存回文件
            private List<string> _allLines = new List<string>();

            public SchoolManageForm(string csvPath)
            {
                _csvPath = csvPath;
                this.Text = "🏫 学校归属管理 (修改后请点保存)";
                this.Size = new Size(600, 700);
                this.StartPosition = FormStartPosition.CenterParent;

                InitializeUI();
                LoadData();
            }

            private void InitializeUI()
            {
                // 1. 表格控件
                dgv = new DataGridView();
                dgv.Dock = DockStyle.Fill; // 填满中间
                dgv.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
                dgv.AllowUserToAddRows = false; // 不准在这里加人，去隔壁加
                this.Controls.Add(dgv);

                // 2. 底部保存按钮
                btnSave = new Button();
                btnSave.Text = "💾 保存修改";
                btnSave.Dock = DockStyle.Bottom;
                btnSave.Height = 60;
                btnSave.BackColor = Color.LightGreen;
                btnSave.Font = new Font("微软雅黑", 12, FontStyle.Bold);
                btnSave.Click += BtnSave_Click;
                this.Controls.Add(btnSave);
            }

            private void LoadData()
            {
                if (!File.Exists(_csvPath)) return;

                try
                {
                    // 读取所有行
                    string[] lines = File.ReadAllLines(_csvPath, Encoding.Default);
                    _allLines = lines.ToList();

                    // 准备表格列
                    DataTable dt = new DataTable();
                    dt.Columns.Add("行号", typeof(int)); // 隐藏列，用来定位
                    dt.Columns.Add("车牌号码 (不可改)", typeof(string));
                    dt.Columns.Add("使用单位 (学校)", typeof(string));

                    // 填充数据
                    // B列=索引1, D列=索引3
                    int colPlate = 1;
                    int colSchool = 3;

                    for (int i = 1; i < lines.Length; i++) // 跳过表头
                    {
                        var line = lines[i];
                        if (string.IsNullOrWhiteSpace(line)) continue;

                        var cols = line.Split(',');
                        if (cols.Length > colSchool)
                        {
                            string plate = cols[colPlate].Replace("\"", "").Trim();
                            string school = cols[colSchool].Trim();

                            // 只显示有车牌的行
                            if (!string.IsNullOrEmpty(plate))
                            {
                                dt.Rows.Add(i, plate, school);
                            }
                        }
                    }

                    dgv.DataSource = dt;

                    // 隐藏行号列，它是内部用的
                    dgv.Columns[0].Visible = false;
                    // 锁住车牌列，不让改，防止乱套
                    dgv.Columns[1].ReadOnly = true;
                }
                catch (Exception ex)
                {
                    MessageBox.Show("加载失败：" + ex.Message);
                }
            }

            private void BtnSave_Click(object sender, EventArgs e)
            {
                try
                {
                    // 遍历表格里的每一行修改
                    foreach (DataGridViewRow row in dgv.Rows)
                    {
                        int lineIndex = (int)row.Cells[0].Value; // 拿到原始行号
                        string newSchool = row.Cells[2].Value?.ToString().Trim() ?? ""; // 拿到新学校名

                        // 取出原始那一行字符串
                        string originalLine = _allLines[lineIndex];
                        string[] cols = originalLine.Split(',');

                        // 修改 D列 (索引3)
                        // 确保数组够长
                        if (cols.Length <= 3)
                        {
                            // 如果这行太短，就补齐逗号
                            List<string> temp = cols.ToList();
                            while (temp.Count <= 3) temp.Add("");
                            cols = temp.ToArray();
                        }

                        // 更新学校名
                        cols[3] = newSchool;

                        // 重新拼成字符串放回去
                        _allLines[lineIndex] = string.Join(",", cols);
                    }

                    // 写入文件
                    File.WriteAllLines(_csvPath, _allLines, Encoding.Default);

                    MessageBox.Show("✅ 保存成功！\n主界面已自动更新关联关系。");
                    this.DialogResult = DialogResult.OK; // 告诉主窗口我完事了
                    this.Close();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("保存失败：" + ex.Message);
                }
            }
        }


        // =================================================================
        // 🆕 新增：独立的文字粘贴弹窗
        // =================================================================
        public class SmartImportDialog : Form
        {
            public string ImportedText { get; private set; } // 把文字传出去

            public SmartImportDialog()
            {
                this.Text = "批量导入 (粘贴阿姨发的名单)";
                this.Size = new Size(600, 500);
                this.StartPosition = FormStartPosition.CenterParent;
                this.FormBorderStyle = FormBorderStyle.FixedDialog;
                this.MaximizeBox = false;
                this.MinimizeBox = false;

                InitializeControls();
            }

            private void InitializeControls()
            {
                Label lblHint = new Label();
                lblHint.Text = "请在下面粘贴文字 (格式: 粤S12345张三，粤B56789李四)：";
                lblHint.Dock = DockStyle.Top;
                lblHint.Padding = new Padding(10);
                lblHint.Height = 50;
                lblHint.Font = new Font("微软雅黑", 10);
                this.Controls.Add(lblHint);

                // 底部按钮面板
                Panel pnlBottom = new Panel();
                pnlBottom.Dock = DockStyle.Bottom;
                pnlBottom.Height = 60;
                this.Controls.Add(pnlBottom);

                Button btnCancel = new Button { Text = "取消", DialogResult = DialogResult.Cancel, Left = 350, Top = 10, Width = 100, Height = 40 };
                pnlBottom.Controls.Add(btnCancel);

                Button btnOK = new Button { Text = "开始识别", DialogResult = DialogResult.OK, Left = 150, Top = 10, Width = 150, Height = 40, BackColor = Color.LightBlue };
                pnlBottom.Controls.Add(btnOK);

                // 输入框 (填满中间)
                RichTextBox txtInput = new RichTextBox();
                txtInput.Dock = DockStyle.Fill;
                txtInput.Font = new Font("微软雅黑", 12);
                txtInput.ScrollBars = RichTextBoxScrollBars.Vertical;
                this.Controls.Add(txtInput);
                txtInput.BringToFront();

                // 点击确定时，把文字存下来
                btnOK.Click += (s, e) => { ImportedText = txtInput.Text; };
            }
        }


        // =================================================================
        // 📖 专属使用说明书弹窗 (读取本地 TXT 文件版)
        // =================================================================
        public class HelpForm : Form
        {
            public HelpForm()
            {
                this.Text = "💡 软件使用说明";
                this.Size = new Size(650, 750);
                this.StartPosition = FormStartPosition.CenterParent;
                // this.FormBorderStyle = FormBorderStyle.FixedDialog; // 可以允许拖拽改变大小
                this.MaximizeBox = false;
                this.MinimizeBox = false;

                RichTextBox rtb = new RichTextBox();
                rtb.Dock = DockStyle.Fill;
                rtb.Font = new Font("微软雅黑", 13); // 字体稍微大一点，阿姨看着舒服
                rtb.ReadOnly = true;                 // 只能看，防误触修改
                rtb.BackColor = Color.White;
                rtb.ScrollBars = RichTextBoxScrollBars.Vertical;
                // 给边缘留点空隙，文字别贴着边
                rtb.SelectAll();
                rtb.SelectionIndent = 10;
                rtb.SelectionRightIndent = 10;
                this.Controls.Add(rtb);

                // ================= 核心：读取本地文件 =================
                // 获取软件运行的当前目录，寻找“使用说明.txt”
                string filePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "使用说明.txt");

                if (File.Exists(filePath))
                {
                    try
                    {
                        // Encoding.Default 是为了防止 Windows 记事本默认编码导致的中文乱码
                        rtb.Text = File.ReadAllText(filePath, Encoding.Default);
                    }
                    catch (Exception ex)
                    {
                        rtb.Text = "读取说明文件失败，可能是文件被占用啦：\n\n" + ex.Message;
                    }
                }
                else
                {
                    // 💡 贴心设计：如果发现没有这个TXT，程序就自动帮你建一个模板！
                    string defaultText =
    @"微信图片拉一个到软件里面
然后搜索那里填司机名，或者车牌号
然后匹配对应司机看司机是不是对应得上
然后按enter确认这个司机
然后按ctrl + s 保存图片
收集完已经发出来的图片然后点复制统计结果
发到对应酒精测试群里面来通知司机，管理员";

                    try
                    {
                        File.WriteAllText(filePath, defaultText, Encoding.Default);
                        rtb.Text = defaultText;
                    }
                    catch
                    {
                        rtb.Text = "找不到【使用说明.txt】，且自动创建失败。你可以自己新建一个这个文件放在软件旁边！";
                    }
                }

                // 把光标移动到最前面，防止一打开就滑到最底下
                rtb.Select(0, 0);
            }
        }

    }
}