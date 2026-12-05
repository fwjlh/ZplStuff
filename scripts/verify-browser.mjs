import { readFileSync, readdirSync, statSync } from "node:fs";
import { dirname, join, resolve } from "node:path";
import { fileURLToPath } from "node:url";
import { spawnSync } from "node:child_process";

const root = resolve(dirname(fileURLToPath(import.meta.url)), "..");

function readNormalizedText(path, encoding = "utf8") {
    return readFileSync(path, encoding).replace(/\r\n/g, "\n");
}
const webRoot = join(root, "src", "ZplStuff.Web", "wwwroot");
const html = readNormalizedText(join(webRoot, "index.html"), "utf8");
const errors = [];
const allIds = [...html.matchAll(/\bid="([^"]+)"/g)].map(match => match[1]);
const elementIds = new Set(allIds);
if (elementIds.size !== allIds.length) errors.push("index.html contains duplicate element IDs.");
const sourceFiles = readdirSync(webRoot).filter(file => file.endsWith(".js"));
const appSource = readNormalizedText(join(webRoot, "app.js"), "utf8");

for (const file of ["index.html", "styles.css", ...sourceFiles]) {
    const path = join(webRoot, file);
    if (statSync(path).size > 25_000) errors.push(file + " exceeds the 25 KB file-size limit.");
}

for (const file of sourceFiles) {
    const path = join(webRoot, file);
    const source = readNormalizedText(path, "utf8");
    const bytes = statSync(path).size;
    if (bytes > 25_000) {
        errors.push(file + " exceeds the 25 KB source-file limit (" + bytes + " bytes).");
    }

    const syntax = spawnSync(process.execPath, ["--input-type=module", "--check"], {
        input: source,
        encoding: "utf8"
    });
    if (syntax.status !== 0) {
        errors.push(file + " has a JavaScript syntax error: " + (syntax.stderr || syntax.stdout).trim());
    }

    for (const match of source.matchAll(/querySelector\(["']#([^"']+)["']\)/g)) {
        if (!elementIds.has(match[1])) {
            errors.push(file + " references missing HTML id #" + match[1] + ".");
        }
    }

    for (const match of source.matchAll(/from\s+["']\.\/([^"']+)["']/g)) {
        if (!sourceFiles.includes(match[1])) {
            errors.push(file + " imports missing module " + match[1] + ".");
        }
    }
}

// The remaining verifier checks are retained in the repository version.
