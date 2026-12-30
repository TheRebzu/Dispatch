using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text.RegularExpressions;
using System.Windows.Forms;

// What Dispatch sees and why it did nothing. The report is made to be pasted in an issue: no phrase, no chat line, no character name.
partial class Radio
{
    readonly List<string> events=new List<string>();
    string gameState="";
    Form debug;

    void Event(string text)
    {
        events.Insert(0,DateTime.Now.ToString("HH:mm:ss.fff")+"  "+text);
        if(events.Count>200)events.RemoveAt(200);
    }

    // Balloons stay hidden behind a full-screen game: keep what they said.
    void Tip(int ms,string text,ToolTipIcon icon=ToolTipIcon.Info)
    {
        Event("Message : "+text);
        tray.ShowBalloonTip(ms,"Dispatch",text,icon);
    }

    // An unreadable client also blocks the shortcuts as a dialog would: say which one it is.
    string ModeName(InputMode mode)
    {
        return mode==InputMode.Play?"jeu":mode==InputMode.Chat?"chat ouvert":dialogReason=="Dialogue"?"dialogue ouvert":dialogReason;
    }

    static string Ago(double seconds)
    {
        return seconds<120?"il y a "+Math.Max(0,(int)seconds)+" s":seconds<7200?"il y a "+(int)(seconds/60)+" min":"il y a "+(int)(seconds/3600)+" h";
    }

    static string HideUser(string text)
    {
        string home=Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        return home==""?text:Regex.Replace(text,Regex.Escape(home)+@"(?![^\\/\s'"",:;])","%USERPROFILE%",RegexOptions.IgnoreCase);
    }

    string GameState(Process p,bool front)
    {
        var lines=new List<string>{"GTA             PID "+p.Id+", "+(front?"au premier plan":"en arrière-plan")+", relevé à "+DateTime.Now.ToString("HH:mm:ss")};
        IntPtr window=p.MainWindowHandle;
        bool? modal=dialogHandle==null?null:ModalFlag(dialogHandle,dialogSlot);
        if(!IsGame(window))lines.Add("Fenêtre         SA-MP n’est pas chargé, Dispatch l’ignore");
        lines.Add("Dialogues       "+(dialogPid!=p.Id?"pas encore vérifiés, mets GTA au premier plan":useBridge?"client non reconnu, il faut MoonLoader et SAMPFUNCS":
            dialogHandle!=null?"client reconnu, "+(!modal.HasValue?"état illisible":modal.Value?"dialogue ouvert":"aucun dialogue"):dialogReason));
        try
        {
            string script=Path.Combine(Path.GetDirectoryName(p.MainModule.FileName),"moonloader","Dispatch.lua");
            lines.Add("Script Lua      "+(!File.Exists(script)?"absent":SameFile(script,Local(@"MoonLoader\Dispatch.lua"))?"installé":"installé, version différente"));
            foreach(string name in new[]{"ready","chat","zone","weapon","visuel"})
            {
                string signal=ReadBridge(window,@"Dispatch\"+name,(line,now)=>{
                    var stamp=Regex.Match(line,@"\d{10}");
                    return stamp.Success?Ago(now-long.Parse(stamp.Value))+"   "+Regex.Replace(line,@"\p{C}"," ").Trim():"illisible";
                });
                lines.Add("  "+name.PadRight(14)+(signal==""?"aucun signal":signal));
            }
        }
        catch(Exception ex){lines.Add("Dossier GTA     illisible, GTA est peut-être lancé en administrateur. "+ex.Message);}
        return String.Join("\r\n",lines);
    }

    // GTA pauses in the background and its script with it: keep what was read while it was in front.
    void WatchGame()
    {
        if(Environment.GetCommandLineArgs().Contains("--test"))return;
        uint id;
        GetWindowThreadProcessId(GetForegroundWindow(),out id);
        var all=Process.GetProcessesByName("gta_sa");
        try
        {
            var p=all.FirstOrDefault(x=>x.Id==id) ?? all.FirstOrDefault();
            if(p==null)gameState="";
            else if(p.Id==id || !gameState.Contains("PID "+p.Id+","))gameState=GameState(p,p.Id==id);
        }
        catch(InvalidOperationException){gameState="";}
        finally{foreach(var x in all)x.Dispose();}
    }

    string DebugState()
    {
        Func<bool,string> yes=on=>on?"oui":"non";
        bool admin;
        using(var user=WindowsIdentity.GetCurrent())admin=new WindowsPrincipal(user).IsInRole(WindowsBuiltInRole.Administrator);
        var log=new FileInfo(ChatLog);
        string engine=ReadPref(@"Correcteur\Journal.txt").TrimEnd().Split('\n').Last().Trim();
        return String.Join("\r\n",new[]{
            "Dispatch        "+Application.ProductVersion+", administrateur "+yes(admin),
            "Windows         build "+Microsoft.Win32.Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion","CurrentBuildNumber","?")+", écrans à l’échelle "+String.Join(" + ",Screen.AllScreens.Select(s=>s.Bounds.Width+"x"+s.Bounds.Height)),
            "Programme       "+AppDomain.CurrentDomain.BaseDirectory,
            "Données         "+DataRoot,
            "",
            gameState==""?"GTA             gta_sa.exe n’est pas lancé":gameState,
            "",
            "Saisie          "+(gameState==""?"sans objet":ModeName(inputMode))+", envoi en cours "+yes(busy)+", menu ouvert "+yes(quick!=IntPtr.Zero),
            "Raccourcis      "+(active?bound.Count+" actifs, scènes "+sceneShortcuts+"/9":"suspendus, "+(quick!=IntPtr.Zero?"menu ouvert":busy?"envoi en cours":Visible?"éditeur ouvert":configuring?"réglages ouverts":"SA-MP n’est pas au premier plan")),
            "Envoi           "+Choices[opt.mode]+", ouvrir le chat "+opt.chatKey+", étapes "+opt.delay+" ms, messages "+opt.gap+" ms",
            "Réglages        suggestions "+yes(smart)+", reprendre "+yes(resume)+", compact "+yes(compact)+", mémoire "+yes(memory)+", correcteur "+yes(useCorrector)+", armes "+yes(autoWeapon)+" "+weaponSeconds+" s",
            "Indicatif       "+(unit==""?"absent":"rempli"),
            "Chat            "+(log.Exists?"chatlog.txt, "+log.Length/1024+" Ko, modifié "+Ago((DateTime.Now-log.LastWriteTime).TotalSeconds):"chatlog.txt introuvable"),
            "Correcteur      "+CorrectorState(),
            "  journal       "+(engine==""?"vide":engine)});
    }

    void ShowDebug(bool preview=false)
    {
        if(debug!=null){debug.Activate();return;}
        gameState="";
        var box=DialogBox("Dispatch · Debug",640,preview);
        box.ClientSize=new Size(860,640);
        box.StartPosition=FormStartPosition.CenterScreen;
        var mono=new Font("Consolas",9);
        Func<string,int,int,TextBox> area=(name,y,h)=>{
            var text=new TextBox{Multiline=true,ReadOnly=true,WordWrap=false,ScrollBars=ScrollBars.Both,BackColor=panel,ForeColor=ForeColor,
                BorderStyle=BorderStyle.None,Font=mono,AccessibleName=name};
            text.SetBounds(16,y,828,h);
            box.Controls.Add(text);
            return text;
        };
        var state=area("État",16,386);
        var title=new Label{Text="Événements, le plus récent en haut",ForeColor=accent,Font=bold};
        title.SetBounds(16,410,828,24);
        box.Controls.Add(title);
        var history=area("Événements",436,136);
        Action refresh=()=>{
            WatchGame();
            string phrases;
            try{phrases=Read().Count+" lues";}
            catch(Exception ex){phrases=ex.Message;}
            string now=HideUser(DebugState()+"\r\nPhrases         "+phrases), past=HideUser(String.Join("\r\n",events));
            // Setting the text drops the selection.
            if(state.SelectionLength==0 && state.Text!=now)state.Text=now;
            if(history.SelectionLength==0 && history.Text!=past)history.Text=past;
        };
        Func<string,int,int,Action,Button> button=(text,x,w,action)=>{
            var b=new Button{Text=text,FlatStyle=FlatStyle.Flat,BackColor=sel};
            b.SetBounds(x,588,w,36);
            b.Click+=(s,e)=>{
                try{action();}
                catch(Exception ex){MessageBox.Show(box,ex.Message,"Dispatch");}
            };
            box.Controls.Add(b);
            return b;
        };
        var copy=button("Copier le rapport",16,170,()=>{
            state.SelectionLength=history.SelectionLength=0;
            refresh();
            Clipboard.SetDataObject(state.Text+"\r\n\r\n"+history.Text,true,5,30);
            title.Text="Rapport copié. Relis-le avant de l’envoyer : un chemin de dossier peut contenir ton nom.";
        });
        copy.BackColor=Color.Teal;
        button("Journal du correcteur",196,190,()=>{
            if(!File.Exists(Local(@"Correcteur\Journal.txt")))throw new IOException("Le journal est vide : le correcteur n’a pas encore démarré.");
            OpenText(Local(@"Correcteur\Journal.txt"));
        });
        button("Dossier des données",396,190,()=>OpenFolder(DataRoot));
        box.CancelButton=button("Fermer",706,138,()=>box.Close());
        box.ActiveControl=copy;
        refresh();
        if(preview){Shoot(box,"Debug.png");box.Dispose();mono.Dispose();return;}
        var clock=new Timer{Interval=1000};
        clock.Tick+=(s,e)=>refresh();
        box.FormClosed+=(s,e)=>{clock.Dispose();mono.Dispose();debug=null;};
        debug=box;
        clock.Start();
        box.Show();
        box.Activate();
    }
}
