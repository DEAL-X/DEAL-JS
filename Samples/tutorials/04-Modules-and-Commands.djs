// LESSON 04 — Modules and reusable commands
// Goal: make dependencies explicit and package repeated work into a command.

Use deal/core;
// Load optional modules only when the program needs their vocabulary.
Use deal/web;

// REUSE explicitly processes a resource again. USE normally skips a module
// that is already registered by the compiler.
Reuse deal/core;

// A command gives a meaningful name to a repeatable operation.
Command describeLearner(name = "Learner", score = 0) {
    If score >= 90,
        Print name + " — distinction";
    Otherwise,
        Print name + " — keep practising";
}

describeLearner("Ada", 96);
describeLearner("Grace", 88);

// Exercise: create a command that accepts a collection and prints its length.
// Keep module loading at the top so dependencies are easy to discover.
