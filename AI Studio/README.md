# AI Studio

AI Studio is a reusable .NET library hosted alongside DEAL.JS. YouTube production is its first workflow, not the name or limit of the product.

The library has two entry points:
- A direct C# API through `IAIStudioService`.
- DEAL.JS through the existing `USE` module loader and a host object named `AIStudio`.

The workflow engine is UI-independent. Console and React clients render the same persisted `PendingInteraction` and submit the same `InteractionResponse`.

## First runnable workflow

The current vertical slice is intentionally small and executable:
1. Create and persist a project.
2. Produce a starter list of topic ideas.
3. Pause for the user to choose one.
4. Generate a starter narration.
5. Pause for explicit narration approval.
6. Mark the project complete only after approval.

The default `DemoContentProvider` is deterministic sample content. It proves the workflow, persistence, and approval path; it does not claim to perform live trend research or generate production-quality narration. Replace it with a Gemini-backed `IContentProvider` implementation next. Google Flow/Veo, audio, rendering, fact-checking, and YouTube publishing remain separate providers/workflow stages.

## Build and run the console wizard

Open `Samples/Console/MiMFa AI Studio Console.csproj` in Visual Studio or run:

```powershell
dotnet run --project "AI Studio/Samples/Console/MiMFa AI Studio Console.csproj"
```

Project state is stored as JSON files under the current user's local application data directory. The session id can be stored by the calling application and loaded after restart.

## Direct C# API

```csharp
var service = new AIStudioService(
    new JsonProductionStore(projectsDirectory),
    new DemoContentProvider());

var session = await service.StartProjectAsync(new AIStudioOptions
{
    Name = "My First AI Video",
    Language = "auto",
    TargetDurationMinutes = 10,
    AspectRatio = "16:9"
});

// StartProjectAsync returns with a persisted pending interaction.
// A UI obtains it from session.PendingInteraction and submits a response.
session = await service.RespondAsync(session.Id, new InteractionResponse
{
    RequestId = session.PendingInteraction.Id,
    Value = "topic-2"
});
```

The public service also provides `GetProjectAsync`, `ContinueProjectAsync`, and `RespondAsync`. A rejection pauses the project; calling `ContinueProjectAsync` generates a new narration draft.

## DEAL.JS registration

The module source is `deal/ai/studio.djs`; it is included as a resource by the DEAL.JS engine project and loaded through the existing `USE` mechanism.

Before executing a script that imports it, register the C# API object in the ClearScript host:

```csharp
var service = new AIStudioService(store, contentProvider);
AIStudioModule.Register(
    (name, value) => v8Engine.AddHostObject(name, value),
    service);
```

Then a DEAL.JS script can call the module functions:

```deal
USE deal/ai/studio;

const project = await StartAIStudioProject(JSON.stringify({
    Name: "My AI Channel",
    Language: "auto",
    TargetDurationMinutes: 10,
    AspectRatio: "16:9"
}));
```

Await the returned CLR Task; do not read `Task.Result`. The script starts the workflow and returns the persisted session at its first approval/input boundary. A host wizard then collects the response and calls `RespondToAIStudioProject` or the C# service. This avoids holding a ClearScript execution call open while waiting for a human.

## Console and React

- `ConsoleWizard` + `ConsoleInteractionProvider` implement the console wizard.
- `Client/React/AIStudioWizard.tsx` is a React view for the same `PendingInteraction`. Its host supplies `onRespond`, typically through the application's HTTP/SignalR layer.
- No ASP.NET Core or SignalR dependency is imposed on this .NET Standard library. The host chooses its transport and authentication model.

## Persistence and extension points

- `IProductionStore`: persistence boundary; `JsonProductionStore` is the initial local implementation.
- `IContentProvider`: research and narration provider boundary.
- `IUserInteractionProvider`: console interaction boundary; React consumes the same interaction DTOs through the host transport.
- `IAIStudioService`: shared orchestration API for DEAL.JS and C# callers.

Each pending interaction is saved before it is returned. A session contains its current step, generated data, pending request, status, and timestamps. Workflow definitions remain in code; only session state and generated outputs are serialized.

## Current scope

This is the first runnable foundation, not the completed video factory. It deliberately does not automate Google Flow's browser UI, call undocumented endpoints, publish videos, or incur API costs. Those capabilities will be added behind explicit provider interfaces and approval/cost checkpoints.
