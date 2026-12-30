// Mutation instructions: INSERT, UPDATE, and DEAL DELETE with WHERE.
use /deal/core;
use /deal/query;
use /deal/data/file;
use /deal/data/temporary;

consider people be [
    { id: 1, name: "Ada", score: 2, active: false },
    { id: 2, name: "Grace", score: 5, active: false },
    { id: 3, name: "Katherine", score: 8, active: false }
];

insert by people, { id: 4, name: "Dorothy", score: 6, active: false };
update people, { reviewed: true };
update by people, { active: true } where score > 4;
delete by people where score < 3;

if (people.length !== 3 || people.some(person => !person.active || !person.reviewed))
    throw new Error("Array INSERT/UPDATE/DELETE did not produce the expected targets.");

consider settings be { mode: "draft", retries: 2 };
update by settings, { mode: "published" } where retries > 1;
if (settings.mode !== "published")
    throw new Error("UPDATE did not change an individual object.");

consider removable be { id: 5, enabled: false };
consider deletedTarget be Delete.delete(removable, item => item.id === 5);
if (deletedTarget !== undefined || Object.keys(removable).length !== 0)
    throw new Error("DEAL DELETE did not signal the deleted object with undefined.");

consider nested be [[{ id: 6 }, { id: 7 }], [{ id: 8 }]];
delete nested where id > 5;
if (nested.length !== 0)
    throw new Error("DELETE did not remove empty nested target arrays.");

consider file be new File by Temporary.path("DEAL-Mutation-Sample-" + Date.now() + ".jsonl"), "utf8";
try {
    file.records = [
        { id: 1, score: 1, active: false },
        { id: 2, score: 4, active: false }
    ];
    insert file, { id: 3, score: 7, active: false };
    update by file, { active: true } where score > 2;
    delete by file where score > 5;

    consider records be Array.from(file.records);
    if (records.length !== 2 || records[0].active || !records[1].active)
        throw new Error("File record mutations were not persisted.");
} finally {
    file.delete();
}

consider nativeObject be { obsolete: true };
delete nativeObject.obsolete;
if ("obsolete" in nativeObject)
    throw new Error("Native JavaScript DELETE semantics were not preserved.");
