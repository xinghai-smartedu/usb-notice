using System;
using System.Diagnostics; // 用于 Process.Start
using System.IO; // 用于 DriveInfo
using System.Management; // 用于 WMI 查询进程
using System.Runtime.InteropServices; // 用于 DllImport 和 Marshal.PtrToStructure
using System.Windows.Forms;

namespace usb_notice
{
    public partial class Form1 : Form
    {
        // Windows 消息常量
        private const int WM_DEVICECHANGE = 0x0219; // 设备状态改变
        private const int DBT_DEVICEARRIVAL = 0x8000; // 设备到达 (插入)
        private const int DBT_DEVICEREMOVECOMPLETE = 0x8004; // 设备移除完成 (拔出)
        private const int DBT_DEVTYP_VOLUME = 0x00000002; // 逻辑卷类型

        // 用于解析 WM_DEVICECHANGE 消息中关于逻辑卷信息的结构体
        [StructLayout(LayoutKind.Sequential)]
        public struct DEV_BROADCAST_VOLUME
        {
            public int dbcv_size;
            public int dbcv_devicetype;
            public int dbcv_reserved;
            public int dbcv_unitmask;
            public short dbcv_flags;
        }

        private string currentDriveLetter = null; // 存储当前插入的U盘盘符

        public Form1()
        {
            InitializeComponent();
            // 设置窗体标题
            this.Text = "U盘插入提醒器";
            // 设置 Label 居中显示
            this.label1.Dock = DockStyle.Top; // 让 Label 在顶部
            this.label1.Height = 40; // 设置 Label 高度
            this.label1.TextAlign = ContentAlignment.MiddleCenter;
            // 设置初始文本
            this.label1.Text = "等待U盘插入...";
            this.label1.ForeColor = System.Drawing.Color.Black; // 初始颜色
            // 设置按钮位置和初始状态
            this.openDriveButton.Location = new System.Drawing.Point(50, 60);
            this.openDriveButton.Size = new System.Drawing.Size(100, 30);
            this.openDriveButton.Visible = false; // 初始隐藏
            this.ejectDriveButton.Location = new System.Drawing.Point(170, 60);
            this.ejectDriveButton.Size = new System.Drawing.Size(120, 30);
            this.ejectDriveButton.Visible = false; // 初始隐藏
        }

        // 重写 OnLoad 方法，在窗体加载完成后立即隐藏
        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            // 窗体加载完成后隐藏自身
            this.Hide();
        }

        // 重写 WndProc 方法以接收 Windows 消息
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_DEVICECHANGE)
            {
                int wparam = m.WParam.ToInt32();

                if (wparam == DBT_DEVICEARRIVAL)
                {
                    // 检查是否是逻辑卷 (通常是U盘)
                    DEV_BROADCAST_VOLUME vol = Marshal.PtrToStructure<DEV_BROADCAST_VOLUME>(m.LParam);
                    if (vol.dbcv_devicetype == DBT_DEVTYP_VOLUME)
                    {
                        // 计算盘符
                        string driveLetter = GetDriveLetterFromMask(vol.dbcv_unitmask);
                        string message = $"发现U盘: {driveLetter}";
                        currentDriveLetter = driveLetter; // 保存当前盘符

                        // 显示窗口并更新消息，显示按钮
                        this.Show();
                        this.WindowState = FormWindowState.Normal;
                        this.Activate();
                        UpdateLabel(message, System.Drawing.Color.Green);
                        this.openDriveButton.Visible = true;
                        this.ejectDriveButton.Visible = true;
                    }
                }
                else if (wparam == DBT_DEVICEREMOVECOMPLETE)
                {
                    DEV_BROADCAST_VOLUME vol = Marshal.PtrToStructure<DEV_BROADCAST_VOLUME>(m.LParam);
                    if (vol.dbcv_devicetype == DBT_DEVTYP_VOLUME)
                    {
                        string driveLetter = GetDriveLetterFromMask(vol.dbcv_unitmask);
                        // 如果拔出的是当前正在处理的U盘
                        if (currentDriveLetter != null && currentDriveLetter == driveLetter)
                        {
                            // 隐藏窗口和按钮
                            this.label1.Text = "U盘已拔出...";
                            this.label1.ForeColor = System.Drawing.Color.Black;
                            this.openDriveButton.Visible = false;
                            this.ejectDriveButton.Visible = false;
                            // 可选：短暂显示拔出消息后隐藏窗口
                            var hideTimer = new System.Windows.Forms.Timer();
                            hideTimer.Interval = 2000; // 2秒后隐藏
                            hideTimer.Tick += (s, args) => {
                                this.Hide();
                                hideTimer.Stop();
                                hideTimer.Dispose();
                                currentDriveLetter = null; // 清空当前盘符
                            };
                            hideTimer.Start();
                        }
                    }
                }
            }
            // 调用基类的 WndProc 来处理其他消息
            base.WndProc(ref m);
        }

        // 根据位掩码计算盘符
        private string GetDriveLetterFromMask(int unitmask)
        {
            for (int i = 0; i < 26; i++)
            {
                if ((unitmask & (1 << i)) != 0)
                {
                    return ((char)('A' + i)).ToString() + ":\\";
                }
            }
            return "未知盘符";
        }

        // 安全地更新 Label 的文本和颜色
        private void UpdateLabel(string message, System.Drawing.Color color)
        {
            // InvokeRequired 检查是否需要跨线程调用
            if (this.label1.InvokeRequired)
            {
                // 如果在非UI线程，使用 Invoke 安全地调用
                this.label1.Invoke(new Action(() => UpdateLabel(message, color)));
            }
            else
            {
                // 在UI线程上执行更新
                this.label1.Text = message;
                this.label1.ForeColor = color;
            }
        }

        // --- 新增方法：查找并关闭使用指定驱动器的进程 ---
        private void CloseProcessesUsingDrive(string drivePath)
        {
            // 获取驱动器根目录路径，例如 "E:\"
            string driveRoot = Path.GetPathRoot(drivePath);

            try
            {
                // 使用 WMI 查询正在运行的进程及其命令行
                // 注意：WMI 查询可能需要一些时间
                using (var searcher = new ManagementObjectSearcher("SELECT ProcessId, ExecutablePath, CommandLine FROM Win32_Process"))
                using (var processes = searcher.Get())
                {
                    foreach (ManagementObject process in processes)
                    {
                        var executablePath = process["ExecutablePath"]?.ToString();
                        var commandLine = process["CommandLine"]?.ToString();

                        // 检查可执行文件路径或命令行参数是否包含驱动器路径
                        if (!string.IsNullOrEmpty(executablePath) && executablePath.StartsWith(driveRoot, StringComparison.OrdinalIgnoreCase))
                        {
                            // 如果进程的exe文件在U盘上
                            try
                            {
                                var proc = Process.GetProcessById(Convert.ToInt32(process["ProcessId"]));
                                proc.Kill(); // 强制结束进程
                                proc.WaitForExit(2000); // 等待最多2秒让进程退出
                                System.Diagnostics.Debug.WriteLine($"强制关闭了进程: {proc.ProcessName} (ID: {proc.Id}) - Exe on USB");
                            }
                            catch (Exception ex)
                            {
                                System.Diagnostics.Debug.WriteLine($"关闭进程失败 (Exe on USB): {ex.Message}");
                            }
                        }
                        else if (!string.IsNullOrEmpty(commandLine) && commandLine.Contains(driveRoot))
                        {
                            // 如果进程的命令行参数包含U盘路径 (例如，正在处理U盘上的文件)
                            try
                            {
                                var proc = Process.GetProcessById(Convert.ToInt32(process["ProcessId"]));
                                proc.Kill(); // 强制结束进程
                                proc.WaitForExit(2000); // 等待最多2秒让进程退出
                                System.Diagnostics.Debug.WriteLine($"强制关闭了进程: {proc.ProcessName} (ID: {proc.Id}) - Arg on USB");
                            }
                            catch (Exception ex)
                            {
                                System.Diagnostics.Debug.WriteLine($"关闭进程失败 (Arg on USB): {ex.Message}");
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"查询进程时出错: {ex.Message}");
                MessageBox.Show($"查询进程时出错: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        // --- 新增方法：安全弹出U盘 ---
        private void SafelyEjectDrive(string drivePath)
        {
            try
            {
                // 获取盘符（例如 "E:"）
                string driveLetter = Path.GetPathRoot(drivePath).TrimEnd('\\');

                // 创建一个临时的 DiskPart 脚本文件
                string tempScriptPath = Path.GetTempFileName();
                try
                {
                    // 修正后的 DiskPart 命令序列
                    // 使用 /force 参数，而不是 force 关键字
                    string diskPartCommands = $@"
select volume {driveLetter}
remove letter={driveLetter} /force
";

                    // 将命令写入临时文件
                    File.WriteAllText(tempScriptPath, diskPartCommands);

                    // 启动 DiskPart 并传入脚本文件
                    using (var diskPartProcess = new Process())
                    {
                        diskPartProcess.StartInfo.FileName = "diskpart.exe";
                        diskPartProcess.StartInfo.Arguments = $"/s \"{tempScriptPath}\"";
                        diskPartProcess.StartInfo.UseShellExecute = false;
                        diskPartProcess.StartInfo.RedirectStandardOutput = true;
                        diskPartProcess.StartInfo.RedirectStandardError = true;
                        diskPartProcess.StartInfo.CreateNoWindow = true;
                        diskPartProcess.StartInfo.Verb = "runas"; // 请求管理员权限

                        diskPartProcess.Start();
                        string output = diskPartProcess.StandardOutput.ReadToEnd();
                        string error = diskPartProcess.StandardError.ReadToEnd();
                        diskPartProcess.WaitForExit();

                        int exitCode = diskPartProcess.ExitCode;

                        System.Diagnostics.Debug.WriteLine($"DiskPart Output:\n{output}");
                        System.Diagnostics.Debug.WriteLine($"DiskPart Error:\n{error}");
                        System.Diagnostics.Debug.WriteLine($"DiskPart Exit Code: {exitCode}");

                        if (exitCode == 0)
                        {
                            UpdateLabel($"U盘 {drivePath} 已被安全弹出。请检查是否可以物理拔出。", System.Drawing.Color.Blue);
                            var hideTimer = new System.Windows.Forms.Timer();
                            hideTimer.Interval = 3000;
                            hideTimer.Tick += (s, args) =>
                            {
                                this.Hide();
                                hideTimer.Stop();
                                hideTimer.Dispose();
                                currentDriveLetter = null;
                            };
                            hideTimer.Start();
                        }
                        else
                        {
                            System.Diagnostics.Debug.WriteLine($"DiskPart 命令执行失败，退出码: {exitCode}");
                            MessageBox.Show($"安全弹出U盘失败，DiskPart 退出码: {exitCode}。\n输出: {output}\n错误: {error}\n请手动弹出。", "弹出失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            UpdateLabel($"U盘 {drivePath} 弹出失败。", System.Drawing.Color.Red);
                        }
                    }
                }
                catch (Exception ex_script)
                {
                    System.Diagnostics.Debug.WriteLine($"创建或执行 DiskPart 脚本时出错: {ex_script.Message}");
                    MessageBox.Show($"弹出U盘时出错 (脚本): {ex_script.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    UpdateLabel($"U盘 {drivePath} 弹出失败: {ex_script.Message}", System.Drawing.Color.Red);
                }
                finally
                {
                    if (File.Exists(tempScriptPath))
                    {
                        try
                        {
                            File.Delete(tempScriptPath);
                        }
                        catch (Exception deleteEx)
                        {
                            System.Diagnostics.Debug.WriteLine($"删除临时 DiskPart 脚本失败: {deleteEx.Message}");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"弹出U盘时出错: {ex.Message}");
                MessageBox.Show($"弹出U盘时出错: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                UpdateLabel($"U盘 {drivePath} 弹出失败: {ex.Message}", System.Drawing.Color.Red);
            }
        }


        // --- 按钮事件处理程序 ---

        private void openDriveButton_Click(object sender, EventArgs e)
        {
            if (!string.IsNullOrEmpty(currentDriveLetter))
            {
                try
                {
                    Process.Start("explorer.exe", currentDriveLetter);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"打开U盘失败: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void ejectDriveButton_Click(object sender, EventArgs e)
        {
            if (!string.IsNullOrEmpty(currentDriveLetter))
            {
                // 询问用户是否确定要弹出
                var result = MessageBox.Show($"即将关闭所有使用U盘 '{currentDriveLetter}' 的程序并尝试安全弹出。是否继续？", "确认弹出", MessageBoxButtons.OKCancel, MessageBoxIcon.Question);
                if (result == DialogResult.OK)
                {
                    // 1. 关闭使用U盘的进程
                    CloseProcessesUsingDrive(currentDriveLetter);
                    // 2. 尝试安全弹出U盘
                    SafelyEjectDrive(currentDriveLetter);
                }
            }
        }
    }
}