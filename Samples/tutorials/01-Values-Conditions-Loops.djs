// LESSON 01 — Values, conditions, and loops
// Goal: understand named values, comparisons, branching, and iteration.

Use deal/core;

Consider temperature be 18;
Consider city be "Kassel";

// If/Otherwise chooses exactly one path based on the condition.
If temperature > 25,
    Print city + " is warm today.";
Otherwise if temperature < 10,
    Print city + " is cold today.";
Otherwise,
    Print city + " has a moderate temperature.";

// Arrays can contain records. Dot notation reads a record's property.
Consider learners be [
    { Name: "Ada", Score: 96 },
    { Name: "Grace", Score: 88 },
    { Name: "Katherine", Score: 93 }
];

// A loop makes the same operation reusable for every record.
For each learner of learners,
    If learner.Score >= 90,
        Print learner.Name + " passed the distinction threshold.";
    Otherwise,
        Print learner.Name + " completed the exercise.";

// Exercise: change the threshold, add a learner, and observe which branch runs.
