using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using System.Diagnostics;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

partial class Radio
{
    [StructLayout(LayoutKind.Sequential)]
    struct KeyInput
    {
        public uint type, alignment;
        public ushort key, scan;
        public uint flags, time;
        public UIntPtr extra;
        public ulong pad;
    }

    [DllImport("user32.dll", SetLastError = true)]
    static extern uint SendInput(uint count, KeyInput[] inputs, int size);
    [DllImport("user32.dll")]
    static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")]
    static extern uint GetClipboardSequenceNumber();
    static bool Held(int k)
    {
        return (GetAsyncKeyState(k) & 0x8000) != 0;
    }

    static KeyInput Key(ushort vk, bool up)
    {
        return new KeyInput
        {
            type = 1,
            key = vk,
            flags = up ? 2u : 0u
        };
    }

    enum Step
    {
        Open,
        Paste,
        Enter
    }

    static Step[] Plan(int mode)
    {
        switch (mode)
        {
            case 3:
                return new[]
                {
                    Step.Open,
                    Step.Paste,
                    Step.Enter
                };
            case 0:
                return new[]
                {
                    Step.Open,
                    Step.Paste
                };
            case 1:
                return new[]
                {
                    Step.Paste
                };
            default:
                return new Step[0];
        }
    }

    static KeyInput[] Sequence(Step stage)
    {
        if (stage == Step.Enter)
            return new[]
            {
                Key(13, false),
                Key(13, true)
            };
        return stage == Step.Open ? new[]
        {
            Key((ushort)VK(opt.chatKey), false),
            Key((ushort)VK(opt.chatKey), true)
        }

        : new[]
        {
            Key(17, false),
            Key(86, false),
            Key(86, true),
            Key(17, true)
        };
    }

    static bool TargetOK(IntPtr h, uint seq)
    {
        return h != IntPtr.Zero && h == GetForegroundWindow() && IsGame(h) && GetClipboardSequenceNumber() == seq;
    }

    static bool HeldMods()
    {
        return Held(16) || Held(17) || Held(18) || Held(91) || Held(92) || Held(13) || Held(VK(opt.chatKey)) || Held(86);
    }

    static KeyInput[] Delivery(Step stage,bool ownsLine,bool finish)
    {
        if(stage!=Step.Paste || !ownsLine)return Sequence(stage);
        // End, Shift+Home, paste, optionally submit in one batch. No global keyboard hook.
        var select=new[]{Key(35,false),Key(35,true),Key(16,false),Key(36,false),Key(36,true),Key(16,true)};
        return select.Concat(Sequence(stage)).Concat(finish?Sequence(Step.Enter):new KeyInput[0]).ToArray();
    }

    bool SendStep(IntPtr h, uint seq, Step opening,bool ownsLine,bool finish)
    {
        var keys = Delivery(opening,ownsLine,finish);
        if (Environment.GetCommandLineArgs().Contains("--test") || !TargetOK(h, seq) || HeldMods() || DialogBlocked(h))
            return false;
        bool? actual=InputBoxOpen();
        if(actual.HasValue && actual.Value!=(opening!=Step.Open))return false;
        uint n = SendInput((uint)keys.Length, keys, Marshal.SizeOf(typeof(KeyInput)));
        if (n > 0 && n < keys.Length)
        {
            var releases = keys.Where(k => k.flags == 2).ToArray();
            SendInput((uint)releases.Length, releases, Marshal.SizeOf(typeof(KeyInput)));
        }

        return n == keys.Length;
    }

    string[] pending;
    Action pendingDone;
    string[] pendingInfo;
    DateTime pendingUntil;
    bool CanResume { get { return pending!=null && DateTime.Now<pendingUntil; } }

    // Enter pressed by the player while the text was in the chat means that message is already sent.
    static string[] Remaining(string[] parts,int part,int phase,bool enterHeld)
    {
        return parts.Skip(part+(phase==2 && enterHeld?1:0)).ToArray();
    }

    // Between two messages Dispatch waits for held keys. The chat is closed, so nothing can be left half typed.
    static bool TimedOut(int part,int phase,long elapsed)
    {
        return (part==0 || phase>0) && elapsed>2200;
    }

    void ResumeSequence()
    {
        if(!CanResume){formNote="Aucune suite à reprendre.";return;}
        IntPtr h=quick;
        try
        {
            if(Environment.GetCommandLineArgs().Contains("--test"))throw new InvalidOperationException();
            Clipboard.SetDataObject(pending[0],true,5,30);
        }
        catch{formNote="Presse-papiers occupé. Réessaie.";return;}
        uint seq=GetClipboardSequenceNumber();
        CloseQuick();
        Paste(h,seq,48,3,pending,pendingDone,pendingInfo);
    }

    void Paste(IntPtr h, uint seq, int trigger, int action, string[] parts, Action completed, string[] info=null)
    {
        var steps = Plan(action);
        if(h!=IntPtr.Zero && steps.Length>0)
        {
            GuardInput(h,true);
            if(!Allowed(inputMode,action,action==1))
            {
                Event("Envoi refusé : "+ModeName(inputMode));
                return;
            }
        }
        int pause = opt.delay;
        if (steps.Length == 0 || h == IntPtr.Zero)
        {
            completed();
            return;
        }
        busy = true;
        // Release hotkeys while F6, Ctrl+V and Enter are generated.
        Bind(false);
        var wait = new Timer
        {
            Interval = 12
        };
        var clock = Stopwatch.StartNew();
        int phase = 0, part = 0;
        bool between = false;
        string cause="";
        Action<bool> end = ok =>
        {
            wait.Stop();
            wait.Dispose();
            busy = false;
            Event(ok ? "Envoi terminé, "+Plural(parts.Length,"message") : "Envoi interrompu au message "+(part+1)+"/"+parts.Length+", étape "+(between?"attente":steps[phase].ToString())+", "+clock.ElapsedMilliseconds+" ms : "+cause);
            if (ok)
            {
                if(parts==pending)pending=null;
                completed();
                return;
            }
            string message="Envoi interrompu. Vérifie le chat avant de réessayer.";
            if(action==3 && (parts.Length>1 || parts==pending))
            {
                var rest=Remaining(parts,part,phase,Held(13));
                pending=rest.Length==0?null:rest;
                pendingDone=completed;
                pendingInfo=info;
                pendingUntil=DateTime.Now.AddMinutes(10);
                if(pending!=null)message="Suite en pause, reste "+rest.Length+". Alt + L puis 0 pour reprendre.";
            }
            SavePlace();
            // Balloons stay hidden behind a full-screen game.
            System.Media.SystemSounds.Exclamation.Play();
            Tip(2000,message);
        };
        wait.Tick += (s, e) =>
        {
            if ((Held(27) && (trigger != 27 || phase != 0)) || !TargetOK(h, seq) || TimedOut(part,phase,clock.ElapsedMilliseconds))
            {
                cause=Held(27)?"Échap":h!=GetForegroundWindow()?"autre fenêtre au premier plan":!IsGame(h)?"SA-MP non reconnu":GetClipboardSequenceNumber()!=seq?"presse-papiers modifié par un autre programme":HeldMods() || trigger>0 && Held(trigger)?"touche restée enfoncée":"délai dépassé";
                end(false);
                return;
            }

            GuardInput(h,true);
            if(!ExpectedChat(inputMode,steps[phase],between))
            {
                cause="état inattendu, "+ModeName(inputMode);
                end(false);
                return;
            }
            if (between)
            {
                if (clock.ElapsedMilliseconds < opt.gap) return;
                if (HeldMods()) return;
                try
                {
                    if (Environment.GetCommandLineArgs().Contains("--test")) throw new InvalidOperationException();
                    Clipboard.SetDataObject(parts[part],true,5,30);
                    seq=GetClipboardSequenceNumber();
                }
                catch { cause="presse-papiers occupé"; end(false); return; }
                between=false;
                clock.Restart();
                return;
            }
            if (phase == 0)
            {
                if (HeldMods() || (trigger > 0 && Held(trigger)) || clock.ElapsedMilliseconds < 25)
                    return;
            }
            else if (clock.ElapsedMilliseconds < pause || HeldMods())return;
            bool owns=phase==1 && steps[0]==Step.Open;
            bool finish=owns && action==3;
            if(owns && InputBoxOpen()==false && clock.ElapsedMilliseconds<Math.Max(350,pause))return;
            if (Held(27) || !SendStep(h, seq, steps[phase],owns,finish))
            {
                cause="touches non envoyées : touche enfoncée, dialogue, ou chat "+(steps[phase]==Step.Open?"déjà ouvert":"fermé");
                end(false);
                return;
            }

            if(steps[phase]==Step.Open)MarkChat(true);
            if(finish)phase++;
            if(steps[phase]==Step.Enter)MarkChat(false);
            phase++;
            if (phase == steps.Length)
            {
                if (action != 3 || ++part >= parts.Length)
                {
                    end(true);
                    return;
                }
                phase=0;
                trigger=0;
                between=true;
            }

            clock.Restart();
        };
        wait.Start();
    }
}
