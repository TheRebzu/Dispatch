using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

partial class Radio
{
    static readonly string[] noteFields={"personne","plaque","véhicule","lieu","heure","motif","saisies","remarques"};
    readonly Dictionary<string,string> notes=new Dictionary<string,string>();
    readonly List<KeyValuePair<DateTime,string>> journal=new List<KeyValuePair<DateTime,string>>();
    DateTime notesStart, notesEdit;
    bool noteForm;

    // An old plate must not slip into a new traffic stop.
    string Noted(string name)
    {
        string value;
        return DateTime.Now-notesEdit<TimeSpan.FromHours(2) && notes.TryGetValue(name,out value)?value:"";
    }

    void BeginNotes()
    {
        var row=new Row{id="note",cat="Notes",msg="",template=String.Join(" / ",noteFields.Select(n=>"["+n+"]"))};
        BeginForm(row);
        noteForm=true;
        foreach(string name in noteFields)
        {
            string value;
            if(notes.TryGetValue(name,out value))edits[name]=value;
        }
        if(notes.Count==0)
        {
            var call=Heard911(ChatTail(),DateTime.Now);
            if(edits["lieu"]=="")edits["lieu"]=call==null?zone:call.place;
            if(call!=null)edits["motif"]=ValidValue(call.text)?call.text:"appel 911";
            edits["heure"]=DateTime.Now.ToString("HH:mm");
        }
        field=Math.Max(0,Array.FindIndex(fields,n=>edits[n]==""));
    }

    void FinishNotes()
    {
        foreach(string name in fields)
            if(edits[name].Trim()!="" && !ValidValue(edits[name].Trim()))
            {
                field=Array.IndexOf(fields,name);
                formNote="Texte simple, 64 caractères maximum.";
                return;
            }
        if(notes.Count==0)notesStart=DateTime.Now;
        notes.Clear();
        foreach(string name in fields)
            if(edits[name].Trim()!="")notes[name]=edits[name].Trim();
        notesEdit=DateTime.Now;
        // The note is newer than whatever an earlier form remembered.
        sceneValues.Remove("plaque");
        sceneValues.Remove("véhicule");
        SaveScene();
        EndForm();
        RefreshRows();
        formNote=SaveNotes()?"Notes gardées. R   Rapport     J   Nouvelle scène":"Notes en mémoire uniquement. Vérifie le dossier.";
    }

    void NoteSent(string message)
    {
        journal.Add(new KeyValuePair<DateTime,string>(DateTime.Now,message.Replace('\r',' ').Replace('\n',' ')));
        if(journal.Count>60)journal.RemoveAt(0);
        SaveNotes();
    }

    bool SaveNotes()
    {
        try
        {
            var lines=new List<string>{notesStart.Ticks+"|"+notesEdit.Ticks};
            lines.AddRange(notes.Select(n=>n.Key+"="+n.Value));
            lines.AddRange(journal.Select(j=>"@"+j.Key.Ticks+"|"+j.Value));
            AtomicText(Local("Notes.ini"),String.Join("\n",lines));
            return true;
        }
        catch(IOException){return false;}
        catch(UnauthorizedAccessException){return false;}
    }

    static bool Moment(string text,out DateTime value)
    {
        long ticks;
        bool ok=long.TryParse(text,out ticks) && ticks>=0 && ticks<=DateTime.MaxValue.Ticks;
        value=ok?new DateTime(ticks):DateTime.MinValue;
        return ok;
    }

    void LoadNotes()
    {
        notes.Clear();
        journal.Clear();
        string[] lines=ReadPref("Notes.ini").Split('\n');
        var head=lines[0].Split('|');
        if(head.Length!=2 || !Moment(head[0],out notesStart) || !Moment(head[1],out notesEdit))return;
        foreach(string line in lines.Skip(1))
        {
            DateTime at;
            int cut=line.IndexOf(line.StartsWith("@")?'|':'=');
            if(cut<=0)continue;
            string key=line.Substring(0,cut), value=line.Substring(cut+1);
            if(key[0]=='@'){if(Moment(key.Substring(1),out at))journal.Add(new KeyValuePair<DateTime,string>(at,value));}
            else if(noteFields.Contains(key) && ValidValue(value))notes[key]=value;
        }
    }

    string ReportText(string chat="")
    {
        Func<string,string> get=name=>{string v;return notes.TryGetValue(name,out v)?v:"À compléter";};
        DateTime start=notes.Count>0?notesStart:DateTime.Now;
        var since=start.AddMinutes(-30);
        var typed=OwnLines(chat,DateTime.Now,since,IdentityValue("nom"));
        // The chat log already holds what Dispatch sent. The journal covers what came before it, after a restart.
        DateTime covered=typed.Count>0?typed[0].Key.AddSeconds(-2):DateTime.MaxValue;
        var events=journal.Where(j=>j.Key>=since && j.Key<covered).Concat(typed).ToList();
        var rights=events.Where(j=>norm(j.Value).Contains("droit de garder le silence")).ToList();
        string author=(IdentityValue("grade")+" "+IdentityValue("nom")).Trim();
        var text=new List<string>{
            "RAPPORT D’INTERVENTION","",
            "Date : "+start.ToString("dd/MM/yyyy"),
            "Heure : "+get("heure"),
            "Lieu : "+get("lieu"),
            "Rédacteur : "+(author==""?"À compléter":author)+(IdentityValue("matricule")==""?"":", matricule "+IdentityValue("matricule")),
            "Indicatif : "+(unit==""?"À compléter":unit)};
        if(IdentityValue("collègue")!="")text.Add("Binôme : "+IdentityValue("collègue"));
        text.AddRange(new[]{"",
            "Personne : "+get("personne"),
            "Véhicule : "+get("véhicule"),
            "Plaque : "+get("plaque"),
            "Motif : "+get("motif"),
            "Droits lus : "+(rights.Count==0?"À compléter":"oui, à "+rights.Last().Key.ToString("HH:mm")),
            "Saisies : "+get("saisies"),
            "Remarques : "+get("remarques"),
            "","Déroulé :"});
        if(events.Count==0)text.Add("À compléter");
        foreach(var e in events)text.Add("- "+e.Key.ToString("HH:mm")+"   "+e.Value);
        return String.Join(Environment.NewLine,text);
    }

    string WriteReport()
    {
        string folder=Local("Rapports");
        Directory.CreateDirectory(folder);
        string path=Path.Combine(folder,"Rapport-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+".txt"), text=ReportText(ChatTail(400000));
        File.WriteAllText(path,text,new UTF8Encoding(true));
        return text;
    }

    void MakeReport()
    {
        try
        {
            string text=WriteReport();
            formNote="Rapport enregistré dans Rapports.";
            if(Environment.GetCommandLineArgs().Contains("--test"))return;
            Clipboard.SetDataObject(text,true,5,30);
            formNote="Rapport copié. Relis-le et complète-le avant de le coller.";
        }
        catch(IOException){formNote="Rapport non enregistré. Vérifie le dossier.";}
        catch(UnauthorizedAccessException){formNote="Rapport non enregistré. Vérifie le dossier.";}
        catch(System.Runtime.InteropServices.ExternalException){formNote="Rapport enregistré, mais presse-papiers occupé.";}
    }

    // Notes are only dropped once their report is on disk.
    bool NewScene()
    {
        bool kept=true;
        if(notes.Count>0)
            try{WriteReport();}
            catch(IOException){kept=false;}
            catch(UnauthorizedAccessException){kept=false;}
        if(kept)
        {
            notes.Clear();
            journal.Clear();
            SaveNotes();
        }
        ClearScene();
        ForgetPlace();
        return kept;
    }
}
