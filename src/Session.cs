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
    static List<Row> Read(bool overrides = true)
    {
        var list = new List<Row>();
        int n = 0;
        var utf=new UTF8Encoding(false,true);
        IEnumerable<string> lines=File.ReadAllLines(file,utf);
        string factory=Local(@"Modeles\Phrases.txt");
        if(File.Exists(factory))
        {
            var ids=new HashSet<string>(lines.Select(l=>Regex.Match(l,@"^\s*-\|[^|]*\|\s*([bnuq]\d\d)\b").Groups[1].Value));
            lines=lines.Concat(File.ReadAllLines(factory,utf).Where(l=>{
                var m=Regex.Match(l,@"^-\|[^|]*\|([bnuq]\d\d)\b");
                return m.Success && ids.Add(m.Groups[1].Value);
            }));
        }
        foreach (string line in lines)
        {
            n++;
            if (line.Trim() == "" || line.TrimStart().StartsWith("#"))
                continue;
            var f = line.Split('|').Select(x => x.Trim()).ToArray();
            if (f.Length != 4 || (f[0] != "-" && !Regex.IsMatch(f[0], @"^[1-9][0-9]*$")) || f[3].Length == 0 || f[3].Length > DraftLimit || f[3].Any(char.IsControl) || (f[0] != "-" && list.Any(r => r.key == f[0])))
                throw new Exception("Ligne " + n + " invalide ou raccourci en double. Vérifie Phrases.txt.");
            if(f[3].StartsWith("/r "))f[3]=Regex.Replace(f[3],@"\bCentral\b","Supervision");
            f[3]=f[3].Replace(@"\n",Environment.NewLine).Trim();
            list.Add(new Row { id = f[0] != "-" ? f[0] : Regex.IsMatch(f[2], @"^[a-z]\d\d\b") ? f[2].Substring(0, 3) : "x" + n, key = f[0], cat = f[1], template = f[3], msg = Fill(f[3], vars), search = norm(line) });
        }

        if (overrides)
        {
            var defaults = list.GroupBy(r=>r.id).ToDictionary(g=>g.Key,g=>g.First());
            foreach (Row r in defaults.Values) r.key = "-";
            for (int i = 0; i < opt.entries.Count; i++)
            {
                var a = opt.entries[i];
                Row r;
                if (!defaults.TryGetValue(a.id, out r))
                {
                    r = new Row { id = a.id, cat = "Mes raccourcis", search = "", template = "" };
                    list.Add(r);
                }
                r.key = (i + 1).ToString();
                if (a.text != "") r.template = a.text;
                if (a.alternate != "")
                {
                    bool second = toggled.Contains(a.id);
                    r.search += " " + norm(r.template + " " + a.alternate);
                    if (second) r.template = a.alternate;
                    r.cat += second ? "   ·   A/B   →   B" : "   ·   A/B   →   A";
                }
                r.msg = Fill(r.template, vars);
                r.search += " " + norm(a.Label + " " + r.template);
            }
        }

        if (list.Count == 0)
            throw new Exception("Phrases.txt est vide.");
        return list;
    }

    List<Row> data = new List<Row>();
    TextBox query = new TextBox(), draft = new TextBox();
    ListBox rows = new ListBox();
    Label hint = new Label();
    NotifyIcon tray = new NotifyIcon();
    Timer timer = new Timer();
    IntPtr game;
    bool active, exit;
    List<int> bound = new List<int>();
    static uint clientPid;
    static bool clientFound;
    static readonly Stopwatch clientClock = Stopwatch.StartNew();
    // Windowed mode mods rewrite the title. Asked every 15 ms, so the modules are listed once a second at most.
    static bool HasClient(uint id)
    {
        if (id == clientPid && (clientFound || clientClock.ElapsedMilliseconds < 1000))
            return clientFound;
        ModuleEntry module;
        clientPid = id;
        clientFound = FindClient(id, out module);
        clientClock.Restart();
        return clientFound;
    }

    static bool IsGame(IntPtr h)
    {
        try
        {
            uint id;
            GetWindowThreadProcessId(h, out id);
            using (var p = Process.GetProcessById((int)id))
                return p.ProcessName.Equals("gta_sa", StringComparison.OrdinalIgnoreCase) && (p.MainWindowTitle.IndexOf("SA:MP", StringComparison.OrdinalIgnoreCase) >= 0 || HasClient(id));
        }
        catch
        {
            return false;
        }
    }

    void Bind(bool on)
    {
        if (active == on && (!on || boundMode==inputMode))
            return;
        active = on;
        boundMode=inputMode;
        if(inputMode==InputMode.Play)undoFrom=undoTo=null;
        for(int n=0;n<=9;n++)UnregisterHotKey(IntPtr.Zero,QuickBase+100+n);
        UnregisterHotKey(IntPtr.Zero,CorrectKey);
        for (int i = 0; i < bound.Count; i++)
            UnregisterHotKey(IntPtr.Zero, i + 100);
        bound.Clear();
        if (!on)
            return;
        for (int i = -1; i <= opt.entries.Count; i++)
        {
            var a = i <= 0 ? null : opt.entries[i - 1];
            if(a!=null && (!a.enabled || a.mod==4 && ReservedChatKey(VK(a.key))))continue;
            int action=a==null?0:a.action<0?opt.mode:a.action;
            if(!Allowed(boundMode,action,a!=null && (Masks[a.mod]&3)!=0))continue;
            if (RegisterHotKey(IntPtr.Zero, bound.Count + 100, 0x4000u | (a == null ? (i == -1 ? 6u : 1u) : Masks[a.mod]), (uint)(a == null ? 76 : VK(a.key))))
                bound.Add(i);
            else
                Tip(2000,"Raccourci indisponible : " + (i == -1 ? "Ctrl + Maj + L" : (a == null ? "Alt + L" : a.Label)),ToolTipIcon.Warning);
        }
        sceneShortcuts=0;
        if(boundMode!=InputMode.Play)
        {
            if(useCorrector && boundMode==InputMode.Chat && HasCorrector(Local("Correcteur")))RegisterHotKey(IntPtr.Zero,CorrectKey,0x4002,32);
            Status(boundMode==InputMode.Chat?"Chat ouvert | raccourcis suspendus | collage "+bound.Count:dialogReason+" | raccourcis suspendus");
            return;
        }
        RegisterHotKey(IntPtr.Zero,QuickBase+100,0x4001,96);
        for(int n=1;n<=9;n++)
            if(RegisterHotKey(IntPtr.Zero,QuickBase+100+n,0x4001,(uint)(96+n)))sceneShortcuts++;
        Status("SA-MP | "+bound.Count+"/"+(2+opt.entries.Count(a=>a.enabled && (a.action<0?opt.mode:a.action)!=1))+" | scènes "+sceneShortcuts+"/9");
    }

    int sceneShortcuts;
    static System.Threading.EventWaitHandle open;
    void Status(string text)
    {
        Event(text);
        try
        {
            File.WriteAllText(Local("Etat.txt"), DateTime.Now.ToString("s") + " " + text);
        }
        catch (IOException)
        {
        }
    }

    public bool PreFilterMessage(ref Message m)
    {
        if (m.Msg != 0x312)
            return false;
        IntPtr front=GetForegroundWindow();
        if(front==IntPtr.Zero || (front!=guardWindow && front!=quick))return true;
        if(DialogBlocked(front) || ReadBridge(front,@"Dispatch\chat",ParseChat)=="dialog")
        {
            inputMode=InputMode.Dialog;
            previousSignal="dialog";
            if(quick!=IntPtr.Zero)CloseQuick();
            Bind(false);
            return true;
        }
        int command=m.WParam.ToInt32()-QuickBase;
        if(command>=100 && command<=109)
        {
            IntPtr target=GetForegroundWindow();
            if(!busy && !configuring && !Visible && quick==IntPtr.Zero && IsGame(target) && MayDispatch(target,null))StartQuick(target,command==100?quickGroups.Length-1:command-98);
            return true;
        }
        if(command==CorrectKey-QuickBase){CorrectChat(GetForegroundWindow());return true;}
        int typed=m.WParam.ToInt32()-TextBase;
        if(typed>=0 && typed<=390 && textKeys.Contains(typed)){TypeField(typed);return true;}
        if(command>=0 && command<quickKeys.Length){QuickAction(command);return true;}
        int i = m.WParam.ToInt32() - 100;
        if (i < 0 || i >= bound.Count)
            return false;
        IntPtr h = GetForegroundWindow();
        if (!busy && !configuring && !Visible && IsGame(h))
        {
            int binding=bound[i];
            if(MayDispatch(h,binding>0?opt.entries[binding-1]:null))Dispatch(binding,h);
        }
        return true;
    }

    void Dispatch(int i, IntPtr h)
    {
        if (i == 0){StartQuick(h);return;}
        if (i < 0)
        {
            OpenMenu(h);
            return;
        }

        if (!opt.entries[i - 1].enabled || !Reload(h))
            return;
        Row row = data.Find(r => r.key == i.ToString());
        if (row != null)
        {
            if (autoRows.Contains(row) || slot.IsMatch(row.msg) || NeedsPicker(row))
            {
                if(inputMode==InputMode.Chat)
                {
                    Tip(1600,"Ferme le chat pour remplir la fiche.");
                    return;
                }
                StartQuick(h,0,row.id);
            }
            else
            {
                usedFrom = "Raccourci";
                Copy(row.msg, h, VK(opt.entries[i - 1].key), row);
            }
        }
        else
            Tip(1500,"Aucune phrase sur cette touche.");
    }

    void TickMenu()
    {
        if (configuring || busy)
            return;
        if(quick!=IntPtr.Zero)
        {
            if(GetForegroundWindow()!=quick || !IsGame(quick)) CloseQuick();
            else if(weaponClock.ElapsedMilliseconds>=nextPaint) PaintQuick();
            return;
        }
        if (open.WaitOne(0))
        {
            if (Visible)
            {
                Activate();
                BringToFront();
            }
            else
            {
                IntPtr h = GetForegroundWindow();
                OpenMenu(IsGame(h) ? h : IntPtr.Zero);
            }

            return;
        }

        IntPtr foreground = GetForegroundWindow();
        bool on = !Visible && IsGame(foreground);
        if (on)
        {
            uint id;
            GetWindowThreadProcessId(foreground, out id);
            // A restarted game drops the weapon and the camera. The scene stays: SA-MP crashes, and its details expire anyway.
            if (gamePid != 0 && id != gamePid)
            {
                toggled.Clear();
                cameraDeclared=null;
                ResetWeapon();
            }

            gamePid = id;
            GuardInput(foreground);
        }

        WatchWeapon(on && inputMode==InputMode.Play ? foreground : IntPtr.Zero);
        if (active != on || (on && inputMode!=boundMode))
        {
            Bind(on);
            if(!on){Status("En attente");KeepWords();}
        }
    }

    bool Reload(IntPtr target)
    {
        try
        {
            SyncUnit();
            UseZone(ReadZone(target));
            data = Read();
            RefreshRows();
            return true;
        }
        catch (Exception e)
        {
            MessageBox.Show(e.Message, "Dispatch");
            return false;
        }
    }

    void OpenMenu(IntPtr h)
    {
        if (!Reload(h))
            return;
        resumeDraft = false;
        game = h;
        Bind(false);
        Suggest();
        if (resume) RestoreEditor();
        else Navigate(smart ? 0 : 2);
        ResumeScene();
        UpdateButton();
        Show();
        WindowState = FormWindowState.Normal;
        BringToFront();
        SetForegroundWindow(Handle);
        Activate();
        query.Focus();
        Status("Menu ouvert");
    }

    void CloseMenu()
    {
        if(unit!="")SaveCall();
        Hide();
        SavePlace();
        if (game != IntPtr.Zero && IsGame(game))
            SetForegroundWindow(game);
        game = IntPtr.Zero;
    }

    void Copy(string msg, IntPtr target = default(IntPtr), int trigger = 0, Row direct = null)
    {
        if (busy || configuring)
            return;
        if (!CheckZone(direct ?? (rows.SelectedItem as Row), Visible ? game : target)) return;
        if (String.IsNullOrWhiteSpace(msg) || msg.Any(c=>char.IsControl(c)&&c!=13&&c!=10))
            return;
        if (msg.Contains("[unité]") && unit == "")
        {
            resumeDraft = true;
            Settings();
            hint.Text = "Écris ton indicatif, ou retire-le de la phrase.";
            return;
        }

        if (msg.Contains("[george]"))
        {
            resumeDraft = true;
            Settings();
            hint.Text = "Cette phrase demande un indicatif GEORGE.";
            return;
        }

        if (slot.IsMatch(msg))
        {
            FocusSlot();
            hint.Text = "Remplis le champ sélectionné. Entrée passe au suivant.";
            return;
        }

        if (msg.Length > DraftLimit || msg.Contains("[") || msg.Contains("]"))
        {
            hint.Text = "Vérifie les crochets et la longueur du texte (" + msg.Length + "/2048).";
            draft.Focus();
            return;
        }

        try
        {
            if (Visible)
                target = game;
            if (Environment.GetCommandLineArgs().Contains("--test"))
                throw new InvalidOperationException("Clipboard access during tests.");
            var item = direct ?? (rows.SelectedItem as Row);
            int action = target==IntPtr.Zero ? 2 : ActionFor(item);
            if(target!=IntPtr.Zero && action!=2)
            {
                if(!Visible)GuardInput(target,true);
                if(!Allowed(inputMode,action,action==1))
                {
                    Tip(1400,action==1?"Ouvre le chat avant le collage.":"Chat ou dialogue ouvert. Rien n’a été envoyé.");
                    return;
                }
            }
            Entry cycle = item == null || item.key == "-" ? null : opt.entries[int.Parse(item.key)-1];
            if (cycle != null && cycle.alternate == "") cycle = null;
            if (autoWeapon && missingSince<0 && cycle != null && IsEquipment(cycle) && target != IntPtr.Zero)
            {
                Tip(1800,"Cette touche est en pause : les annonces d’armes automatiques sont actives.");
                return;
            }
            string from = Visible ? "Éditeur" : usedFrom;
            var info = new[]{item==null?"":item.id, item==null?"":item.cat, cycle==null?"":cycle.id, from, item!=null && msg==item.msg?"oui":"non", msg};
            string[] parts = action==2 ? new[]{msg} : SplitChat(msg);
            if (parts.Length>1 && IsPasteMode(action))
            {
                if (!PickPassage(ref parts) || !CheckZone(item,target))return;
            }
            if(target!=IntPtr.Zero && DialogBlocked(target))return;
            Clipboard.SetDataObject(parts[0], true, 5, 30);
            uint seq = GetClipboardSequenceNumber();
            if (item != null)
            {
                last = item.id;
                copied = DateTime.Now;
            }

            if (Visible)
            {
                original = draft.Text;
                CloseMenu();
            }
            Paste(target, seq, trigger, action, parts, () => Sent(info,action), info);
        }
        catch (Exception e)
        {
            MessageBox.Show("Copie impossible. " + e.Message, "Dispatch");
        }
    }
}
