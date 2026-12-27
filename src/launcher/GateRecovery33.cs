// Only the shared 1/2 launcher calls this, under the existing game-session mutex.
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using Obj = System.Collections.Generic.Dictionary<string, object>;

internal sealed partial class AutoBridge32 {
    const string BookOne = "sorcerySaveState1.json";
    static Obj Decode(byte[] bytes) {
        var json = new JavaScriptSerializer { MaxJsonLength = Limit, RecursionLimit = 128 };
        return (Obj)json.DeserializeObject(new UTF8Encoding(false,true).GetString(Expand(bytes)));
    }
    static bool EqualTree(object a, object b) {
        if (a == null || b == null) return a == b;
        if (a.GetType() != b.GetType()) return false;
        if (a is Obj) {
            var l=(Obj)a; var r=(Obj)b;
            return l.Count == r.Count && l.All(p => r.ContainsKey(p.Key) && EqualTree(p.Value,r[p.Key]));
        }
        if (a is object[]) {
            var l=(object[])a; var r=(object[])b;
            return l.Length == r.Length && l.Zip(r,EqualTree).All(x=>x);
        }
        return a.Equals(b);
    }
    static bool Interrupted(Obj now) {
        int i=(int)now["currentWaypointIndex"];
        var w=(Obj)((object[])now["playerWaypoints"])[i];
        var s=(Obj)now["storyState"];
        return (int)w["index"]==i && (string)w["locationReference"]=="TheGatesOfKhare"
            && ((string)w["stitchPath"]).TrimStart(':')=="endofBook"
            && (bool)w["visited"] && !(bool)w["complete"] && !(bool)w["diedHere"]
            && !(bool)s["Finished"] && ((object[])s["Chunks"]).Length==0;
    }
    static bool SameJourney(Obj old, Obj now) {
        int i=(int)now["currentWaypointIndex"], j=(int)old["currentWaypointIndex"];
        var a=(object[])old["playerWaypoints"]; var b=(object[])now["playerWaypoints"];
        if (a.Length!=b.Length || i==j || (int)((Obj)b[i])["previousWaypointIndex"]!=j) return false;
        var last=(Obj)a[j]; var gate=(Obj)a[i];
        var state=(Obj)old["storyState"];
        if ((int)last["index"]!=j || !(bool)last["complete"] || !(bool)last["visited"]
            || (bool)last["diedHere"] || !(bool)state["Finished"] || (bool)gate["visited"]
            || ((object[])state["Chunks"]).Length==0) return false;
        if (!EqualTree(old["prologueStoryLogicState"],now["prologueStoryLogicState"])
            || !EqualTree(old["modelState"],now["modelState"])) return false;
        // Compare the actual route, including branches and all other waypoints.
        var arrived=new Obj((Obj)b[i]);
        arrived.Remove("startFractionalDay"); arrived.Remove("endFractionalDay"); arrived["visited"]=false;
        // Reloading the pre-move map materializes an empty modelState on the destination.
        if (!gate.ContainsKey("modelState") && arrived.ContainsKey("modelState")
            && arrived["modelState"] is Obj && ((Obj)arrived["modelState"]).Count==0)
            arrived.Remove("modelState");
        var prev=new Obj((Obj)b[j]); var diff=(Obj)prev["lastStoryLogicStateDiffs"];
        prev.Remove("lastStoryLogicStateDiffs");
        for (int k=0;k<a.Length;k++)
            if (!EqualTree(a[k], k==i ? arrived : k==j ? prev : b[k])) return false;
        var before=(Obj)state["InitialLogicContext"];
        var after=(Obj)((Obj)now["storyState"])["InitialLogicContext"];
        foreach (var key in new[]{"Variables","ReadCounts","SequenceElementIndices"}) {
            var merged=new Obj((Obj)before[key]);
            foreach (var item in (Obj)diff["Diff"+key]) merged[item.Key]=item.Value;
            if (!EqualTree(merged,after[key])) return false;
        }
        // Check the source save's own final variables, independently of the arrival diff.
        var actual=new Obj((Obj)before["Variables"]);
        foreach (Obj chunk in (object[])state["Chunks"]) {
            var delta=(Obj)chunk["LogicContextDiff"];
            if (delta.ContainsKey("DiffVariables"))
                foreach (var item in (Obj)delta["DiffVariables"]) actual[item.Key]=item.Value;
        }
        return (int)actual["starting_book"]==1 && EqualTree(actual,after["Variables"]);
    }
    static int Generation(string dir,string stem) {
        int high=-1;
        var re=new Regex("^"+Regex.Escape(stem)+@"\.([0-9]+)\.gz$",RegexOptions.IgnoreCase);
        foreach (string f in Directory.GetFiles(dir)) {
            var m=re.Match(Path.GetFileName(f));
            if (!m.Success) continue;
            int i=int.Parse(m.Groups[1].Value);
            if (i.ToString()!=m.Groups[1].Value) throw new InvalidDataException();
            high=Math.Max(high,i);
        }
        return high;
    }
    static string PathFor(string dir,string stem,int n) {
        return Path.Combine(dir,stem+"."+n+".gz");
    }
    static bool BookOneOnly(string dir) {
        return !Directory.GetFiles(dir).Any(p=>Path.GetFileName(p).StartsWith("sorcerySaveState2.json",StringComparison.OrdinalIgnoreCase))
            && !File.Exists(Path.Combine(dir,BookOne));
    }
    static void Preserve(string dir,byte[] bytes) {
        string file=Path.Combine(dir,Hash(bytes).Replace("-","")+".bak");
        if (!File.Exists(file)) Publish(file,bytes);
        if (!Read(file).SequenceEqual(bytes)) throw new InvalidDataException();
    }
    internal static string RestoreGate(string dir) {
        bool found=false;
        try {
            if (!Directory.Exists(dir)) return "skip";
            Regular(Path.GetDirectoryName(dir)); Regular(dir);
            if (!BookOneOnly(dir)) return "skip";
            int n=Generation(dir,BookOne);
            if (n<1) return "skip";
            string here=PathFor(dir,BookOne,n), prior=PathFor(dir,BookOne,n-1);
            var current=Read(here); var now=Decode(current);
            if (!Interrupted(now)) return "skip";
            found=true;
            const string pref="AP_UserDefaults.plist";
            int v=Generation(dir,pref);
            if (v<0) return "blocked";
            string cfg=PathFor(dir,pref,v); var settings=Read(cfg);
            if ((int)Decode(settings)["currentEpisode"]!=1) return "skip";
            var previous=Read(prior);
            if (!SameJourney(Decode(previous),now)) return "blocked";
            string safe=Path.Combine(dir,"KO_Gate_Backup");
            Directory.CreateDirectory(safe); Regular(safe);
            Preserve(safe,previous); Preserve(safe,current);
            if (!BookOneOnly(dir) || n!=Generation(dir,BookOne) || v!=Generation(dir,pref)
                || !Read(cfg).SequenceEqual(settings) || !Read(here).SequenceEqual(current)
                || !Read(prior).SequenceEqual(previous)) return "blocked";
            // Append only. The game sees an exact, playable pre-move save at the highest generation.
            Publish(PathFor(dir,BookOne,checked(n+1)),previous);
            return "restored";
        } catch (Exception) { return found ? "blocked" : "skip"; }
    }
}
