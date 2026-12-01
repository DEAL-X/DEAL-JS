reserve it as							"()";
reserve #its:identifier as				"(typeof arguments == 'undefined' ? this??globalThis : between(...arguments, this??globalThis))";

reserve global as						"globalThis";

reserve empty as						"''";

command Time () => (new Date()).getTime();