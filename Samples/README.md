# DEAL.JS learning samples

This directory is organized as a learning path. Read the tutorials in numerical order, then use the practical exercises to combine the instructions.

## Learning path

1. [00 — Start here](tutorials/00-Start-Here.djs): run a minimal DEAL program and understand comments, modules, and output.
2. [01 — Values, decisions, and loops](tutorials/01-Values-Conditions-Loops.djs): variables, conditions, and iteration.
3. [02 — Collection queries](tutorials/02-Collections-Where-Order-Limit.djs): filter, sort, and page arrays using `where`, `order by`, and `limit`.
4. [03 — Select, collect, and distinct](tutorials/03-Select-Collect-Distinct.djs): project fields, build records, and remove duplicates.
5. [04 — Modules and commands](tutorials/04-Modules-and-Commands.djs): compose reusable DEAL modules and commands.
6. [05 — Browser and Fetch](tutorials/05-Browser-and-Fetch.djs): browser navigation and HTTP requests.
7. [06 — Asynchronous work and errors](tutorials/06-Async-and-Errors.djs): Promise workflows and error handlers.

## Practical exercises

- [Product catalogue](practicals/01-Product-Catalog.djs): combine filtering, ordering, paging, projection, and collection.
- [Runtime smoke tests](tests/README.md): manual checks for a configured ClearScript host.

## How to run

Run a `.djs` file with the DEAL.JS host configured for this repository. Browser tutorials additionally require a supported browser driver; Fetch examples require network access. The examples use safe placeholder URLs and data. A smoke test is a runtime check, not a substitute for testing every supported browser driver.

## Reading conventions

- DEAL is the primary language in every tutorial. JavaScript appears only where it is deliberately used as interoperable host code.
- Comments explain the intent, the effect of each instruction, and what to inspect when learning.
- Each lesson introduces one concept before combining it with earlier concepts.
- Expected outputs are illustrative and are included where they make a syntax example easier to verify.
- Keyword spelling follows the compiler's DEAL grammar. User-defined identifiers and object member names retain their normal JavaScript case sensitivity.
