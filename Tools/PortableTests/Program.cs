using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;

// Runs the same engine-independent NUnit tests as Unity EditMode; not a Unity substitute.
internal static class Program
{
    private const int MaxRoutineSteps = 1000;

    private static int Main()
    {
        int passed = 0;
        int failed = 0;

        foreach (Type type in Assembly.GetExecutingAssembly().GetTypes())
        {
            foreach (MethodInfo method in type.GetMethods())
            {
                if (IsUnsupported(method))
                {
                    throw new NotSupportedException(
                        "Portable runner supports plain parameterless tests only; use Unity Test Runner for "
                        + method.Name);
                }

                if (!method.IsDefined(typeof(TestAttribute), true))
                    continue;

                if (RunTest(type, method))
                    passed++;
                else
                    failed++;
            }
        }

        Console.WriteLine($"Tests: {passed + failed}; passed: {passed}; failed: {failed}");
        return failed == 0 && passed > 0 ? 0 : 1;
    }

    private static bool IsUnsupported(MethodInfo method) =>
        method.IsDefined(typeof(TestCaseAttribute), true)
        || method.IsDefined(typeof(SetUpAttribute), true)
        || method.IsDefined(typeof(TearDownAttribute), true);

    private static bool RunTest(Type type, MethodInfo method)
    {
        try
        {
            object result = method.Invoke(Activator.CreateInstance(type), null);

            if (result is IEnumerator routine)
                Drive(routine);

            Console.WriteLine("PASS " + type.Name + "." + method.Name);
            return true;
        }
        catch (Exception error)
        {
            Console.WriteLine("FAIL " + type.Name + "." + method.Name + ": " + (error.InnerException ?? error));
            return false;
        }
    }

    // [UnityTest] routines in these tests complete synchronously; a routine that keeps yielding
    // means the test needs the Unity runner.
    private static void Drive(IEnumerator routine)
    {
        for (int steps = 0; routine.MoveNext(); steps++)
        {
            if (steps > MaxRoutineSteps)
                throw new InvalidOperationException("Test routine did not finish; run it in Unity Test Runner");
        }
    }
}
