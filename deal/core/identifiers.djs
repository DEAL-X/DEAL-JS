reserve #argument:identifier as			"between(...(typeof arguments == 'undefined' ? [] : arguments))";
reserve #its:identifier as				"between(...(typeof arguments == 'undefined' ? [] : arguments), this??globalThis)";
reserve #it:identifier as				"between(...(typeof arguments == 'undefined' ? [] : arguments), this??globalThis)";

reserve that as						"by";

reserve global as						"globalThis";

reserve empty as						"''";

command Time () => (new Date()).getTime();