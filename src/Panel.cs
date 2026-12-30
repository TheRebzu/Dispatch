using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

partial class Radio
{
    bool smart=true, compact=true, resume=true, memory=true, useCorrector=true;
    // Names this version does not know are written back untouched, so going back to an older Dispatch loses nothing.
    readonly Dictionary<string,string> settings=new Dictionary<string,string>();

    void LoadPreferences()
    {
        settings.Clear();
        foreach(string line in ReadPref("Reglages.ini").Split('\n'))
        {
            int cut=line.IndexOf('=');
            if(cut>0)settings[line.Substring(0,cut).Trim()]=line.Substring(cut+1).Trim();
        }
        if(settings.Count==0)
        {
            // Two files before this one.
            var old=ReadPref("Preferences.ini").Split('|');
            if(old.Length==4 && old[0]=="1")
            {
                settings["armes"]=old[1]=="1"?"oui":"non";
                settings["armes_secondes"]=old[2];
                settings["menu_compact"]=old[3]=="0"?"non":"oui";
            }
            if(ReadPref("Contexte.ini")=="off")settings["suggestions"]="non";
        }
        Func<string,bool,bool> on=(name,usual)=>{string v;return settings.TryGetValue(name,out v)?v=="oui":usual;};
        smart=on("suggestions",true);
        compact=on("menu_compact",true);
        resume=on("reprendre",true);
        memory=on("memoire",true);
        useCorrector=on("correcteur",true);
        autoWeapon=on("armes",false);
        string text;
        int seconds;
        weaponSeconds=settings.TryGetValue("armes_secondes",out text) && int.TryParse(text,out seconds) && seconds>=2 && seconds<=30?seconds:3;
    }

    void SavePreferences()
    {
        settings["suggestions"]=smart?"oui":"non";
        settings["menu_compact"]=compact?"oui":"non";
        settings["reprendre"]=resume?"oui":"non";
        settings["memoire"]=memory?"oui":"non";
        settings["correcteur"]=useCorrector?"oui":"non";
        settings["armes"]=autoWeapon?"oui":"non";
        settings["armes_secondes"]=weaponSeconds.ToString();
        AtomicText(Local("Reglages.ini"),String.Join("\r\n",settings.Select(p=>p.Key+"="+p.Value)));
    }

    void LoadAll()
    {
        LoadBinds();
        stars=new HashSet<string>(ReadPref("Favoris.txt").Split(' '));
        LoadPreferences();
        LoadIdentity();
        LoadNotes();
        LoadUsage();
        LoadPlace();
    }

    static void OpenFolder(string path)
    {
        Directory.CreateDirectory(path);
        Process.Start("explorer.exe","\""+path+"\"");
    }

    static void OpenText(string path)
    {
        Process.Start("notepad.exe","\""+path+"\"");
    }

    void ShowSettings(int first=0,bool preview=false)
    {
        if(configuring || busy || quick!=IntPtr.Zero)return;
        configuring=true;
        Bind(false);
        Action after=null;
        try
        {
            // This window holds the ways to repair the phrases: it opens even when they cannot be read.
            string problem="";
            try{data=Read();}
            catch(Exception ex){problem=ex.Message;first=2;}
            using(var box=DialogBox("Dispatch · Réglages",500,preview))
            {
                box.ClientSize=new Size(790,500);
                var names=new[]{"Général","Mémoire","Mes données"};
                var tabs=new List<Button>();
                var pane=new Panel();
                pane.SetBounds(196,16,574,424);
                var status=new Label{ForeColor=Color.FromArgb(249,202,127),Font=small,TextAlign=ContentAlignment.MiddleLeft};
                status.SetBounds(22,452,602,34);
                box.Controls.AddRange(new Control[]{pane,status});
                Action<int> show=null;
                int wide=574;
                Action<string,int,int,Color,Font> caption=(t,y,h,c,font)=>{
                    var label=new Label{Text=t,ForeColor=c,Font=font,UseMnemonic=false,AutoEllipsis=true};
                    label.SetBounds(0,y,wide,h);
                    pane.Controls.Add(label);
                };
                // Every action reports its own failure here: nothing is lost in silence.
                Func<string,int,int,int,Action,Button> button=(t,x,y,w,action)=>{
                    var b=new Button{Text=t,FlatStyle=FlatStyle.Flat,BackColor=sel,Font=small};
                    b.FlatAppearance.BorderSize=0;
                    b.SetBounds(x,y,w,34);
                    b.Click+=(s,e)=>{
                        status.Text="";
                        try{action();}
                        catch(Exception ex){status.Text=ex.Message;}
                    };
                    pane.Controls.Add(b);
                    return b;
                };
                Action<string,string,int,bool,Action<bool>> choice=(t,note,y,on,set)=>{
                    var check=new CheckBox{Text=t,Checked=on,ForeColor=ForeColor,Font=Font};
                    check.SetBounds(0,y,424,26);
                    var label=new Label{Text=note,ForeColor=muted,Font=small};
                    label.SetBounds(19,y+25,wide-19,20);
                    pane.Controls.AddRange(new Control[]{check,label});
                    check.CheckedChanged+=(s,e)=>{
                        set(check.Checked);
                        try{SavePreferences();status.Text="Enregistré.";}
                        catch(Exception ex){status.Text="Réglage non enregistré. "+ex.Message;}
                    };
                };
                // Later, because the page being rebuilt holds the button that asked for it.
                Action<int,string> reload=(index,text)=>box.BeginInvoke(new Action(()=>{show(index);status.Text=text;}));
                // Everything here stays above other windows: close first, then open.
                Action<Action> leave=open=>{after=()=>{if(Visible)CloseMenu();open();};box.Close();};
                // The other windows refuse to open while one is already up.
                Action<Action> child=open=>{
                    configuring=false;
                    try{open();}
                    finally{configuring=true;}
                    data=Read();
                    reload(0,"");
                };
                show=index=>{
                    status.Text="";
                    while(pane.Controls.Count>0)pane.Controls[0].Dispose();
                    for(int i=0;i<tabs.Count;i++){tabs[i].BackColor=i==index?sel:panel;tabs[i].ForeColor=i==index?accent:ForeColor;}
                    // The first page has buttons on the right of its lines.
                    wide=index==0?434:574;
                    if(index==0)
                    {
                        string who=(IdentityValue("grade")+" "+IdentityValue("nom")).Trim();
                        caption("Mon profil",0,24,accent,bold);
                        caption((who==""?"Nom et grade à remplir":who)+"   ·   "+(unit==""?"sans indicatif":unit),25,24,ForeColor,Font);
                        button("Modifier",444,8,130,()=>child(()=>EditIdentity()));
                        caption("Raccourcis",56,24,accent,bold);
                        caption(Plural(opt.entries.Count(a=>a.enabled),"raccourci")+"   ·   "+Choices[opt.mode],81,24,ForeColor,Font);
                        button("Modifier",444,64,130,()=>child(()=>Configure()));
                        choice("Suggestions","Proposer la suite d’après le chat, la scène et tes habitudes.",118,smart,v=>{smart=v;Suggest();});
                        choice("Reprendre où j’en étais","Menu, éditeur et brouillon, même après un redémarrage.",170,resume,v=>resume=v);
                        choice("Menu compact","Une étape à la fois, sans les phrases en double.",222,compact,v=>compact=v);
                        choice("Correcteur","Chat ouvert, Ctrl + Espace corrige la ligne.",274,useCorrector,v=>{
                            useCorrector=v;
                            if(v)StartCorrector(Local("Correcteur"));
                            else{StopCorrector();corrector=null;correctorReady=false;}
                        });
                        button("État et MoonLoader",444,276,130,()=>child(()=>ShowAddons()));
                        choice("Annonces d’armes","Un /me après "+weaponSeconds+" s avec la même arme. Il faut MoonLoader.",326,autoWeapon,v=>{autoWeapon=v;warnedMissing=false;missingSince=-1;ResetWeapon();});
                        button("Régler",444,328,130,()=>{
                            if(!EditWeaponMode(box,ref autoWeapon,ref weaponSeconds))return;
                            warnedMissing=false;missingSince=-1;ResetWeapon();
                            SavePreferences();
                            reload(0,"Enregistré.");
                        });
                        button("Mots à ne pas corriger",0,384,190,()=>{
                            string path=Local("Mots.txt");
                            if(!File.Exists(path))AtomicText(path,"# Un mot par ligne : le correcteur n’y touche plus.\r\n# faute=correction : il remplace toujours l’un par l’autre.\r\n");
                            leave(()=>OpenText(path));
                        });
                    }
                    if(index==1)
                    {
                        choice("Retenir ce que j’utilise","Phrase, rubrique, heure, raccourci ou menu, et ce qui se passait à la radio.",0,memory,v=>memory=v);
                        if(uses.Count==0)caption("Rien de retenu pour l’instant. Joue une vacation, puis reviens voir.",62,24,muted,small);
                        else
                        {
                            caption(Plural(uses.Count,"envoi")+" depuis le "+uses[0].at.ToString("dd/MM/yyyy"),62,24,accent,bold);
                            caption("Rubriques :   "+Share(uses.Select(u=>u.cat.Split(new[]{" · "},StringSplitOptions.None)[0]),4),88,20,ForeColor,small);
                            caption("Depuis :   "+Share(uses.Select(u=>u.from),4),108,20,ForeColor,small);
                            var top=new ListBox{BackColor=panel,ForeColor=ForeColor,BorderStyle=BorderStyle.None,Font=small,IntegralHeight=false,
                                SelectionMode=SelectionMode.None,DrawMode=DrawMode.OwnerDrawFixed,ItemHeight=22,AccessibleName="Phrases les plus utilisées"};
                            top.SetBounds(0,138,574,198);
                            top.Items.AddRange(UsageLines(30).ToArray());
                            top.DrawItem+=(s,e)=>{
                                using(var brush=new SolidBrush(panel))e.Graphics.FillRectangle(brush,e.Bounds);
                                if(e.Index>=0)TextRenderer.DrawText(e.Graphics,(string)top.Items[e.Index],small,new Rectangle(e.Bounds.X+8,e.Bounds.Y,e.Bounds.Width-12,e.Bounds.Height),
                                    ForeColor,TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine);
                            };
                            pane.Controls.Add(top);
                        }
                        caption("Sert aux suggestions, à la rubrique Récentes et à la demande pour l’IA. Reste sur ton PC.",344,20,muted,small);
                        button("Mes phrases avec l’IA",0,374,190,()=>{after=()=>AskAi();box.Close();}).BackColor=Color.Teal;
                        button("Effacer la mémoire",200,374,170,()=>{
                            if(MessageBox.Show(box,"Effacer les phrases retenues et tes messages gardés pour l’IA ? Les sauvegardes déjà faites les contiennent encore.","Effacer la mémoire",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
                            ForgetUsage();
                            reload(1,"Mémoire effacée.");
                        });
                    }
                    if(index==2)
                    {
                        caption("Rangées à part du programme",0,24,accent,bold);
                        var path=new TextBox{Text=DataRoot,ReadOnly=true,BackColor=panel,ForeColor=ForeColor,BorderStyle=BorderStyle.FixedSingle,Font=small,AccessibleName="Dossier de mes données"};
                        path.SetBounds(0,28,434,26);
                        pane.Controls.Add(path);
                        button("Ouvrir",444,23,130,()=>leave(()=>OpenFolder(DataRoot)));
                        caption("Ce dossier reste en place si tu mets à jour, déplaces ou supprimes Dispatch. Il contient ton profil, tes réglages, tes raccourcis, tes phrases et ta mémoire. Tout est en clair, ne le donne à personne.",60,54,muted,small);
                        caption("Sauvegarde",126,24,accent,bold);
                        caption("Une copie est faite à chaque nouvelle version.",151,20,muted,small);
                        button("Sauvegarder maintenant",0,176,190,()=>status.Text="Sauvegarde : "+Path.GetFileName(BackupLocal("manuel")));
                        button("Voir les sauvegardes",200,176,170,()=>leave(()=>OpenFolder(Local("Sauvegardes"))));
                        button("Mes rapports",380,176,194,()=>leave(()=>OpenFolder(Local("Rapports"))));
                        caption("Reprendre d’autres données",228,24,accent,bold);
                        caption("Un ancien dossier Dispatch, ou une sauvegarde. Les données actuelles sont sauvegardées avant.",253,20,muted,small);
                        button("Choisir le dossier",0,278,190,()=>{
                            using(var pick=new FolderBrowserDialog{Description="Ancien dossier Dispatch ou sauvegarde",ShowNewFolderButton=false})
                            {
                                if(pick.ShowDialog(box)!=DialogResult.OK)return;
                                ReplaceData(pick.SelectedPath);
                                status.Text="Données reprises.";
                            }
                        });
                        caption("Phrases",330,24,accent,bold);
                        caption("Une mise à jour change seulement les phrases que tu n’as pas modifiées.",355,20,muted,small);
                        button("Modifier les phrases",0,380,190,()=>leave(()=>OpenText(file)));
                        button("Remettre les phrases d’origine",200,380,210,()=>{
                            if(MessageBox.Show(box,"Les phrases fournies que tu as modifiées reprennent leur texte d’origine. Celles que tu as ajoutées restent. Une sauvegarde est faite avant.","Phrases d’origine",MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
                            BackupLocal("phrases");
                            WritePhrases(null);
                            data=Read();
                            RefreshRows();
                            status.Text="Phrases d’origine remises.";
                        });
                    }
                };
                for(int i=0;i<names.Length;i++)
                {
                    int index=i;
                    var tab=new Button{Text="   "+names[i],TextAlign=ContentAlignment.MiddleLeft,FlatStyle=FlatStyle.Flat,Font=Font};
                    tab.FlatAppearance.BorderSize=0;
                    tab.SetBounds(16,16+i*42,160,38);
                    tab.Click+=(s,e)=>show(index);
                    tabs.Add(tab);
                    box.Controls.Add(tab);
                }
                var close=new Button{Text="Fermer",FlatStyle=FlatStyle.Flat,DialogResult=DialogResult.Cancel};
                close.SetBounds(640,450,130,36);
                box.Controls.Add(close);
                box.CancelButton=close;
                show(first);
                status.Text=problem;
                if(preview){Shoot(box,"Reglages-"+(first+1)+".png");return;}
                if(Visible)box.ShowDialog(this);else box.ShowDialog();
            }
            // Closing to repair the phrases: no second error message.
            if(after==null && Visible && Reload(game))
            {
                RestoreEditor();
                Suggest();
                ResumeScene();
                UpdateButton();
            }
        }
        catch(Exception ex){MessageBox.Show(ex.Message,"Dispatch");}
        finally{configuring=false;}
        if(after==null)return;
        try{after();}
        catch(Exception ex){MessageBox.Show(ex.Message,"Dispatch");}
    }
}
