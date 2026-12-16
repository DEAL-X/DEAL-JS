reserve it as							"()";
reserve #argument:identifier as			"between(...(typeof arguments == 'undefined' ? [] : arguments))";
reserve #its:identifier as				"between(...(typeof arguments == 'undefined' ? [] : arguments), this??globalThis)";

reserve global as						"globalThis";

reserve empty as						"''";

command Time () => (new Date()).getTime();