using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using MiMFa.Engine.Model;
using MiMFa.Engine.Walker;

namespace MiMFa.Engine.DEAL.JS
{
    public class Generator : MiMFa.Engine.JavaScript.Generator
    {
        public new Engine Engine { get; set; }

        public override bool Initialize(MiMFa.Engine.Engine engine)
        {
            if (engine != null) base.Initialize(Engine = engine as Engine);
            return true;
        }

        protected override string GenerateStructureCode(Node node, NodeWalker walker)
        {
            var code = base.GenerateStructureCode(node, walker);
            if (node == null || !node.Is(NodeType.DefineStructure) ||
                (node.Token == null || !node.Token.Is("function", "async function", "function*")) ||
                node.Children == null || node.Children.Count == 0)
                return code;

            var name = node.Children[0]?.Token?.Value;
            if (string.IsNullOrWhiteSpace(name) || !System.Text.RegularExpressions.Regex.IsMatch(name, @"^[A-Za-z_$][A-Za-z0-9_$]*$"))
                return code;

            var keyword = Engine?.Keywords?.Get(name)?.FirstLeaf() ??
                          Engine?.GetFunctionCommand(name)?.FirstLeaf() ??
                          Engine?.GetDefinitionCommand(name)?.FirstLeaf();
            if (keyword?.MetaData == null) return code;

            var metadata = JsonConvert.SerializeObject(keyword.MetaData);
            return code + NewLine() + "DEAL.register(" + name + ", " + metadata + ");";
        }
    }
}
