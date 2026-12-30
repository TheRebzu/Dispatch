using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;

partial class Radio
{
    readonly Dictionary<string,string> sceneValues = new Dictionary<string,string>();
    readonly Dictionary<string,string> edits = new Dictionary<string,string>();
    Row editing;
    string[] fields;
    int field;
    DateTime sceneUntil;
    bool replaceField;
    string formNote="";
    string[] passages;
    int passage;
    string reviewed;
    string lastContext="";
    const int TextBase=0x6200;
    readonly List<int> textKeys=new List<int>();
    static readonly Dictionary<string,string[]> options=new Dictionary<string,string[]> {
        {"grade",new[]{"officier","inspecteur","sergent","lieutenant","capitaine"}},
        {"direction",new[]{"nord","nord-est","est","sud-est","sud","sud-ouest","ouest","nord-ouest"}},
        {"nombre",new[]{"1","2","3","4","5","6","7","8"}},
        {"motif",new[]{"un défaut d’éclairage","un excès de vitesse","un refus de priorité","un franchissement de feu rouge","une conduite dangereuse","un signalement à vérifier"}},
        {"état",new[]{"fluide","ralenti","dense","bloqué"}},
        {"poste",new[]{"Pershing Square","Dillimore","Montgomery","Market"}},
        {"véhicule",new[]{"berline","coupé","SUV","moto","fourgon","pick-up","vélo"}},
        {"raison",new[]{"tâches administratives","un rapport","un entretien","une formation","un concours"}},
        {"durée",new[]{"5 minutes","10 minutes","15 minutes","20 minutes"}},
        {"délai",new[]{"une minute","deux minutes","cinq minutes"}},
        {"état observé",new[]{"Bilan en cours","Personne consciente","Personne inconsciente"}},
        {"danger observé",new[]{"Individu armé","Coups de feu","Attroupement sur la voie publique"}}
    };
    void ClearScene()
    {
        sceneCutoff=DateTime.Now;
        pending=null;
        sceneValues.Clear();
        sceneUntil=DateTime.MinValue;
        SaveScene();
        last="";
        copied=DateTime.MinValue;
    }

    static string ValueKey(Row row,string name)
    {
        // Count and location can mean very different things even in a single incident.
        if(name=="numéro UPS" || name=="matricule" || name=="grade" || name=="plaque" || name=="véhicule" || name=="référence" || name=="poste" || name=="nom" || name=="collègue")return name;
        if((name=="description" || name=="tenue") && row.id.StartsWith("q"))return "radio/"+name;
        if(name=="personne" && (row.id=="lookupPerson" || row.id=="q23"))return "radio/personne";
        if(name=="nombre" && new[]{"r11","c07","r22","q20"}.Contains(row.id))return "occupants";
        if(name=="demande" && (row.id=="n10" || row.id=="n12"))return "negociation/demande";
        if(name=="lieu" && (row.id=="b01" || row.id=="b02"))return "braquage/lieu";
        return row.id+"/"+name;
    }

    static bool ValidValue(string text)
    {
        return text.Length>0 && text.Length<=64 && !Regex.IsMatch(text,@"[\p{C}\[\]{}|~/\\]");
    }

    string Known(Row row,string name)
    {
        if(name=="zone" && zone!="")return zone;
        if(personal.Contains(name))return IdentityValue(name);
        string manual;
        if(sceneUntil>DateTime.Now && sceneValues.TryGetValue(ValueKey(row,name),out manual))return manual;
        if((name=="plaque" || name=="véhicule") && Noted(name)!="")return Noted(name);
        if(name=="unité")return unit;
        if(name=="george")return kind=="G"?unit:"";
        if(name=="date")return DateTime.Now.ToString("dd-MM-yyyy");
        if(name=="heure" && (row.id=="a01" || row.id=="a07"))return DateTime.Now.ToString("HH:mm");
        return "";
    }

    static string[] Names(Row row)
    {
        return slot.Matches(row.template).Cast<Match>().Select(m=>FieldName(m.Groups[1].Value)).Distinct().ToArray();
    }
    void RefreshRows()
    {
        ApplyFacts(CurrentFacts());
    }

    void ApplyFacts(Dictionary<string,string> facts)
    {
        autoRows.Clear();
        foreach(var row in data.Concat(replies).Distinct())
        {
            var values=Names(row).ToDictionary(n=>n,n=>Known(row,n));
            if(Propose(row,facts,values,false))autoRows.Add(row);
            row.msg=Fill(row.template,values);
        }
    }

    void BeginForm(Row row)
    {
        editing=row;
        fields=Names(row);
        edits.Clear();
        foreach(string name in fields)edits[name]=Known(row,name);
        formNote="";
        bool proposed=Propose(row,CurrentFacts(),edits,true);
        // Only proposed in the form : these words change meaning from one sentence to another.
        foreach(string name in new[]{"lieu","motif","heure"})
            if(fields.Contains(name) && edits[name]=="")edits[name]=Noted(name);
        field=Math.Max(0,Array.FindIndex(fields,k=>edits[k]==""));
        replaceField=true;
        if(formNote=="")formNote=proposed?"Proposition du chat • Vérifie les valeurs avant de valider.":"";
        if(quick==IntPtr.Zero)return;
        // Only claim plain text keys while the in-game form is visible.
        foreach(int k in Enumerable.Range(65,26).Concat(Enumerable.Range(48,10)).Concat(Enumerable.Range(96,10)).Concat(new[]{8,32,46,109,110,189,190,222}))
        {
            if(Enumerable.Range(0,quickKeys.Length).Any(i=>IsTextShortcut(i) && quickKeys[i]==k))continue;
            if(RegisterHotKey(IntPtr.Zero,TextBase+k,0x4000,(uint)k))textKeys.Add(k);
        }
        for(int k=65;k<=90;k++)
            if(RegisterHotKey(IntPtr.Zero,TextBase+300+k,0x4004,(uint)k))textKeys.Add(300+k);
        if(RegisterHotKey(IntPtr.Zero,TextBase+257,0x4002,85))textKeys.Add(257);
        if(RegisterHotKey(IntPtr.Zero,TextBase+256,0x4002,86))textKeys.Add(256);
    }
    void EndForm()
    {
        foreach(int k in textKeys)UnregisterHotKey(IntPtr.Zero,TextBase+k);
        textKeys.Clear();
        profileForm=false;
        noteForm=false;
        editing=null;
        edits.Clear();
        passages=null;
        formNote="";
    }

    void TypeField(int key)
    {
        if(editing==null || quick==IntPtr.Zero)return;
        if(GetForegroundWindow()!=quick || !IsGame(quick)){CloseQuick();return;}
        bool shift=key>=365 && key<=390;
        if(shift)key-=300;
        if(key==257)
        {
            string label=fields[field];
            if(label!="zone" || zone=="")edits[label]=ChangeCase(edits[label]);
            replaceField=false;
            PaintQuick();
            return;
        }
        string input="";
        if(key==256)
        {
            try {input=Clipboard.GetText().Trim();}
            catch{return;}
            if(!ValidValue(input)){formNote="Collage refusé : texte simple, 64 caractères max.";PaintQuick();return;}
        }
        else if(key>=65 && key<=90)input=((char)key).ToString();
        else if(key>=48 && key<=57)input=(key-48).ToString();
        else if(key>=96 && key<=105)input=(key-96).ToString();
        else if(key==32)input=" ";
        else if(key==109 || key==189)input="-";
        else if(key==110 || key==190)input=".";
        else if(key==222)input="'";
        else if(key!=8 && key!=46)return;
        string name=fields[field],value=edits[name];
        if(name=="zone" && zone!=""){formNote="Quartier détecté automatiquement.";PaintQuick();return;}
        if(name!="plaque" && name!="unité" && name!="george" && name!="référence" && name!="numéro UPS" && key!=256 && !(shift ^ Control.IsKeyLocked(Keys.CapsLock)))
            input=input.ToLowerInvariant();
        if(key==8) value=value.Length>0 ? value.Substring(0,value.Length-1) : "";
        else if(key==46)value="";
        else value=(replaceField?"":value)+input;
        if(value.Length<=64)edits[name]=value;
        formNote="";
        replaceField=false;
        PaintQuick();
    }

    string[] FormLines()
    {
        var lines=Enumerable.Repeat(" ",10).ToArray();
        lines[0]="Fiche · "+editing.cat+"     "+(field+1)+" / "+fields.Length;
        lines[1]="Haut/bas   Champ      Gauche/droite   Choix      Ctrl+V   Coller      Suppr   Vider";
        if(profileForm)lines[0]=field<4?"Mon profil · Identité     1 / 2":"Mon profil · Vacation     2 / 2";
        if(noteForm)lines[0]="Notes     "+(field+1)+" / "+fields.Length;
        int start=profileForm?(field<4?0:4):field/6*6;
        int stop=profileForm && field<4?4:Math.Min(start+6,fields.Length);
        for(int i=start;i<stop;i++)
        {
            string key=fields[i];
            lines[2+i-start]=(i==field?"> ":"  ")+Clip(key.ToUpperInvariant(),17).PadRight(18)+(edits[key]==""?noteForm?"-":"À préciser":edits[key]);
        }
        lines[8]=profileForm?"Entrée   Enregistrer      Pg   Changer de page":noteForm?"Entrée   Garder les notes      Champs vides acceptés":"Entrée   Valider la fiche      Rien n’est encore envoyé";
        lines[9]=formNote!=""?formNote:profileForm?"Maj ou Verr. maj   Saisir en capitales     Ctrl+U   Convertir     Échap   Annuler":
            "Maj   Capitales     Ctrl+U   Convertir     P dans la liste   Mon profil";
        return lines;
    }

    void FormKey(int index)
    {
        if(index==5){EndForm();return;}
        formNote="";
        if(profileForm && (index==19 || index==20))field=field<4?4:0;
        if(index<2)field=(field+(index==0?-1:1)+fields.Length)%fields.Length;
        string key=fields[field];
        if((index==2 || index==3) && key=="état" && editing.id=="r14")
        {
            string[] traffic={"fluide","ralentie","dense","bloquée"};
            int current=Array.IndexOf(traffic,edits[key]);
            edits[key]=traffic[(current<0?0:(current+(index==2?-1:1)+traffic.Length)%traffic.Length)];
        }
        else if(index==2 || index==3)
        {
            string[] set;
            if(!options.TryGetValue(key,out set))
                set=key=="zone" || key=="lieu" || key=="secteur" || key=="destination" ? new[]{zone} : new string[0];
            if(set.Length>0 && set[0]!="")
            {
                int pos=Array.IndexOf(set,edits[key]);
                edits[key]=set[pos<0?(index==2?set.Length-1:0):(pos+(index==2?-1:1)+set.Length)%set.Length];
            }
            else formNote="Saisis la valeur ou colle-la avec Ctrl+V.";
        }
        replaceField=true;
        if(index!=4)return;
        if(profileForm)
        {
            try {SaveIdentity(edits);}
            catch(Exception ex){formNote=ex.Message;return;}
            EndForm();
            RefreshRows();
            formNote="Profil enregistré sur ce PC.";
            return;
        }
        if(noteForm){FinishNotes();return;}
        foreach(string name in fields)
        {
            string value=edits[name].Trim();
            bool indicatif=name=="unité" || name=="george";
            if(!ValidValue(value) || (indicatif && (IdentityError("unité",value.ToUpperInvariant())!="" || (name=="george" && Kind(value)!="G"))) ||
                ((name=="zone" || name=="lieu") && !value.Any(Char.IsLetter)) ||
                (name=="nombre" && !Regex.IsMatch(value,@"^[1-9]\d?$")))
            {
                field=Array.IndexOf(fields,name);
                formNote=indicatif ? "Indicatif complet requis, ex. 1A12 ou 1G07 pour GEORGE." : "Complète le champ "+name+".";
                return;
            }
        }
        if(fields.Any(k=>personal.Contains(k) || k=="george"))
        {
            try {SaveIdentity(edits);}
            catch(Exception ex){formNote=ex.Message;return;}
        }
        if(DateTime.Now>=sceneUntil)sceneValues.Clear();
        foreach(string name in fields)
        {
            string value=edits[name].Trim();
            if(personal.Contains(name) || name=="george")continue;
            if(name!="zone" || zone=="")
            {
                if((name=="date" || name=="heure") && Known(editing,name)==value)continue;
                sceneValues[ValueKey(editing,name)]=value;
                if(notes.Count>0 && (name=="plaque" || name=="véhicule"))notes[name]=value;
            }
        }
        sceneUntil=DateTime.Now.AddMinutes(10);
        EndForm();
        RefreshRows();
        formNote="Fiche prête. Vérifie la phrase avant de valider.";
        SaveScene();
        if(notes.Count>0)SaveNotes();
    }

    void PrepareQuick(Row row,int trigger)
    {
        string old=row.msg;
        UseZone(ReadZone(quick));
        RefreshRows();
        if(slot.IsMatch(row.msg)){BeginForm(row);return;}
        if(old!=row.msg){formNote="Données actualisées. Vérifie avant de valider.";return;}
        if(NeedsPicker(row))
        {
            try { passages=SplitChat(row.msg); }
            catch(Exception){formNote="Séquence invalide. Vérifie les champs avec I.";return;}
            passage=0;
            reviewed=row.msg;
            return;
        }
        IntPtr h=quick;
        CloseQuick();
        Copy(row.msg,h,trigger,row);
    }

    string[] SequenceLines()
    {
        var lines=Enumerable.Repeat(" ",10).ToArray();
        lines[0]="Message long     "+(passage+1)+" / "+passages.Length;
        lines[1]="Haut/bas   Parcourir      Échap   Retour";
        for(int j=0;j<3;j++)
        {
            int i=passage/3*3+j;
            if(i>=passages.Length)break;
            string msg=passages[i];
            lines[2+j*2]=(passage==i?"> ":"  ")+(i+1)+"   "+msg.Substring(0,Math.Min(77,msg.Length));
            if(msg.Length>77)lines[3+j*2]="      "+msg.Substring(77);
        }
        lines[8]="Entrée   Coller ce passage";
        return lines;
    }

    void SequenceKey(int index)
    {
        if(index==5){EndForm();return;}
        if(index<2)passage=(passage+(index==0?-1:1)+passages.Length)%passages.Length;
        if(index!=4)return;
        Row row=choices[cursor];
        UseZone(ReadZone(quick));
        RefreshRows();
        if(reviewed!=row.msg){EndForm();formNote="Données modifiées, vérifie le texte.";return;}
        IntPtr h=quick;
        string message=passages[passage];
        CloseQuick();
        Copy(message,h,13,row);
    }
}
