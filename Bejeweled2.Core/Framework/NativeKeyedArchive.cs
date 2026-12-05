namespace Sexy;

// Distinguish encodeObject:forKey: from primitive encodeInteger/Bool/Int64.
// Reference identity is retained across localUser/users/currentGame/boostedGame.
public sealed record NativeKeyedReference(object? Value);
public sealed class NativeKeyedSet(string className,string[] classes)
{
    public string ClassName {get;}=className;
    public string[] Classes {get;}=classes;
    public readonly List<object?> Items=[];
}
public sealed class NativeKeyedObject(string className,params string[] superclasses)
{
    public string ClassName {get;}=className;
    public string[] Classes {get;}=[className,..superclasses.Length==0?["NSObject"]:superclasses];
    public readonly Dictionary<string,object?> Fields=new(StringComparer.Ordinal);
    public void Object(string key,object? value)=>Fields[key]=new NativeKeyedReference(value);
    public void Primitive(string key,object? value)=>Fields[key]=value;
    public object? Get(string key)=>Fields.GetValueOrDefault(key) is NativeKeyedReference r?r.Value:Fields.GetValueOrDefault(key);
    public int Int(string key,int fallback=0)=>Get(key) is {} value?unchecked((int)Convert.ToInt64(value)):fallback;
    public long Long(string key,long fallback=0)=>Get(key) is {} value?Convert.ToInt64(value):fallback;
    public bool Bool(string key)=>Get(key) is {} value&&Convert.ToBoolean(value);
}

// NSKeyedArchiver's platform container, not an invented game save format.
// Native game encodeWithCoder methods supply exact class names/keys/types.
public static class NativeKeyedArchive
{
    public static byte[] Write(object? root)
    {
        var objects=new List<object?>{"$null"};var identities=new Dictionary<object,int>(ReferenceEqualityComparer.Instance);
        var classes=new Dictionary<string,NativePlistUid>();var rootId=Reference(root);
        return NativeBinaryPlist.Write(new Dictionary<string,object?>
        { ["$archiver"]="NSKeyedArchiver",["$version"]=100000,["$objects"]=objects,["$top"]=new Dictionary<string,object?>{["root"]=rootId} });

        NativePlistUid Reference(object? value)
        {
            if(value is null)return new(0);
            if(identities.TryGetValue(value,out int old))return new(unchecked((ulong)old));
            int index=objects.Count;objects.Add(null);identities.Add(value,index);object? encoded;
            if(value is NativeKeyedObject instance)
            {
                var fields=new Dictionary<string,object?>(StringComparer.Ordinal);
                foreach(var field in instance.Fields)fields.Add(field.Key,Inline(field.Value));
                fields.Add("$class",Class(instance.ClassName,instance.Classes));encoded=fields;
            }
            else if(value is NativeKeyedSet set)
                encoded=new Dictionary<string,object?>{["NS.objects"]=set.Items.Select(v=>(object?)Reference(v)).ToArray(),["$class"]=Class(set.ClassName,set.Classes)};
            else if(value is Dictionary<object,object?> dictionary)
            {
                encoded=new Dictionary<string,object?>{["NS.keys"]=dictionary.Keys.Select(k=>(object?)Reference(k)).ToArray(),
                    ["NS.objects"]=dictionary.Values.Select(v=>(object?)Reference(v)).ToArray(),["$class"]=Class("NSMutableDictionary",["NSMutableDictionary","NSDictionary","NSObject"])};
            }
            else if(value is IReadOnlyList<object?> array)
                encoded=new Dictionary<string,object?>{["NS.objects"]=array.Select(v=>(object?)Reference(v)).ToArray(),["$class"]=Class("NSMutableArray",["NSMutableArray","NSArray","NSObject"])};
            else encoded=value;
            objects[index]=encoded;return new(unchecked((ulong)index));
        }
        object? Inline(object? value)=>value switch
        {
            NativeKeyedReference reference=>Reference(reference.Value),
            IReadOnlyList<object?> array=>array.Select(Inline).ToArray(),
            Dictionary<string,object?> map=>map.ToDictionary(entry=>entry.Key,entry=>Inline(entry.Value),StringComparer.Ordinal),
            _=>value
        };
        NativePlistUid Class(string name,string[] hierarchy)
        {
            if(classes.TryGetValue(name,out var old))return old;
            var id=new NativePlistUid(unchecked((ulong)objects.Count));objects.Add(new Dictionary<string,object?>{["$classname"]=name,["$classes"]=hierarchy.Cast<object?>().ToArray()});
            classes.Add(name,id);return id;
        }
    }
    public static object? Read(byte[] bytes)
    {
        var document=(Dictionary<string,object?>)NativeBinaryPlist.Read(bytes)!;
        if(document.GetValueOrDefault("$archiver") is not string name||name!="NSKeyedArchiver")throw new InvalidDataException("Not an NSKeyedArchiver archive.");
        var objects=(List<object?>)document["$objects"]!;var cache=new Dictionary<ulong,object?>{{0,null}};
        return Resolve(((Dictionary<string,object?>)document["$top"]!)["root"]);
        object? Resolve(object? reference)
        {
            if(reference is not NativePlistUid uid)return reference;
            if(cache.TryGetValue(uid.Value,out var existing))return existing;
            object? raw=objects[checked((int)uid.Value)];
            if(raw is not Dictionary<string,object?> fields||fields.GetValueOrDefault("$class") is not NativePlistUid classId)
            {cache.Add(uid.Value,raw);return raw;}
            var cls=(Dictionary<string,object?>)objects[checked((int)classId.Value)]!;string type=(string)cls["$classname"]!;
            var hierarchy=((List<object?>)cls["$classes"]!).Cast<string>().ToArray();
            // Foundation may inline these values in $objects or encode its
            // class form. Accept both without exposing NSNumber/NSString
            // wrappers to the translated primitive getters.
            if(hierarchy.Contains("NSString")||hierarchy.Contains("NSData")||hierarchy.Contains("NSNumber"))
            {
                string? key=new[]{"NS.string","NS.data","NS.intval","NS.boolval","NS.real"}.FirstOrDefault(fields.ContainsKey);
                if(key is not null){var value=Resolve(fields[key]);cache.Add(uid.Value,value);return value;}
            }
            if(hierarchy.Contains("NSDictionary"))
            {
                var map=new Dictionary<object,object?>();cache.Add(uid.Value,map);
                var keys=(List<object?>)fields["NS.keys"]!;var values=(List<object?>)fields["NS.objects"]!;
                for(int i=0;i<keys.Count;i++)map.Add(Resolve(keys[i])!,Resolve(values[i]));return map;
            }
            if(hierarchy.Contains("NSSet"))
            {
                var set=new NativeKeyedSet(type,hierarchy);cache.Add(uid.Value,set);
                foreach(var value in (List<object?>)fields["NS.objects"]!)set.Items.Add(Resolve(value));return set;
            }
            if(hierarchy.Contains("NSArray"))
            {
                var array=new List<object?>();cache.Add(uid.Value,array);
                foreach(var value in (List<object?>)fields["NS.objects"]!)array.Add(Resolve(value));return array;
            }
            var instance=new NativeKeyedObject(type,hierarchy.Skip(1).ToArray());cache.Add(uid.Value,instance);
            foreach(var field in fields)if(field.Key!="$class")instance.Fields.Add(field.Key,Inline(field.Value));
            return instance;
        }
        object? Inline(object? value)=>value switch
        {
            NativePlistUid=>new NativeKeyedReference(Resolve(value)),
            List<object?> array=>array.Select(Inline).ToList(),
            Dictionary<string,object?> map=>map.ToDictionary(entry=>entry.Key,entry=>Inline(entry.Value),StringComparer.Ordinal),
            _=>value
        };
    }
}
