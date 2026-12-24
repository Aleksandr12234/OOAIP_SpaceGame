using App;
using App.Scopes;

internal static class CourseLibraryChecks
{
    public static void Run()
    {
        new InitCommand().Execute();
        var parent = Ioc.Resolve<object>("IoC.Scope.Current");
        var child = Ioc.Resolve<object>("IoC.Scope.Create", parent);
        Ioc.Resolve<App.ICommand>("IoC.Scope.Current.Set", child).Execute();
        try
        {
            Func<object[], object> step = _ => 2;
            Ioc.Resolve<App.ICommand>("IoC.Register", "test.step", step).Execute();
            Checks.Check(Ioc.Resolve<int>("test.step") == 2, "Course DLLs resolve a value in a child scope");
        }
        finally
        {
            Ioc.Resolve<App.ICommand>("IoC.Scope.Current.Set", parent).Execute();
        }
    }
}
