use deal/core;

use deal/data/temporary;
use deal/make/logical;

reserve #Download:identifier as "Download";
reserve #Send:identifier as "Send";

command current = null;
command back = null;
command next = null;
command loaded = false;
command fetched = false;