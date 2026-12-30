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
    void Run()
    {
        tray.Icon = Icon;
        tray.Text = "Dispatch · Alt + L en jeu";
        tray.ContextMenuStrip = new ContextMenuStrip();
        tray.ContextMenuStrip.Items.Add("Ouvrir Dispatch", null, (s, e) => OpenMenu(IntPtr.Zero));
        tray.ContextMenuStrip.Items.Add("Mes phrases avec l’IA", null, (s, e) => AskAi());
        tray.ContextMenuStrip.Items.Add("Réglages", null, (s, e) => ShowSettings());
        tray.ContextMenuStrip.Items.Add("Guide", null, (s, e) => OpenText(Local("Guide.txt")));
        tray.ContextMenuStrip.Items.Add("Debug", null, (s, e) => ShowDebug());
        tray.ContextMenuStrip.Items.Add("Quitter", null, (s, e) =>
        {
            exit = true;
            Application.ExitThread();
        });
        tray.DoubleClick += (s, e) => OpenMenu(IntPtr.Zero);
        tray.Visible = true;
        if (firstRun)
        {
            tray.BalloonTipClicked += (s, e) => { if (firstRun) { firstRun = false; AskAi(); } };
            tray.ShowBalloonTip(8000, "Dispatch est prêt", "Alt + L en jeu. Clique ici pour faire écrire tes propres phrases par une IA.", ToolTipIcon.Info);
        }
        Application.AddMessageFilter(this);
        if (useCorrector) StartCorrector(Local("Correcteur"));
        Status("Démarrage");
        timer.Interval = 100;
        timer.Tick += (s, e) => TickMenu();
        timer.Start();
        var guard=new Timer{Interval=15};
        guard.Tick+=(s,e)=>GuardTick();
        guard.Start();
        try
        {
            Application.Run();
        }
        finally
        {
            guard.Stop();
            guard.Dispose();
            timer.Stop();
            CloseQuick();
            SavePlace();
            StopCorrector();
            if(passive!=null)passive.Dispose();
            Bind(false);
            ReleaseDialog();
            Application.RemoveMessageFilter(this);
            tray.Visible = false;
            tray.Dispose();
        }
    }

    static bool firstRun;

    [STAThread]
    static void Main(string[] args)
    {
        Application.EnableVisualStyles();
        bool first;
        // Former name kept on purpose : an old copy and this one must not run together.
        using (var mutex = new System.Threading.Mutex(true, "Local\\LSPD_PhrasesRP_Desktop", out first))
        {
            using (open = new System.Threading.EventWaitHandle(false, System.Threading.EventResetMode.AutoReset, @"Local\LSPD_Menu_Desktop"))
            {
                if (!first)
                {
                    open.Set();
                    return;
                }

                if (args.Contains("--menu"))
                    open.Set();
                try { InstallDefaults(); }
                catch(Exception ex)
                {
                    MessageBox.Show("Mise à jour interrompue. "+ex.Message,"Dispatch");
                    return;
                }
                using (var f = new Radio())
                {
                    try { f.LoadAll(); }
                    catch(Exception ex){MessageBox.Show("Lecture impossible. "+ex.Message,"Dispatch");return;}
                    try { f.OfferOldData(); }
                    catch(Exception ex){MessageBox.Show("Rien n’a été repris. "+ex.Message,"Dispatch");}
                    // Scripts installed before the list existed.
                    try { RememberGame(GameFolder()); }
                    catch(IOException){}
                    catch(UnauthorizedAccessException){}
                    f.Run();
                }
            }
        }
    }
}
