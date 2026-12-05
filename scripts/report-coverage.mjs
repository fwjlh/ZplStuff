import { existsSync, readFileSync, readdirSync } from "node:fs";
import { join, relative, resolve } from "node:path";
import { fileURLToPath } from "node:url";

const root = join(fileURLToPath(new URL(".", import.meta.url)), "..");
const configuredResultsRoot = process.env.ZPLSTUFF_TEST_RESULTS_DIR;
const testRoots = configuredResultsRoot
    ? [resolve(configuredResultsRoot)]
    : [
        join(root, "TestResults"),
        join(root, "tests", "ZplStuff.Core.Tests", "TestResults"),
        join(root, "tests", "ZplStuff.Web.Tests", "TestResults")
    ];

function findReports(directory) {
    if (!existsSync(directory)) return [];
    const reports = [];
    for (const entry of readdirSync(directory, { withFileTypes: true })) {
        const path = join(directory, entry.name);
        if (entry.isDirectory()) reports.push(...findReports(path));
        else if (entry.isFile() && entry.name === "coverage.cobertura.xml") reports.push(path);
    }
    return reports;
}

function attributes(source) {
    return Object.fromEntries([...source.matchAll(/([\w-]+)="([^"]*)"/g)].map(match => [match[1], match[2]]));
}

const reports = testRoots.flatMap(findReports);
if (reports.length === 0) {
    console.error("No Cobertura reports were found. Run the full test suite with Coverlet collection enabled.");
    process.exit(1);
}

let linesCovered = 0;
let linesValid = 0;
let branchesCovered = 0;
let branchesValid = 0;
const uncovered = [];
const partialBranches = [];
const seenReportContents = new Set();
let uniqueReportCount = 0;

for (const report of reports) {
    const xml = readFileSync(report, "utf8");
    if (seenReportContents.has(xml)) continue;
    seenReportContents.add(xml);
    uniqueReportCount++;
    const coverageTag = xml.match(/<coverage\b([^>]*)>/);
    if (!coverageTag) {
        console.error("Invalid Cobertura report: " + relative(root, report));
        process.exitCode = 1;
        continue;
    }
    const totals = attributes(coverageTag[1]);
    linesCovered += Number(totals["lines-covered"] || 0);
    linesValid += Number(totals["lines-valid"] || 0);
    branchesCovered += Number(totals["branches-covered"] || 0);
    branchesValid += Number(totals["branches-valid"] || 0);

    for (const classMatch of xml.matchAll(/<class\b([^>]*)>([\s\S]*?)<\/class>/g)) {
        const classAttributes = attributes(classMatch[1]);
        const fileName = classAttributes.filename || classAttributes.name || relative(root, report);
        for (const lineMatch of classMatch[2].matchAll(/<line\b([^>]*)\/?\s*>/g)) {
            const line = attributes(lineMatch[1]);
            if (Number(line.hits || 0) === 0)
                uncovered.push(fileName + ":" + (line.number || "?"));
            if (line["condition-coverage"] && !line["condition-coverage"].startsWith("100%"))
                partialBranches.push(fileName + ":" + (line.number || "?") + " (" + line["condition-coverage"] + ")");
        }
    }
}

const percent = (covered, valid) => valid === 0 ? "n/a" : (covered * 100 / valid).toFixed(2) + "%";
console.log("Coverage reports: " + uniqueReportCount);
console.log("Line coverage: " + linesCovered + "/" + linesValid + " (" + percent(linesCovered, linesValid) + ")");
console.log("Branch coverage: " + branchesCovered + "/" + branchesValid + " (" + percent(branchesCovered, branchesValid) + ")");
console.log("Uncovered source lines: " + uncovered.length);
for (const item of uncovered.slice(0, 200)) console.log("  " + item);
if (uncovered.length > 200) console.log("  ... " + (uncovered.length - 200) + " additional uncovered lines");
console.log("Partially covered branch lines: " + partialBranches.length);
for (const item of partialBranches.slice(0, 200)) console.log("  " + item);
if (partialBranches.length > 200) console.log("  ... " + (partialBranches.length - 200) + " additional branch lines");
console.log("Coverage is reported without excluding uncovered application code; the engineering target remains 100% line and branch coverage.");
