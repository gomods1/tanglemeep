using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;

namespace Tangledeeper.Dev {
    /// <summary>
    /// Eval for runtimes without System.Reflection.Emit. Current Tangledeep builds ship a stubbed
    /// mscorlib whose <c>AppDomain.DefineDynamicAssembly</c> always throws, so Mono.CSharp (the
    /// <c>/eval</c> REPL) cannot compile in-process. Instead the snippet is compiled on the host by
    /// <c>scripts/eval.sh</c> (Roslyn, against the game's own Managed DLLs) and POSTed here as a
    /// base64 assembly, which we <c>Assembly.Load</c> and run: the entry point is the public static
    /// <c>TbEval.Run()</c>, whose return value is reported as <c>=&gt; value</c>.
    ///
    /// <para>Each call is a fresh assembly, so locals do not persist between calls; stash anything
    /// that must survive in <see cref="Vars"/>. MUST run on the Unity main thread.</para>
    /// </summary>
    public static class AssemblyEvaluator {
        /// <summary>Cross-call scratch storage for evaluated snippets (replaces REPL variables).</summary>
        public static readonly Dictionary<string, object> Vars = new Dictionary<string, object>();

        internal static string Eval(string body) {
            body = body.Trim();
            MethodInfo run;
            try {
                // "path:<dll>" loads from disk; otherwise the body is the base64 image. Prefer the path:
                // an in-memory image gets a synthetic "data-<address>" name that Unity's Mono later
                // fails to resolve ("Fallback handler could not load library"), and with such images
                // loaded the next gameplay scene load was observed to hang the main thread.
                Assembly asm = body.StartsWith("path:", StringComparison.Ordinal)
                    ? Assembly.LoadFrom(body.Substring("path:".Length).Trim())
                    : Assembly.Load(Convert.FromBase64String(body));
                Type type = asm.GetType("TbEval");
                run = type?.GetMethod("Run", BindingFlags.Public | BindingFlags.Static);
                if (run == null) {
                    return "[bad assembly] no public static TbEval.Run()\n";
                }
            } catch (Exception e) {
                return "[load error] " + e + "\n";
            }

            var output = new StringWriter();
            TextWriter origOut = Console.Out;
            TextWriter origErr = Console.Error;
            object value = null;
            Exception thrown = null;
            Console.SetOut(output);
            Console.SetError(output);
            try {
                value = run.Invoke(null, null);
            } catch (TargetInvocationException e) {
                thrown = e.InnerException ?? e;
            } catch (Exception e) {
                thrown = e;
            } finally {
                Console.SetOut(origOut);
                Console.SetError(origErr);
            }

            var sb = new StringBuilder();
            string captured = output.ToString();
            if (captured.Length > 0) {
                sb.Append(captured);
                if (!captured.EndsWith("\n")) {
                    sb.Append('\n');
                }
            }
            if (thrown != null) {
                sb.Append("[exception] ").Append(thrown).Append('\n');
            } else if (value != null) {
                sb.Append("=> ").Append(value).Append('\n');
            }
            if (sb.Length == 0) {
                sb.Append("(ok)\n");
            }
            return sb.ToString();
        }
    }
}
