Use /deal/core;
Use console/handler;

Handler.folder(
    application.Engine.Resource.Normalize("./"),
    title: "DEAL.JS Test Outputs",
    unit: "File",
    alwaysPrint: true,
    allowExecute: false,
    allowCompile: false,
    allowPrint: false,
    allowClear: true,
    allowRepeat: true,
    allowAll: false
);