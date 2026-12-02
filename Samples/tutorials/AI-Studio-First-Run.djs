use deal/ai/studio;

// Start a project. The first run returns a persisted session waiting for topic selection.
// Await the CLR Task inside an async function; do not access Task.Result.
async function main() {
    const project = await StartAIStudioProject(JSON.stringify({
        Name: "My First AI Video",
        Language: "auto",
        TargetDurationMinutes: 10,
        AspectRatio: "16:9",
        ContentType: "YouTube"
    }));

    console.log("Project:", project.Id);
    console.log("Status:", project.Status);
    console.log("Pending step:", project.PendingInteraction && project.PendingInteraction.Title);

    // The console wizard or React client displays PendingInteraction and submits a response.
    // The project can be loaded later by id and continued without rerunning completed steps.
}
main();
