// LESSON 03 — SELECT, COLLECT, and DISTINCT
// Goal: shape data without writing a JavaScript map/reduce pipeline.

Use deal/core;

Consider people be [
    { Name: "Ada", Language: "Analytical Engine", City: "London" },
    { Name: "Grace", Language: "COBOL", City: "Arlington" },
    { Name: "Ada", Language: "ALGOL", City: "London" }
];

// SELECT projects named properties. A single property returns an array
// of values; multiple properties return an array of smaller records.
Consider names be select Name from people;
Consider profiles be select Name, City from people;
Print names;
Print profiles;

// DISTINCT removes repeated primitive values. DISTINCT BY compares one
// or more named properties and keeps the first record for each key.
Consider cities be select City from people;
Consider uniqueCities be cities distinct;
Consider oneRecordPerName be people distinct by Name;
Consider uniqueNameLanguagePairs be people distinct by Name, Language;
Print uniqueCities;
Print oneRecordPerName;
Print uniqueNameLanguagePairs;

// COLLECT combines objects into one record. Later values replace earlier
// values when the same property is supplied again.
Consider summary be collect(
    { Category: "learners", Count: people.length },
    { Source: "tutorial", Reviewed: true }
);
Print summary;

// Exercise: add a property, project it with SELECT, and include it in DISTINCT BY.
