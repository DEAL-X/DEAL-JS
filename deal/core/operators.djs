// BY is the canonical invocation instruction. These words are normalized to BY
// by the tokenizer, so the parser and assembler only need to understand one form.
reserve on as by;
reserve to as by;
reserve from as by;
reserve into as by;
reserve that as by;

reserve and as		"&&";
reserve or as		"||";
reserve with as		",";