using System;
using System.IO;
using System.Threading.Tasks;
using MiMFa.Engine.AI.Studio;
using MiMFa.Engine.AI.Studio.Interaction;
using MiMFa.Engine.AI.Studio.Providers;
using MiMFa.Engine.AI.Studio.Storage;
using MiMFa.Engine.AI.Studio.Workflow;

namespace MiMFa.Engine.AI.Studio.Samples.ConsoleApp
{
    internal static class Program
    {
        private static async Task Main(string[] args)
        {
            var directory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "MiMFa", "AI Studio", "Projects");
            var service = new AIStudioService(
                new JsonProductionStore(directory),
                new DemoContentProvider());
            var session = await service.StartProjectAsync(new AIStudioOptions
            {
                Name = args.Length > 0 ? args[0] : "My First AI Video",
                Language = "auto",
                TargetDurationMinutes = 10,
                AspectRatio = "16:9"
            });
            session = await new ConsoleWizard(service).RunAsync(session.Id);
            Console.WriteLine();
            Console.WriteLine("Project: " + session.Id);
            Console.WriteLine("Final status: " + session.Status);
        }
    }
}