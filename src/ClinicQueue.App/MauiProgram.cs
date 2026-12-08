using ClinicQueue.Core;

namespace ClinicQueue.App;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp() =>
        MauiApp.CreateBuilder().UseMauiApp<ClinicQueueApplication>().Build();
}

public sealed class ClinicQueueApplication : Application
{
    protected override Window CreateWindow(IActivationState? activationState)
    {
        var path = Path.Combine(FileSystem.Current.AppDataDirectory, "clinic-queue-csharp-v1.json");
        return new Window(new QueuePage(new QueueFile(path))) { Title = "طابور العيادة" };
    }
}
