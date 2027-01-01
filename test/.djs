use /deal/core;
use /console/handler;

command Test = function(name, fromExt = ".djs", toExt = ".js", openResultsApp = 'notepad'){
	if(openResultsApp) return Local write(path be (local path `/test/outputs/${name}${toExt}`), application.Engine.Compile `/test/inputs/${name}${fromExt}`) then start openResultsApp by path, otherwise print its;
	else return Local write(path be (local path `/test/outputs/${name}${toExt}`), compile `/test/inputs/${name}${fromExt}`);
};

command Test.compare = function(name, fromExt = ".djs", toExt = ".js", pattern = "\\w+|\\W+") {
	Test(name, fromExt, toExt, null);
	return application.Engine.Compare(`/test/outputs/${name}${toExt}`, `/test/expects/${name}${toExt}`, pattern);
}

// Keep this bootstrap call positional: it must work before the named-argument
// metadata for imported Console commands is available in the runtime.
return Handler.files(
    [
        "/test/Inputs",
        "/test/Outputs",
        "/test/Expects",
        "/test/Runtimes"
    ],
    "DEAL.JS Test Categories",
    true,
    false,
    false,
    "Tests Category",
    false,
    true,
    true,
    false
);