using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Principal;
using System.Text;
using System.Windows.Forms;

[assembly: AssemblyTitle("GPT-deskpet Setup")]
[assembly: AssemblyVersion("1.1.0.0")]

sealed class Setup : Form
{
    const string TaskName = "GPTFocusPet - Codex";
    const string Arguments = "--codex $(CodexPid)";
    const string Channel = "Microsoft-Windows-AppModel-Runtime/Admin";
    static readonly string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GPTFocusPet");
    static readonly string Exe = Path.Combine(Folder, "GPTFocusPet.exe");
    readonly TextBox nameBox = new TextBox { MaxLength = 64, Text = "GPT" };

    internal static dynamic Connect()
    {
        dynamic service = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service", true));
        service.Connect();
        return service;
    }

    internal static dynamic Definition(dynamic service, string sid)
    {
        dynamic task = service.NewTask(0);
        task.RegistrationInfo.Description = "Show GPT-deskpet while Codex is running.";
        task.Principal.UserId = sid;
        task.Principal.LogonType = 3;
        task.Principal.RunLevel = 0;
        task.Settings.DisallowStartIfOnBatteries = false;
        task.Settings.StopIfGoingOnBatteries = false;
        task.Settings.ExecutionTimeLimit = "PT0S";
        task.Settings.MultipleInstances = 0;
        task.Settings.StartWhenAvailable = false;
        task.Settings.WakeToRun = false;
        dynamic trigger = task.Triggers.Create(0);
        trigger.Subscription = "<QueryList><Query Id='0' Path='" + Channel + "'><Select Path='" + Channel +
            "'>*[System[Provider[@Name='Microsoft-Windows-AppModel-Runtime'] and (EventID=201)]" +
            " and EventData[Data[@Name='ApplicationName']='" + CodexHost.AppId +
            "']]</Select></Query></QueryList>";
        trigger.ValueQueries.Create("CodexPid", "Event/EventData/Data[@Name='ProcessID']");
        dynamic action = task.Actions.Create(0);
        action.Path = Exe;
        action.WorkingDirectory = Folder;
        action.Arguments = Arguments;
        return task;
    }

    static void Extract(string directory, string resource)
    {
        using (var input = Assembly.GetExecutingAssembly().GetManifestResourceStream(resource))
        using (var output = new FileStream(Path.Combine(directory, resource), FileMode.CreateNew, FileAccess.Write))
            input.CopyTo(output);
    }

    internal static void WriteFiles(string folder, string name)
    {
        if (String.IsNullOrWhiteSpace(name) || name.Length > 64 || name.Any(Char.IsControl))
            throw new ArgumentException("请填写伙伴在 Codex 中的显示名。");
        Directory.CreateDirectory(folder);
        Extract(folder, "GPTFocusPet.exe");
        Extract(folder, "LICENSE");
        using (var output = new FileStream(Path.Combine(folder, "pet-name.txt"), FileMode.CreateNew))
        using (var text = new StreamWriter(output, new UTF8Encoding(false)))
            text.WriteLine(name.Trim());
    }

    static void Install(string name)
    {
        dynamic service = Connect();
        dynamic root = service.GetFolder(@"\");
        string sid = WindowsIdentity.GetCurrent().User.Value;
        dynamic def = Definition(service, sid);
        foreach (dynamic item in root.GetTasks(1))
            if (String.Equals((string)item.Name, TaskName, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("已有同名任务。更换版本前请先退出并卸载旧版。");
        if (Directory.Exists(Folder) && Directory.EnumerateFileSystemEntries(Folder).Any())
            throw new IOException("安装目录非空，请先检查 " + Folder);
        string stage = Folder + "-" + Guid.NewGuid().ToString("N");
        try
        {
            WriteFiles(stage, name);
            if (Directory.Exists(Folder)) Directory.Delete(Folder, false);
            Directory.Move(stage, Folder);
            try { root.RegisterTaskDefinition(TaskName, def, 2, sid, null, 3); }
            catch { RemoveFiles(Folder); throw; }
        }
        finally { if (Directory.Exists(stage)) RemoveFiles(stage); }
    }

    internal static void RemoveFiles(string folder)
    {
        foreach (var file in new[] { "GPTFocusPet.exe", "pet-name.txt", "LICENSE" })
            File.Delete(Path.Combine(folder, file));
        if (!Directory.EnumerateFileSystemEntries(folder).Any()) Directory.Delete(folder, false);
    }

    internal static bool Matches(dynamic def)
    {
        dynamic actions = def.Actions;
        return actions.Count == 1 && String.Equals((string)actions[1].Path, Exe, StringComparison.OrdinalIgnoreCase)
            && (string)actions[1].Arguments == Arguments;
    }

    static void Uninstall()
    {
        dynamic root = Connect().GetFolder(@"\");
        if (!Matches(root.GetTask(TaskName).Definition))
            throw new InvalidOperationException("任务与本程序不匹配，已取消卸载。");
        foreach (var process in Process.GetProcessesByName("GPTFocusPet"))
            using (process)
                if (process.SessionId == Process.GetCurrentProcess().SessionId)
                    throw new InvalidOperationException("请先右键托盘的小白龙，选择「退出本次运行」。");
        root.DeleteTask(TaskName, 0);
        if (File.Exists(Path.Combine(Folder, "pet-name.txt"))) RemoveFiles(Folder);
        else File.Delete(Exe);
    }

    void Apply(bool remove)
    {
        if (remove && MessageBox.Show(this, "移除小程序和启动任务？Codex 的伙伴设置会保留。", Text,
            MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK) return;
        try
        {
            if (remove) Uninstall();
            else Install(nameBox.Text);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        string result = remove ? "已卸载。" : "安装完成。下次打开 Codex 时会自动运行。";
        if (!remove)
        {
            try
            {
                using (var host = CodexHost.Find(new string[0]))
                    if (host != null)
                    {
                        Process.Start(Exe, "--codex " + host.Id);
                        result = "安装完成，已为当前 Codex 启动小程序。";
                    }
            }
            catch (Exception) { /* The task will start the app on the next activation. */ }
        }
        MessageBox.Show(this, result, Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
        Close();
    }

    internal Setup()
    {
        Text = "GPT-deskpet  1.1.0";
        Font = new Font("Microsoft YaHei UI", 10f);
        AutoScaleMode = AutoScaleMode.Dpi;
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        ClientSize = new Size(540, 310);
        BackColor = Color.FromArgb(249, 248, 255);
        using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("Preview.png"))
        using (var image = Image.FromStream(stream))
            Controls.Add(new PictureBox { Image = new Bitmap(image), Bounds = new Rectangle(20, 26, 130, 142), SizeMode = PictureBoxSizeMode.Zoom });
        Controls.Add(new Label { Text = "让小白龙陪你敲代码", Font = new Font(Font.FontFamily, 16, FontStyle.Bold),
            Bounds = new Rectangle(170, 28, 350, 40), ForeColor = Color.FromArgb(57, 46, 95) });
        Controls.Add(new Label { Text = "填写 Codex 中已启用的智能伙伴显示名", Bounds = new Rectangle(172, 82, 360, 32) });
        nameBox.Bounds = new Rectangle(174, 119, 331, 32);
        Controls.Add(nameBox);
        Controls.Add(new Label { Text = "仅为当前用户创建跟随 Codex 启动的计划任务。\n全部任务完成后恢复原伙伴，退出 Codex 时小程序一起退出。",
            Bounds = new Rectangle(28, 182, 490, 58) });
        var install = new Button { Text = "安装", Bounds = new Rectangle(391, 250, 114, 38),
            BackColor = Color.FromArgb(79, 64, 145), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
        var uninstall = new Button { Text = "卸载", Bounds = new Rectangle(264, 250, 106, 38) };
        install.Click += delegate { Apply(false); };
        uninstall.Click += delegate { Apply(true); };
        Controls.AddRange(new Control[] { install, uninstall });
        AcceptButton = install;
    }

    [STAThread] static void Main()
    {
        Application.EnableVisualStyles();
        Application.Run(new Setup());
    }
}
