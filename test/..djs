use /deal/core;
use console;
use console/handler;

command Test = function(name, fromExt = ".djs", toExt = ".js", openResultsApp = 'notepad'){
	if(openResultsApp) return Local write(path be (local path `./Test/outputs/${name}${toExt}`), application.Engine.Compile `./Test/inputs/${name}${fromExt}`) then start openResultsApp by path, otherwise print its;
	else return Local write(path be (local path `./Test/outputs/${name}${toExt}`), compile `./Test/inputs/${name}${fromExt}`);
};

command Test.compare = function(name, fromExt = ".djs", toExt = ".js", pattern = "\\w+|\\W+") {
	Test(name, fromExt, toExt, null);
	return application.Engine.Compare(`./Test/outputs/${name}${toExt}`, `./Test/expects/${name}${toExt}`, pattern);
}

Handler.files(
    [
        "test/Inputs",
        "test/Outputs",
        "test/Expects",
        "test/Runtimes"
    ],
    title: "DEAL.JS Test Categories",
    unit: "Tests Category",
    alwaysPrint: false,
    allowExecute: true,
    allowCompile: false,
    allowPrint: false,
    allowClear: true,
    allowRepeat: true,
    allowAll: false
);