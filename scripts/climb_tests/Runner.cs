using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using System.Diagnostics;
static class Runner
{
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    static bool Has(MemberInfo m, string name) => m.GetCustomAttributes(true).Any(x => x.GetType().Name == name);
    static IEnumerable<object[]> Cases(MethodInfo m)
    {
        var tc = m.GetCustomAttributes(true).Where(x => x.GetType().Name == "TestCaseAttribute").ToList();
        var ps = m.GetParameters();
        if (tc.Count > 0) { foreach (var t in tc) yield return ((object[])t.GetType().GetProperty("Arguments").GetValue(t)).Select((v, i) => Fit(v, ps[i].ParameterType)).ToArray(); yield break; }
        if (ps.Length == 0) { yield return new object[0]; yield break; }
        var sets = new List<object[]>();
        foreach (var p in ps)
        {
            var v = p.GetCustomAttributes(true).FirstOrDefault(x => x.GetType().Name == "ValuesAttribute" || x.GetType().Name == "RangeAttribute");
            object[] d = null;
            if (v != null)
            {
                for (var t = v.GetType(); t != null && d == null; t = t.BaseType) { var f = t.GetField("data", Any) ?? t.GetField("_data", Any); if (f != null) d = ((System.Collections.IEnumerable)f.GetValue(v)).Cast<object>().ToArray(); }
                if (d == null && v.GetType().Name == "RangeAttribute")
                {
                    var q = v.GetType().GetFields(Any).ToDictionary(f => f.Name.TrimStart('_').ToLower(), f => f.GetValue(v));
                    var l = new List<object>(); int a = Convert.ToInt32(q["from"]), b = Convert.ToInt32(q["to"]), s = Convert.ToInt32(q["step"]); for (int i = a; i <= b; i += Math.Max(1, s)) l.Add(i); d = l.ToArray();
                }
            }
            if (d == null || d.Length == 0) d = p.ParameterType == typeof(bool) ? new object[] { true, false } : p.ParameterType.IsEnum ? Enum.GetValues(p.ParameterType).Cast<object>().ToArray() : null;
            if (d == null) { yield return null; yield break; }
            sets.Add(d.Select(x => Fit(x, p.ParameterType)).ToArray());
        }
        IEnumerable<object[]> all = new[] { new object[0] };
        foreach (var s in sets) all = all.SelectMany(a => s.Select(x => a.Append(x).ToArray())).ToList();
        foreach (var a in all) yield return a;
    }
    static object Fit(object v, Type t) => v == null ? null : t.IsInstanceOfType(v) ? v : t.IsEnum ? Enum.ToObject(t, v) : Convert.ChangeType(v, t);
    static void Call(object o, Type t, string attr)
    {
        var chain = new List<Type>(); for (var b = t; b != null && b != typeof(object); b = b.BaseType) chain.Insert(0, b);
        foreach (var b in chain) foreach (var m in b.GetMethods(Any | BindingFlags.DeclaredOnly)) if (Has(m, attr)) m.Invoke(m.IsStatic ? null : o, null);
    }
    static Assembly nunit;
    // NUnit's own context, so TestContext.WriteLine works.
    static void Context(Type t, MethodInfo m)
    {
        try
        {
            nunit = nunit ?? AppDomain.CurrentDomain.GetAssemblies().First(a => a.GetName().Name == "nunit.framework");
            var tm = Activator.CreateInstance(nunit.GetType("NUnit.Framework.Internal.TestMethod"), new object[] { Activator.CreateInstance(nunit.GetType("NUnit.Framework.Internal.MethodWrapper"), new object[] { t, m }) });
            var ct = nunit.GetType("NUnit.Framework.Internal.TestExecutionContext"); var c = Activator.CreateInstance(ct);
            ct.GetProperty("CurrentTest").SetValue(c, tm); ct.GetProperty("CurrentResult").SetValue(c, tm.GetType().GetMethod("MakeTestResult").Invoke(tm, null));
            ct.GetMethod("EstablishExecutionEnvironment").Invoke(c, null);
        }
        catch (Exception e) { if (!said) { said = true; Console.WriteLine("no test context: " + Root(e).Message); } }
    }
    static bool said;
    // The numbers of the rules a test may set: one that leaves them changed spoils the tests after it.
    static FieldInfo[] numbers = new FieldInfo[0];
    static string[] Numbers() => numbers.Select(f => { var v = f.GetValue(null); return v is Array l ? string.Join(",", l.Cast<object>()) : v?.ToString(); }).ToArray();
    static Exception Root(Exception e) { while (e is TargetInvocationException || e is TypeInitializationException) { if (e.InnerException == null) break; e = e.InnerException; } return e; }
    static int Main(string[] a)
    {
        var dirs = File.ReadAllLines(a[1]);
        AppDomain.CurrentDomain.AssemblyResolve += (s, e) => { var n = new AssemblyName(e.Name).Name + ".dll"; foreach (var d in dirs) { var p = d.EndsWith(".dll") ? d : Path.Combine(d, n); if (Path.GetFileName(p).Equals(n, StringComparison.OrdinalIgnoreCase) && File.Exists(p)) return Assembly.LoadFrom(p); } return null; };
        int part = int.Parse(a[2]), parts = int.Parse(a[3]); var only = a.Skip(4).ToArray();
        return Go(a[0], part, parts, only);
    }
    static int Go(string dll, int part, int parts, string[] only)
    {
        var asm = Assembly.LoadFrom(dll); Type[] types; try { types = asm.GetTypes(); } catch (ReflectionTypeLoadException e) { types = e.Types.Where(t => t != null).ToArray(); }
        foreach (var t in types) if (Has(t, "SetUpFixtureAttribute")) Call(Activator.CreateInstance(t, true), t, "OneTimeSetUpAttribute");
        var classes = types.Where(t => t.IsClass && !t.IsAbstract && t.GetMethods(Any).Any(m => Has(m, "TestAttribute") || Has(m, "TestCaseAttribute"))).OrderBy(t => t.Name).ToList();
        if (only.Length > 0) classes = classes.Where(t => only.Any(o => t.Name.Contains(o))).ToList();
        int pass = 0, fail = 0, unity = 0, skip = 0, at = 0; var needs = new SortedSet<string>();
        foreach (var r in asm.GetReferencedAssemblies()) if (r.Name == "Drakepg.Rules") numbers = Assembly.Load(r).GetTypes().SelectMany(t => t.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
            .Where(f => !f.IsLiteral && !f.IsInitOnly && (f.FieldType.IsPrimitive || f.FieldType.IsArray && f.FieldType.GetElementType().IsPrimitive)).ToArray();
        var before = Numbers();
        foreach (var t in classes)
        {
            object o = null; var watch = Stopwatch.StartNew();
            foreach (var m in t.GetMethods(Any)) 
            {
                if (!(Has(m, "TestAttribute") || Has(m, "TestCaseAttribute")) || Has(m, "IgnoreAttribute")) continue;
                foreach (var args in Cases(m))
                {
                    if (at++ % parts != part) continue;
                    if (args == null) { skip++; continue; }
                    if (o == null) { o = Activator.CreateInstance(t, true); try { Call(o, t, "OneTimeSetUpAttribute"); } catch (Exception e) { needs.Add(t.Name + ": " + Root(e).GetType().Name); } }
                    Exception bad = null; Context(t, m);
                    try { Call(o, t, "SetUpAttribute"); m.Invoke(m.IsStatic ? null : o, args); } catch (Exception e) { bad = Root(e); }
                    try { Call(o, t, "TearDownAttribute"); } catch (Exception e) { bad = bad ?? Root(e); }
                    var now = Numbers();
                    for (int i = 0; i < now.Length; i++) if (now[i] != before[i]) Console.WriteLine("LEFT " + t.Name + "." + m.Name + ": " + numbers[i].Name + " " + before[i] + " -> " + now[i]);
                    before = now;
                    string kind = bad?.GetType().Name ?? "";
                    if (bad == null || kind == "SuccessException") pass++;
                    else if (kind == "IgnoreException" || kind == "InconclusiveException") skip++;
                    else if (bad is System.Security.SecurityException || bad is EntryPointNotFoundException || bad is DllNotFoundException || bad is MissingMethodException || bad is FileNotFoundException || bad is TypeLoadException || (bad.StackTrace ?? "").Contains("UnityEngine.") ) { unity++; needs.Add(t.Name); }
                    else { fail++; Console.WriteLine("FAIL " + t.Name + "." + m.Name + "(" + string.Join(", ", args.Select(x => x?.ToString() ?? "null")) + "): " + bad.GetType().Name + " " + bad.Message.Trim().Replace("\r", "").Replace("\n", " | ")); var st = (bad.StackTrace ?? "").Split('\n').FirstOrDefault(l => l.Contains("Tests.")); if (st != null) Console.WriteLine("       " + st.Trim()); }
                }
            }
        }
        Console.WriteLine($"part {part + 1}/{parts}: {pass} passed, {fail} failed, {skip} skipped, {unity} need Unity" + (needs.Count > 0 ? " (" + string.Join(", ", needs) + ")" : ""));
        return fail > 0 ? 1 : 0;
    }
}
