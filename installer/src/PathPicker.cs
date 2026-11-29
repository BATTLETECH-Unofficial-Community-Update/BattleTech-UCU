// The launcher's Browse window. A folder is chosen in Windows' own folder picker (the Vista-style dialog, not the old tree):
// it opens inside the folder the box already holds, shows that folder's contents, and takes a path typed or pasted into
// its address bar or name box. A file is chosen in the ordinary Open dialog, which does the same. If the system has no
// such dialog (some Wine setups), the old folder tree is used instead.
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace ReleaseGate
{
    static class PathPicker
    {
        /// <summary>
        /// Returns the chosen path, or null when cancelled. Opens at <paramref name="current"/> (its folder, or the nearest
        /// existing parent), else <paramref name="start"/>. <paramref name="allowNew"/> lets a file name that does not exist yet be chosen.
        /// </summary>
        public static string Pick(IWin32Window owner, string title, string current, bool folder, bool allowNew, string start = null)
        {
            string begin = StartFolder(current, start);
            return folder ? PickFolder(owner, title, begin) : PickFile(owner, title, current, begin, allowNew);
        }

        static string PickFile(IWin32Window owner, string title, string current, string begin, bool allowNew)
        {
            using (var d = new OpenFileDialog { Title = title, CheckFileExists = !allowNew, Filter = "All files (*.*)|*.*" })
            {
                if (begin != null) d.InitialDirectory = begin;
                try { string name = Path.GetFileName(Clean(current)); if (!string.IsNullOrEmpty(name)) d.FileName = name; } catch (ArgumentException) { }
                return d.ShowDialog(owner) == DialogResult.OK ? d.FileName : null;
            }
        }

        static string PickFolder(IWin32Window owner, string title, string begin)
        {
            try { return PickFolderModern(owner, title, begin); }
            catch (Exception e) when (e is COMException || e is EntryPointNotFoundException || e is InvalidCastException || e is DllNotFoundException)
            {
                using (var d = new FolderBrowserDialog { Description = title, ShowNewFolderButton = true })
                {
                    if (begin != null) d.SelectedPath = begin;
                    return d.ShowDialog(owner) == DialogResult.OK ? d.SelectedPath : null;
                }
            }
        }

        static string PickFolderModern(IWin32Window owner, string title, string begin)
        {
            var dialog = (IFileOpenDialogLike)new FileOpenDialogCom();
            try
            {
                uint options;
                dialog.GetOptions(out options);
                dialog.SetOptions(options | FosPickFolders | FosForceFileSystem | FosPathMustExist);
                dialog.SetTitle(title);
                if (begin != null)
                {
                    Guid iid = typeof(IShellItem).GUID;
                    IShellItem item;
                    SHCreateItemFromParsingName(begin, IntPtr.Zero, ref iid, out item);
                    dialog.SetFolder(item);
                    Marshal.ReleaseComObject(item);
                }
                int hr = dialog.Show(owner == null ? IntPtr.Zero : owner.Handle);
                if (hr == unchecked((int)0x800704C7)) return null; // cancelled
                if (hr != 0) Marshal.ThrowExceptionForHR(hr);
                IShellItem result;
                dialog.GetResult(out result);
                IntPtr p;
                result.GetDisplayName(SigdnFileSysPath, out p);
                string path = Marshal.PtrToStringUni(p);
                Marshal.FreeCoTaskMem(p);
                Marshal.ReleaseComObject(result);
                return path;
            }
            finally { Marshal.ReleaseComObject(dialog); }
        }

        static string Clean(string s)
        {
            return (s ?? "").Trim().Trim('"').Trim();
        }

        /// <summary>The folder of <paramref name="current"/>: itself when it is a folder, else the nearest existing parent, else <paramref name="start"/>, else Documents.</summary>
        static string StartFolder(string current, string start)
        {
            string p = Clean(current);
            try
            {
                while (p.Length > 0 && !Directory.Exists(p)) p = Path.GetDirectoryName(p) ?? "";
            }
            catch (ArgumentException) { p = ""; }
            catch (NotSupportedException) { p = ""; }
            catch (PathTooLongException) { p = ""; }
            if (p.Length > 0) return p;
            string s = Clean(start);
            try { if (s.Length > 0 && Directory.Exists(s)) return s; } catch (Exception) { }
            string home = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            return Directory.Exists(home) ? home : null;
        }

        const uint FosPickFolders = 0x20, FosForceFileSystem = 0x40, FosPathMustExist = 0x800;
        const uint SigdnFileSysPath = 0x80058000;

        [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
        static extern void SHCreateItemFromParsingName(string path, IntPtr bindContext, ref Guid iid, out IShellItem item);

        [ComImport, Guid("DC1C5A9C-E88A-4DDE-A5A1-60F82A20AEF7")]
        class FileOpenDialogCom { }

        // IFileDialog's vtable, in order (IModalWindow::Show first); the methods this does not call are placeholders.
        [ComImport, Guid("42f85136-db7e-439c-85f1-e4075d135fc8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IFileOpenDialogLike
        {
            [PreserveSig] int Show(IntPtr owner);
            void SetFileTypes(uint count, IntPtr specs);
            void SetFileTypeIndex(uint index);
            void GetFileTypeIndex(out uint index);
            void Advise(IntPtr events, out uint cookie);
            void Unadvise(uint cookie);
            void SetOptions(uint options);
            void GetOptions(out uint options);
            void SetDefaultFolder(IShellItem item);
            void SetFolder(IShellItem item);
            void GetFolder(out IShellItem item);
            void GetCurrentSelection(out IShellItem item);
            void SetFileName([MarshalAs(UnmanagedType.LPWStr)] string name);
            void GetFileName([MarshalAs(UnmanagedType.LPWStr)] out string name);
            void SetTitle([MarshalAs(UnmanagedType.LPWStr)] string title);
            void SetOkButtonLabel([MarshalAs(UnmanagedType.LPWStr)] string text);
            void SetFileNameLabel([MarshalAs(UnmanagedType.LPWStr)] string text);
            void GetResult(out IShellItem item);
            void AddPlace(IShellItem item, int placement);
            void SetDefaultExtension([MarshalAs(UnmanagedType.LPWStr)] string extension);
            void Close(int hr);
            void SetClientGuid(ref Guid guid);
            void ClearClientData();
            void SetFilter(IntPtr filter);
        }

        [ComImport, Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IShellItem
        {
            void BindToHandler(IntPtr bindContext, ref Guid handler, ref Guid iid, out IntPtr result);
            void GetParent(out IShellItem parent);
            void GetDisplayName(uint form, out IntPtr name);
            void GetAttributes(uint mask, out uint attributes);
            void Compare(IShellItem other, uint hint, out int order);
        }
    }
}
