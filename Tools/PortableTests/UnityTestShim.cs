using System;
using System.Collections;

// Lets engine-independent EditMode tests that use [UnityTest] + UniTask.ToCoroutine run without the Unity Editor.
namespace UnityEngine.TestTools
{
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class UnityTestAttribute : NUnit.Framework.TestAttribute { }
}

namespace Cysharp.Threading.Tasks
{
    public readonly partial struct UniTask
    {
        public static IEnumerator ToCoroutine(Func<UniTask> taskFactory)
        {
            UniTask task = taskFactory();

            while (task.Status == UniTaskStatus.Pending)
                yield return null;

            task.GetAwaiter().GetResult();
        }
    }
}
