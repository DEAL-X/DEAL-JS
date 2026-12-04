// LESSON 02 — Query collections with DEAL
// Goal: filter records, sort by multiple keys, and select a page of results.
// These collection expressions are DEAL instructions, not JavaScript callbacks.

Use deal/core;

Consider people be [
    { Name: "Ada", Team: "Research", Score: 96, Year: 2024 },
    { Name: "Grace", Team: "Platform", Score: 88, Year: 2023 },
    { Name: "Katherine", Team: "Research", Score: 93, Year: 2022 },
    { Name: "Dorothy", Team: "Platform", Score: 91, Year: 2024 },
    { Name: "Margaret", Team: "Research", Score: 89, Year: 2023 }
];

// WHERE keeps only records satisfying the condition.
Consider highScorers be people where Score >= 90;
Print highScorers;

// ORDER BY sorts records. Multiple keys are evaluated from left to right.
// "des" means descending; "asc" means ascending.
Consider ranked be people order by Score des, Name asc;
Print ranked;

// LIMIT uses offset,count: skip the first item, then take the next two.
// This is useful for paging a sorted result set.
Consider middlePage be people order by Score des, limit 1, 2;
Print middlePage;

// A WHERE clause can combine conditions with AND.
Consider researchHighScorers be people where Team is "Research" and Score > 90;
Print researchHighScorers;

// Scalar arrays use the same filtering idea. The result preserves input order.
Consider largeNumbers be [7, 5, 1, 3, 6, 5, 9, 1] where > 5;
Print largeNumbers;

// Expected largeNumbers: [7, 6, 9]
// Exercise: try "order by Score asc" and change the limit offset/count.
