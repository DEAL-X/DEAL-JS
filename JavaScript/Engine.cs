using MiMFa.Net;
using MiMFa.Net.Transfers;
using MiMFa.Net.Browsers;
using MiMFa.Engine.Model;
using MiMFa.Engine.Stage;
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using MiMFa.Core.Resources;
using System.Linq;

namespace MiMFa.Engine.JavaScript
{
    public class Engine : MiMFa.Engine.Engine
    {
        public Keywords Keywords { get; } = new Keywords("", TokenType.Unknown, -1);

        public Transfer Transfer { get; set; }
        public Browser Browser { get; set; }
        public XmlQuery XmlQuery { get; } = new XmlQuery();

        public Engine(StageBase[] compileStages = null, StageBase executeStage = null, Options options = null, ResourceProvider resourceProvider = null)
            : base(compileStages ?? new StageBase[] {
                    new Tokenizer(),
                    new Preprocessor(),
                    new Parser(),
                    new Assembler(),
                    new Generator()
                }, executeStage, options ?? new Options(), resourceProvider ?? new UniversalResourceProvider() { DefaultExtension = ".js"})
        {
            Transfer = new Transfer { Resource = Resource };
            Browser = new Browser { Resource = Resource };
        }
        public override void Dispose()
        {
            Browser?.Final();
            Transfer?.Final();
            base.Dispose();
        }

        public virtual bool SetKeyword(Node node, object metadata = null) => Keywords.Set(node.Token.Type, node.Location, metadata, node.Token.Value.Split('.').Select(n => new KeyValuePair<string, string>(n, n)).ToArray());
        public virtual Keywords GetKeyword(string name) => Keywords.Get(name.Split('.'));
        public virtual Keywords GetKeyword(string name, TokenType type) => Keywords.Get(type, name.Split('.'));

        public virtual bool IsIndependent(Node node) => !node.Is(NodeType.BlockStructure, NodeType.CallStructure, NodeType.DefineStructure) && node.Is(NodeType.Program, NodeType.Structure, NodeType.Independ);
        public virtual bool IsDependent(Node node) => node.Is(NodeType.Append, NodeType.Prepend, NodeType.Depend, NodeType.Chunk, NodeType.BlockStructure, NodeType.CallStructure, NodeType.DefineStructure);
        public virtual bool IsAppendent(Node node) => node.Is(NodeType.Append, NodeType.Chunk, NodeType.BlockStructure, NodeType.CallStructure);
        public virtual bool IsPrependent(Node node) => !node.Is(NodeType.BlockStructure) && node.Is(NodeType.Prepend, NodeType.Chunk, NodeType.CallStructure, NodeType.DefineStructure);

        public virtual bool IsFlag(Node node) => IsFlag(node?.Token);
        public virtual bool IsFlag(Token token) => token != null && token.Is(TokenType.End | TokenType.Scope);

        /// <summary>
        /// Like --, ++, new, will, async, class, await, etc.
        /// </summary>
        public virtual bool IsInitializers(Node node) => IsInitializers(node?.Token);
        public virtual bool IsInitializers(Token token) => token != null && token.Is(TokenType.Start, TokenType.Prefix);
        /// <summary>
        /// Like (, [, ===, *=, ++, --, etc.
        /// </summary>
        public virtual bool IsConnectors(Node node) => node != null && (IsConnectors(node.Token) || (false && node.Is(TokenType.Comment) && node.Is(NodeType.Prepend)));
        public virtual bool IsConnectors(Token token) => token != null && (token.Is("[", "(") || token.Is(TokenType.Middle | TokenType.Symbol, TokenType.Suffix | TokenType.Symbol));
        /// <summary>
        /// Like ++, --, ., ?., !., where, order, then, otherwise, etc.
        /// </summary>
        public virtual bool IsComplementors(Node node) => IsComplementors(node?.Token);
        public virtual bool IsComplementors(Token token) => token != null && token.Is(TokenType.Suffix, TokenType.ConcatenatorSymbol);
        /// <summary>
        /// Like as, is, be, *, +, *=, ==, etc.
        /// </summary>
        public virtual bool IsMediators(Node node) => IsMediators(node?.Token);
        public virtual bool IsMediators(Token token) => token != null && token.Is(TokenType.Middle);
        /// <summary>
        /// , and ;
        /// </summary>
        public virtual bool IsSeparators(Node node) => IsSeparators(node?.Token);
        public virtual bool IsSeparators(Token token) => token != null && token.Is(TokenType.DelimiterSymbol, TokenType.TerminatorSymbol);
        /// <summary>
        /// ,
        /// </summary>
        public virtual bool IsDelimiters(Node node) => IsDelimiters(node?.Token);
        public virtual bool IsDelimiters(Token token) => token != null && token.Is(TokenType.DelimiterSymbol);
        /// <summary>
        /// Like ;, }, ), ]
        /// </summary>
        public virtual bool IsFinalizers(Node node) => IsFinalizers(node?.Token);
        public virtual bool IsFinalizers(Token token) => token != null && token.Is(TokenType.End, TokenType.TerminatorSymbol);
        /// <summary>
        /// Like if, for, ;, switch, etc.
        /// </summary>
        public virtual bool IsOrganizers(Node node) => IsOrganizers(node?.Token);
        public virtual bool IsOrganizers(Token token) => token != null && token.Is(TokenType.Statement, TokenType.TerminatorSymbol);
    }
}
