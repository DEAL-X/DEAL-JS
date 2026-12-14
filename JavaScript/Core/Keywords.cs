using MiMFa.Engine.Model;
using System;
using System.Collections.Generic;
using System.Linq;

namespace MiMFa.Engine.JavaScript
{
    public class Keywords : Dictionary<string, Keywords>
    {
        public string Name { get; set; }
        public int Locality { get; set; }
        public TokenType Type { get; set; }
        public object MetaData { get; set; } = null;

        public Keywords(string name, TokenType type, int locality)
        {
            Name = name;
            Type = type;
            Locality = locality;
        }

        public virtual Keywords FirstLeaf() => Count > 0 ? this.First().Value ?? this : this;
        public virtual Keywords LastLeaf() => Count > 0 ? Values.Last()?.LastLeaf() ?? this : this;
        public virtual int Depth() => Count > 0 ? Values.Select(v => v?.Depth() ?? 0).Max() + 1 : 0;
        public virtual string Namespace(int index = 0, string separator = ".") => index < Count ? string.Join(separator, Name, Values.ElementAt(index)?.Namespace(index, separator)) : Name;

        public virtual bool Has(params string[] keysHierarchy) => Get(keysHierarchy) != null;
        public virtual bool Has(string name, TokenType type) => Get(name, type) != null;

        private Keywords FindReference(params string[] keysHierarchy)
        {
            var current = this;
            if (keysHierarchy == null) return null;
            foreach (var key in keysHierarchy)
            {
                if (key == null || !current.TryGetValue(key, out var next)) return null;
                current = next;
            }
            return current;
        }

        public virtual object GetMetaData(params string[] keysHierarchy)
        {
            return FindReference(keysHierarchy)?.MetaData;
        }

        public virtual T GetMetaData<T>(params string[] keysHierarchy) where T : class
        {
            return GetMetaData(keysHierarchy) as T;
        }

        public virtual bool SetMetaData(object metaData, params string[] keysHierarchy)
        {
            var target = FindReference(keysHierarchy);
            if (target == null) return false;
            target.MetaData = metaData;
            return true;
        }

        private Keywords CopyRoot()
        {
            return new Keywords(Name, Type, Locality) { MetaData = MetaData };
        }

        public virtual Keywords Get(params string[] keysHierarchy)
        {
            if (keysHierarchy.Length == 0) return CopyRoot();

            if (TryGetValue(keysHierarchy[0], out var keyword))
            {
                var nested = keyword.Get(keysHierarchy.Skip(1).ToArray());
                if (nested != null)
                {
                    var result = CopyRoot();
                    result.Add(keyword.Name.ToLower(), nested);
                    return result;
                }
            }
            return null;
        }

        public virtual Keywords Get(params int[] localitiesHierarchy)
        {
            if (localitiesHierarchy.Length == 0) return CopyRoot();

            var locality = localitiesHierarchy[0];
            var found = this.FirstOrDefault(k => k.Value.Locality == locality).Value?.Get(localitiesHierarchy.Skip(1).ToArray());
            if (found != null)
            {
                var result = CopyRoot();
                result.Add(found.Name.ToLower(), found);
                return result;
            }
            return null;
        }

        public virtual Keywords Get(params TokenType[] typeHierarchy)
        {
            if (typeHierarchy.Length == 0) return CopyRoot();

            var type = typeHierarchy[0];
            var found = this.FirstOrDefault(k => (k.Value.Type & type) == type).Value?.Get(typeHierarchy.Skip(1).ToArray());
            if (found != null)
            {
                var result = CopyRoot();
                result.Add(found.Name.ToLower(), found);
                return result;
            }
            return null;
        }

        public virtual Keywords Get(string name, TokenType type)
        {
            if (ContainsKey(name) && ((this[name].Type & type) == type))
                return this[name];
            return null;
        }

        public virtual bool Set(Node node, object metaData = null) => Set(node.Token.Value, node, metaData);
        public virtual bool Set(string key, Node node, object metaData = null) => Set(key, node.Token.Value, node.Token.Type, node.Location, metaData);
        public virtual bool Set(string name, TokenType type, int location, object metaData = null) => Set(name, name, type, location, metaData);

        public virtual bool Set(string key, string name, TokenType type, int location, object metaData = null)
        {
            if (key == null) return false;
            if (ContainsKey(key))
            {
                this[key].Name = name;
                this[key].Type = type;
                this[key].Locality = location;
                this[key].MetaData = metaData;
            }
            else
                this[key] = new Keywords(name, type, location) { MetaData = metaData };
            return true;
        }

        public virtual bool Set(TokenType type, int location, params KeyValuePair<string, string>[] keyNames)
        {
            return Set(type, location, null, keyNames);
        }

        /// <summary>
        /// Registers a hierarchical keyword and attaches metadata to its leaf.
        /// Intermediate namespace nodes retain their existing metadata.
        /// </summary>
        public virtual bool Set(TokenType type, int location, object metaData, params KeyValuePair<string, string>[] keyNames)
        {
            if (keyNames == null || keyNames.Length == 0) return false;

            var current = this;
            for (var i = 0; i < keyNames.Length; i++)
            {
                var item = keyNames[i];
                if (string.IsNullOrEmpty(item.Key)) return false;

                if (!current.TryGetValue(item.Key, out var child))
                {
                    child = new Keywords(item.Value, type, location);
                    current[item.Key] = child;
                }
                else
                {
                    child.Name = item.Value;
                    child.Type = type;
                    child.Locality = location;
                }

                if (i == keyNames.Length - 1 && metaData != null)
                    child.MetaData = metaData;

                current = child;
            }
            return true;
        }

        public virtual bool Set(Keywords keyword)
        {
            if (keyword == null) return false;
            this[keyword.Name] = keyword;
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
            var count = 0;
            foreach (var key in keys)
                if (((this[key].Type & type) == type) && Remove(key))
                    count++;
            return count;
        }

        public virtual int RemoveAll(int fromLocality = 1)
        {
            var keys = Keys.ToArray();
            var count = 0;
            foreach (var key in keys)
                if (this[key].Locality >= fromLocality && Remove(key))
                    count++;
            return count;
        }

        public override string ToString() => Namespace();
    }
}
