using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;

partial class Radio
{
    static readonly HashSet<string> toggled = new HashSet<string>();
    static void Flip(string id)
    {
        if (!toggled.Remove(id)) toggled.Add(id);
    }

    class Equipment
    {
        public string name, draw, store;
        public int[] ids;
        public Equipment(string label, string first, string second, params int[] weapons)
        {
            name=label;
            draw="/me "+first;
            store="/me "+second;
            ids=weapons;
        }
    }

    static readonly Equipment[] kit = {
        new Equipment("Pistolet","sort son arme de service.","range son arme de service.",22,23,24),
        new Equipment("Matraque","sort sa matraque.","range sa matraque.",3),
        new Equipment("Aérosol","sort son aérosol.","range son aérosol.",41),
        new Equipment("Fusil à pompe","prend en main son fusil à pompe.","remet son fusil à pompe en bandoulière.",25,26,27),
        new Equipment("Pistolet-mitrailleur","prend en main son pistolet-mitrailleur.","remet son pistolet-mitrailleur en bandoulière.",28,29,32),
        new Equipment("Fusil d’assaut","prend en main son fusil d’assaut, canon vers le sol.","remet son fusil d’assaut en bandoulière.",30,31),
        new Equipment("Fusil de précision","prend son fusil de précision en main.","remet son fusil de précision en bandoulière.",33,34),
        new Equipment("Appareil photo","sort son appareil photo.","range son appareil photo.",43)
    };

    static bool IsEquipment(Entry a)
    {
        return kit.Any(k=>a.text==k.draw || a.alternate==k.store) ||
            Regex.IsMatch(a.text+" "+a.alternate,@"\b(arme|pistolet|matraque|fusil|glock|mp5|aérosol|spray|taser|étui|carabine|shotgun|m4)\b",RegexOptions.IgnoreCase);
    }

    Form DialogBox(string title, int height, bool preview=false)
    {
        Form form=preview ? (Form)new PreviewForm() : new Form();
        form.Text=title;
        form.Icon=Icon;
        form.Font=Font;
        form.BackColor=bg;
        form.ForeColor=ForeColor;
        form.FormBorderStyle=FormBorderStyle.FixedDialog;
        form.MaximizeBox=false;
        form.MinimizeBox=false;
        form.StartPosition=FormStartPosition.CenterParent;
        form.ClientSize=new Size(650,height);
        form.TopMost=!preview;
        return form;
    }
    void DialogButtons(Form box)
    {
        var back=new Button { Text="Annuler", FlatStyle=FlatStyle.Flat, DialogResult=DialogResult.Cancel };
        var ok=new Button { Text="Appliquer", FlatStyle=FlatStyle.Flat, BackColor=Color.Teal,DialogResult=DialogResult.OK };
        back.SetBounds(350,box.ClientSize.Height-57,128,36);
        ok.SetBounds(490,box.ClientSize.Height-57,138,36);
        box.Controls.AddRange(new Control[]{back,ok});
        box.CancelButton=back;
        box.AcceptButton=ok;
    }

    void EditCycle(Form parent,Entry a)
    {
        using (var box=DialogBox("Dispatch · Deux phrases sur une touche",450))
        {
            var preset=SceneCombo("Modèle");
            preset.Items.Add("Personnalisé");
            preset.Items.AddRange(kit.Select(x=>x.name).ToArray());
            preset.SelectedIndex=0;
            preset.SetBounds(22,20,288,30);
            var pair=new[]{a.text,a.alternate}.Select(x=>new TextBox { Multiline=true, AcceptsReturn=true,
                ScrollBars=ScrollBars.Vertical,MaxLength=DraftLimit,Text=x,BackColor=panel,ForeColor=ForeColor }).ToArray();
            for(int i=0;i<2;i++)
            {
                var label=new Label{Text=i==0?"A    Premier appui":"B    Appui suivant",ForeColor=accent,Font=bold};
                label.SetBounds(22,73+i*138,590,26);
                pair[i].SetBounds(22,102+i*138,606,91);
                box.Controls.AddRange(new Control[]{label,pair[i]});
            }
            var use=new Button{Text="Charger le modèle",FlatStyle=FlatStyle.Flat,Enabled=false};
            use.SetBounds(323,17,200,34);
            preset.SelectedIndexChanged+=(s,e)=>use.Enabled=preset.SelectedIndex>0;
            use.Click+=(s,e)=>{
                var selected=kit[preset.SelectedIndex-1];
                pair[0].Text=selected.draw;
                pair[1].Text=selected.store;
            };
            var note=new Label{Text="Après B, retour à A. Laisse B vide pour désactiver le cycle.",ForeColor=muted};
            note.SetBounds(22,345,606,35);
            box.Controls.AddRange(new Control[]{preset,use,note});
            DialogButtons(box);
            while(box.ShowDialog(parent)==DialogResult.OK)
            {
                try
                {
                    string first=Clean(pair[0].Text), second=Clean(pair[1].Text);
                    if(first=="") throw new Exception("Complète la première action.");
                    a.text=first;
                    a.alternate=second;
                    return;
                }
                catch(Exception ex){MessageBox.Show(parent,ex.Message);}
            }
        }
    }

    bool warnedMissing;
    bool autoWeapon;
    int weaponSeconds=3;
    bool EditWeaponMode(Form parent,ref bool automatic,ref int seconds)
    {
        using (var box=DialogBox("Dispatch · Annonces d’armes",320))
        {
            var check=new CheckBox{Text="Envoyer un /me quand je sors ou range une arme",Checked=automatic,ForeColor=accent,Font=bold};
            check.SetBounds(22,18,606,32);
            var delay=new NumericUpDown{BackColor=panel,ForeColor=ForeColor,BorderStyle=BorderStyle.FixedSingle,Minimum=2, Maximum=30,Value=seconds};
            delay.SetBounds(22,65,84,30);
            var label=new Label{Text="secondes sur la même arme avant envoi"};
            label.SetBounds(119,66,487,28);
            var note=new Label{ForeColor=muted, Text="Nécessite MoonLoader et Dispatch.lua. Le premier équipement sert de référence. Reviens à mains nues pour le rangement.\r\n\r\nEnvoi direct avec T ou F6, collage et Entrée. Les dialogues du jeu ne sont pas toujours détectés. Vérifie le règlement du serveur. Les cycles d’armes reconnus sont suspendus pendant ce mode."};
            note.SetBounds(22,108,606,143);
            box.Controls.AddRange(new Control[]{check,delay,label,note});
            DialogButtons(box);
            if(box.ShowDialog(parent)!=DialogResult.OK)return false;
            automatic=check.Checked;
            seconds=(int)delay.Value;
            return true;
        }
    }

    static string WeaponState(string text,long now)
    {
        var m=Regex.Match(text,@"\AW2\|(\d{10})\|(-1|[0-9]{1,2})\|(ok|player|vehicle|pause|chat|typing|error)\|\n\z");
        if(!m.Success)return ParseLegacyWeapon(text,now);
        long age=now-long.Parse(m.Groups[1].Value);
        return age>=0 && age<=2 ? m.Groups[2].Value+"|"+m.Groups[3].Value : "";
    }

    static string ParseWeapon(string text,long now)
    {
        string state=WeaponState(text,now);
        int i=state.IndexOf('|');
        return i<0 ? state : state.Substring(i+1)=="ok" ? state.Substring(0,i) : "-1";
    }

    string WeaponInfo(IntPtr h)
    {
        string state=ReadBridge(h,@"Dispatch\weapon",WeaponState);
        string prefix=autoWeapon ? "Armes : auto "+weaponSeconds+" s" : "Armes : manuel";
        if(state=="")return prefix;
        var parts=state.Split('|');
        int id=int.Parse(parts[0]);
        var item=kit.FirstOrDefault(x=>x.ids.Contains(id));
        string name=id==0 ? "mains nues" : id<0 ? "indisponible" : item==null ? "ID "+id : item.name;
        string why="";
        if(parts.Length>1) switch(parts[1])
        {
            case "vehicle": why="véhicule";break;
            case "chat": case "typing": why="chat";break;
            case "pause": why="pause";break;
            case "error": why="erreur Lua";break;
            case "player": why="joueur inactif";break;
        }
        return prefix+", "+name+(why==""?"":" ("+why+")");
    }

    static string ParseLegacyWeapon(string text,long now)
    {
        var m=Regex.Match(text,@"\AW1\|(\d{10})\|(-1|[0-9]{1,2})\|\n\z");
        if(!m.Success)return "";
        long age=now-long.Parse(m.Groups[1].Value);
        return age>=0 && age<=1 ? m.Groups[2].Value : "";
    }

    long missingSince=-1;
    int stable=-1,candidate=-1;
    long since, poll, lastAuto=-10000;
    readonly Stopwatch weaponClock=Stopwatch.StartNew();
    void ResetWeapon(){stable=candidate=-1;}
    string ObserveWeapon(int id,long now)
    {
        if(id<0){ResetWeapon();return null;}
        if(stable<0){stable=candidate=id;since=now;return null;}
        if(candidate!=id){candidate=id;since=now;return null;}
        if(stable==id || now-since<weaponSeconds*1000 || now-lastAuto<5000)return null;
        var before=kit.FirstOrDefault(x=>x.ids.Contains(stable));
        var after=kit.FirstOrDefault(x=>x.ids.Contains(id));
        stable=id;
        if(before==after)return null;
        string message=after!=null ? after.draw : id==0 && before!=null ? before.store : null;
        if(message!=null)lastAuto=now;
        return message;
    }

    void WatchWeapon(IntPtr h)
    {
        if (!autoWeapon || h==IntPtr.Zero){ResetWeapon();return;}
        long now=weaponClock.ElapsedMilliseconds;
        if(now-poll<200)return;
        if(now-poll>1000)ResetWeapon();
        poll=now;
        int id;
        string raw=ReadBridge(h,@"Dispatch\weapon",ParseWeapon);
        if(raw=="")
        {
            ResetWeapon();
            if(missingSince<0)missingSince=now;
            if(now-missingSince>4000 && !warnedMissing)
            {
                warnedMissing=true;
                tray.ShowBalloonTip(3000,"Dispatch","Données MoonLoader absentes. Mode auto en pause. Vérifie Dispatch.lua et relance GTA.",ToolTipIcon.Info);
            }
            return;
        }
        missingSince=-1;
        warnedMissing=false;
        if(!int.TryParse(raw,out id) || id<0 || Held(27)){ResetWeapon();return;}
        if(HeldMods()){candidate=stable;since=now;return;}
        string message=ObserveWeapon(id,now);
        if(message==null || GetForegroundWindow()!=h || !IsGame(h))return;
        try
        {
            if(Environment.GetCommandLineArgs().Contains("--test"))return;
            if(DialogBlocked(h))return;
            Clipboard.SetDataObject(message,true,5,30);
            Paste(h,GetClipboardSequenceNumber(),0,3,new[]{message},()=>{});
        }
        catch {ResetWeapon();}
    }
}
