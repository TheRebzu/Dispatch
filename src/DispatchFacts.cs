using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

partial class Radio
{
    DateTime sceneCutoff;
    static readonly Regex ResultField=new Regex(@"^\[(nom complet|permis de conduire|plaque|immatriculation|mod[eè]le|v[ée]hicule|couleur|taille|[âa]ge|sexe|tenue|direction|occupants?)\]\s*:\s*(.+)$",RegexOptions.IgnoreCase);
    static readonly Regex ResultTag=new Regex(@"^\[(?:LSPD|MDC|MDT|BDD|RADAR|ANPR|ALPR|PLAQUE|IMMATRICULATION|V[ÉE]HICULE|IDENTIT[ÉE]|CARTE D.IDENTIT[ÉE]|PERMIS DE CONDUIRE|SIGNALEMENT|DESCRIPTION|STATS?|FICHE)\]\s*:?\s*",RegexOptions.IgnoreCase);
    static readonly Regex Labelled=new Regex(@"(?:^|[\s,;|])(?<key>permis de conduire|immatriculation|plaque|mod[eè]le|v[ée]hicule|couleur|direction|occupants?|signalement|description|tenue|v[êe]tements?|identit[ée]|nom complet|nom|pr[ée]nom|sexe|[âa]ge|taille|corpulence|cheveux|poids|secteur|quartier)\s*[:=]\s*",RegexOptions.IgnoreCase);

    // Keep a single result block. Never infer the owner is the driver or reuse a previous plate.
    static Dictionary<string,string> DispatchFacts(string chat,DateTime now,DateTime cutoff)
    {
        var facts=new Dictionary<string,string>();
        DateTime block=DateTime.MinValue;
        foreach(var line in Dated(chat,now))
        {
            if(line.Key<=cutoff || now-line.Key>TimeSpan.FromSeconds(120))continue;
            string text=line.Value;
            if(text.Length==0)continue;
            var labelled=ResultField.Match(text);
            if(labelled.Success)
                text="[MDC] "+labelled.Groups[1].Value+": "+labelled.Groups[2].Value;
            var tag=ResultTag.Match(text);
            if(!tag.Success && (line.Key!=block || !Labelled.IsMatch(text) || !Char.IsLetter(text[0])))continue;
            if(text.Contains("((") || Regex.IsMatch(text,@"(?i)\b(dit|crie|mot de passe|password|adresse ip|compte|argent|email)\b"))continue;
            if(line.Key!=block){facts.Clear();block=line.Key;}
            string body=text.Substring(tag.Length);
            if(tag.Success && !Labelled.IsMatch(body))body=tag.Value.Split(']')[0].TrimStart('[')+": "+body;
            var labels=Labelled.Matches(body);
            for(int i=0;i<labels.Count;i++)
            {
                var m=labels[i];
                int start=m.Index+m.Length,end=i+1<labels.Count?labels[i+1].Index:body.Length;
                string val=Regex.Split(body.Substring(start,end-start),@"[|;,]|\s+-\s+|\s+[\p{L}]+\s*[:=]")[0].Trim(' ','.','-');
                if(!ValidValue(val))continue;
                string key=norm(m.Groups["key"].Value);
                if(key=="permis de conduire")
                {
                    if(!Regex.IsMatch(val,"^(oui|non)$",RegexOptions.IgnoreCase))continue;
                    key="permis";
                }
                if(key=="immatriculation")key="plaque";
                if(key=="plaque" && !Regex.IsMatch(val,@"^[A-Za-z0-9-]{2,12}$"))continue;
                if(key=="occupant" || key=="occupants"){if(!Regex.IsMatch(val,@"^[1-9]\d?$"))continue;key="nombre";}
                if(key=="modele" || key=="vehicule")key="véhicule";
                if(key=="signalement")key="description";
                if(key.StartsWith("vetement"))key="tenue";
                if(key=="identite" || key=="nom complet")key="personne";
                if(key=="quartier")key="lieu";
                if(key=="plaque" && facts.ContainsKey(key) && facts[key]!=val)facts.Clear();
                facts[key]=val;
            }
        }
        if(facts.ContainsKey("véhicule") && facts.ContainsKey("couleur"))
            facts["véhicule"]+=" "+facts["couleur"];
        if(!facts.ContainsKey("personne") && facts.ContainsKey("nom") && facts.ContainsKey("prenom"))
            facts["personne"]=facts["prenom"]+" "+facts["nom"];
        if(!facts.ContainsKey("description"))
        {
            var traits=new List<string>();
            foreach(string k in new[]{"sexe","age","taille","corpulence","cheveux","tenue"})
            {
                if(!facts.ContainsKey(k))continue;
                string t=facts[k];
                if(k=="age" && Regex.IsMatch(t,@"^\d+$"))t+=" ans";
                if(k=="cheveux")t="cheveux "+t;
                if(String.Join(", ",traits.Concat(new[]{t})).Length<=64)traits.Add(t);
            }
            if(traits.Count>0)facts["description"]=String.Join(", ",traits);
        }
        // Never allow a result to set the officer's identity or account data.
        var allowed=new[]{"permis","personne","plaque","véhicule","nombre","description","direction","tenue","lieu","secteur"};
        return facts.Where(p=>allowed.Contains(p.Key) && ValidValue(p.Value)).ToDictionary(p=>p.Key,p=>p.Value);
    }

    // Call sign of the speaker : "Ici U57, ...", "L52 pour S61, ..." or "Supervision de U58, ...".
    static string SpokenUnit(string text)
    {
        const string sign=@"[1-9]?(?:lincoln|adam|george|sam|union|henry|[ALGSHU])\s?\d{1,3}\b";
        var m=Regex.Match(text,@"(?i)^(?:"+sign+@" (?:de|pour|à)|[\p{L}-]+ de) (?:la )?("+sign+")");
        if(!m.Success)m=Regex.Match(text,@"(?i)^(?:ici |de )?("+sign+")");
        return m.Groups[1].Value.ToUpperInvariant();
    }

    readonly HashSet<Row> autoRows=new HashSet<Row>();
    static string VisualState(string text,long now)
    {
        var match=Regex.Match(text,@"\ALV1\|(\d{10})\|([VP])\|([\p{L}0-9 .&'’()-]{2,56})\|(|nord|sud|est|ouest|(?:nord|sud)-(?:est|ouest))\|\n\z");
        if(!match.Success)return "";
        long age=now-long.Parse(match.Groups[1].Value);
        return age<0 || age>1 ? "" : match.Groups[2].Value+"|"+match.Groups[3].Value+"|"+match.Groups[4].Value;
    }

    Dictionary<string,string> AutoFacts(string chat,DateTime now,string visual)
    {
        if(!smart)return new Dictionary<string,string>();
        var facts=DispatchFacts(chat,now,sceneCutoff);
        var heard=HeardRadio(chat,now,IdentityValue("nom"));
        if(heard!=null && heard.at>sceneCutoff)
        {
            string spoken=SpokenUnit(heard.text);
            facts["destinataire"]=spoken!="" && spoken!=unit?spoken:heard.sender.Split(' ').Last();
            if(heard.place!="" && !facts.ContainsKey("lieu"))facts["lieu"]=heard.place;
            if(facts.Count==1 || (facts.Count==2 && facts.ContainsKey("lieu")))
            {
                var radioPlate=Regex.Match(heard.text,@"(?i)\b(?:plaque|immatriculation)\s*[:=]?\s*([a-z0-9-]{2,12})\b");
                if(radioPlate.Success && radioPlate.Groups[1].Value.Any(Char.IsDigit))facts["plaque"]=radioPlate.Groups[1].Value.ToUpperInvariant();
                var dir=Regex.Match(heard.text,@"(?i)\b(?:direction|vers)\s+(?:le |l['’])?(nord(?:[- ](?:est|ouest))?|sud(?:[- ](?:est|ouest))?|est|ouest)\b");
                if(dir.Success)facts["direction"]=dir.Groups[1].Value.ToLowerInvariant();
            }
        }
        if(visual!="")
        {
            string[] parts=visual.Split('|');
            string kind=parts[0],label=parts[1];
            if(kind=="V" && !facts.ContainsKey("véhicule") && !facts.ContainsKey("plaque"))
            {
                facts["visibleCar"]=label;
                if(parts[2]!="")facts["carBearing"]=parts[2];
            }
            if(kind=="P" && !facts.ContainsKey("personne") && !facts.ContainsKey("description"))
            {
                facts["visiblePed"]=label.Replace(" a pied"," à pied");
                if(parts[2]!="")facts["pedBearing"]=parts[2];
            }
        }
        return facts;
    }

    Dictionary<string,string> CurrentFacts()
    {
        if(!smart)return new Dictionary<string,string>();
        string visual=quick==IntPtr.Zero?"":ReadBridge(quick,@"Dispatch\visuel",VisualState);
        return AutoFacts(ChatTail(),DateTime.Now,visual);
    }

    bool Propose(Row row,Dictionary<string,string> facts,Dictionary<string,string> values,bool form)
    {
        if(!smart || row.id=="profile" || facts.Count==0 || values.Count==0)return false;
        string plate,model;
        bool vehicleConflict=(facts.TryGetValue("plaque",out plate) && Known(row,"plaque")!="" && !Same(plate,Known(row,"plaque"))) ||
            (facts.TryGetValue("véhicule",out model) && Known(row,"véhicule")!="" && !Same(model,Known(row,"véhicule")));
        bool used=false;
        foreach(string name in values.Keys.ToArray())
        {
            string value;
            if(values[name]!="")continue;
            string source=name;
            bool observedCar=Known(row,"plaque")=="" && Known(row,"véhicule")=="" &&
                Regex.IsMatch(row.id,@"^(q08|q09|q15|q19|q20|q21|r11|r17|r18|t09|note)$");
            if(name=="véhicule" && observedCar && facts.ContainsKey("visibleCar"))source="visibleCar";
            if(name=="description" && (row.id=="q17" || row.id=="r19") && facts.ContainsKey("visiblePed"))source="visiblePed";
            if(name=="lieu" && row.id=="q17" && facts.ContainsKey("visiblePed"))
            {
                if(zone!=""){values[name]=zone;used=true;}
                continue;
            }
            if(name=="direction")
            {
                if(observedCar && facts.ContainsKey("carBearing"))source="carBearing";
                if((row.id=="q14" || row.id=="r19") && facts.ContainsKey("pedBearing"))source="pedBearing";
            }
            if(!facts.TryGetValue(source,out value) || !ValidValue(value))continue;
            if(vehicleConflict && (name=="plaque" || name=="véhicule" || name=="nombre"))continue;
            if(name=="nombre" && !new[]{"q20","r11","c07","r22"}.Contains(row.id))continue;
            if(name=="lieu" && row.id!="note" && row.id!="q17" && row.id!="r04")continue;
            if(name=="personne" && row.id!="note" && row.id!="q23" && row.id!="lookupPerson")continue;
            if(name=="direction" && !row.msg.StartsWith("/r "))continue;
            values[name]=value;used=true;
        }
        if(form && used && facts.ContainsKey("permis") && values.ContainsKey("personne"))
            formNote="Permis de conduire • "+facts["permis"]+"   /   Vérifie la pièce présentée.";
        return used;
    }
}
