using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Text;
using System.Security.Cryptography;

partial class Radio
{
    static string SnapshotFolder(string purpose)
    {
        string path=Local(Path.Combine("Sauvegardes",DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+"-"+purpose+"-"+Guid.NewGuid().ToString("N").Substring(0,6)));
        Directory.CreateDirectory(path);
        return path;
    }

    static void AtomicText(string path,string text,string previous=null)
    {
        string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        File.WriteAllText(temp,text,new UTF8Encoding(true));
        if(File.Exists(path))File.Replace(temp,path,previous);
        else File.Move(temp,path);
    }

    // Files written for the player. Installation.ini and Etat.txt are left out: they describe this copy of the program.
    const string DataFiles=@"^((Binds|Contexte|Identite|Notes|Preferences|Reglages|Reprise|Scene)\.ini|(Phrases|Phrases-origine|Favoris|Habitudes|Usage|Mots)\.txt)$";

    // Out of the program folder, so replacing, moving or deleting Dispatch never touches it.
    static string DataRoot
    {
        get
        {
            return Environment.GetCommandLineArgs().Contains("--test")
                ? Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Donnees")
                : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"Dispatch");
        }
    }

    static string Local(string name)
    {
        bool supplied=Regex.IsMatch(name,@"^((Modeles|MoonLoader|Correcteur)(\\|$)|Guide\.txt$|[^\\]+\.png$)");
        return Path.Combine(supplied?AppDomain.CurrentDomain.BaseDirectory:DataRoot,name);
    }

    static string[] ProfileFiles(string folder)
    {
        return Directory.GetFiles(folder).Where(p=>p.EndsWith(".dispatch",StringComparison.OrdinalIgnoreCase)
            || p.EndsWith(".lspd",StringComparison.OrdinalIgnoreCase)).ToArray();
    }

    static void CopyFolder(string source,string target)
    {
        if(!Directory.Exists(source))return;
        if((File.GetAttributes(source)&FileAttributes.ReparsePoint)!=0)
            throw new IOException("Dossier lié : "+source+". Remplace-le par un vrai dossier avant de continuer.");
        Directory.CreateDirectory(target);
        foreach(string path in Directory.GetFiles(source))
            File.Copy(path,Path.Combine(target,Path.GetFileName(path)),true);
        foreach(string sub in Directory.GetDirectories(source))
            CopyFolder(sub,Path.Combine(target,Path.GetFileName(sub)));
    }

    static Dictionary<string,string> FindData(string source)
    {
        var found=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        foreach(string folder in new[]{source,Path.Combine(source,"Correcteur"),Path.Combine(source,"Donnees")})
            if(Directory.Exists(folder))
                foreach(string path in Directory.GetFiles(folder))
                    if(Regex.IsMatch(Path.GetFileName(path),DataFiles,RegexOptions.IgnoreCase))found[Path.GetFileName(path)]=path;
        string shipped=Path.Combine(source,"Modeles","Phrases.txt");
        if(found.ContainsKey("Phrases.txt") && !found.ContainsKey("Phrases-origine.txt") && File.Exists(shipped))found["Phrases-origine.txt"]=shipped;
        return found;
    }

    // Copies the data of an older Dispatch folder or of a backup. The source is never changed.
    static bool ImportData(string source)
    {
        var found=FindData(source);
        if(found.Count==0)return false;
        Directory.CreateDirectory(Local("Profils"));
        foreach(string path in ProfileFiles(source))File.Copy(path,Path.Combine(Local("Profils"),Path.GetFileName(path)),true);
        foreach(string sub in new[]{"Profils","Rapports","Sauvegardes"})CopyFolder(Path.Combine(source,sub),Local(sub));
        foreach(string path in Directory.GetFiles(Local("Profils"),"*.lspd"))
        {
            string target=Path.ChangeExtension(path,".dispatch");
            if(!File.Exists(target))File.Move(path,target);
        }
        // Phrases.txt goes last: once it is there, the copy is complete.
        foreach(var file in found.OrderBy(f=>f.Key.Equals("Phrases.txt",StringComparison.OrdinalIgnoreCase)))
            File.Copy(file.Value,Local(file.Key),true);
        return true;
    }

    static string[] DataPaths()
    {
        return Directory.Exists(DataRoot)?Directory.GetFiles(DataRoot).Where(p=>Regex.IsMatch(Path.GetFileName(p),DataFiles,RegexOptions.IgnoreCase)).ToArray():new string[0];
    }

    static string BackupLocal(string purpose)
    {
        string dest=SnapshotFolder(purpose);
        foreach(string path in DataPaths())File.Copy(path,Path.Combine(dest,Path.GetFileName(path)));
        CopyFolder(Local("Profils"),Path.Combine(dest,"Profils"));
        return dest;
    }

    // Replaces the current data, or puts it back as it was if the other data cannot be read.
    void ReplaceData(string source)
    {
        source=Path.GetFullPath(source).TrimEnd('\\');
        if(source.Equals(Path.GetFullPath(DataRoot),StringComparison.OrdinalIgnoreCase))throw new IOException("Ce sont déjà les données utilisées.");
        // The former layout keeps Profils and Rapports next to Donnees.
        if(Path.GetFileName(source).Equals("Donnees",StringComparison.OrdinalIgnoreCase))source=Path.GetDirectoryName(source);
        var found=FindData(source);
        if(found.Count==0)throw new IOException("Aucune donnée de Dispatch dans ce dossier.");
        string backup=BackupLocal("avant-reprise");
        try
        {
            // A full set replaces everything: favourites by line number, or newer settings, would not match the other phrases.
            foreach(string path in DataPaths())
            {
                string name=Path.GetFileName(path);
                if(!found.ContainsKey(name) && (found.ContainsKey("Phrases.txt") || (name=="Reglages.ini" && (found.ContainsKey("Preferences.ini") || found.ContainsKey("Contexte.ini")))))File.Delete(path);
            }
            ImportData(source);
            if(File.Exists(Local("Binds.ini")))Options.Parse(File.ReadAllLines(Local("Binds.ini")));
            InstallDefaults();
            LoadAll();
            data=Read();
        }
        catch(Exception)
        {
            foreach(string path in DataPaths())
                if(!File.Exists(Path.Combine(backup,Path.GetFileName(path))))File.Delete(path);
            ImportData(backup);
            LoadAll();
            data=Read();
            throw;
        }
        RefreshRows();
    }

    static string PhraseCode(string line)
    {
        var f=line.Split('|');
        if(f.Length!=4 || line.TrimStart().StartsWith("#"))return "";
        return f[0].Trim()!="-"?f[0].Trim():Regex.Match(f[2].Trim(),@"^[a-z]\d\d\b").Value;
    }

    // A line the player never touched follows the new version, any other line stays. A line they removed stays removed.
    // Lines keep their place and new ones go last: some favourites and shortcuts point at line numbers.
    static List<string> MergePhrases(string[] mine,string[] before,string[] supplied)
    {
        Func<string[],Dictionary<string,string>> index=lines=>lines.Where(l=>PhraseCode(l)!="").GroupBy(PhraseCode).ToDictionary(g=>g.Key,g=>g.First());
        var old=index(before);
        var current=index(supplied);
        var known=new HashSet<string>(mine.Select(PhraseCode));
        return mine.Select(line=>{
            string was, now, code=PhraseCode(line);
            return code!="" && old.TryGetValue(code,out was) && was.Trim()==line.Trim() && current.TryGetValue(code,out now)?now:line;
        }).Concat(supplied.Where(l=>PhraseCode(l)!="" && !known.Contains(PhraseCode(l)) && !old.ContainsKey(PhraseCode(l)))).ToList();
    }

    static void WritePhrases(string[] before)
    {
        // Strict: a lenient read would replace every accent of a file saved in another encoding.
        var mine=File.ReadAllLines(Local("Phrases.txt"),new UTF8Encoding(false,true));
        var next=MergePhrases(mine,before??mine,File.ReadAllLines(Local(@"Modeles\Phrases.txt")));
        if(!next.SequenceEqual(mine))AtomicText(Local("Phrases.txt"),String.Join("\r\n",next)+"\r\n");
    }

    // Old data beside the program that was neither copied nor refused yet.
    static bool OldDataBeside(string root)
    {
        return !ReadPref("Dossiers.txt").Split('\n').Any(l=>l.Trim().Equals(root,StringComparison.OrdinalIgnoreCase))
            && (File.Exists(Path.Combine(root,"Donnees","Phrases.txt")) || File.Exists(Path.Combine(root,"Phrases.txt")));
    }

    static void RememberFolder(string root)
    {
        File.AppendAllText(Local("Dossiers.txt"),root+"\r\n",new UTF8Encoding(false));
    }

    void OfferOldData()
    {
        string root=AppDomain.CurrentDomain.BaseDirectory;
        if(!OldDataBeside(root))return;
        if(MessageBox.Show("Ce dossier contient les données d’une ancienne version de Dispatch. Les reprendre ?\n\nElles remplacent les données actuelles, qui sont sauvegardées avant. Tu peux aussi le faire plus tard : Réglages, Mes données.","Dispatch",MessageBoxButtons.YesNo)==DialogResult.Yes)
            ReplaceData(root);
        RememberFolder(root);
    }

    static string InstallDefaults(string version)
    {
        string root=AppDomain.CurrentDomain.BaseDirectory, source=Local("Modeles");
        if(!File.Exists(Path.Combine(source,"Phrases.txt")))throw new IOException("Le dossier Modeles manque. Extrais le ZIP complet.");
        Directory.CreateDirectory(Local("Profils"));
        string previous=ReadPref("Installation.ini").Trim(), snapshot="";
        // Only once: later on, a missing Phrases.txt must not bring the old copy back over newer data.
        if(!File.Exists(Local("Phrases.txt")) && previous=="")
        {
            firstRun=!ImportData(root);
            if(!firstRun)
            {
                RememberFolder(root);
                try{File.WriteAllText(Path.Combine(root,"Donnees deplacees.txt"),"Dispatch lit maintenant tes données ici :\r\n"+DataRoot+"\r\nCe qui reste dans ce dossier est l’ancienne copie.",new UTF8Encoding(true));}
                catch(IOException){}
                catch(UnauthorizedAccessException){}
            }
        }
        if(previous!=version && DataPaths().Length>0)snapshot=BackupLocal("avant-version");
        foreach(string profile in Directory.GetFiles(Path.Combine(source,"Profils"),"*.dispatch"))
        {
            string target=Path.Combine(Local("Profils"),Path.GetFileName(profile));
            if(!File.Exists(target))File.Copy(profile,target);
        }
        string supplied=Path.Combine(source,"Phrases.txt"), before=Local("Phrases-origine.txt");
        if(!File.Exists(Local("Phrases.txt")))File.Copy(supplied,Local("Phrases.txt"));
        else if(File.Exists(before) && !SameFile(supplied,before))
        {
            if(snapshot=="")snapshot=BackupLocal("avant-version");
            try{WritePhrases(File.ReadAllLines(before));}
            // The file stays as it is and the merge waits for a readable one.
            catch(DecoderFallbackException){return snapshot;}
        }
        // Without this file the data comes from an older version: every line may be the player's, so none is replaced.
        if(!SameFile(supplied,before))File.Copy(supplied,before,true);
        if(previous!=version)AtomicText(Local("Installation.ini"),version);
        return snapshot;
    }

    static void InstallDefaults()
    {
        using(var sha=SHA256.Create())
        using(var stream=File.OpenRead(System.Windows.Forms.Application.ExecutablePath))
            InstallDefaults(BitConverter.ToString(sha.ComputeHash(stream)).Replace("-",""));
    }
}
