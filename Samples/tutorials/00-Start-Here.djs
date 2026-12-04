// LESSON 00 — Start here
// Goal: run one complete DEAL program and observe the values it produces.

// Load the core vocabulary before using the standard DEAL instructions.
Use deal/core;

// Consider introduces a named value. "be" assigns its initial value.
Consider learner be "Ada";
Consider topics be ["values", "collections", "modules"];

// Print makes the result visible in the configured host.
Print "Welcome to DEAL.JS, " + learner;
Print topics;

// For each repeats the following instruction for every item in the array.
// The loop variable is local to this iteration.
For each topic of topics,
    Print "Next topic: " + topic;

// Learning check: change learner and add one topic, then run the file again.
