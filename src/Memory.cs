using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

// What the player uses and where they left off. Stored in clear text on this PC only.
partial class Radio
{
    class Use
    {
        public DateTime at;
        public string id, cat, from, heard, text;
        public int action;
    }

    const string RecentGroup="Récentes";
    readonly List<Use> uses=new List<Use>();
    string usedFrom="", habit="";

    static string OneLine(string text)
    {
        return text.Replace("\r","").Replace("\n","\\n").Replace('\t',' ');
    }

    static string UseLine(Use u)
    {
        return String.Join("\t",new[]{u.at.Ticks.ToString(),u.id,u.cat,u.from,u.action.ToString(),u.heard,OneLine(u.text)});
    }

    static Use ParseUse(string line)
    {
        var f=line.TrimEnd('\r').Split('\t');
        DateTime at;
        int action;
        if(f.Length!=7 || !Moment(f[0],out at) || !int.TryParse(f[4],out action) || action<0 || action>3 || f[1]=="" || f[6]=="")return null;
        return new Use{at=at,id=f[1],cat=f[2],from=f[3],action=action,heard=f[5],text=f[6].Replace("\\n","\r\n")};
    }

    void LoadUsage()
    {
        uses.Clear();
        uses.AddRange(ReadPref("Usage.txt").Split('\n').Select(ParseUse).Where(u=>u!=null));
        if(uses.Count<=2000)return;
        uses.RemoveRange(0,uses.Count-1500);
        try{AtomicText(Local("Usage.txt"),String.Join("\n",uses.Select(UseLine))+"\n");}
        catch(IOException){}
        catch(UnauthorizedAccessException){}
    }

    void LogUse(Row row,string text,int action,string from)
    {
        if(memory && row!=null)
        {
            // A radio reply is titled with the call it answers: only the rubric is kept, not what others said.
            var use=new Use{at=DateTime.Now,id=row.id,cat=row.id=="reponse"?ReplyGroup:Regex.Replace(row.cat,@"\s+·\s+A/B.*$",""),from=from,action=action,
                heard=smart?Recent(ChatTail(),DateTime.Now).Split('|')[0]:"",text=text};
            // Sent again from this rubric: it still belongs to the category it came from.
            if(from==RecentGroup)use.cat=uses.Where(u=>u.id==row.id).Select(u=>u.cat).LastOrDefault()??use.cat;
            uses.Add(use);
            try{File.AppendAllText(Local("Usage.txt"),UseLine(use)+"\n",new UTF8Encoding(false));}
            catch(IOException){}
            catch(UnauthorizedAccessException){}
        }
        SavePlace();
    }

    void ForgetUsage()
    {
        File.Delete(Local("Usage.txt"));
        uses.Clear();
        habit="";
        ForgetWords();
    }

    // The game log still holds them: only what is said from now on is kept again.
    void ForgetWords()
    {
        File.Delete(Local("Habitudes.txt"));
        settings["oubli"]=DateTime.Now.Ticks.ToString();
        SavePreferences();
    }

    static List<Row> RecentRows(List<Use> uses)
    {
        return uses.AsEnumerable().Reverse().GroupBy(u=>u.text).Take(18).Select(g=>g.First()).Select(u=>new Row{
            id=u.id,key="-",cat=RecentGroup+", "+u.at.ToString(u.at.Date==DateTime.Today?"HH:mm":"dd/MM HH:mm"),
            template=u.text,msg=u.text,search=norm(u.text)}).ToList();
    }

    // What this player usually does next: after the same phrase, or on the same kind of call.
    static string Habits(List<Use> uses,string after,string heard)
    {
        var next=new List<string>();
        for(int i=0;i<uses.Count;i++)
            if((after!="" && i>0 && uses[i-1].id==after && (uses[i].at-uses[i-1].at).TotalMinutes<3) || (heard!="" && uses[i].heard==heard))
                next.Add(uses[i].id);
        bool idle=after=="" && heard=="";
        if(idle)next=uses.Select(u=>u.id).ToList();
        return String.Join(" ",next.Where(id=>id!=after).GroupBy(id=>id).Where(g=>g.Count()>=(idle?3:2))
            .OrderByDescending(g=>g.Count()).Take(3).Select(g=>g.Key));
    }

    // Phrases are shown as written in the menu, so no plate or name is repeated.
    List<string> UsageLines(int size)
    {
        return uses.Where(u=>data.Any(r=>r.id==u.id)).GroupBy(u=>u.id).OrderByDescending(g=>g.Count()).ThenByDescending(g=>g.Last().at).Take(size).Select(g=>{
            var row=data.Find(r=>r.id==g.Key);
            string heard=g.Where(u=>u.heard!="").GroupBy(u=>u.heard).OrderByDescending(h=>h.Count()).Select(h=>h.Key).FirstOrDefault();
            return g.Count()+" fois · "+g.Last().cat+(heard==null?"":" · "+heard)+" · "+Clip(row.template,128);
        }).ToList();
    }

    static string Share(IEnumerable<string> names,int size)
    {
        var all=names.ToList();
        return String.Join("   ",all.GroupBy(n=>n).OrderByDescending(g=>g.Count()).Take(size).Select(g=>g.Key+" "+100*g.Count()/all.Count+" %"));
    }

    // Editor: page, scene, step, phrase, draft. Null once shown again, then read from the window itself.
    string[] editorPlace;

    string[] EditorPlace()
    {
        var row=rows.SelectedItem as Row;
        return new[]{page.ToString(),InScene?sceneBox.Text:"",stepBox.SelectedIndex>0?stepBox.Text:"",row==null?"":row.id,draft.Text==original?"":OneLine(draft.Text)};
    }

    void SavePlace()
    {
        if(!resume)return;
        var lines=new List<string>{
            "editeur="+String.Join("\t",editorPlace??EditorPlace()),
            "menu="+(placeGroup==""?"":placeGroup+"|"+placeId+"|"+placeLine),
            "ferme="+closedAt.Ticks,
            "scene="+sceneCutoff.Ticks,
            "derniere="+copied.Ticks+"|"+last,
            "jeu="+gamePid,
            "phases="+String.Join(" ",toggled),
            "camera="+(cameraDeclared.HasValue?cameraDeclared.Value?"oui":"non":"")};
        if(CanResume)
        {
            lines.Add("suite="+pendingUntil.Ticks+"\t"+String.Join("\t",pending));
            if(pendingInfo!=null)lines.Add("envoi="+String.Join("\t",pendingInfo.Select(OneLine)));
        }
        try{AtomicText(Local("Reprise.ini"),String.Join("\n",lines));}
        catch(IOException){}
        catch(UnauthorizedAccessException){}
    }

    void LoadPlace()
    {
        placeGroup=placeId="";
        editorPlace=null;
        if(!resume)return;
        var saved=new Dictionary<string,string>();
        foreach(string line in ReadPref("Reprise.ini").Split('\n'))
        {
            int cut=line.IndexOf('=');
            if(cut>0)saved[line.Substring(0,cut)]=line.Substring(cut+1).TrimEnd('\r');
        }
        Func<string,string> get=name=>{string v;return saved.TryGetValue(name,out v)?v:"";};
        var menu=get("menu").Split('|');
        int number;
        if(menu.Length==3 && quickGroups.Contains(menu[0]) && int.TryParse(menu[2],out number) && number>=0)
        {
            placeGroup=menu[0];
            placeId=menu[1];
            placeLine=number;
        }
        DateTime at;
        if(Moment(get("ferme"),out at))closedAt=at;
        if(Moment(get("scene"),out at))sceneCutoff=at;
        var sent=get("derniere").Split('|');
        if(sent.Length==2 && Moment(sent[0],out at)){copied=at;last=sent[1];}
        uint.TryParse(get("jeu"),out gamePid);
        toggled.Clear();
        toggled.UnionWith(get("phases").Split(' ').Where(id=>opt.entries.Any(a=>a.id==id && a.alternate!="")));
        cameraDeclared=get("camera")==""?(bool?)null:get("camera")=="oui";
        var editor=get("editeur").Split('\t');
        if(editor.Length==5)editorPlace=editor;
        var rest=get("suite").Split('\t');
        if(rest.Length>1 && Moment(rest[0],out at) && at>DateTime.Now)
        {
            pendingUntil=at;
            pending=rest.Skip(1).ToArray();
            var info=get("envoi").Split('\t');
            pendingInfo=info.Length==6?info:null;
            pendingDone=()=>{if(info.Length==6)Sent(info,3);else SavePlace();};
        }
    }

    // What a finished message changes. info: phrase, category, A/B shortcut, origin, sent as written, text.
    void Sent(string[] info,int action)
    {
        string text=info[5].Replace("\\n","\r\n");
        if(info[2]!="")Flip(info[2]);
        if(action==3 && info[4]=="oui")NoteAction(info[0]);
        if(action==3)NoteSent(text);
        LogUse(info[0]==""?null:new Row{id=info[0],cat=info[1]},text,action,info[3]);
    }

    // Suggestions change by themselves: a phrase being written is looked up in the full list rather than lost.
    void Reselect(string id,string typed)
    {
        Func<bool> pick=()=>{
            int same=rows.Items.Cast<Row>().ToList().FindIndex(r=>r.id==id);
            if(same>=0)rows.SelectedIndex=same;
            return same>=0;
        };
        if(pick()){if(typed!=null)draft.Text=typed;return;}
        if(typed==null)return;
        if(id!="" && data.Any(r=>r.id==id))
        {
            query.Clear();
            sceneBox.SelectedIndex=0;
            page=2;
            Filter();
            pick();
        }
        else rows.ClearSelected();
        draft.Text=typed;
    }

    void RestoreEditor()
    {
        if(editorPlace==null)return;
        var place=editorPlace;
        editorPlace=null;
        int number;
        if(sceneBox.Items.Contains(place[1]))
        {
            sceneBox.SelectedItem=place[1];
            if(stepBox.Items.Contains(place[2]))stepBox.SelectedItem=place[2];
        }
        else if(int.TryParse(place[0],out number) && number>=0 && number<pages.Length)page=number;
        Filter();
        Reselect(place[3],place[4]==""?null:place[4].Replace("\\n","\r\n"));
    }
}
