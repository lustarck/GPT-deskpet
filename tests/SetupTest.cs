using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Security.Principal;

static class SetupTest
{
    [STAThread] static void Main(string[] args)
    {
        if (args.Length == 1 && args[0] == "--check-task")
        {
            dynamic service = Setup.Connect();
            dynamic task = Setup.Definition(service, WindowsIdentity.GetCurrent().User.Value);
            if (!Setup.Matches(task) || task.Triggers.Count != 1 || (int)task.Triggers[1].Type != 0 ||
                !((string)task.Triggers[1].Subscription).Contains(CodexHost.AppId))
                throw new Exception("Invalid installation task");
            Console.WriteLine("PASS task definition, no changes registered");
            return;
        }
        Application.EnableVisualStyles();
        using (var form = new Setup())
        using (var bmp = new Bitmap(form.Width, form.Height))
        {
            form.StartPosition = FormStartPosition.Manual;
            form.Location = new Point(-28000, -28000);
            form.ShowInTaskbar = false;
            form.Show();
            Application.DoEvents();
            form.DrawToBitmap(bmp, new Rectangle(0, 0, bmp.Width, bmp.Height));
            bmp.Save(@"bin\SetupPreview.png");
        }
        string dir = Path.Combine(Path.GetTempPath(), "deskpet-" + Guid.NewGuid().ToString("N"));
        try
        {
            Setup.WriteFiles(dir, "  星云 Luna  ");
            if (File.ReadAllText(Path.Combine(dir, "pet-name.txt")).Trim() != "星云 Luna" ||
                !File.ReadAllBytes(Path.Combine(dir, "GPTFocusPet.exe")).SequenceEqual(File.ReadAllBytes(@"bin\GPTFocusPet.exe")))
                throw new Exception("Payload differs");
            File.WriteAllText(Path.Combine(dir,"keep.txt"),"untouched");
            Setup.RemoveFiles(dir);
            if (Directory.GetFiles(dir).Length != 1 || !File.Exists(Path.Combine(dir,"keep.txt")))
                throw new Exception("Cleanup mismatch");
            File.Delete(Path.Combine(dir,"keep.txt"));
            Console.WriteLine("PASS installer extraction, Unicode name, cleanup");
        }
        finally
        {
            if (Directory.Exists(dir)) Setup.RemoveFiles(dir);
        }
    }
}
