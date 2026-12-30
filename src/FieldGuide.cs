using System;
using System.Drawing;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;

partial class Radio
{
    static readonly string[][] cards={
        new[]{"Le menu","Se déplacer","Gauche et droite changent de rubrique, haut et bas de phrase. Pg change d’étape.",
            "Écrire","Entrée met la phrase dans le chat. S’il manque une info, une fiche s’ouvre d’abord.",
            "Reprendre","Alt + L rouvre le menu là où tu l’as laissé. J repart de zéro."},
        new[]{"Public et hiérarchie","Face au public","Vouvoie et explique ce que tu fais. La presse, c’est pour ton responsable.",
            "Compte rendu","Dis ce que tu as vu, puis ce qu’on t’a raconté.",
            "En difficulté","Demande une relève ou un superviseur."},
        new[]{"Droits et services","Droits","Lis les droits, puis attends une vraie réponse avant de poser tes questions.",
            "Fouille","Demande l’accord avant de fouiller. L’autre joueur peut refuser.",
            "Ville et comté","En ville, c’est ton département. Dans le comté, c’est le shérif."},
        new[]{"Fair-play","Laisse jouer","Écris « tente de » dans tes /me et attends la réaction de l’autre joueur.",
            "Si ça dérape","Fais une pause ou appelle un sergent. Les désaccords se règlent en OOC, après.",
            "Fin de scène","Tiens compte du temps que l’autre joueur a déjà passé avec toi."},
        new[]{"Insigne et caméra piéton","Insigne","Ton matricule ne change jamais. Ton indicatif change à chaque vacation.",
            "Caméra","Allume-la avant le contact, préviens la personne, éteins-la à la fin.",
            "Images","Tu ne les relis pas toi-même : demande à un superviseur."},
        new[]{"Véhicule de patrouille","À l’avant","Radio, ordinateur de bord, projecteur, mégaphone et râtelier.",
            "À l’arrière","Grille de séparation. Les portes ne s’ouvrent que de l’extérieur.",
            "Numéro de toit","Il sert à l’unité aérienne pour reconnaître ton véhicule."}
    };

    bool readingGuide;
    int guidePage, previousGroup, previousCursor;
    bool? cameraDeclared;
    void NoteAction(string id)
    {
        if(id=="e01")cameraDeclared=true;
        if(id=="e02")cameraDeclared=false;
    }

    string CameraNote()
    {
        return !cameraDeclared.HasValue ? "Caméra non annoncée" :
            cameraDeclared.Value ? "Caméra allumée" : "Caméra éteinte";
    }

    void ToggleGear()
    {
        int equipment=Array.IndexOf(quickGroups,"Équipement");
        if(quickGroup==equipment)
        {
            quickGroup=previousGroup;
            PickGroup();
            cursor=Math.Max(0,Math.Min(choices.Count-1,previousCursor));
        }
        else
        {
            previousGroup=quickGroup;
            previousCursor=cursor;
            quickGroup=equipment;
            PickGroup();
            if(cameraDeclared==true && choices.Count>1 && choices[1].id=="e02")cursor=1;
        }
    }
    static int GuideFor(Row r)
    {
        if(r==null)return 0;
        if(r.id.StartsWith("e"))return String.CompareOrdinal(r.id,"e09")>=0?5:4;
        if(r.id=="h19" || r.id=="h20" || r.id=="h22" || r.id=="h23" || r.cat.StartsWith("Droits"))return 2;
        if(r.id=="h25" || Regex.IsMatch(r.id,"^h1[4-8]$"))return 1;
        if(r.id=="x35" || r.cat.StartsWith("Interpellation") || r.cat.StartsWith("Poursuite"))return 3;
        return 0;
    }

    static string Channel(Row r)
    {
        if(r.msg.StartsWith("/me "))return "ACTION";
        if(r.msg.StartsWith("/m "))return "MÉGA";
        if(r.msg.StartsWith("/r "))return "RADIO";
        if(r.msg.StartsWith("/do "))return "SCÈNE";
        return r.msg.StartsWith("/")?"CMD":"VOIX";
    }

    static string Advice(Row r)
    {
        if(r==null)return "Ajoute un favori dans l’éditeur avec Ctrl + D.";
        if(r.id=="reponse")
        {
            if(r.cat=="Annonce de service")return "Vérifie ton grade et ton nom dans P avant la prise de service.";
            if(r.cat.StartsWith("911 :"))return "Adresse donnée par le 911. Annonce ton arrivée sur place.";
            string call=norm(r.cat.Substring(r.cat.IndexOf(':')+1));
            if(Regex.IsMatch(call,@"\b(fin de poursuite|fin de cp|fin d.intervention)\b"))
                return "Dis si tu es disponible ou si tu restes pour le transport.";
            if(Regex.IsMatch(call,@"\b(tirs?|fusillade|coups de feu)\b"))
                return "Laisse la radio libre. S’il manque la position, demande-la d’abord.";
            if(Regex.IsMatch(call,@"\b(poursuite|cp|refus d.obtemperer)\b"))
                return "Demande seulement ce qui n’a pas été dit à la radio.";
            if(Regex.IsMatch(call,@"\b(ups|pneu|hs|vehicule mort|en panne)\b"))
                return "Vérifie le numéro de toit et précise qui récupère l’équipage.";
            if(call.Contains("balise") || call.Contains("renfort") || call.Contains("appui"))
                return "Annonce ton départ, puis ton arrivée.";
            return "Vérifie le destinataire et réponds à sa dernière question.";
        }
        switch(r.id)
        {
            case "q01": case "q02":return "P • Vérifie ton indicatif et ton équipage avant d’annoncer la patrouille.";
            case "q03": case "q04": case "q05":return "I • Vérifie à qui tu réponds, surtout si plusieurs unités parlent.";
            case "q06": case "q11":return "Attends le feu vert de l’autre unité avant de prendre la radio.";
            case "q07":return "Donne la direction au message suivant.";
            case "q08": case "q19": case "q22":return "Plaque incomplète ? Donne ce que tu as lu.";
            case "q09": case "q10": case "q15":return "Annonce les changements de direction et les repères.";
            case "q12": case "r20":return "Si tu l’as perdu ailleurs, r20 permet de donner le lieu.";
            case "q13": case "r22":return "Dis ensuite si les occupants restent à bord.";
            case "q14": case "r19":return "Donne la tenue et la direction.";
            case "q16": case "q24":return "J enregistre les notes de la scène et repart de zéro.";
            case "q17": case "q18":return "Donne la tenue et un détail qui se remarque.";
            case "q20": case "q21":return "Compte seulement ceux que tu vois.";
            case "q23": case "lookupPerson":return "Relis le nom sur la pièce d’identité.";
            case "lookupPlate": case "lookupAddress":return "La commande s’écrit dans le chat. Entrée la lance.";
            case "u05": case "u06": case "u07":return "Préviens si tu prends du retard.";
            case "u09": case "u10": case "u11":return "Demande à l’unité sur place ce qu’il lui faut.";
            case "n05": case "n06": case "n07": case "n08":return "Une question à la fois.";
            case "n10": case "n11": case "n12":return "Fais confirmer la demande avant de la passer à la radio.";
            case "b11": case "b12":return "Vois le bilan avec les autres unités avant d’annoncer la fin.";
        }
        if(Regex.IsMatch(r.id,"^n[0-9]{2}$"))return "Laisse l’autre répondre et ne promets rien.";
        if(Regex.IsMatch(r.id,"^b[0-9]{2}$"))return "Dis si tu l’as vu ou si on te l’a signalé.";
        if(r.id=="e15" || r.id=="e16")return "Une caméra vers l’avant, une vers la banquette arrière.";
        if(r.id=="e17")return "Numéro peint sur le toit de ton véhicule.";
        if(r.id=="e07" || r.id=="e08")return "Grade et matricule viennent de Mon profil (P).";
        if(r.id=="h22" || r.id=="h23")return "Attends sa réponse.";
        if(r.id=="l01" || r.id=="d06")return "Attends sa réponse avant toute autre question.";
        if(r.id=="h09" || r.id=="h07" || r.id=="h08")return "Laisse ton collègue répondre.";
        if(r.id=="h12" || r.id=="h13")return "Vérifie la date en jeu.";
        if(r.id=="h25")return "Sépare ce que tu as vu de ce qu’on t’a dit.";
        if(r.id.StartsWith("g"))return "En civil, présente-toi d’abord.";
        if(r.id.StartsWith("h0"))return "Trouve l’appelant, puis les témoins.";
        if(r.id=="r36" || r.id=="i04")return "Demande si la personne est blessée avant de partir.";
        if(r.id=="x35")return "Attends la réaction du joueur.";
        if(r.id=="r11" || r.id=="4" || r.id=="t02")return "Donne le motif du contrôle.";
        if(r.id=="p06")return "Dis ensuite pourquoi tu as besoin de renfort.";
        if(r.id=="r17" || r.id=="r18")return "Préviens dès que tu perds le visuel.";
        if(r.id=="h10" || r.id=="h11")return "Laisse la personne raconter.";
        return new[]{"Laisse l’autre joueur répondre.",
            "Au besoin, appelle un superviseur.",
            "Attends sa réponse.",
            "Laisse à l’autre joueur le temps de réagir.",
            "Dispatch retient si tu l’as allumée ou éteinte.",
            "Sers-toi de ce qu’il y a dans le véhicule."}[GuideFor(r)];
    }

    string[] GuideLines()
    {
        var card=cards[guidePage];
        var lines=new string[10];
        lines[0]=card[0];
        lines[1]="Page "+(guidePage+1)+" sur "+cards.Length+"   ·   Rien n’est envoyé dans le chat";
        Array.Copy(card,1,lines,2,6);
        lines[8]="À retenir";
        lines[9]=new[]{"H ouvre et ferme ce guide. Le guide complet est dans Guide.txt.",
            "Reste dans ton personnage pour régler un désaccord entre personnages.",
            "Les règles de ta faction passent avant ces conseils.",
            "Quand le ton monte, laisse un collègue prendre le relais.",
            "La caméra est jouée en RP : Dispatch ne filme rien.",
            "Le numéro du coffre indique le poste du véhicule."}[guidePage];
        return lines;
    }

    void ChangeSection(int delta)
    {
        if(choices.Count==0)return;
        if(quickGroup<3)
        {
            int pages=(choices.Count+5)/6;
            cursor=((cursor/6+delta+pages)%pages)*6;
            return;
        }
        var offsets=sections;
        if(offsets.Count==0)return;
        int pos=Math.Max(0,offsets.FindLastIndex(i=>i<=cursor));
        cursor=offsets[(pos+delta+offsets.Count)%offsets.Count];
    }

    void GuideKey(int index)
    {
        if(index==5 || index==18){readingGuide=false;return;}
        if(index<4 || index==19 || index==20)
            guidePage=(guidePage+(index==0 || index==2 || index==19?-1:1)+cards.Length)%cards.Length;
    }
}
