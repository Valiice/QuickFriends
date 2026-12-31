using System.Reflection;
using System.Runtime.CompilerServices;

namespace QuickFriends.Core;

public static class Precompiler
{
    private const BindingFlags Declared = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly;

    public static void CompileAll(IEnumerable<Type> types, Action<MethodBase, Exception> failed, CancellationToken stop)
    {
        var methods = types
            .Where(type => !type.ContainsGenericParameters && !type.IsSubclassOf(typeof(Delegate)))
            .SelectMany(type => type.GetMembers(Declared))
            .OfType<MethodBase>()
            .Where(method => !method.IsAbstract && !method.ContainsGenericParameters);
        foreach (var method in methods)
        {
            if (stop.IsCancellationRequested)
                return;
            try
            {
                RuntimeHelpers.PrepareMethod(method.MethodHandle);
            }
            catch (Exception e)
            {
                if (!stop.IsCancellationRequested)
                    failed(method, e);
            }
        }
    }
}
