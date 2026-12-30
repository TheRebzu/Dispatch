using System;
using System.IO;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

partial class Radio
{
    // Only the verified 32-bit SA-MP 0.3.DL-R1 build. See SAMP-API v03dl RefDialog
    // and CDialog::m_bIsActive. Never read a caption, edit buffer or dialog contents.
    const string DialogBuild="10D12316C2977AB6F9041B615003B6D2F2ADEED0A414045493B9F2B8D3B12880";
    [DllImport("kernel32.dll")] static extern SafeProcessHandle OpenProcess(uint access,bool inherit,uint pid);
    [DllImport("kernel32.dll")] static extern bool ReadProcessMemory(SafeProcessHandle process,IntPtr address,out uint value,UIntPtr size,out UIntPtr count);
    const string LauncherBuild="BCCDB297464BD382625635BE25585DF07A8FA6668BC0015650708E3EB4FFCD4B";

    // Framework Process.Modules may omit the 32-bit DLLs of a WOW64 game.
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
    struct ModuleEntry
    {
        public uint size, moduleId, pid, globalRefs, localRefs;
        public IntPtr address;
        public uint bytes;
        public IntPtr module;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=256)] public string name;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=260)] public string path;
    }
    [DllImport("kernel32.dll")] static extern SafeFileHandle CreateToolhelp32Snapshot(uint flags,uint pid);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] static extern bool Module32FirstW(SafeFileHandle snapshot,ref ModuleEntry info);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] static extern bool Module32NextW(SafeFileHandle snapshot,ref ModuleEntry info);
    static bool FindClient(uint pid,out ModuleEntry info)
    {
        info=new ModuleEntry{size=(uint)Marshal.SizeOf(typeof(ModuleEntry))};
        using(var snapshot=CreateToolhelp32Snapshot(0x18,pid)) // TH32CS_SNAPMODULE | TH32CS_SNAPMODULE32
        {
            if(snapshot.IsInvalid || !Module32FirstW(snapshot,ref info))return false;
            do
            {
                if(String.Equals(info.name,"samp.dll",StringComparison.OrdinalIgnoreCase))return true;
            }while(Module32NextW(snapshot,ref info));
        }
        return false;
    }
    static bool SupportedDialogBuild(string hash){return hash==DialogBuild || hash==LauncherBuild;}
    SafeProcessHandle dialogHandle;
    uint dialogPid;
    long dialogSlot, retryDialog;
    bool useBridge;
    string dialogReason="Dialogue";
    bool DialogStatus(string reason)
    {
        if(dialogReason!=reason && active && boundMode==InputMode.Dialog)
            Status(reason+" | raccourcis suspendus");
        dialogReason=reason;
        return true;
    }
    bool ReadModal()
    {
        bool? flag=ModalFlag(dialogHandle,dialogSlot);
        if(!flag.HasValue)
            return DialogStatus("État SA-MP indisponible");
        return flag.Value && DialogStatus("Dialogue");
    }

    void ReleaseDialog()
    {
        if(dialogHandle!=null)dialogHandle.Dispose();
        dialogHandle=null;
        dialogPid=0;
        dialogSlot=retryDialog=0;
        useBridge=false;
    }

    static bool ReadFlagWord(SafeProcessHandle handle,long address,out uint value)
    {
        UIntPtr count;
        return ReadProcessMemory(handle,new IntPtr(address),out value,new UIntPtr(4),out count) && count.ToUInt64()==4;
    }

    static bool? ModalFlag(SafeProcessHandle handle,long slot)
    {
        uint dialog,active;
        if(!ReadFlagWord(handle,slot,out dialog) || dialog<65536 ||
            !ReadFlagWord(handle,(long)dialog+40,out active))return null;
        return active!=0;
    }

    // SAMP-API 0.3.DL-1 CInput::m_bEnabled only. Never read the text.
    bool? InputBoxOpen()
    {
        if(useBridge || dialogHandle==null || dialogHandle.IsInvalid)return null;
        uint input,flag;
        if(!ReadFlagWord(dialogHandle,dialogSlot+(0x2ACA14-0x2AC9E0),out input) || input<65536 ||
           !ReadFlagWord(dialogHandle,(long)input+16+144*(4+33),out flag) || flag>1)return null;
        return flag==1;
    }

    bool DialogBlocked(IntPtr window)
    {
        uint pid;
        GetWindowThreadProcessId(window,out pid);
        if(pid==0)return true;
        if(pid!=dialogPid){ReleaseDialog();dialogPid=pid;}
        if(useBridge)return false;
        if(dialogHandle!=null && !dialogHandle.IsInvalid)return ReadModal();
        if(inputClock.ElapsedMilliseconds<retryDialog)return true;
        retryDialog=inputClock.ElapsedMilliseconds+1000;
        try
        {
            using(var process=Process.GetProcessById((int)pid))
            {
                if(!process.ProcessName.Equals("gta_sa",StringComparison.OrdinalIgnoreCase))return true;
                ModuleEntry module;
                if(FindClient(pid,out module))
                {
                    using(var sha=SHA256.Create())
                    using(var stream=new FileStream(module.path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))
                        if(!SupportedDialogBuild(BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","")))
                        {
                            useBridge=true; // Other clients keep their MoonLoader check.
                            return false;
                        }
                    dialogSlot=module.address.ToInt64()+0x2AC9E0;
                    dialogHandle=OpenProcess(0x0010,false,pid); // PROCESS_VM_READ only
                    if(dialogHandle.IsInvalid){dialogHandle.Dispose();dialogHandle=null;return DialogStatus("Accès SA-MP refusé");}
                    return ReadModal();
                }
                return DialogStatus("Module SA-MP introuvable");
            }
        }
        catch(System.ComponentModel.Win32Exception){}
        catch(InvalidOperationException){}
        catch(IOException){}
        catch(UnauthorizedAccessException){}
        return DialogStatus("Lecture du client impossible");
    }
}
