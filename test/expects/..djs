Use /deal/core;
Use console/handler;

Handler.folder(
    application.Engine.Resource.Normalize("./"),
    "DEAL.JS Expected Test Results",
    false,
    false,
    false,
    "File",
    true,
    true
);
Handler.folder(
    application.Engine.Resource.Normalize("./"),
    title: "DEAL.JS Test Expected Results",
    unit: "File",
    alwaysPrint: true,
    allowExecute: false,
    allowCompile: false,
    allowPrint: false,
    allowClear: true,
    allowRepeat: true,
    allowAll: false
);