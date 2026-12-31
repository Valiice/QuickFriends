using QuickFriends.Core;
using QuickFriends.Windows;

namespace QuickFriends;

// .NET ignores precompiled code in unloadable plugins, so the first open would compile the whole window in one frame.
internal static class Warmup
{
    public static void Start(CancellationToken stop) => Task.Run(() =>
    {
        var windowFirst = typeof(Plugin).Assembly.GetTypes().OrderByDescending(type => type.Namespace == typeof(MainWindow).Namespace);
        Precompiler.CompileAll(windowFirst.Concat(typeof(Precompiler).Assembly.GetTypes()), (method, e) => Diagnostics.Error(e, $"compiling {method.DeclaringType}.{method.Name}"), stop);
    }, stop);
}
