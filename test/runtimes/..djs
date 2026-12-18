Use /deal/core;
Use console/handler;

Handler.folder(
    application.Engine.Resource.Normalize("./"),
    title: "DEAL.JS Runtime Test Items",
    unit: "Test",
    alwaysPrint: true,
    allowExecute: true,
    allowCompile: true,
    allowPrint: true,
    allowClear: false,
    allowRepeat: true,
    allowAll: true
);