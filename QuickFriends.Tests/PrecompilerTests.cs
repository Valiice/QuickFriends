using System.Reflection;
using System.Reflection.Emit;
using System.Runtime;
using QuickFriends.Core;
using Xunit;

namespace QuickFriends.Tests;

public class PrecompilerTests
{
    private static bool initialized;

    [Fact]
    public void CompilesMethodsAheadOfTheFirstCall()
    {
        Precompiler.CompileAll([typeof(Mixed)], (_, e) => throw e, CancellationToken.None);
        var before = JitInfo.GetCompiledMethodCount(currentThread: true);

        Precompiler.CompileAll([typeof(Plain)], (_, e) => throw e, CancellationToken.None);

        Assert.Equal(2, JitInfo.GetCompiledMethodCount(currentThread: true) - before);
    }

    [Fact]
    public void SkipsMethodsWithoutCodeToCompile()
    {
        var failed = new List<MethodBase>();

        Precompiler.CompileAll([typeof(Mixed), typeof(Generic<>), typeof(IContract), typeof(Callback)], (method, _) => failed.Add(method), CancellationToken.None);

        Assert.Empty(failed);
    }

    [Fact]
    public void DoesNotRunStaticInitializers()
    {
        Precompiler.CompileAll([typeof(Eager), typeof(Lazy)], (_, e) => throw e, CancellationToken.None);

        Assert.False(initialized);
    }

    [Fact]
    public void GoesOnAfterAMethodThatCannotCompile()
    {
        var failed = new List<string>();

        Precompiler.CompileAll([TypeWithBrokenMethod(), TypeWithBrokenMethod()], (method, _) => failed.Add(method.Name), CancellationToken.None);

        Assert.Equal(["Broken", "Broken"], failed);
    }

    [Fact]
    public void StopsBetweenMethodsWhenAsked()
    {
        using var stop = new CancellationTokenSource();
        var failed = 0;

        Precompiler.CompileAll([TypeWithBrokenMethod(), TypeWithBrokenMethod()], (_, _) => { failed++; stop.Cancel(); }, stop.Token);

        Assert.Equal(1, failed);
    }

    private static Type TypeWithBrokenMethod()
    {
        var assembly = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("Broken"), AssemblyBuilderAccess.RunAndCollect);
        var type = assembly.DefineDynamicModule("Broken").DefineType("Broken", TypeAttributes.Public | TypeAttributes.Abstract | TypeAttributes.Sealed);
        type.DefineMethod("Broken", MethodAttributes.Public | MethodAttributes.Static, typeof(int), []).GetILGenerator().Emit(OpCodes.Add);
        return type.CreateType();
    }

    private static bool MarkInitialized() => initialized = true;

    private static class Plain
    {
        public static int One() => 1;

        private static int Two() => 2;
    }

    private abstract class Mixed
    {
        public abstract void Abstract();

        public static void OpenGeneric<T>() => _ = typeof(T);
    }

    private sealed class Generic<T>
    {
        public T? Value { get; set; }
    }

    private delegate void Callback();

    private interface IContract
    {
        void Do();
    }

    private static class Eager
    {
        public static readonly bool Value;

        static Eager() => Value = MarkInitialized();

        public static bool Read() => Value;
    }

    private static class Lazy
    {
        public static readonly bool Value = MarkInitialized();

        public static bool Read() => Value;
    }
}
