# Invoke-HiddenDesktop <command line> <seconds>: runs a command, and every window it or its children open, on a desktop of its own that
# is never shown, and returns its exit code. Window-message tests (win.ps1) work there; nothing appears on the user's desktop. When
# the time is up the command is killed with everything it started, and the answer is -1.
Add-Type -TypeDefinition @'
using System; using System.ComponentModel; using System.Runtime.InteropServices; using System.Text;
public static class HiddenDesktop {
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct STARTUPINFO { public int cb; public string lpReserved, lpDesktop, lpTitle; public int dwX, dwY, dwXSize, dwYSize, dwXCountChars, dwYCountChars, dwFillAttribute, dwFlags; public short wShowWindow, cbReserved2; public IntPtr lpReserved2, hStdInput, hStdOutput, hStdError; }
    [StructLayout(LayoutKind.Sequential)] struct PROCESS_INFORMATION { public IntPtr hProcess, hThread; public int dwProcessId, dwThreadId; }
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern IntPtr CreateDesktop(string name, IntPtr device, IntPtr mode, int flags, uint access, IntPtr sa);
    [DllImport("user32.dll")] static extern bool CloseDesktop(IntPtr h);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool CreateProcess(string app, StringBuilder cmd, IntPtr pa, IntPtr ta, bool inherit, int flags, IntPtr env, string dir, ref STARTUPINFO si, out PROCESS_INFORMATION pi);
    [DllImport("kernel32.dll", SetLastError = true)] static extern IntPtr CreateJobObject(IntPtr sa, string name);
    [DllImport("kernel32.dll", SetLastError = true)] static extern bool AssignProcessToJobObject(IntPtr job, IntPtr p);
    [DllImport("kernel32.dll")] static extern bool TerminateJobObject(IntPtr job, int code);
    [DllImport("kernel32.dll")] static extern int ResumeThread(IntPtr t);
    [DllImport("kernel32.dll")] static extern int WaitForSingleObject(IntPtr h, int ms);
    [DllImport("kernel32.dll")] static extern bool GetExitCodeProcess(IntPtr h, out int code);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    public static int Run(string command, int seconds) {
        string name = "ucu-test-" + Guid.NewGuid().ToString("N").Substring(0, 8);
        IntPtr desk = CreateDesktop(name, IntPtr.Zero, IntPtr.Zero, 0, 0x10000000, IntPtr.Zero);
        if (desk == IntPtr.Zero) throw new Win32Exception();
        IntPtr job = CreateJobObject(IntPtr.Zero, null);
        try {
            var si = new STARTUPINFO(); si.cb = Marshal.SizeOf(si); si.lpDesktop = name;
            PROCESS_INFORMATION pi;
            // CREATE_SUSPENDED (in the job before it runs) | CREATE_NO_WINDOW
            if (!CreateProcess(null, new StringBuilder(command), IntPtr.Zero, IntPtr.Zero, false, 0x08000004, IntPtr.Zero, null, ref si, out pi)) throw new Win32Exception();
            if (!AssignProcessToJobObject(job, pi.hProcess)) { int e = Marshal.GetLastWin32Error(); TerminateJobObject(job, -1); throw new Win32Exception(e); }
            ResumeThread(pi.hThread);
            int code = -1;
            if (WaitForSingleObject(pi.hProcess, seconds * 1000) == 0) GetExitCodeProcess(pi.hProcess, out code);
            TerminateJobObject(job, -1);
            CloseHandle(pi.hThread); CloseHandle(pi.hProcess);
            return code;
        }
        finally { CloseHandle(job); CloseDesktop(desk); }
    }
}
'@
function Invoke-HiddenDesktop([string]$Command, [int]$Seconds = 300) { [HiddenDesktop]::Run($Command, $Seconds) }
