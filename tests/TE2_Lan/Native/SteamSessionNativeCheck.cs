using System;
using System.IO;
using System.Reflection;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;

class SteamSessionNativeCheck
{
    static string repo, game;
    static Assembly Resolve(object sender, ResolveEventArgs e)
    {
        string name = new AssemblyName(e.Name).Name + ".dll";
        foreach (string dir in new[] { Path.Combine(game, "TheEscapists2_Data", "Managed"),
            Path.Combine(game, "BepInEx", "core"), Path.Combine(repo, "src", "TE2_ModMenu", "bin", "Release"),
            Path.Combine(repo, "src", "TE2_Lan", "bin", "Release") })
        {
            string path = Path.Combine(dir, name);
            if (File.Exists(path)) return Assembly.LoadFrom(path);
        }
        return null;
    }
    static int Main(string[] args)
    {
        repo = args[0]; game = args[1]; AppDomain.CurrentDomain.AssemblyResolve += Resolve;
        try
        {
            var asm = Assembly.LoadFrom(Path.Combine(repo, "src", "TE2_Lan", "bin", "Release", "TE2_Lan.dll"));
            var type = asm.GetType("TE2_Lan.SteamSessionPatches", true);
            var processor = new Harmony("TE2_Lan.offline-steam-check").CreateClassProcessor(type, true);
            var patches = (ICollection)processor.GetType().GetField("patchMethods", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(processor);
            if (patches.Count != 7) throw new Exception("Expected seven Steam session patches, found " + patches.Count);
            int targets = 0;
            foreach (var method in type.GetMethods(BindingFlags.Static | BindingFlags.NonPublic))
            {
                foreach (HarmonyPatch patch in method.GetCustomAttributes(typeof(HarmonyPatch), false))
                {
                    var info = patch.info;
                    var target = AccessTools.DeclaredMethod(info.declaringType, info.methodName, info.argumentTypes);
                    if (target == null) throw new Exception("Missing target " + info.declaringType + "." + info.methodName);
                    // Harmony binds prefix arguments by name and type. Check these against
                    // the actual game, not just the test's platform boundary replacement.
                    if (method.IsDefined(typeof(HarmonyPrefix), false))
                    {
                        foreach (var parameter in method.GetParameters())
                        {
                            if (parameter.Name.StartsWith("__")) continue;
                            bool found = false;
                            foreach (var nativeParameter in target.GetParameters())
                                if (nativeParameter.Name == parameter.Name && nativeParameter.ParameterType == parameter.ParameterType) found = true;
                            if (!found) throw new Exception("Invalid prefix parameter " + method.Name + "." + parameter.Name);
                        }
                    }
                    targets++;
                }
            }
            if (targets != 7) throw new Exception("Unexpected resolved target count " + targets);
            var native = Assembly.LoadFrom(Path.Combine(game, "TheEscapists2_Data", "Managed", "Assembly-CSharp.dll"));
            foreach (var pair in new[] {
                new[] { "NetGoOnlineHelper", "GoOnline", "MultiplayerEntry", "GetSessionAccessCode", "1" },
                new[] { "PauseMenu", "OnPlaymodeContextItemClicked", "ChangePlaymode", "SessionOnlineCheck", "2" } })
            {
                var target = AccessTools.DeclaredMethod(native.GetType(pair[0], true), pair[1],
                    pair[0] == "NetGoOnlineHelper" ? Type.EmptyTypes : new[] { typeof(int) });
                var input = PatchProcessor.GetOriginalInstructions(target);
                var output = (IEnumerable<CodeInstruction>)type.GetMethod(pair[2], BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { input });
                int count = 0, wrappers = 0;
                foreach (var instruction in output)
                {
                    count++;
                    var call = instruction.operand as MethodInfo;
                    if (call != null && call.DeclaringType == type && call.Name == pair[3]) wrappers++;
                }
                if (count != input.Count || wrappers != int.Parse(pair[4])) throw new Exception("Unexpected native rewrite for " + pair[0]);
                Console.WriteLine("PASS " + pair[0] + "." + pair[1] + ": " + count + " instructions, " + wrappers + " scoped platform calls");
            }
            Console.WriteLine("PASS seven actual game/Harmony targets and prefix signatures. No Unity detours, game methods or Steam API executed.");
            return 0;
        }
        catch (Exception e) { Console.Error.WriteLine(e); return 1; }
    }
}
