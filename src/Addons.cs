using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

partial class Radio
{
    static string GameFolder()
    {
        try
        {
            string path=Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\SAMP","gta_sa_exe",null) as string;
            return !String.IsNullOrEmpty(path) && File.Exists(path)?Path.GetDirectoryName(path):"";
        }
        catch(Exception){return "";}
    }

    static bool SameFile(string a,string b)
    {
        return File.Exists(a) && File.Exists(b) && File.ReadAllBytes(a).SequenceEqual(File.ReadAllBytes(b));
    }

    // Read by Desinstaller.cmd, which has no other way to know which game was picked.
    static void RememberGame(string game)
    {
        if(game=="" || !File.Exists(Path.Combine(game,"moonloader","Dispatch.lua")))return;
        if(!ReadPref("MoonLoader.txt").Split('\n').Any(l=>l.Trim().Equals(game,StringComparison.OrdinalIgnoreCase)))
            File.AppendAllText(Local("MoonLoader.txt"),game+"\r\n",new System.Text.UTF8Encoding(false));
    }

    static string InstallScript(string game)
    {
        string source=Local(@"MoonLoader\Dispatch.lua"), folder=Path.Combine(game,"moonloader"), target=Path.Combine(folder,"Dispatch.lua");
        if(!File.Exists(source))return "MoonLoader\\Dispatch.lua manque. Extrais le ZIP complet.";
        if(!Directory.Exists(folder))return "MoonLoader n’est pas installé dans ce dossier. Installe-le d’abord, puis recommence.";
        if(File.Exists(target) && !SameFile(source,target))File.Copy(target,Path.Combine(SnapshotFolder("moonloader"),"Dispatch.lua"));
        File.Copy(source,target,true);
        RememberGame(game);
        var old=Directory.GetFiles(folder,"LSPD_*.lua").Select(Path.GetFileName).ToArray();
        return "Script installé. Relance GTA."+(old.Length==0?"":" Supprime les anciens scripts du dossier moonloader : "+String.Join(", ",old)+".");
    }

    string CorrectorState()
    {
        if(!useCorrector)return "Désactivé dans les réglages.";
        if(!HasCorrector(Local("Correcteur")))return "Absent : ce dossier est incomplet. Extrais le ZIP complet.";
        if(corrector!=null && corrector.HasExited && correctorReady)return "Arrêté. Il redémarre au prochain Ctrl + Espace.";
        if(corrector==null || corrector.HasExited)return "Arrêté : Python est introuvable ou bloqué. Détails dans Correcteur\\Journal.txt.";
        return correctorReady?"Prêt.":"Démarrage en cours.";
    }

    void ShowAddons(bool preview=false)
    {
        if(configuring || busy || quick!=IntPtr.Zero)return;
        configuring=true;
        Bind(false);
        try
        {
            using(var box=DialogBox("Dispatch · Correcteur et MoonLoader",452,preview))
            {
                Func<string,int,int,Color,Font,Label> caption=(t,y,h,c,font)=>{
                    var label=new Label{Text=t,ForeColor=c,Font=font};
                    label.SetBounds(22,y,606,h);
                    box.Controls.Add(label);
                    return label;
                };
                caption("Correcteur",16,24,accent,bold);
                var engine=caption(CorrectorState(),42,24,ForeColor,Font);
                caption("Chat ouvert, Ctrl + Espace corrige la ligne que tu tapes. Un second appui remet ton texte. La ligne n’est pas envoyée et le correcteur fonctionne sans Internet.",68,42,muted,small);
                caption("MoonLoader, facultatif",128,24,accent,bold);
                string known=GameFolder();
                var state=caption(known!="" && SameFile(Local(@"MoonLoader\Dispatch.lua"),Path.Combine(known,"moonloader","Dispatch.lua"))?"Script installé.":"Script pas encore installé.",154,24,ForeColor,Font);
                caption("MoonLoader est un programme gratuit, fait par d’autres, qui ajoute des scripts à GTA San Andreas. Dispatch marche sans lui.\r\n\r\nAvec lui :\r\n"+
                    "·  le menu s’affiche aussi en plein écran\r\n·  ton quartier se remplit tout seul\r\n·  le véhicule que tu vises est proposé dans les phrases\r\n·  Dispatch peut annoncer l’arme que tu sors ou ranges, si tu l’actives dans les réglages",180,150,muted,small);
                caption("Installe MoonLoader, puis choisis gta_sa.exe ici. Vérifie que ton serveur l’autorise.",338,24,Color.FromArgb(249,202,127),small);
                var install=new Button{Text="Installer le script",FlatStyle=FlatStyle.Flat,BackColor=Color.Teal};
                install.SetBounds(22,392,190,36);
                install.Click+=(s,e)=>{
                    using(var pick=new OpenFileDialog{Title="Choisis gta_sa.exe",Filter="GTA San Andreas|gta_sa.exe",InitialDirectory=known,FileName=known==""?"":"gta_sa.exe"})
                    {
                        if(pick.ShowDialog(box)!=DialogResult.OK)return;
                        try{state.Text=InstallScript(Path.GetDirectoryName(pick.FileName));}
                        catch(Exception ex){state.Text="Copie impossible. "+ex.Message;}
                        state.Height=state.Text.Length>80?40:24;
                        state.BringToFront();
                    }
                };
                var close=new Button{Text="Fermer",FlatStyle=FlatStyle.Flat,DialogResult=DialogResult.Cancel};
                close.SetBounds(490,392,138,36);
                box.Controls.AddRange(new Control[]{install,close});
                box.CancelButton=close;
                if(preview){Shoot(box,"Complements.png");return;}
                using(var refresh=new Timer{Interval=500})
                {
                    refresh.Tick+=(s,e)=>engine.Text=CorrectorState();
                    refresh.Start();
                    if(Visible)box.ShowDialog(this);else box.ShowDialog();
                }
            }
        }
        finally{configuring=false;}
    }

    // Test captures only: drawn off screen.
    static void Shoot(Form box,string name)
    {
        box.TopMost=false;
        box.StartPosition=FormStartPosition.Manual;
        box.Location=new Point(-5000,-5000);
        box.Opacity=0;
        box.Show();
        box.Refresh();
        using(var bmp=new Bitmap(box.Width,box.Height))
        {
            box.DrawToBitmap(bmp,new Rectangle(0,0,bmp.Width,bmp.Height));
            bmp.Save(Local(name));
        }
    }
}
