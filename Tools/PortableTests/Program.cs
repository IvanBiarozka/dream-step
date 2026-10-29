using System;
using System.Reflection;
using System.Threading.Tasks;
using NUnit.Framework;

// Runs the same engine-independent NUnit tests as Unity EditMode; not a Unity substitute.
internal static class Program
{
    private static async Task<int> Main()
    {
        int passed = 0, failed = 0;
        foreach (var type in Assembly.GetExecutingAssembly().GetTypes())
        foreach (var method in type.GetMethods())
        {
            if (method.IsDefined(typeof(TestCaseAttribute), true) ||
                method.IsDefined(typeof(SetUpAttribute), true) || method.IsDefined(typeof(TearDownAttribute), true))
                throw new NotSupportedException("Portable runner supports plain parameterless tests only; use Unity Test Runner for " + method.Name);
            if (!method.IsDefined(typeof(TestAttribute), true)) continue;
            try
            {
                var result = method.Invoke(Activator.CreateInstance(type), null);
                if (result is Task task) await task;
                Console.WriteLine("PASS " + type.Name + "." + method.Name);
                passed++;
            }
            catch (Exception error)
            {
                Console.WriteLine("FAIL " + type.Name + "." + method.Name + ": " + (error.InnerException ?? error));
                failed++;
            }
        }
        Console.WriteLine($"Tests: {passed + failed}; passed: {passed}; failed: {failed}");
        return failed == 0 && passed > 0 ? 0 : 1;
    }
}
