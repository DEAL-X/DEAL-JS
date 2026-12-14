using MiMFa.Engine.Model;
using System;
using System.Collections.Generic;
using System.Linq;

namespace MiMFa.Engine.JavaScript
{
    /// <summary>
    /// A registered keyword's metadata represented as a dictionary so its shape
    /// can be passed through script hosts without requiring a separate registry.
    /// </summary>
    public sealed class KeywordMetaData : Dictionary<string, object>
    {
        public KeywordMetaData(string name, IEnumerable<KeywordParameterMetaData> parameters = null)
            : base(StringComparer.Ordinal)
        {
            this["name"] = name;
            this["parameters"] = (parameters ?? Enumerable.Empty<KeywordParameterMetaData>())
                .Select(parameter => parameter.ToDictionary())
                .ToList();
        }
    }

    /// <summary>Metadata for one declared function or command parameter.</summary>
    public sealed class KeywordParameterMetaData
    {
        public string Name { get; private set; }
        public object Default { get; private set; }
        public bool HasDefault { get; private set; }

        public KeywordParameterMetaData(string name)
        {
            Name = name;
        }

        public KeywordParameterMetaData(string name, object defaultValue)
        {
            Name = name;
            Default = defaultValue;
            HasDefault = true;
        }

        /// <summary>
        /// Creates the agreed metadata shape. The "default" key is omitted
        /// entirely when the parameter has no default value.
        /// </summary>
        public Dictionary<string, object> ToDictionary()
        {
            var result = new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["name"] = Name
            };
            if (HasDefault) result["default"] = Default;
            return result;
        }
    }

}
