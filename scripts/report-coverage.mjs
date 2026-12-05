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

const sourceLines = new Map();
const seenReportContents = new Set();
let uniqueReportCount = 0;

for (const report of reports) {
    const xml = readFileSync(report, "utf8");
    if (seenReportContents.has(xml)) continue;
    seenReportContents.add(xml);
    uniqueReportCount++;

    if (!xml.match(/<coverage\\b[^>]*>/)) {
        console.error("Invalid Cobertura report: " + relative(root, report));
        process.exitCode = 1;
        continue;
    }

    for (const classMatch of xml.matchAll(/<class\\b([^>]*)>([\\s\\S]*?)<\\/class>/g)) {
        const classAttributes = attributes(classMatch[1]);
        const fileName = classAttributes.filename || classAttributes.name || relative(root, report);
        for (const lineMatch of classMatch[2].matchAll(/<line\\b([^>]*?)(?:\\/?>)([\\s\\S]*?)<\\/line>|<line\\b([^>]*?)\\/>/g)) {
            const line = attributes(lineMatch[1] || lineMatch[3] || "");
            const lineNumber = line.number || "?";
            const lineKey = fileName + ":" + lineNumber;
            const existing = sourceLines.get(lineKey) || { covered: false, branches: new Map() };
            existing.covered ||= Number(line.hits || 0) > 0;

            const lineBody = lineMatch[2] || "";
            const conditions = [...lineBody.matchAll(/<condition\\b([^>]*)\\/>/g)];
            for (const conditionMatch of conditions) {
                const condition = attributes(conditionMatch[1]);
                const conditionKey = (condition.type || "branch") + ":" + (condition.number || "unknown");
                const branch = existing.branches.get(conditionKey) || { covered: false };
                branch.covered ||= (condition.coverage || "").startsWith("100%");
                existing.branches.set(conditionKey, branch);
            }

            if (conditions.length === 0 && line["condition-coverage"]) {
                const counts = line["condition-coverage"].match(/(\\d+)\\/(\\d+)/);
                if (counts) {
                    const coveredCount = Number(counts[1]);
                    const branchCount = Number(counts[2]);
                    for (let index = 0; index < branchCount; index++) {
                        const key = "fallback:" + index;
                        const branch = existing.branches.get(key) || { covered: false };
                        branch.covered ||= index < coveredCount;
                        existing.branches.set(key, branch);
                    }
                }
            }

            sourceLines.set(lineKey, existing);
        }
    }
}

const linesCovered = [...sourceLines.values()].filter(line => line.covered).length;
const linesValid = sourceLines.size;
const allBranches = [...sourceLines.entries()].flatMap(([lineKey, line]) =>
    [...line.branches.values()].map(branch => ({ lineKey, covered: branch.covered })));
const branchesCovered = allBranches.filter(branch => branch.covered).length;
const branchesValid = allBranches.length;
const uncovered = [...sourceLines.entries()]
    .filter(([, line]) => !line.covered)
    .map(([lineKey]) => lineKey);
const partialBranches = [...sourceLines.entries()]
    .filter(([, line]) => line.branches.size > 0 && [...line.branches.values()].some(branch => !branch.covered))
    .map(([lineKey, line]) => {
        const covered = [...line.branches.values()].filter(branch => branch.covered).length;
        return lineKey + " (" + percent(covered, line.branches.size) + ")";
    });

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
