using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;

// The player's own phrases, written by the AI of their choice. Dispatch only prepares the request and checks the answer.
partial class Radio
{
    const string MineGroup="Mes phrases";
    const string RequestStart="Écris-moi des phrases pour Dispatch";
    static readonly Regex channel=new Regex(@"^/(r|m|me|do|s|b|low|radio|d)\s+",RegexOptions.IgnoreCase);

    static List<string> OwnWords(string chat,string self,DateTime since=default(DateTime))
    {
        return OwnLines(chat,DateTime.Now,since,self,true).Select(l=>
            l.Value.StartsWith("Radio : ")?"/r "+l.Value.Substring(8):l.Value.StartsWith("Action : ")?"/me "+l.Value.Substring(9):l.Value)
            .Where(t=>t.Length>=8 && !t.Contains("((")).Distinct().ToList();
    }

    static List<string> MergeWords(List<string> known,List<string> current)
    {
        var all=known.Except(current).Concat(current).ToList();
        return all.Skip(Math.Max(0,all.Count-400)).ToList();
    }

    // SA-MP empties its log at every launch, so the player's own lines are kept aside.
    List<string> KeepWords()
    {
        if(!memory)return new List<string>();
        var known=ReadPref("Habitudes.txt").Split('\n').Select(l=>l.Trim()).Where(l=>l!="").ToList();
        string cut;
        DateTime since;
        if(!settings.TryGetValue("oubli",out cut) || !Moment(cut,out since))since=DateTime.MinValue;
        var all=MergeWords(known,OwnWords(ChatTail(400000,true),IdentityValue("nom"),since));
        if(!all.SequenceEqual(known))
            try{AtomicText(Local("Habitudes.txt"),String.Join("\n",all));}
            catch(IOException){}
            catch(UnauthorizedAccessException){}
        return all;
    }

    static string AiRequest(string need,string grade,List<string> words,List<Entry> binds,List<string> used)
    {
        var text=new List<string>{
            RequestStart+", mon menu de phrases pour un serveur RP SA-MP français où je joue "+(grade==""?"un policier":"un policier, grade "+grade.ToLowerInvariant())+".",
            "Sers-toi de "+(words.Count+used.Count>0?"mes habitudes et de mes messages en bas de page, et de ":"")+"ce que tu sais de moi par nos conversations. Garde mon ton et mes mots, puis ajoute ce qui me manque.",
            "",
            "Ce qu'il me faut : "+(need.Trim()==""?"devine-le d'après mes habitudes.":need.Trim()),
            "",
            "Réponds uniquement avec une ligne par phrase, dans ce format :",
            "raccourci | catégorie | mots-clés | phrase",
            "",
            "- raccourci : un tiret pour une phrase du menu. Pour les cinq que je répète le plus, une touche comme Ctrl + F5.",
            "- Touches déjà prises : "+String.Join(", ",binds.Where(b=>b.enabled).Select(b=>b.Label))+".",
            "- phrase : courte, comme à l'oral, 128 caractères maximum.",
            "- Début de phrase : /r pour la radio, /m pour le mégaphone, /me pour une action, /do pour le décor, rien pour parler.",
            "- Entre crochets, ce que Dispatch remplit ou me demande : [unité] [zone] [lieu] [plaque] [véhicule] [direction] [nombre] [motif] [nom] [grade] [collègue].",
            "- Pas de nom de joueur, pas de guillemets, aucun de ces signes dans la phrase : ~ | { }",
            "",
            "Exemple :",
            "- | Contrôle | papiers permis | Bonsoir, police. Vos papiers, s'il vous plaît.",
            "Ctrl + F5 | Radio | dispo | /r [unité], de nouveau dispo sur [zone]."};
        if(binds.Any(b=>b.text!=""))
        {
            text.AddRange(new[]{"","Mes raccourcis actuels :"});
            text.AddRange(binds.Where(b=>b.text!="").Select(b=>b.Label+" : "+Clip(b.text,128)));
        }
        if(used.Count>0)
        {
            text.AddRange(new[]{"","Ce que j'utilise le plus (nombre, rubrique, ce qui se passait à la radio, phrase) :"});
            text.AddRange(used);
        }
        if(words.Count>0)
        {
            text.AddRange(new[]{"","Mes messages en jeu :"});
            text.AddRange(words.Skip(Math.Max(0,words.Count-150)));
        }
        return String.Join(Environment.NewLine,text);
    }

    static bool ParseKeys(string text,out int mod,out string key)
    {
        var parts=norm(text).Split('+').Select(p=>p.Trim()).Where(p=>p!="").Select(p=>p=="shift"?"maj":p).ToList();
        mod=-1;
        key=parts.Count==0?null:KeyNames.FirstOrDefault(k=>norm(k)==parts.Last());
        if(key==null)return false;
        var held=parts.Take(parts.Count-1).OrderBy(p=>p).ToList();
        // A bare letter would fire while walking around: only F1 to F12 may stand alone.
        if(held.Count==0){mod=4;return VK(key)>=112 && VK(key)<=123 && !ReservedChatKey(VK(key));}
        mod=Array.FindIndex(Mods,m=>norm(m).Split('+').Select(p=>p.Trim()).OrderBy(p=>p).SequenceEqual(held));
        return mod>=0;
    }

    static bool GoodPhrase(string text)
    {
        if(text.StartsWith("/") && !channel.IsMatch(text) || text.Contains(@"\n"))return false;
        string rest=slot.Replace(text,"");
        if(rest.Contains("[") || rest.Contains("]"))return false;
        try{return Clean(text)==text && SplitChat(text).Length>0;}
        catch(Exception){return false;}
    }

    // Fills lines and next with what the answer adds. Returns how many lines were refused.
    static int ReadAnswer(string answer,HashSet<string> known,List<string> lines,Options next)
    {
        int refused=0;
        foreach(string raw in answer.Split('\n'))
        {
            var f=raw.Trim().Trim('|','`').Split('|').Select(x=>x.Trim()).ToArray();
            if(f.Length!=4 || norm(f[3])=="phrase" || !f[3].Any(char.IsLetter))continue;
            if(!GoodPhrase(f[3]) || f.Any(x=>x.Any(char.IsControl))){refused++;continue;}
            if(!known.Add(norm(f[3])))continue;
            string shortcut=Regex.Replace(f[0],@"^[-*]\s+","").Trim('`','*',' ');
            if(shortcut=="" || shortcut=="-")
            {
                // A leading code would replace the supplied phrase that has the same one.
                string words=Regex.Replace(f[2],@"^[a-z]\d\d\b","").Trim();
                lines.Add("-|"+MineGroup+" · "+(f[1]==""?"Divers":Clip(f[1],40))+"|"+words+"|"+f[3]);
                continue;
            }
            int mod;
            string key;
            var entry=new Entry{text=f[3]};
            bool usable=ParseKeys(shortcut,out mod,out key);
            if(usable)
            {
                entry.mod=mod;
                entry.key=key;
                next.entries.Add(entry);
                try{Options.Parse(next.Lines());}
                catch(Exception){usable=false;}
                next.entries.Remove(entry);
            }
            if(!usable)
            {
                entry=NewBinding(next.entries,null,next.chatKey);
                entry.text=f[3];
                entry.action=-1;
            }
            next.entries.Add(entry);
        }
        return refused;
    }

    void AddPhrases(List<string> lines,Options next)
    {
        BackupLocal("ia");
        // Lines are only appended: favourites and shortcuts point at line numbers.
        if(lines.Count>0)AtomicText(file,File.ReadAllText(file).TrimEnd()+"\r\n"+String.Join("\r\n",lines)+"\r\n");
        if(next.entries.Count!=opt.entries.Count)
        {
            next.Save(Local("Binds.ini"));
            opt=next;
        }
        data=Read();
        RefreshRows();
    }

    static string Plural(int n,string word)
    {
        return n+" "+word+(n>1?"s":"");
    }

    void AskAi(bool preview=false)
    {
        if(configuring || busy || quick!=IntPtr.Zero)return;
        configuring=true;
        Bind(false);
        // The editor stays above every window: it would cover the browser.
        if(!preview){Hide();game=IntPtr.Zero;}
        bool added=false;
        try
        {
            data=Read();
            var words=KeepWords();
            var used=memory?UsageLines(40):new List<string>();
            using(var box=DialogBox("Dispatch · Mes phrases avec l’IA",604,preview))
            {
                box.TopMost=false;
                box.MinimizeBox=true;
                box.StartPosition=FormStartPosition.CenterScreen;
                Action<string,int,Color,Font> caption=(t,y,c,font)=>{
                    var label=new Label{Text=t,ForeColor=c,Font=font};
                    label.SetBounds(22,y,606,22);
                    box.Controls.Add(label);
                };
                Func<string,int,int,int,Button> button=(t,x,y,w)=>{
                    var b=new Button{Text=t,FlatStyle=FlatStyle.Flat,BackColor=sel,Font=small};
                    b.FlatAppearance.BorderSize=0;
                    b.SetBounds(x,y,w,34);
                    box.Controls.Add(b);
                    return b;
                };
                caption("1.  Dis ce qu’il te faut",14,accent,bold);
                caption("Laisse vide pour que l’IA parte de tes habitudes.",36,muted,small);
                var need=new TextBox{BackColor=panel,ForeColor=ForeColor,BorderStyle=BorderStyle.FixedSingle,MaxLength=500,AccessibleName="Ce qu’il te faut"};
                need.SetBounds(22,62,606,28);
                var join=new CheckBox{Text=words.Count==0 && used.Count>0 && IdentityValue("nom")==""?"Joindre mes habitudes ("+used.Count+"). Pour tes messages, remplis ton nom.":words.Count+used.Count>0?"Joindre mes habitudes ("+used.Count+") et mes messages ("+Math.Min(150,words.Count)+")":!memory?"Mémoire coupée dans les réglages":IdentityValue("nom")==""?"Remplis ton nom dans Mon profil pour joindre tes messages":"Aucun message à toi pour l’instant",
                    Checked=words.Count+used.Count>0,AutoCheck=words.Count+used.Count>0,ForeColor=ForeColor,Font=small};
                join.SetBounds(22,98,420,28);
                var erase=button("Effacer mes messages",458,96,170);
                erase.Visible=words.Count>0;
                var text=new TextBox{Multiline=true,ScrollBars=ScrollBars.Vertical,BackColor=panel,ForeColor=ForeColor,BorderStyle=BorderStyle.FixedSingle,Font=small,AccessibleName="Demande ou réponse"};
                text.SetBounds(22,138,606,252);
                box.Controls.AddRange(new Control[]{need,join,text});
                caption("Relis avant de partager : tes messages peuvent citer d’autres joueurs.",396,Color.FromArgb(249,202,127),small);
                caption("2.  Copie la demande et colle-la dans l’IA que tu utilises",428,accent,bold);
                var copy=button("Copier la demande",22,454,190);
                caption("3.  Copie sa réponse en entier, puis reviens ici",500,accent,bold);
                var read=button("Lire la réponse",22,526,190);
                var status=new Label{ForeColor=muted,Font=small,TextAlign=ContentAlignment.MiddleLeft};
                status.SetBounds(224,520,404,46);
                box.Controls.Add(status);
                List<string> lines=null;
                Options next=null;
                Action write=()=>{
                    lines=null;
                    read.Text="Lire la réponse";
                    read.BackColor=sel;
                    text.ReadOnly=false;
                    text.Text=AiRequest(need.Text,IdentityValue("grade"),join.Checked?words:new List<string>(),opt.entries,join.Checked?used:new List<string>());
                };
                write();
                need.TextChanged+=(s,e)=>write();
                join.CheckedChanged+=(s,e)=>write();
                erase.Click+=(s,e)=>{
                    try{ForgetWords();}
                    catch(Exception ex){status.Text=ex.Message;return;}
                    words.Clear();
                    erase.Visible=false;
                    join.Text="Joindre mes habitudes ("+used.Count+")";
                    if(used.Count==0)join.AutoCheck=join.Checked=false;
                    write();
                    status.Text="Messages effacés.";
                };
                copy.Click+=(s,e)=>{
                    if(lines!=null)write();
                    try{Clipboard.SetDataObject(text.Text,true,5,30);status.Text="Demande copiée.";}
                    catch(Exception){status.Text="Presse-papiers occupé. Réessaie.";}
                };
                read.Click+=(s,e)=>{
                    if(lines!=null)
                    {
                        try{AddPhrases(lines,next);added=true;box.Close();}
                        catch(Exception ex){status.Text="Rien n’a été ajouté. "+ex.Message;}
                        return;
                    }
                    string answer="";
                    try{answer=Clipboard.GetText();}
                    catch(Exception){}
                    if(answer.Contains(RequestStart)){status.Text="Le presse-papiers contient encore ta demande. Copie la réponse de l’IA.";return;}
                    var found=new List<string>();
                    var draftOptions=Options.Parse(opt.Lines());
                    int before=draftOptions.entries.Count;
                    int refused=ReadAnswer(answer,new HashSet<string>(data.Select(r=>norm(r.template))),found,draftOptions);
                    int binds=draftOptions.entries.Count-before;
                    if(found.Count+binds==0){status.Text="Aucune phrase nouvelle au bon format. Copie toute la réponse de l’IA.";return;}
                    lines=found;
                    next=draftOptions;
                    text.ReadOnly=true;
                    text.Text=String.Join(Environment.NewLine,draftOptions.entries.Skip(before).Select(b=>b.Label+"   "+b.text)
                        .Concat(found.Select(l=>l.Split('|')).Select(p=>p[1].Substring(MineGroup.Length+3)+"   "+p[3])));
                    read.Text="Ajouter à Dispatch";
                    read.BackColor=Color.Teal;
                    status.Text=Plural(found.Count,"phrase")+", "+Plural(binds,"raccourci")+(refused>0?". Lignes refusées : "+refused:"")+". Tes phrases actuelles ne changent pas.";
                };
                if(preview)
                {
                    Shoot(box,"Phrases-IA.png");
                    return;
                }
                box.ShowDialog();
            }
        }
        catch(Exception ex){MessageBox.Show(ex.Message,"Dispatch");}
        finally{configuring=false;}
        if(!added)return;
        OpenMenu(IntPtr.Zero);
        Navigate(2);
        query.Text=MineGroup;
    }
}
