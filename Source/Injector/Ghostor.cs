using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

internal static class Program {
    internal const string DllName = "GhostorClient.dll";
    internal const string ExpectedHash = "F316C9F84E14C7356244437799A7B18E3D28A56E0256F05EFAE38587DA2CDA7B";
    internal static string DllPath { get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, DllName); } }
    [STAThread] static int Main(string[] args) {
        if (args.Length == 1 && args[0] == "--test-host") { Thread.Sleep(30000); return 0; }
        if (args.Length == 1 && args[0] == "--verify-files") {
            try { using (var dll = OpenVerifiedDll()) {} return 0; }
            catch (Exception e) { Console.Error.WriteLine(e.Message); return 1; }
        }
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        if (args.Length == 1 && args[0] == "--self-test") {
            try {
                using (var verifiedDll = OpenVerifiedDll())
                using (Process host = Process.Start(new ProcessStartInfo(Application.ExecutablePath, "--test-host") { UseShellExecute = false, CreateNoWindow = true })) {
                    try { Thread.Sleep(1000); Loader.Inject(host, DllPath); }
                    finally { if (!host.HasExited) host.Kill(); host.WaitForExit(); }
                }
                File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "self-test-result.txt"), "PASS: verified bundled DLL hash and loaded it into a disposable x64 test process. No game process was touched.");
                return 0;
            } catch (Exception e) {
                File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "self-test-result.txt"), "FAIL: " + e.Message); return 1;
            }
        }
        if (args.Length == 2 && args[0] == "--preview") {
            using (var form = new GhostorForm()) {
                form.Show(); form.Refresh();
                using (var bmp = new Bitmap(form.Width, form.Height)) { form.DrawToBitmap(bmp, new Rectangle(Point.Empty, bmp.Size)); bmp.Save(args[1]); }
            }
            return 0;
        }
        Application.Run(new GhostorForm()); return 0;
    }
    internal static void PrepareDllAccess() {
        // Packaged Minecraft needs directory traversal/read access as well as DLL access.
        var principal = new SecurityIdentifier("S-1-15-2-1");
        var directory = Directory.GetAccessControl(AppDomain.CurrentDomain.BaseDirectory);
        directory.AddAccessRule(new FileSystemAccessRule(principal, FileSystemRights.ReadAndExecute, AccessControlType.Allow));
        Directory.SetAccessControl(AppDomain.CurrentDomain.BaseDirectory, directory);
        var file = File.GetAccessControl(DllPath);
        file.AddAccessRule(new FileSystemAccessRule(principal, FileSystemRights.ReadAndExecute, AccessControlType.Allow));
        File.SetAccessControl(DllPath, file);
    }
    internal static FileStream OpenVerifiedDll() {
        return DllIntegrity.OpenVerified(DllPath, ExpectedHash);
    }

}

internal sealed class GhostorButton : Button {
    protected override void OnPaint(PaintEventArgs e) {
        e.Graphics.Clear(Enabled ? BackColor : Color.FromArgb(50, 42, 76));
        TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle,
            Enabled ? Color.White : Color.FromArgb(182, 166, 219), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        if (Focused) ControlPaint.DrawFocusRectangle(e.Graphics, Rectangle.Inflate(ClientRectangle, -4, -4));
    }
}

internal sealed class GhostorForm : Form {
    bool loading;
    readonly Color muted = Color.FromArgb(161, 164, 190);
    readonly ComboBox targets = new ComboBox();
    readonly Label status = new Label();
    readonly Button load = new GhostorButton();
    readonly Button refresh = new GhostorButton();
    sealed class Target {
        public int Id; public long Started; public string Name;
        public override string ToString() { return Name + "   /   PID " + Id; }
    }
    internal GhostorForm() {
        Text = "Ghostor Client | experimental";
        ClientSize = new Size(580, 490); FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(15, 17, 27); ForeColor = Color.White;
        Font = new Font("Segoe UI", 10); AutoScaleMode = AutoScaleMode.Dpi;
        DoubleBuffered = true;
        AddLabel("Ghostor Client", 32, 23, 430, 63, 36, Color.White, FontStyle.Bold);
        AddLabel("UTILITY MOD   /   1.0", 36, 93, 440, 25, 10, Color.FromArgb(188, 169, 252), FontStyle.Bold);
        AddLabel("EXPERIMENTAL BUILD", 36, 137, 500, 26, 13, Color.White, FontStyle.Bold);
        AddLabel("MINECRAFT BEDROCK  ·  X64", 36, 174, 510, 23, 9, muted, FontStyle.Bold);
        AddLabel("GAME SESSION", 36, 224, 430, 20, 9, muted, FontStyle.Bold);
        targets.SetBounds(36, 253, 390, 32); targets.DropDownStyle = ComboBoxStyle.DropDownList;
        targets.BackColor = Color.FromArgb(32, 35, 51); targets.ForeColor = Color.White; targets.FlatStyle = FlatStyle.Flat;
        targets.DrawMode = DrawMode.OwnerDrawFixed; targets.ItemHeight = 25;
        targets.DrawItem += delegate(object sender, DrawItemEventArgs e) {
            using (var brush = new SolidBrush(Color.FromArgb(32,35,51))) e.Graphics.FillRectangle(brush, e.Bounds);
            string value = e.Index >= 0 ? targets.Items[e.Index].ToString() : "No game session found";
            TextRenderer.DrawText(e.Graphics, value, targets.Font, e.Bounds, Color.FromArgb(220,220,235), TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
        };
        Controls.Add(targets);
        SetupButton(refresh, "Refresh", 438, 251, 106, 34, Color.FromArgb(41, 43, 61));
        refresh.Click += delegate { RefreshTargets(); };
        SetupButton(load, "Load utility mod   →", 36, 309, 508, 49, Color.FromArgb(117, 78, 219));
        load.Click += async delegate { await LoadSelected(); };
        status.SetBounds(36, 376, 508, 56); status.ForeColor = muted; status.Font = new Font("Segoe UI", 10);
        Controls.Add(status);
        AddLabel("UNVERIFIED GAME COMPATIBILITY", 36, 451, 300, 19, 8, muted, FontStyle.Bold);
        AddLabel("GHOSTOR  /  01", 423, 451, 140, 19, 8, muted, FontStyle.Bold);
        RefreshTargets();
    }
    void AddLabel(string text, int x, int y, int w, int h, float size, Color color, FontStyle style) {
        Controls.Add(new Label { Text = text, Bounds = new Rectangle(x,y,w,h), Font = new Font("Segoe UI",size,style), ForeColor = color, BackColor = Color.Transparent });
    }
    void SetupButton(Button button, string text, int x, int y, int w, int h, Color color) {
        button.Text = text; button.SetBounds(x,y,w,h); button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 0; button.BackColor = color; button.ForeColor = Color.White;
        button.Font = new Font("Segoe UI", 11, FontStyle.Bold); button.Cursor = Cursors.Hand; Controls.Add(button);
    }
    protected override void OnPaint(PaintEventArgs e) {
        base.OnPaint(e);
        using (var brush = new LinearGradientBrush(new Rectangle(0,0,Width,5), Color.FromArgb(105,75,240), Color.FromArgb(85,211,232), 0f)) e.Graphics.FillRectangle(brush,0,0,Width,5);
        using (var pen = new Pen(Color.FromArgb(44,46,66))) { e.Graphics.DrawLine(pen,36,207,544,207); e.Graphics.DrawLine(pen,36,440,544,440); }
    }
    void RefreshTargets() {
        targets.Items.Clear();
        foreach (var p in Process.GetProcessesByName("Minecraft.Windows")) {
            using (p) {
                try { targets.Items.Add(new Target { Id = p.Id, Started = p.StartTime.ToUniversalTime().Ticks, Name = "Minecraft Bedrock" }); }
                catch (InvalidOperationException) { /* Session exited while refreshing. */ }
                catch (Win32Exception) { /* This session cannot be inspected at our privilege level. */ }
            }
        }
        if (targets.Items.Count == 0) targets.Items.Add("No game session found");
        targets.SelectedIndex = 0;
        load.Enabled = targets.SelectedItem is Target;
        status.Text = load.Enabled ? "Ready. Use a fresh game session before loading." : "Open Minecraft Bedrock, then select Refresh.";
    }
    static void VerifyGameBuild(Process process) {
        // Match the upstream layout fingerprint, never assume a version string
        // means that hard-coded addresses are safe for another executable.
        using (var stream = File.OpenRead(process.MainModule.FileName))
        using (var reader = new BinaryReader(stream)) {
            if (reader.ReadUInt16() != 0x5A4D) throw new IOException("Invalid game executable.");
            stream.Position = 0x3C;
            int pe = reader.ReadInt32();
            if (pe < 64 || pe > stream.Length - 256) throw new IOException("Invalid PE header.");
            stream.Position = pe;
            if (reader.ReadUInt32() != 0x4550 || reader.ReadUInt16() != 0x8664)
                throw new IOException("Only Windows x64 Minecraft is supported.");
            stream.Position = pe + 8; uint timestamp = reader.ReadUInt32();
            stream.Position = pe + 24;
            if (reader.ReadUInt16() != 0x20B) throw new IOException("Invalid x64 game image.");
            stream.Position = pe + 24 + 56; uint imageSize = reader.ReadUInt32();
            if (timestamp != 0x6A8378BA || imageSize != 0x12888000)
                throw new IOException("Unsupported Minecraft build. This experimental client has not been ported to your version.");
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs e) {
        if (loading && e.CloseReason == CloseReason.UserClosing) {
            e.Cancel = true;
            status.Text = "Please wait for loading to finish before closing Ghostor.";
        }
        base.OnFormClosing(e);
    }
    internal static bool SameSession(long expected, long actual) { return expected == actual; }
    async Task LoadSelected() {
        var selected = targets.SelectedItem as Target; if (selected == null) return;
        if (loading) return;
        loading = true;
        load.Enabled = refresh.Enabled = targets.Enabled = false;
        status.Text = "Checking the game and loading the utility mod…";
        try {
            await Task.Run(delegate {
                using (var verifiedDll = Program.OpenVerifiedDll())
                using (var process = Process.GetProcessById(selected.Id)) {
                    if (!String.Equals(process.ProcessName, "Minecraft.Windows", StringComparison.OrdinalIgnoreCase)) throw new IOException("The selected session has ended. Refresh the list.");
                    if (!SameSession(selected.Started, process.StartTime.ToUniversalTime().Ticks))
                        throw new IOException("The selected session has been replaced. Refresh the list.");
                    VerifyGameBuild(process);
                    Program.PrepareDllAccess();
                    Loader.Inject(process, Program.DllPath);
                }
            });
            if (IsDisposed || Disposing) return;
            status.Text = "Loaded successfully. In Minecraft, press Tab to open the menu.";
        } catch (Exception e) { if (!IsDisposed && !Disposing) status.Text = e.Message; }
        finally {
            loading = false;
            if (!IsDisposed && !Disposing) { refresh.Enabled = targets.Enabled = true; load.Enabled = targets.SelectedItem is Target; }
        }
    }
}

internal static class Loader {
    [DllImport("kernel32.dll", SetLastError=true)] static extern IntPtr OpenProcess(uint access, bool inherit, int id);
    [DllImport("kernel32.dll", SetLastError=true)] static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32.dll", CharSet=CharSet.Unicode)] static extern IntPtr GetModuleHandle(string name);
    [DllImport("kernel32.dll", CharSet=CharSet.Ansi, ExactSpelling=true)] static extern IntPtr GetProcAddress(IntPtr module, string name);
    [DllImport("kernel32.dll", SetLastError=true)] static extern IntPtr VirtualAllocEx(IntPtr process, IntPtr address, UIntPtr size, uint allocation, uint protect);
    [DllImport("kernel32.dll", SetLastError=true)] static extern bool WriteProcessMemory(IntPtr process, IntPtr address, byte[] data, UIntPtr size, out UIntPtr written);
    [DllImport("kernel32.dll", SetLastError=true)] static extern IntPtr CreateRemoteThread(IntPtr process, IntPtr attributes, UIntPtr stack, IntPtr start, IntPtr parameter, uint flags, IntPtr id);
    [DllImport("kernel32.dll", SetLastError=true)] static extern uint WaitForSingleObject(IntPtr handle, uint milliseconds);
    [DllImport("kernel32.dll", SetLastError=true)] static extern bool VirtualFreeEx(IntPtr process, IntPtr address, UIntPtr size, uint type);
    [DllImport("kernel32.dll", SetLastError=true)] static extern bool IsWow64Process(IntPtr process, out bool wow64);
    internal static bool IsClientModule(string name, string path, string requested) {
        return name.StartsWith("BedrockUtilityFramework", StringComparison.OrdinalIgnoreCase) ||
            String.Equals(name, Program.DllName, StringComparison.OrdinalIgnoreCase) ||
            String.Equals(path, requested, StringComparison.OrdinalIgnoreCase);
    }
    internal static void Inject(Process process, string dll) {
        IntPtr handle = OpenProcess(0x043A, false, process.Id);
        if (handle == IntPtr.Zero) throw new Win32Exception(Marshal.GetLastWin32Error(), "Cannot open the game. Try running Ghostor with the same permissions as Minecraft.");
        IntPtr memory = IntPtr.Zero, thread = IntPtr.Zero; bool mayFree = true;
        try {
            bool wow64;
            if (!IsWow64Process(handle, out wow64)) throw new Win32Exception(Marshal.GetLastWin32Error());
            if (wow64) throw new IOException("The selected process must be 64-bit.");
            IntPtr local = GetProcAddress(GetModuleHandle("kernel32.dll"), "LoadLibraryW");
            if (local == IntPtr.Zero) throw new IOException("Windows loader is unavailable.");
            string owner = null; long offset = 0;
            using (var current = Process.GetCurrentProcess()) {
                foreach (ProcessModule m in current.Modules) {
                    long delta = local.ToInt64() - m.BaseAddress.ToInt64();
                    if (delta >= 0 && delta < m.ModuleMemorySize) { owner = m.ModuleName; offset = delta; break; }
                }
            }
            IntPtr remote = IntPtr.Zero;
            process.Refresh();
            foreach (ProcessModule m in process.Modules) {
                if (IsClientModule(m.ModuleName, m.FileName, dll))
                    throw new IOException("A utility DLL is already loaded. Restart Minecraft first.");
                if (String.Equals(m.ModuleName, owner, StringComparison.OrdinalIgnoreCase)) remote = new IntPtr(m.BaseAddress.ToInt64() + offset);
            }
            if (remote == IntPtr.Zero) throw new IOException("Could not locate the Windows loader in the selected process.");
            byte[] path = Encoding.Unicode.GetBytes(Path.GetFullPath(dll) + "\0");
            memory = VirtualAllocEx(handle, IntPtr.Zero, (UIntPtr)path.Length, 0x3000, 4);
            if (memory == IntPtr.Zero) throw new Win32Exception(Marshal.GetLastWin32Error());
            UIntPtr written;
            if (!WriteProcessMemory(handle, memory, path, (UIntPtr)path.Length, out written) || written.ToUInt64() != (ulong)path.Length) throw new Win32Exception(Marshal.GetLastWin32Error());
            thread = CreateRemoteThread(handle, IntPtr.Zero, UIntPtr.Zero, remote, memory, 0, IntPtr.Zero);
            if (thread == IntPtr.Zero) throw new Win32Exception(Marshal.GetLastWin32Error());
            mayFree = false;
            uint wait = WaitForSingleObject(thread, 15000);
            if (wait != 0) throw new IOException("The load has not completed. Restart the game before retrying.");
            mayFree = true;
            process.Refresh(); bool loaded = false;
            foreach (ProcessModule m in process.Modules) if (String.Equals(m.FileName, dll, StringComparison.OrdinalIgnoreCase)) loaded = true;
            if (!loaded) throw new IOException("Windows could not load the DLL. Check folder access and Windows compatibility; see README.");
        } finally {
            if (thread != IntPtr.Zero) CloseHandle(thread);
            if (memory != IntPtr.Zero && mayFree) VirtualFreeEx(handle, memory, UIntPtr.Zero, 0x8000);
            CloseHandle(handle);
        }
    }
}

// Keep this handle alive through LoadLibrary completion. FileShare.Read denies
// writes/deletion to the verified file during the normal verification/load path.
internal static class DllIntegrity {
    internal static FileStream OpenVerified(string path, string expectedHash) {
        FileStream stream;
        try { stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read); }
        catch (FileNotFoundException) { throw new IOException("GhostorClient.dll is missing. Reinstall Ghostor or keep the DLL beside Ghostor.exe."); }
        try {
            using (var hash = SHA256.Create()) {
                if (!String.Equals(BitConverter.ToString(hash.ComputeHash(stream)).Replace("-", ""), expectedHash, StringComparison.OrdinalIgnoreCase))
                    throw new IOException("The DLL does not match this release. Restore the matching GhostorClient.dll.");
            }
            stream.Position = 0;
            return stream;
        } catch { stream.Dispose(); throw; }
    }
}
