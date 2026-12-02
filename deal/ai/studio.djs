// AI Studio bridge. The host registers the AIStudio C# object before executing DEAL.
if (typeof AIStudio === "undefined")
    throw new Error("AI Studio is not registered in the JavaScript host. Register AIStudioModule first.");

function StartAIStudioProject(optionsJson) {
    return AIStudio.StartProjectAsync(optionsJson || "{}");
}
function GetAIStudioProject(id) {
    return AIStudio.GetProjectAsync(id);
}
function ContinueAIStudioProject(id) {
    return AIStudio.ContinueProjectAsync(id);
}
function RespondToAIStudioProject(id, requestId, value, approved) {
    return AIStudio.RespondAsync(id, requestId, value || "", approved);
}
