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
    static string ReadPref(string name)
    {
        try
        {
            return File.ReadAllText(Local(name)).Trim();
        }
        catch
        {
            return "";
        }
    }

    HashSet<string> stars = new HashSet<string>();
    string rec = "", why = "", last = "";
    DateTime copied;
    static string Detect(string line)
    {
        string s = norm(Regex.Replace(line, @"\{[0-9a-fA-F]{6,8}\}", ""));
        if (s.Contains("((") || s.Contains("[sms") || s.Contains("[mp") || s.Contains("[ooc") || s.Contains("http") || (s.Contains(" /") && !s.Contains("[balise]")))
            return "";
        if (s.Contains("[balise]") && s.Contains("votre balise"))
            return s.Contains("retire") ? "Fin de balise|c11 r28 r02" : "Balise active|c09 r23 r05";
        if (s.Contains("[casier]") && s.Contains("vous avez pris"))
            return "Équipement|c01 c02 r02 g01";
        if (s.Contains("[permis de conduire]"))
            return "Vérification des papiers|c13 c14 r13";
        if (Regex.IsMatch(s, @"^(\[[0-9:]+\] )?\[localisation"))
            return "Appel 911|r05 h01 h02 h03 h06 h04";
        if (!s.Contains("[freq "))
            return "";
        s = Regex.Split(s, @" dit\s*:\s*").Last();
        if (Regex.IsMatch(s, @"\b(recu|bien pris)\b.*\ben route\b"))
            return "";
        if (Regex.IsMatch(s, @"\b(fin de braquage|fausse alerte|levee de doute|annulez? (ma demande|les renforts?)|plus besoin de renforts?)\b"))
            return "Fin d’appui|r28 c11 v02";
        if (Regex.IsMatch(s, @"\b(negociateur|negociation|otages?)\b"))
            return "Négociation|b05 n01 n04 n05 n06 n09";
        if (Regex.IsMatch(s, @"\b(braquage|hold[- ]up|vol a main armee)\b"))
            return "Braquage|b02 u05 u09 b04 b05 b06";
        if (Regex.IsMatch(s,@"\b(fin de poursuite|fin de cp|fin de course poursuite)\b"))
            return "Fin de poursuite|q16 q24 r28 r02";
        if (Regex.IsMatch(s,@"\b(poursuite|cp|refus d.obtemperer|refus d.arret|fuite)\b"))
            return "Poursuite|q07 q08 q09 q12 q14 q16";
        if (Regex.IsMatch(s,@"\b(signalement|description|tenue|recherche de vehicule)\b"))
            return "Signalement|q17 q18 q19 q20 q22 q23";
        if (Regex.IsMatch(s, @"\b(bodycam|dashcam|camera pieton|enregistrement video)\b"))
            return "Images et équipement|e03 e05 e15 e16";
        if (Regex.IsMatch(s, @"\b(presse|journaliste|superviseur|reclamation)\b"))
            return "Public et hiérarchie|h16 h15 h14 h17";
        if (Regex.IsMatch(s, @"\b(sherif|comte|interservices)\b"))
            return "Relais interservices|h19 h20";
        if (Regex.IsMatch(s, @"\b(accident|collision|carambolage)\b"))
            return "Accident|t15 r14 r27 x30 r15 t17";
        if (Regex.IsMatch(s, @"\b(interpelle|interpellation|garde a vue|menotte)\b"))
            return "Interpellation|r35 i01 t12 d01 l01 r36";
        if (Regex.IsMatch(s, @"\b(temoin|plainte|deposition|cambriolage)\b"))
            return "Enquête|x27 x28 x29 t21 a02 t23";
        if (Regex.IsMatch(s, @"\b(tirs?|fusillade|coups de feu)\b"))
            return "Renfort|c10 r04 t24 r27 r29 r28";
        if (Regex.IsMatch(s, @"\b(avocat|defenseur)\b"))
            return "Demande d'avocat|d08 d11 d12";
        if (s.Contains("fin de service"))
            return "Fin de service|c05 r08";
        if (s.Contains("fin de controle") || s.Contains("controle termine"))
            return "Fin de contrôle|r13 r02";
        if (s.Contains("fin de poursuite") || s.Contains("fin d'intervention"))
            return "Fin d'intervention|c11 r28 r02";
        if (Regex.IsMatch(s, @"\b(blesse|blessee|blesses|ambulance|secours|a terre|medicalisee?)\b"))
            return "Secours|r27 s05 s06 r23";
        if (Regex.IsMatch(s, @"\b(renforts?|appui|balise|assistance)\b"))
            return "Appui demandé|u05 u06 u07 u08 u09 t24";
        if (Regex.IsMatch(s, @"\b(controle|permis|plaque|immatriculation)\b"))
            return "Contrôle routier|q21 q22 r11 c08 c13 r13";
        if (s.Contains("911")) return "Appel 911|r05 h01 h02 h03 h06 h04";
        if (s.Contains("code 7"))
            return "Pause signalée sur la radio|v02 c12";
        if (Regex.IsMatch(s, @"\b(george|anti-gang|antigang)\b"))
            return "Division anti-gangs|g01 g02 g05 g06";
        if (Regex.IsMatch(s, @"\b(prise d.ecoute|prise de service|debute? (de |sa |la )?patrouille)\b"))
            return "Prise de service|c02 r02 c12";
        return "";
    }

    static string Recent(string text, DateTime now)
    {
        foreach (string line in text.Split('\n').Reverse().Take(48))
        {
            var m = Regex.Match(line, @"^\[(\d\d:\d\d:\d\d)\]");
            TimeSpan stamp;
            if (!m.Success || !TimeSpan.TryParse(m.Groups[1].Value, out stamp))
                continue;
            var age = now.TimeOfDay - stamp;
            if (age.TotalHours < -12)
                age += TimeSpan.FromDays(1);
            if (age.TotalSeconds < 0 || age.TotalSeconds > 180)
                continue;
            string hit = Detect(line);
            if (hit != "")
                return hit;
        }

        return "";
    }

    static string ChatLog { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), @"GTA San Andreas User Files\SAMP\chatlog.txt"); } }

    static string ChatTail(int size=24576,bool old=false)
    {
        if(Environment.GetCommandLineArgs().Contains("--test"))return "";
        try
        {
            string p = ChatLog;
            if (!File.Exists(p) || !old && (DateTime.Now - File.GetLastWriteTime(p)).TotalMinutes > 3)
                return "";
            using (var stream = new FileStream(p, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            {
                stream.Position = Math.Max(0, stream.Length - size);
                using (var reader = new BinaryReader(stream))
                {
                    var bytes = reader.ReadBytes(size);
                    string s;
                    try
                    {
                        s = new UTF8Encoding(false, true).GetString(bytes);
                    }
                    catch (DecoderFallbackException)
                    {
                        s = Encoding.GetEncoding(1252).GetString(bytes);
                    }

                    return s;
                }
            }
        }
        catch
        {
            return "";
        }
    }

    string Next()
    {
        if ((DateTime.Now - copied).TotalMinutes > 3)
            return "";
        switch (last)
        {
            case "h01": return "h02 h03 h06 x27";
            case "h02": case "h03": return "x28 x29 t21 h24 h04 h05";
            case "h04": return "h05 r02";
            case "h22": return "h23 h21";
            case "h16": return "h14 h17";
            case "e01": return "e04 e03 e02";
            case "e02": return "e05 e06";
            case "e13": return "i04 i05 r36";
            case "r05": return "h01 h02 h03 h06 t24";
            case "t01": return "2 3 v03 4 t02 r11";
            case "t06": return "x32 x19 t07 t08 r02";
            case "t15": case "r14": return "x30 x31 r27 r15 t17";
            case "t09": case "r18": return "t09 r19 r20 r22 t11";
            case "t11": return "7 x23 r35 r28";
            case "t12": return "i02 i03 t13 d01";
            case "l01": return "d07 d08 d09 d10";
            case "r36": return "r37 t14 r38";
            case "t19": return "g06 g08 g10 t18 g12";
            case "x27": return "x28 x29 x34 t21 t23";
            case "t24": return "r29 t25 r28 c11";
            case "v01":
                return "v02 c01 r02";
            case "v03":
                return "v04 r11 c08";
            case "1":
                return "2 3 r11";
            case "2":
                return "3 4";
            case "3":
                return "4 r11";
            case "4":
                return "5 c13";
            case "5":
                return "c14 6";
            case "6":
                return "r13";
            case "r11":
            case "c06":
            case "c07":
                return "4 c08 r12";
            case "d06":
                return "d07 d08 d09 d10";
            case "d08":
                return "d11 d12";
            case "d09":
                return "d12";
            case "c03":
                return "c04";
            case "b01": case "b02": return "u09 b03 b04 b05 b06";
            case "n01": return "n02 n03 n04 n05";
            case "n09": return "n10 n11 n12";
            case "n10": return "n11 n12";
            case "u05": case "u06": case "u07": return "u09 u10 t24 u11";
            case "u09": return "t24 u10 u11 r28 c11";
            case "r04":
                return "r05";
            case "q07": case "q08": case "q09": case "q15":
                return "q09 q10 q12 q13 q14 q16";
            case "q12": return "q15 q19 q16 q24";
            case "q13": case "q14": return "q17 q18 q16 q24";
            case "q16": return "q24 r28 v02";
            case "r17":
                return "r18 r19 r20 r21";
            case "g01":
                return "g02 g04 g03";
            case "g06":
                return "g14 g15 g17";
            case "r35":
                return "i01 i02 i03 i04";
        }

        if (Regex.IsMatch(last, "^d0[1-5]$"))
            return "d0" + (1 + int.Parse(last.Substring(2)));
        return "";
    }

    void Suggest()
    {
        rec = habit = "";
        why = "Suggestions désactivées";
        if (!smart)
            return;
        string log=ChatTail();
        string hit=Recent(log,DateTime.Now), next=Next();
        var facts=DispatchFacts(log,DateTime.Now,sceneCutoff);
        if(next=="" && !hit.Contains("Poursuite") && !hit.Contains("Fin de"))
        {
            if(facts.ContainsKey("plaque") || facts.ContainsKey("véhicule"))hit="Retour véhicule|q21 q19 q22 q20 r12 q08";
            else if(facts.ContainsKey("description") || facts.ContainsKey("personne"))hit="Fiche de personne|q17 q18 q23 q14 r31 r32";
        }
        if(memory)
        {
            // Lookups and radio replies are not in the list. A live call only brings what was used on that kind of call.
            var ids=new HashSet<string>(data.Select(r=>r.id));
            habit=Habits(uses.Where(u=>ids.Contains(u.id)).ToList(),hit=="" && (DateTime.Now-copied).TotalMinutes<3?last:"",hit.Split('|')[0]);
        }
        if (next != "")
        {
            rec = next;
            why = "Suite possible après " + last.ToUpperInvariant();
        }

        if (hit != "")
        {
            rec += " " + hit.Split('|')[1];
            why = (next == "" ? "Chat récent  ·  " : why + "   /   ") + hit.Split('|')[0];
        }

        if (rec.Trim() == "")
        {
            if (kind == "G")
            {
                rec = "g01 g02 g04 c16 g06 g14 g15 g12";
                why = "GEORGE   /   Deux inspecteurs minimum et deux unités ADAMS en patrouille";
            }
            else
            {
                rec = "v01 v02 h08 h10 e12 h07 c01 c09 c06 c05 v03 v04";
                why = "Suggestions de patrouille";
            }
        }
        if (habit != "") why = "Tes habitudes   /   " + why;
    }
}
