using MiMFa.Engine.Model;
using System;
using System.Collections.Generic;
using System.Linq;

namespace MiMFa.Engine.JavaScript
{
    public class Keywords : Dictionary<string, Keywords>
    {
        private readonly Dictionary<string, Stack<Keywords>> Shadowed = new Dictionary<string, Stack<Keywords>>();
        // Multiple declarations of the same name can coexist in one lexical scope
        // when they have different accessibility. The dictionary entry remains the
        // parser-facing primary definition; these alternatives are used by resolution.
        private readonly List<Keywords> Alternatives = new List<Keywords>();

        public string Name { get; set; }
        public string OriginalName { get; set; }
        public string NamespaceName { get; set; }
        public string Accessibility { get; set; }
        public int Locality { get; set; }
        public TokenType Type { get; set; }
        public object MetaData { get; set; } = null;

        public Keywords(string name, TokenType type, int locality)
        {
            Name = name;
            OriginalName = name;
            NamespaceName = "";
            Accessibility = "";
            Type = type;
            Locality = locality;
        }

        private Keywords CloneTree()
        {
            var clone = new Keywords(Name, Type, Locality)
            {
                OriginalName = OriginalName,
                NamespaceName = NamespaceName,
                Accessibility = Accessibility,
                MetaData = MetaData
            };
            foreach (var item in this)
                clone[item.Key] = item.Value?.CloneTree();
            clone.Alternatives.AddRange(Alternatives.Select(item => item.CloneTree()));
            foreach (var item in Shadowed)
            {
                var stack = new Stack<Keywords>();
                foreach (var shadowed in item.Value.Reverse())
                    stack.Push(shadowed.CloneTree());
                clone.Shadowed[item.Key] = stack;
            }
            return clone;
        }

        private void SetEntry(string key, string name, TokenType type, int locality, object metadata)
        {
            if (TryGetValue(key, out var current))
            {
                // A registration in a deeper assembler scope shadows the previous
                // entry. Keep the complete subtree so removing the inner scope can
                // restore the exact outer registration and its metadata.
                if (current.Locality != locality)
                {
                    if (!Shadowed.TryGetValue(key, out var stack))
                        Shadowed[key] = stack = new Stack<Keywords>();
                    stack.Push(current.CloneTree());
                    // The new scope starts with its own definitions, not the
                    // accessibility alternatives belonging to the shadowed scope.
                    current.Alternatives.Clear();
                }
                current.Name = name;
                current.Type = type;
                current.Locality = locality;
                current.MetaData = metadata;
            }
            else this[key] = new Keywords(name, type, locality) { MetaData = metadata };
        }

        public virtual Keywords FirstLeaf() => Count > 0 ? this.First().Value ?? this : this;
        public virtual Keywords LastLeaf() => Count > 0 ? Values.Last()?.LastLeaf() ?? this : this;
        public virtual int Depth() => Count > 0 ? Values.Select(v => v?.Depth() ?? 0).Max() + 1 : 0;
        public virtual string Namespace(int index = 0, string separator = ".") => index < Count ? string.Join(string.IsNullOrWhiteSpace(Name) ? "" : separator, Name, Values.ElementAt(index)?.Namespace(index, separator)) : Name;

        public virtual bool Has(params string[] keysHierarchy) => Get(keysHierarchy) != null;
        public virtual bool Has(string name, TokenType type) => Get(name, type) != null;

        public virtual Keywords Get(TokenType type, params string[] keysHierarchy)
        {
            if (keysHierarchy.Length == 0)
                if (type != (Type & type)) return null;
                else return CloneShallow();
            if (TryGetValue(keysHierarchy[0], out var keyword))
            {
                var nested = keyword.Get(type, keysHierarchy.Skip(1).ToArray());
                if (nested != null)
                {
                    var result = CloneShallow();
                    result.MetaData = nested.MetaData;
                    result.OriginalName = nested.OriginalName;
                    result.NamespaceName = nested.NamespaceName;
                    result.Accessibility = nested.Accessibility;
                    result.Add(keyword.Name.ToLowerInvariant(), nested);
                    return result;
                }
            }
            return null;
        }

        public virtual Keywords Get(params string[] keysHierarchy)
        {
            if (keysHierarchy.Length == 0) return CloneShallow();
            if (TryGetValue(keysHierarchy[0], out var keyword))
            {
                var nested = keyword.Get(keysHierarchy.Skip(1).ToArray());
                if (nested != null)
                {
                    var result = CloneShallow();
                    result.MetaData = nested.MetaData;
                    result.OriginalName = nested.OriginalName;
                    result.NamespaceName = nested.NamespaceName;
                    result.Accessibility = nested.Accessibility;
                    result.Add(keyword.Name.ToLowerInvariant(), nested);
                    return result;
                }
            }
            return null;
        }

        public virtual Keywords Get(params int[] localitiesHierarchy)
        {
            if (localitiesHierarchy.Length == 0) return CloneShallow();
            var locality = localitiesHierarchy[0];
            var found = this.FirstOrDefault(k => k.Value.Locality == locality).Value?.Get(localitiesHierarchy.Skip(1).ToArray());
            if (found != null)
            {
                var result = CloneShallow();
                result.MetaData = found.MetaData;
                result.OriginalName = found.OriginalName;
                result.NamespaceName = found.NamespaceName;
                result.Accessibility = found.Accessibility;
                result.Add(found.Name.ToLowerInvariant(), found);
                return result;
            }
            return null;
        }

        public virtual Keywords Get(params TokenType[] typeHierarchy)
        {
            if (typeHierarchy.Length == 0) return CloneShallow();
            var type = typeHierarchy[0];
            var found = this.FirstOrDefault(k => (k.Value.Type & type) == type).Value?.Get(typeHierarchy.Skip(1).ToArray());
            if (found != null)
            {
                var result = CloneShallow();
                result.MetaData = found.MetaData;
                result.OriginalName = found.OriginalName;
                result.NamespaceName = found.NamespaceName;
                result.Accessibility = found.Accessibility;
                result.Add(found.Name.ToLowerInvariant(), found);
                return result;
            }
            return null;
        }

        private Keywords CloneShallow() => new Keywords(Name, Type, Locality)
        {
            OriginalName = OriginalName,
            NamespaceName = NamespaceName,
            Accessibility = Accessibility,
            MetaData = MetaData
        };

        public virtual IEnumerable<Keywords> GetDefinitions(params string[] keysHierarchy)
        {
            if (keysHierarchy == null) yield break;
            if (keysHierarchy.Length == 0)
            {
                yield return CloneShallow();
                foreach (var alternative in Alternatives)
                    yield return alternative.CloneShallow();
                yield break;
            }

            if (!TryGetValue(keysHierarchy[0], out var keyword) || keyword == null)
                yield break;

            foreach (var definition in keyword.GetDefinitions(keysHierarchy.Skip(1).ToArray()))
                yield return definition;
        }



        public virtual Keywords Get(string name, TokenType type)
        {
            if (ContainsKey(name) && ((this[name].Type & type) == type))
                return this[name];
            return null;
        }

        public virtual bool Set(Node node, object metaData = null) => Set(node.Token.Value, node, metaData);
        public virtual bool Set(string key, Node node, object metaData = null) => Set(key, node.Token.Value, node.Token.Type, node.Location, metaData);

        public virtual bool Set(string name, TokenType type, int location, object metaData = null)
        {
            if (string.IsNullOrEmpty(name)) return false;
            var names = name.Split('.');
            var pairs = names.Select(n => new KeyValuePair<string, string>(n, n)).ToArray();
            return Set(type, location, metaData, pairs);
        }

        public virtual bool Set(string key, string name, TokenType type, int location, object metaData = null)
        {
            if (string.IsNullOrEmpty(key)) return false;
            SetEntry(key, name, type, location, metaData);
            return true;
        }

        public virtual bool Set(TokenType type, int location, params KeyValuePair<string, string>[] keyNames)
            => Set(type, location, null, keyNames);

        public virtual bool Set(TokenType type, int location, object metaData, params KeyValuePair<string, string>[] keyNames)
        {
            if (keyNames == null || keyNames.Length == 0) return false;
            var current = this;
            for (int i = 0; i < keyNames.Length; i++)
            {
                var item = keyNames[i];
                current.SetEntry(item.Key, item.Value, type, location, metaData);
                current = current[item.Key];
            }
            return true;
        }

        public virtual bool Set(TokenType type, int location, object metaData, string namespaceName, string accessibility, params KeyValuePair<string, string>[] keyNames)
        {
            if (keyNames == null || keyNames.Length == 0) return false;

            var current = this;
            for (int i = 0; i < keyNames.Length - 1; i++)
            {
                var item = keyNames[i];
                current.SetEntry(item.Key, item.Value, type, location, metaData);
                current = current[item.Key];
            }

            var leaf = keyNames[keyNames.Length - 1];
            if (!current.TryGetValue(leaf.Key, out var entry))
            {
                entry = new Keywords(leaf.Value, type, location);
                current[leaf.Key] = entry;
            }
            else if (entry.Locality != location)
            {
                // Preserve the outer scope before replacing it with this declaration.
                current.SetEntry(leaf.Key, leaf.Value, type, location, metaData);
                entry = current[leaf.Key];
            }
            else if (!string.Equals(entry.Accessibility ?? "", accessibility ?? "", StringComparison.OrdinalIgnoreCase))
            {
                entry = entry.Alternatives.FirstOrDefault(item =>
                    string.Equals(item.Accessibility ?? "", accessibility ?? "", StringComparison.OrdinalIgnoreCase));
                if (entry == null)
                {
                    entry = new Keywords(leaf.Value, type, location);
                    current[leaf.Key].Alternatives.Add(entry);
                }
            }

            entry.Name = leaf.Value;
            entry.OriginalName = leaf.Value;
            entry.Type = type;
            entry.Locality = location;
            entry.NamespaceName = namespaceName ?? "";
            entry.Accessibility = accessibility ?? "";
            entry.MetaData = metaData;
            return true;
        }

        public virtual bool Set(Keywords keyword)
        {
            if (keyword == null) return false;
            SetEntry(keyword.Name, keyword.Name, keyword.Type, keyword.Locality, keyword.MetaData);
            foreach (var child in keyword)
                this[keyword.Name][child.Key] = child.Value?.CloneTree();
            return true;
        }

        public virtual bool Remove(Keywords keyword)
        {
            if (keyword == null) return false;
            return Remove(keyword.Name);
        }

        public virtual int RemoveAll(TokenType type)
        {
            var keys = Keys.ToArray();
            int count = 0;
            foreach (var key in keys)
                if (((this[key].Type & type) == type) && Remove(key))
                    count++;
            return count;
        }

        public virtual int RemoveAll(int fromLocality = 1)
        {
            int count = 0;
            foreach (var key in Keys.ToArray())
            {
                if (!TryGetValue(key, out var current)) continue;

                // Namespace nodes contain registrations at multiple lexical depths.
                // Prune their descendants too; checking only the root leaves stale
                // nested symbols available to later compilations and scopes.
                if (current.Locality < fromLocality)
                    count += current.RemoveAll(fromLocality);

                count += current.Alternatives.RemoveAll(item => item.Locality >= fromLocality);

                while (TryGetValue(key, out current) && current.Locality >= fromLocality)
                {
                    if (Shadowed.TryGetValue(key, out var stack) && stack.Count > 0)
                    {
                        this[key] = stack.Pop();
                        if (stack.Count == 0) Shadowed.Remove(key);
                    }
                    else
                    {
                        Remove(key);
                        break;
                    }
                    count++;
                    if (TryGetValue(key, out current))
                    {
                        count += current.Alternatives.RemoveAll(item => item.Locality >= fromLocality);
                        if (current.Locality < fromLocality)
                            count += current.RemoveAll(fromLocality);
                    }
                }
            }
            return count;
        }

        public override string ToString() => Namespace();
    }
}