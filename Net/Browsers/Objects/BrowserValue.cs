using Newtonsoft.Json.Linq;
using System;

namespace MiMFa.Net.Browsers.Objects
{
    internal sealed class BrowserValue
    {
        public string Type { get; }
        public string Subtype { get; }
        public string ObjectId { get; }
        public JToken Value { get; }
        public string UnserializableValue { get; }
        public bool IsObject => !string.IsNullOrEmpty(ObjectId);

        public BrowserValue(string type, string subtype, string objectId, JToken value, string unserializableValue = null)
        {
            Type = type;
            Subtype = subtype;
            ObjectId = objectId;
            Value = value;
            UnserializableValue = unserializableValue;
        }

        public object ToClrValue()
        {
            switch (UnserializableValue)
            {
                case "NaN": return double.NaN;
                case "Infinity": return double.PositiveInfinity;
                case "-Infinity": return double.NegativeInfinity;
                case "-0": return -0d;
            }
            return BrowserPage.ToClrValue(Value);
        }
    }
}