// Mutation runtime tests: arrays, objects, nested target arrays and File records.
use /deal/core;
use /deal/query;
use /deal/data/file;
use /deal/data/temporary;

consider inserted be [{ id: 1, score: 2 }];
insert by inserted, { id: 2, score: 4 }, { id: 3, score: 6 };
if (inserted.length !== 3 || inserted[2].id !== 3)
    throw new Error("INSERT with BY did not append array records.");

consider updated be [
    { id: 1, score: 2, active: false },
    { id: 2, score: 4, active: false },
    { id: 3, score: 6, active: false }
];
update by updated, { active: true } where score > 3;
if (updated[0].active !== false || updated[1].active !== true || updated[2].active !== true)
    throw new Error("UPDATE did not target matching independent objects.");

consider single be { id: 4, active: false };
update single, { active: true };
if (!single.active) throw new Error("UPDATE without WHERE did not update its target.");

consider deleted be [{ id: 1, score: 1 }, { id: 2, score: 5 }, { id: 3, score: 8 }];
consider deletedReference be deleted;
delete by deleted where score > 3;
if (deleted !== deletedReference)
    throw new Error("DELETE replaced the original target array.");
if (deleted.length !== 1 || deleted[0].id !== 1)
    throw new Error("DELETE did not remove matching targets from the array.");
if (Object.keys(deleted[0]).length !== 2)
    throw new Error("DELETE changed an unmatched object.");

consider direct be { id: 4, score: 9 };
consider directResult be Delete.delete(direct, item => item.score > 3);
if (directResult !== undefined || Object.keys(direct).length !== 0)
    throw new Error("DELETE did not clear a matched individual object.");

consider allRemoved be [{ id: 5 }, { id: 6 }];
consider allRemovedResult be Delete.delete(allRemoved, () => true);
if (allRemovedResult !== undefined || allRemoved.length !== 0)
    throw new Error("DELETE did not return undefined for an emptied target collection.");

consider nativeDeleteTarget be { value: 1 };
delete nativeDeleteTarget.value;
if ("value" in nativeDeleteTarget)
    throw new Error("A one-operand DELETE did not retain native JavaScript behavior.");

consider nested be [[{ id: 1 }, { id: 2 }], { id: 3 }];
delete by nested where id > 1;
if (nested.length !== 1 || nested[0].length !== 1 || nested[0][0].id !== 1)
    throw new Error("DELETE did not clean nested target arrays.");

consider nestedAll be [[{ id: 4 }], [{ id: 5 }]];
delete nestedAll where id > 0;
if (nestedAll.length !== 0)
    throw new Error("DELETE did not remove empty nested target arrays.");

consider file be new File by Temporary.path(), "utf8";
file.records = [{ id: 1, score: 1, active: false }, { id: 2, score: 5, active: false }];
insert file, { id: 3, score: 9, active: false };
update by file, { active: true } where score > 3;
consider records be Array.from(file.records);
if (records.length !== 3 || records[1].active !== true || records[0].active !== false)
    throw new Error("INSERT or UPDATE did not persist File records.");
delete by file where score > 5;
records = Array.from(file.records);
if (records.length !== 2 || records.some(record => record.score > 5))
    throw new Error("DELETE did not remove File records.");
file.delete();
