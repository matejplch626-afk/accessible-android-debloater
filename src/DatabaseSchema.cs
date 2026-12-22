using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Collections.Generic;

namespace Aad {
// Both upstream formats consist of flat records containing strings and string arrays.
// Parse only that grammar. No runtime type names, comments, nested objects or ignored extra fields.
internal sealed class ListParser {
    static readonly UTF8Encoding utf8=new UTF8Encoding(false,true);
    static readonly string[] uadFields={"list","description","removal","neededBy","dependencies","labels","suggestions","leabel","labelid"};
    static readonly string[] adlFields={"id","label","description","removal","warning","suggestions","suppress","dependencies","required_by","web"};
    static readonly string[] arrays={"neededBy","dependencies","labels","required_by","web"};
    static readonly string[] knownDuplicates={"com.aura.oobe.kddi","com.aura.oobe.motorola","com.dti.motorola"};
    static readonly Regex identifier=new Regex(@"^[a-zA-Z0-9_.]{1,255}\z");
    readonly string raw;
    int pos;
    ListParser(byte[] data){raw=utf8.GetString(data);if(raw.Length>0&&raw[0]=='\uFEFF')pos++;}
    static void Require(bool good){if(!good)throw new InvalidDataException(Ui.BadData);}
    void Space(){while(pos<raw.Length&&" \t\r\n".IndexOf(raw[pos])>=0)pos++;}
    bool Take(char c){Space();if(pos>=raw.Length||raw[pos]!=c)return false;pos++;return true;}
    string Text(){
        Require(Take('"'));
        int start=pos;
        StringBuilder builder=null;
        while(pos<raw.Length){
            char c=raw[pos++];
            if(c=='"'){
                string value=builder==null?raw.Substring(start,pos-start-1):builder.Append(raw,start,pos-start-1).ToString();
                Require(value.Length<=16384&&value.IndexOf('\0')<0);
                if(builder!=null)utf8.GetByteCount(value);
                return value;
            }
            Require(c>=32);
            if(c!='\\')continue;
            if(builder==null)builder=new StringBuilder();
            builder.Append(raw,start,pos-start-1);
            Require(pos<raw.Length);
            char escape=raw[pos++];
            if(escape=='u'){
                Require(pos+4<=raw.Length);
                int number=0;
                for(int j=0;j<4;j++){
                    int digit="0123456789abcdef".IndexOf(Char.ToLowerInvariant(raw[pos++]));
                    Require(digit>=0);number=16*number+digit;
                }
                builder.Append((char)number);
            }else{
                int k="\"\\/bfnrt".IndexOf(escape);Require(k>=0);builder.Append("\"\\/\b\f\n\r\t"[k]);
            }
            start=pos;
        }
        throw new InvalidDataException(Ui.BadData);
    }
    string[] ArrayOfStrings(){
        Require(Take('['));var list=new List<string>();
        if(!Take(']')){
            do{Require(list.Count<512);list.Add(Text());}while(Take(','));
            Require(Take(']'));
        }
        return list.ToArray();
    }
    Catalog.Entry Record(bool uad){
        Require(Take('{'));var entry=new Catalog.Entry();
        var seen=new HashSet<string>(StringComparer.Ordinal);
        do{
            string k=Text();Require((uad?uadFields:adlFields).Contains(k)&&seen.Add(k)&&Take(':'));
            if(arrays.Contains(k)){
                string[] items=ArrayOfStrings();
                if(k=="neededBy")entry.neededBy=items;
                if(k=="required_by")entry.required_by=items;
                if(k=="dependencies")entry.dependencies=items;
            }else{
                string v=Text();
                switch(k){
                    case "id":entry.id=v;break;
                    case "description":entry.description=v;break;
                    case "label":entry.label=v;break;
                    case "removal":entry.removal=v;break;
                    case "warning":entry.warning=v;break;
                    case "suggestions":entry.suggestions=v;break;
                    case "suppress":entry.suppress=v;break;
                }
            }
        }while(Take(','));
        Require(Take('}')&&entry.description!=null);
        if(uad)Require(entry.neededBy!=null&&entry.dependencies!=null&&seen.Contains("labels")&&seen.Contains("list")&&
            new[]{"Recommended","Advanced","Expert","Unsafe"}.Contains(entry.removal));
        else Require(entry.id!=null&&new[]{"delete","replace","caution","unsafe"}.Contains(entry.removal));
        return entry;
    }
    internal static void Read(byte[] data, bool uad,Dictionary<string,Catalog.Entry> result,int floor){
        var input=new ListParser(data);
        int start=result.Count;var duplicates=new HashSet<string>();
        Require(input.Take(uad?'{':'['));
        do{
            string id=null;
            if(uad){id=input.Text();Require(input.Take(':'));}
            var e=input.Record(uad);if(!uad)id=e.id;
            Require(identifier.IsMatch(id)&&result.Count<16000);
            Catalog.Entry existing;
            if(result.TryGetValue(id,out existing)){
                // Three duplicate pairs exist in the original UAD file. Only their list and prose differ.
                Require(uad&&knownDuplicates.Contains(id)&&duplicates.Add(id)&&
                    SameDecision(existing,e)&&existing.removal=="Recommended"&&e.neededBy.Length==0&&
                    e.dependencies.Length==0&&!Catalog.RiskyDescription(existing.description)&&!Catalog.RiskyDescription(e.description));
            }
            result[id]=e;
        }while(input.Take(','));
        Require(input.Take(uad?'}':']'));
        input.Space();Require(input.pos==input.raw.Length&&result.Count-start>=floor);
    }
    static bool Equal(string[] a,string[] b){return (a??new string[0]).SequenceEqual(b??new string[0]);}
    internal static bool SameDecision(Catalog.Entry a,Catalog.Entry b){
        return a.removal==b.removal&&a.warning==b.warning&&a.suppress==b.suppress&&a.suggestions==b.suggestions&&
            Equal(a.neededBy,b.neededBy)&&Equal(a.required_by,b.required_by)&&Equal(a.dependencies,b.dependencies);
    }
}
internal sealed partial class Catalog {
    internal readonly HashSet<string> Withheld=new HashSet<string>(StringComparer.Ordinal);
    internal int DecisionCount {get{return Names.Count-Withheld.Count;}}
    internal static bool RiskyDescription(string s){return assistiveText.IsMatch(s)||sensitiveText.IsMatch(s);}
    // Keep historical Names and Origin so even a new veto cannot destroy the user's recovery records.
    // The original catalogue is the maximum grant. Remote data may tighten it, never expand it.
    void Restrict(Dictionary<string,Entry> original,Dictionary<string,Entry> next){
        foreach(var p in Names.Keys){
            Entry old,now;
            bool had=original.TryGetValue(p,out old),has=next.TryGetValue(p,out now);
            if(had!=has||(has&&(!ListParser.SameDecision(old,now)||
                ((old.description!=now.description||old.label!=now.label)&&RiskyDescription(now.label+" "+now.description)))))
                Withheld.Add(p);
        }
    }
    static void CheckOverlap(Dictionary<string,Entry> original,Dictionary<string,Entry> next){
        if(original.Keys.Count(next.ContainsKey)*10<original.Count*9||next.Count>original.Count*2)
            throw new InvalidDataException(Ui.BadData);
    }
    void Overlay(byte[][] bytes,Dictionary<string,Entry> source,Dictionary<string,Entry> secondary){
        if(bytes.Length!=6)throw new InvalidDataException(Ui.BadData);
        var u=new Dictionary<string,Entry>(StringComparer.Ordinal);
        var a=new Dictionary<string,Entry>(StringComparer.Ordinal);
        int[] minimum={4800,220,180,150,350,3300};
        for(int i=0;i<6;i++)ListParser.Read(bytes[i],i==0,i==0?u:a,minimum[i]);
        CheckOverlap(source,u);CheckOverlap(secondary,a);
        Restrict(source,u);Restrict(secondary,a);
        if(DecisionCount*10<Names.Count*8)throw new InvalidDataException(Ui.BadData);
        foreach(var pair in a){
            if(!display.ContainsKey(pair.Key)&&!Names.ContainsKey(pair.Key)&&Label(pair.Key,pair.Value)==pair.Value.label)
                display.Add(pair.Key,pair.Value.label);
        }
        Total=u.Count;Secondary=a.Count;
    }
}
}
