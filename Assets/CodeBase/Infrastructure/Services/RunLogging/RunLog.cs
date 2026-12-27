namespace CodeBase.Infrastructure.Services.RunLogging
{
    /// <summary>Where the game reports to the run log: <c>RunLog.Current?.…</c> (null in EditMode tests).</summary>
    public static class RunLog
    {
        public static IRunLogService Current => AllServices.Container.Single<IRunLogService>();
    }
}
