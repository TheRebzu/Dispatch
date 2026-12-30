using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

partial class Radio
{
    const string ReplyGroup="Radio";
    readonly List<Row> replies=new List<Row>();
    static readonly string[] districts={"Playa del Seville","Santa Maria Beach","East Los Santos","Pershing Square","Conference Center",
        "Palomino Creek","Verdant Bluffs","Little Mexico","Verona Beach","Unity Station","Flint County","Red County","Ocean Docks","Las Colinas",
        "Los Flores","Willowfield","East Beach","Angel Pine","Glen Park","El Corona","Montgomery","Mulholland","Jefferson","Dillimore","Blueberry",
        "Idlewood","Vinewood","Downtown","Commerce","Richman","Ganton","Market","Marina","Temple","Rodeo"};

    class Call
    {
        public string sender, text="", place="";
        public DateTime at;
        public bool beacon;
    }

    // Chat lines with a real date, oldest first. The log only holds the time of day.
    static List<KeyValuePair<DateTime,string>> Dated(string chat,DateTime now)
    {
        var list=new List<KeyValuePair<DateTime,string>>();
        foreach(string raw in chat.Split('\n'))
        {
            var m=Regex.Match(Regex.Replace(raw.TrimEnd('\r'),@"\{[0-9a-fA-F]{6,8}\}",""),@"^\[(\d\d:\d\d:\d\d)\] (.+)$");
            TimeSpan stamp;
            if(!m.Success || !TimeSpan.TryParse(m.Groups[1].Value,out stamp))continue;
            DateTime at=now.Date+stamp;
            if(at>now.AddSeconds(2))at=at.AddDays(-1);
            list.Add(new KeyValuePair<DateTime,string>(at,m.Groups[2].Value.Trim()));
        }
        return list;
    }

    // Long messages are cut by the server : the end follows on a bare line with the same time.
    static bool Follows(KeyValuePair<DateTime,string> line,DateTime at)
    {
        return line.Key==at && !Regex.IsMatch(line.Value,@"^[*\[({]|\b(dit|crie)\b[^:]*:");
    }

    static bool Same(string a,string b){return norm(a.Replace('_',' ').Trim())==norm(b.Trim());}

    static string District(string text)
    {
        text=Regex.Replace(text,@"\bWill(wofield|ow)\b","Willowfield",RegexOptions.IgnoreCase);
        text=Regex.Replace(text,@"\bPSHQ\b","Pershing Square",RegexOptions.IgnoreCase);
        return districts.FirstOrDefault(d=>Regex.IsMatch(text,@"\b"+d+@"\b",RegexOptions.IgnoreCase)) ?? "";
    }

    // Latest radio message or beacon from someone else.
    static Call HeardRadio(string chat,DateTime now,string self)
    {
        var log=Dated(chat,now);
        Call fallback=null;
        for(int i=log.Count-1;i>=0;i--)
        {
            var line=log[i];
            if(now-line.Key>TimeSpan.FromMinutes(3))continue;
            var m=Regex.Match(line.Value,@"^\*\* \[FREQ [^\]]+\] ([\p{L}_'-]+)(?: \([^)]*\))? dit ?: (.+)$");
            if(!m.Success)m=Regex.Match(line.Value,@"^\{\[ \[LSPD\] ([\p{L}_'-]+)(?: \([^)]*\))? (a activé sa balise GPS.*?)\s*\]\}$");
            if(!m.Success || Same(m.Groups[1].Value,self))continue;
            string text=m.Groups[2].Value.Trim();
            for(int j=i+1;j<log.Count && line.Value[0]=='*' && Follows(log[j],line.Key);j++)text+=" "+log[j].Value;
            string place=District(text);
            if(text.Contains("((") || text.Contains("http") || text.Contains("[OOC]"))continue;
            string sender=m.Groups[1].Value;
            var call=new Call{sender=sender.Replace('_',' ').Trim(),text=text,place=place,at=line.Key};
            var marker=log.LastOrDefault(x=>x.Key<=line.Key && line.Key-x.Key<TimeSpan.FromSeconds(45) &&
                x.Value.StartsWith("{[ [LSPD] "+sender+" ") && x.Value.Contains("balise GPS"));
            bool cleared=log.Any(x=>x.Key>=line.Key && x.Value.StartsWith("{[ [LSPD] "+sender+" ") && x.Value.Contains("a retiré sa balise"));
            if(cleared && norm(text).StartsWith("a active sa balise"))continue;
            call.beacon=!cleared && marker.Value!=null && marker.Value.Contains("a activé sa balise");
            if(Regex.IsMatch(norm(text),@"\b(prise de service|prise d.ecoute|debut de service|debute? (de |sa |la )?patrouille|standby|fin de service|recu|bien pris|affirmatif|merci)\b") &&
               !Regex.IsMatch(norm(text),@"\b(tirs?|appui|renforts?|poursuite|a terre)\b"))
            {
                if(fallback==null)fallback=call;
                continue;
            }
            return call;
        }
        return fallback;
    }

    // Latest 911 call : street and district, then what the caller says.
    static Call Heard911(string chat,DateTime now)
    {
        var lines=Dated(chat,now);
        int i=lines.FindLastIndex(l=>l.Value.StartsWith("[Localisation"));
        if(i<0 || now-lines[i].Key>TimeSpan.FromMinutes(10))return null;
        string place=String.Join(", ",Regex.Replace(lines[i].Value,@"^\[[^\]]*\]:?\s*","").Split(',').Select(p=>p.Trim()).Take(2));
        if(!ValidValue(place))return null;
        var call=new Call{sender="911",place=place,at=lines[i].Key};
        foreach(var line in lines.Skip(i+1).TakeWhile(l=>l.Key==call.at))
        {
            var m=Regex.Match(line.Value,@"^\[(?:Urgences|Description)\]:?\s*(.+)$");
            if(m.Success)call.text=m.Groups[1].Value;
        }
        return call;
    }

    static List<Row> Replies(Call heard,string me)
    {
        var list=new List<Row>();
        if(heard==null)return list;
        List<string> texts;
        string to="Supervision";
        if(heard.sender=="911")
            texts=new List<string>{"je prends l'appel à "+heard.place+".","en route vers "+heard.place+".","sur place à "+heard.place+".",
                "besoin d'une unité en soutien à "+heard.place+".","fausse alerte à "+heard.place+", de nouveau disponible.",
                "fin d'intervention à "+heard.place+", de nouveau disponible."};
        else
        {
            to=heard.sender.Split(' ').Last();
            string s=norm(heard.text);
            bool beacon=heard.beacon || s.StartsWith("a active sa balise");
            bool help=beacon || Regex.IsMatch(s,@"\b(renforts?|appui|assistance|soutien|balise|coups de feu|fusillade|braquage|poursuite|a terre|medicalisee?)\b") &&
                !Regex.IsMatch(s,@"\b(fin de|annulez?|plus besoin|arreter)\b");
            string route="reçu, en route"+(heard.place!=""?" vers "+heard.place:beacon?" sur votre balise":"")+".";
            texts=new List<string>{"reçu.",route,"sur place.","quelle est votre position ?","répétez votre dernier message.","indisponible pour le moment."};
            if(help){texts.Remove(route);texts.Insert(0,route);}
            if(Regex.IsMatch(s,@"\b(fin de poursuite|fin de cp|fin d.intervention|fin de course poursuite)\b"))
                texts=new List<string>{"reçu, je reprends ma patrouille.","besoin de monde pour le transport ?","un bilan des interpellations ?","vous avez besoin des secours ?","je reste sur place.","je suis de nouveau disponible."};
            else if(Regex.IsMatch(s,@"\b(tirs?|coups de feu|fusillade|a terre)\b") && !s.Contains("fin de"))
                texts=new List<string>{route,"précisez votre position.","des blessés sur place ?","vous avez un signalement ?","sur place, je vous rejoins.","besoin d’une ambulance ?"};
            else if(Regex.IsMatch(s,@"\b(vehicule mort|pneu|hs|en panne|vehicule hors service)\b"))
                texts=new List<string>{"vous êtes blessé ?","donnez votre position, je vous récupère.","je prends le relais.","vous avez besoin d’une dépanneuse ?","je vous rejoins.","qui est encore au visuel ?"};
            else if(Regex.IsMatch(s,@"\b(ups|patrouilleuse)\b"))
                texts=new List<string>{"c’est mon UPS, numéro [numéro UPS].","je suis avec [collègue].","mon véhicule est immobilisé à [zone].","je passe avec [collègue].","on ramène le véhicule au poste.","vous avez le numéro de toit ?"};
            else if(Regex.IsMatch(s,@"\b(poursuite|refus d.obtemperer|course poursuite|cp)\b") && !s.Contains("fin de"))
                texts=new List<string>{route,"dernière position et direction ?","vous avez la plaque ?","quel véhicule et combien à bord ?","je prends la radio.","toujours au visuel ?"};
            else if(Regex.IsMatch(s,@"\b(rapport de situation|point de situation|votre position|vous en etes ou|(vous etes|tu es|t.es) ou\s*(\?|$))"))
                texts=new List<string>{"sur [zone], [situation].","je suis à [zone].","j’attends du renfort à [zone].","RAS sur [zone].","je vous rappelle dans une minute.","répétez votre dernier."};
            else if(!help && Regex.IsMatch(s,@"\b(parlez|(me )?recevez[- ]vous|vous me recevez|etes[- ]vous la)\b"))
                texts=new List<string>{"transmettez.","je vous reçois, je suis à [zone].","en intervention, je vous rappelle.","répétez votre dernier message."};
        }
        // Radio order : the person called, then the caller.
        foreach(string text in texts)
        {
            string message="/r "+to+" de "+me+", "+text;
            list.Add(new Row{id="reponse",key="-",cat=heard.sender+" : "+(heard.text==""?heard.place:heard.text),template=message,msg=message,search=""});
        }
        return list;
    }

    string Surname()
    {
        string name=IdentityValue("nom");
        return name!=""?name.Split(' ').Last():unit!=""?unit:"[nom]";
    }

    // Service call : "Ici", rank and name or call sign, then status and place.
    static List<Row> ServiceCalls(string grade,string me)
    {
        string who=grade==""?me:(Regex.IsMatch(norm(grade),"^[aeiouh]")?"l'":"le ")+grade.ToLowerInvariant()+" "+me;
        string crew=who.StartsWith("le ")?"du "+who.Substring(3):"de "+who;
        return new[]{who+", prise de service, en attente d'affectation.","[unité], composé "+crew+" et de [collègue]. Début de patrouille depuis [zone].",
            who+", standby au poste pour [raison].",who+", fin de service. Bonne soirée à tous."}.Select(t=>{
            string message="/r Ici "+t;
            return new Row{id="reponse",key="-",cat="Annonce de service",template=message,msg=message,search=""};
        }).ToList();
    }

    static Row QueryRow(string id,string template)
    {
        return new Row{id=id,key="-",cat="Recherches • Validation manuelle",template=template,msg=template,search=""};
    }
    void RadioPage(IEnumerable<Row> items)
    {
        var rows=items.Where(r=>r!=null).ToList();
        if(rows.Count==0)return;
        sections.Add(replies.Count);
        replies.AddRange(rows);
    }
    void PickReplies()
    {
        string chat=smart?ChatTail():"";
        var now=DateTime.Now;
        replies.Clear();
        var calls=new[]{HeardRadio(chat,now,IdentityValue("nom")),Heard911(chat,now)};
        var live=calls.Where(c=>c!=null && c.at>sceneCutoff).OrderByDescending(c=>c.at).ToList();
        bool follow=rec.StartsWith("q09") || rec.StartsWith("q15") || rec.StartsWith("q16") || rec.StartsWith("q17") || rec.StartsWith("q21");
        if(!follow)foreach(var call in live)RadioPage(Replies(call,Surname()));
        var pages=new List<string>{"q01 p00 p06 q03 q06 q24","q07 q08 q09 q10 q11 q12","q13 q14 q15 q16 r21 r28","q17 q18 q19 q20 q22 q23","q21 r12 u05 u09 r26 u12"};
        int first=(rec.StartsWith("q15") || rec.StartsWith("q16"))?2:(rec.Contains("q07") || rec.StartsWith("q09"))?1:rec.Contains("q17")?3:rec.Contains("q21")?4:0;
        string priority=pages[first];
        foreach(var ids in pages.OrderByDescending(x=>x==priority))
        {
            RadioPage(ids.Split(' ').Select(id=>data.Find(r=>r.id==id)));
            if(follow && ids==priority)foreach(var call in live)RadioPage(Replies(call,Surname()));
        }
        RadioPage(new[]{QueryRow("lookupPlate","/rechercherplaque [plaque]"),
            QueryRow("lookupPerson","/bddrecherche [personne]"),QueryRow("lookupAddress","/rechercheradresse [adresse]")});
        RadioPage(ServiceCalls(IdentityValue("grade"),Surname()));
        choices=replies.ToList();
        RefreshRows();
    }

    string unitEvent="";
    // The server announces the unit chosen with its own command, so the call sign follows it.
    static string ServerUnit(string chat,string self,out string source)
    {
        source="";
        string found="";
        if(self=="")return "";
        foreach(string raw in chat.Split('\n'))
        {
            string line=Regex.Replace(raw.TrimEnd('\r'),@"\{[0-9a-fA-F]{6,8}\}","");
            var m=Regex.Match(line,@"^\[\d\d:\d\d:\d\d\] \{ \[LSPD\] ([\p{L}_'-]+)(?: \([^)]*\))? a fixe son unité a ""([A-Za-z0-9 -]{2,18})"" \}$");
            if(!m.Success || !Same(m.Groups[1].Value,self))continue;
            string value=m.Groups[2].Value.Trim().ToUpperInvariant();
            if(IdentityError("unité",value)!="")continue;
            found=value;
            source=line;
        }
        return found;
    }

    void SyncUnit()
    {
        string source, value=ServerUnit(ChatTail(400000),IdentityValue("nom"),out source);
        if(value=="" || source==unitEvent)return;
        unitEvent=source;
        if(value==unit)return;
        try{SaveIdentity(new Dictionary<string,string>{{"unité",value}});}
        catch(System.IO.IOException){}
        catch(UnauthorizedAccessException){}
    }

    // Own radio messages and actions, plus the reading of rights. Ordinary talk stays out of the report unless asked for.
    static List<KeyValuePair<DateTime,string>> OwnLines(string chat,DateTime now,DateTime since,string self,bool talk=false)
    {
        var list=new List<KeyValuePair<DateTime,string>>();
        if(self=="")return list;
        bool open=false;
        string name=Regex.Escape(self).Replace("\\ ","[ _]");
        foreach(var line in Dated(chat,now))
        {
            if(open && Follows(line,list.Last().Key))
            {
                list[list.Count-1]=new KeyValuePair<DateTime,string>(line.Key,list.Last().Value+" "+line.Value);
                continue;
            }
            open=false;
            if(line.Key<since)continue;
            var m=Regex.Match(line.Value,@"^\*\* \[FREQ [^\]]+\] "+name+@"(?: \([^)]*\))? dit ?: (.+)$",RegexOptions.IgnoreCase);
            string text=m.Success?"Radio : "+m.Groups[1].Value:"";
            if(text=="")
            {
                m=Regex.Match(line.Value,@"^\* "+name+@" (.+)$",RegexOptions.IgnoreCase);
                if(m.Success)text="Action : "+m.Groups[1].Value;
            }
            if(text=="")
            {
                m=Regex.Match(line.Value,"^"+name+@" (?:dit|crie)[^:]*: ("+(talk?".+":".*droit de garder le silence.*")+")$",RegexOptions.IgnoreCase);
                if(m.Success)text=m.Groups[1].Value;
            }
            if(text=="")continue;
            list.Add(new KeyValuePair<DateTime,string>(line.Key,text));
            open=true;
        }
        return list;
    }
}
