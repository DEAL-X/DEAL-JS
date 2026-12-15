using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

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

        protected override string GenerateProgramCode(MiMFa.Engine.Model.Node node, MiMFa.Engine.Walker.NodeWalker walker)
        {
            return RewriteNamedCalls(base.GenerateProgramCode(node, walker));
        }

        // Named arguments are a DEAL call-site feature. Rewrite only calls that
        // actually contain a top-level name:value argument; ordinary JS calls
        // remain byte-for-byte unchanged.
        private static string RewriteNamedCalls(string source)
        {
            if (string.IsNullOrEmpty(source)) return source;
            var openings = Regex.Matches(source,
                @"(?<callee>[A-Za-z_$][\\w$]*(?:\\s*\\.\\s*[A-Za-z_$][\\w$]*)*)\\s*\\(")
                .Cast<Match>()
                .Select(m => m.Index + m.Length - 1)
                .OrderByDescending(i => i)
                .ToArray();

            foreach (var opening in openings)
            {
                if (opening >= source.Length || source[opening] != '(' || !IsCodePosition(source, opening)) continue;
                var prefix = source.Substring(0, opening);
                var calleeMatch = Regex.Match(prefix,
                    @"(?<callee>[A-Za-z_$][\\w$]*(?:\\s*\\.\\s*[A-Za-z_$][\\w$]*)*)\\s*$");
                if (!calleeMatch.Success) continue;
                var callee = calleeMatch.Groups["callee"].Value.Trim();
                var before = prefix.Substring(0, calleeMatch.Index).TrimEnd();
                var previousWord = Regex.Match(before, @"([A-Za-z_$][\\w$]*)\\s*$");
                if (previousWord.Success && new[] { "function", "if", "for", "while", "switch", "catch", "with", "new", "typeof", "void", "delete" }
                    .Contains(previousWord.Groups[1].Value)) continue;

                var closing = FindCallClose(source, opening);
                if (closing < 0) continue;
                var arguments = SplitCallArguments(source.Substring(opening + 1, closing - opening - 1));
                if (arguments.Count == 0) continue;

                var entries = new List<string>();
                var hasNamed = false;
                for (int i = 0; i < arguments.Count; i++)
                {
                    var argument = arguments[i].Trim();
                    var named = Regex.Match(argument, @"^(?<name>[A-Za-z_$][\\w$]*)\\s*:\\s*(?<value>[\\s\\S]+)$");
                    if (named.Success)
                    {
                        hasNamed = true;
                        entries.Add(named.Groups["name"].Value + ": " + named.Groups["value"].Value.Trim());
                    }
                    else
                        entries.Add(i.ToString(System.Globalization.CultureInfo.InvariantCulture) + ": " + argument);
                }
                if (!hasNamed) continue;

                var member = Regex.Match(callee, @"^(?<receiver>[\\s\\S]+)\\.\\s*(?<member>[A-Za-z_$][\\w$]*)$");
                var callable = member.Success
                    ? callee + ".bind(" + member.Groups["receiver"].Value.Trim() + ")"
                    : callee;
                var receiver = member.Success ? "" : ", this";
                var rewritten = "DEAL.invoke(" + callable + ", { " + string.Join(", ", entries) + " }" + receiver + ")";
                source = source.Substring(0, calleeMatch.Index) + rewritten + source.Substring(closing + 1);
            }
            return source;
        }

        private static bool IsCodePosition(string source, int target)
        {
            char quote = '\\0';
            bool escaped = false, lineComment = false, blockComment = false;
            for (int i = 0; i < target; i++)
            {
                char c = source[i], next = i + 1 < target ? source[i + 1] : '\\0';
                if (lineComment) { if (c == '\\n') lineComment = false; continue; }
                if (blockComment) { if (c == '*' && next == '/') { blockComment = false; i++; } continue; }
                if (quote != '\\0')
                {
                    if (escaped) escaped = false;
                    else if (c == '\\\\') escaped = true;
                    else if (c == quote) quote = '\\0';
                    continue;
                }
                if (c == '/' && next == '/') { lineComment = true; i++; continue; }
                if (c == '/' && next == '*') { blockComment = true; i++; continue; }
                if (c == '"' || c == '\\'' || c == '`') quote = c;
            }
            return quote == '\\0' && !lineComment && !blockComment;
        }

        private static int FindCallClose(string source, int opening)
        {
            int depth = 0;
            char quote = '\\0';
            bool escaped = false, lineComment = false, blockComment = false;
            for (int i = opening; i < source.Length; i++)
            {
                char c = source[i], next = i + 1 < source.Length ? source[i + 1] : '\\0';
                if (lineComment) { if (c == '\\n') lineComment = false; continue; }
                if (blockComment) { if (c == '*' && next == '/') { blockComment = false; i++; } continue; }
                if (quote != '\\0')
                {
                    if (escaped) escaped = false;
                    else if (c == '\\\\') escaped = true;
                    else if (c == quote) quote = '\\0';
                    continue;
                }
                if (c == '/' && next == '/') { lineComment = true; i++; continue; }
                if (c == '/' && next == '*') { blockComment = true; i++; continue; }
                if (c == '"' || c == '\\'' || c == '`') { quote = c; continue; }
                if (c == '(') depth++;
                else if (c == ')' && --depth == 0) return i;
            }
            return -1;
        }

        private static List<string> SplitCallArguments(string source)
        {
            var result = new List<string>();
            int start = 0, round = 0, square = 0, curly = 0;
            char quote = '\\0';
            bool escaped = false, lineComment = false, blockComment = false;
            for (int i = 0; i < source.Length; i++)
            {
                char c = source[i], next = i + 1 < source.Length ? source[i + 1] : '\\0';
                if (lineComment) { if (c == '\\n') lineComment = false; continue; }
                if (blockComment) { if (c == '*' && next == '/') { blockComment = false; i++; } continue; }
                if (quote != '\\0')
                {
                    if (escaped) escaped = false;
                    else if (c == '\\\\') escaped = true;
                    else if (c == quote) quote = '\\0';
                    continue;
                }
                if (c == '/' && next == '/') { lineComment = true; i++; continue; }
                if (c == '/' && next == '*') { blockComment = true; i++; continue; }
                if (c == '"' || c == '\\'' || c == '`') { quote = c; continue; }
                if (c == '(') round++;
                else if (c == ')') round--;
                else if (c == '[') square++;
                else if (c == ']') square--;
                else if (c == '{') curly++;
                else if (c == '}') curly--;
                else if (c == ',' && round == 0 && square == 0 && curly == 0)
                {
                    result.Add(source.Substring(start, i - start));
                    start = i + 1;
                }
            }
            var last = source.Substring(start);
            if (!string.IsNullOrWhiteSpace(last)) result.Add(last);
            return result;
        }
    }
}
