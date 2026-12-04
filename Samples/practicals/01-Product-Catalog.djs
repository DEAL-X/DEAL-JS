// PRACTICAL 01 — Product catalogue
// Goal: combine the collection-query and data-shaping lessons in one workflow.

Use deal/core;

Consider products be [
    { Sku: "A-10", Name: "Notebook", Category: "Stationery", Price: 4.5, Stock: 40 },
    { Sku: "B-20", Name: "Pen", Category: "Stationery", Price: 1.8, Stock: 120 },
    { Sku: "C-30", Name: "Desk lamp", Category: "Home", Price: 24, Stock: 12 },
    { Sku: "D-40", Name: "Cable", Category: "Electronics", Price: 8, Stock: 0 },
    { Sku: "E-50", Name: "USB hub", Category: "Electronics", Price: 18, Stock: 8 }
];

// Step 1: exclude out-of-stock products.
Consider available be products where Stock > 0;

// Step 2: sort by price, then name for stable and understandable ordering.
Consider sorted be available order by Price asc, Name asc;

// Step 3: return the first three records.
Consider page be sorted limit 0, 3;

// Step 4: project only the fields needed by the storefront.
Consider cards be select Sku, Name, Price from page;

// Step 5: collect metadata into one summary record.
Consider result be collect(
    { Items: cards },
    { TotalAvailable: available.length, PageSize: cards.length }
);

Print result;

// Extension: add a maximum-price condition, then order descending to show
// the most expensive available items first.
