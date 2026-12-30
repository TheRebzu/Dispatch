using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows.Forms;

partial class Radio
{
    enum InputMode { Play, Chat, Dialog }
    InputMode inputMode, boundMode;
    IntPtr guardWindow;
    readonly Stopwatch inputClock=Stopwatch.StartNew();
    long nextSignal, lastLocalChange=-1000;
    string previousSignal="";
    bool downT, downF6, downSlash, downEnd;
    int slashCode, slashMask;

    [DllImport("user32.dll")] static extern IntPtr GetKeyboardLayout(uint thread);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern short VkKeyScanEx(char ch,IntPtr layout);

    static string ParseChat(string line,long now)
    {
        var match=Regex.Match(line,@"\AC1\|(\d{10})\|(open|closed|typing|idle|dialog)\|\n\z");
        if(!match.Success)return "";
        long age=now-long.Parse(match.Groups[1].Value);
        return age>=0 && age<=2 ? match.Groups[2].Value : "";
    }

    static InputMode Reconcile(InputMode current,string signal,bool changed,bool recent)
    {
        if(signal=="dialog")return InputMode.Dialog;
        if(recent)return current;
        if(signal=="open" || signal=="typing" && changed)return InputMode.Chat;
        if(signal=="closed" || signal=="idle" && changed)return InputMode.Play;
        return current;
    }

    static bool Allowed(InputMode mode,int action,bool modified)
    {
        if(mode==InputMode.Dialog)return false;
        if(mode==InputMode.Chat)return modified && action==1;
        return action!=1;
    }

    static bool ReservedChatKey(int key)
    {
        return key==84 || key==117 || key==111 || key==13 || key==27;
    }

    void MarkChat(bool openChat)
    {
        inputMode=openChat?InputMode.Chat:InputMode.Play;
        lastLocalChange=inputClock.ElapsedMilliseconds;
    }

    void InputEdges(bool t,bool f6,bool slash,bool end,bool modifier)
    {
        if(end && !downEnd && inputMode==InputMode.Chat)MarkChat(false);
        else if(inputMode==InputMode.Play && !modifier && !end &&
            ((t && !downT) || (f6 && !downF6) || (slash && !downSlash)))MarkChat(true);
        downT=t; downF6=f6; downSlash=slash; downEnd=end;
    }

    static bool ExpectedChat(InputMode mode,Step step,bool between)
    {
        return mode==((between || step==Step.Open)?InputMode.Play:InputMode.Chat);
    }

    void GuardInput(IntPtr h,bool checkBridge=false)
    {
        if(h==IntPtr.Zero || h!=GetForegroundWindow())return;
        if(guardWindow!=h)
        {
            guardWindow=h;
            inputMode=InputMode.Play;
            previousSignal="";
            nextSignal=0;
            lastLocalChange=-1000;
            uint pid;
            short slashKey=VkKeyScanEx('/',GetKeyboardLayout(GetWindowThreadProcessId(h,out pid)));
            slashCode=slashKey<0 ? 191 : slashKey & 255;
            slashMask=slashKey<0 ? 0 : (slashKey>>8)&7;
        }

        if(DialogBlocked(h))
        {
            inputMode=InputMode.Dialog;
            previousSignal="dialog";
            nextSignal=0;
            lastLocalChange=-1000;
            return;
        }
        bool? actual=InputBoxOpen();
        if(actual.HasValue && !busy)
        {
            inputMode=actual.Value?InputMode.Chat:InputMode.Play;
            return;
        }
        if(!useBridge && inputMode==InputMode.Dialog)
        {
            inputMode=InputMode.Play;
            // A T typed in a password can leave the keyboard-only Lua fallback on "typing".
            previousSignal="typing";
        }
        // Only sample the keys that open/close the game chat while SA-MP is in front.
        bool t=Held(84), f6=Held(117), end=Held(13)||Held(27);
        int mods=(Held(16)?1:0)|(Held(17)?2:0)|(Held(18)?4:0);
        bool slash=Held(111) || (slashCode!=0 && Held(slashCode) && mods==slashMask);
        InputEdges(t,f6,slash,end,(mods&6)!=0);
        long now=inputClock.ElapsedMilliseconds;
        if(!checkBridge && now<nextSignal)return;
        nextSignal=now+100;
        string signal=ReadBridge(h,@"Dispatch\chat",ParseChat);
        if(signal=="")return;
        bool recent=now-lastLocalChange<240;
        inputMode=Reconcile(inputMode,signal,previousSignal!=signal,recent);
        if(!recent || signal=="dialog")previousSignal=signal;
    }

    void GuardTick()
    {
        if(configuring || Visible || busy)return;
        if(quick!=IntPtr.Zero)
        {
            if(GetForegroundWindow()==quick)
            {
                if(editing!=null)
                {
                    if(DialogBlocked(quick) || ReadBridge(quick,@"Dispatch\chat",ParseChat)=="dialog")CloseQuick();
                    return;
                }
                GuardInput(quick);
                if(inputMode!=InputMode.Play)CloseQuick();
            }
            return;
        }
        IntPtr h=GetForegroundWindow();
        if(!active || h!=guardWindow)return;
        GuardInput(h);
        if(boundMode!=inputMode)Bind(true);
    }

    bool MayDispatch(IntPtr h,Entry entry)
    {
        GuardInput(h,true);
        int action=entry==null ? 0 : entry.action<0 ? opt.mode : entry.action;
        bool allowed=Allowed(inputMode,action,entry!=null && (Masks[entry.mod]&3)!=0);
        if(!allowed)Event("Raccourci ignoré : "+ModeName(inputMode));
        return allowed;
    }
}
