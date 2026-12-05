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

for (const required of [
    "maximumFileBytes=4_000_000",
    "source.length>1_000_000",
    "activeFileReader.abort()",
    "function scheduleEditorRender(){\n setOutputActionsEnabled(false);\n clearProofread();\n labelaryLabelIndex=0;",
    "invalidateRender();",
    "editorRenderTimer=setTimeout(()=>{\n  editorRenderTimer=null;\n  render();\n },180);",
    "if(requestId!==latestRequest)return;"
]) {
    if (!appSource.includes(required)) {
        errors.push("app.js is missing expected editor safety behaviour: " + required);
    }
}

for (const [required, label] of [
    ["let templateListSequence=0;", "saved-template list sequencing"],
    ["let versionLoadSequence=0;", "template-version sequencing"],
    ["let templateLoadSequence=0;", "template-definition sequencing"],
    ["sequence!==versionLoadSequence", "stale template-version response rejection"],
    ["sequence!==templateLoadSequence", "stale template-definition response rejection"]
]) {
    if (!readNormalizedText(join(webRoot, "templates.js"), "utf8").includes(required)) {
        errors.push("templates.js is missing " + label + ".");
    }
}

for (const [required, label] of [
    ["let databaseQuerySequence=0;", "database query sequencing"],
    ["let databaseLabelSequence=0;", "database label preview sequencing"],
    ["if(JSON.stringify(readDatabaseQueryRequest())!==requestSnapshot)return;", "stale database query rejection"],
    ["sourceSnapshot!==editor.value", "stale database batch rejection"]
]) {
    if (!readNormalizedText(join(webRoot, "data-sources.js"), "utf8").includes(required)) {
        errors.push("data-sources.js is missing " + label + ".");
    }
}

for (const [required, label] of [
    ["function invalidateDatabaseOperations()", "database operation invalidation"],
    ["queryButton.disabled=false", "database query button recovery"],
    ["if(sequence===localBatchSequence)", "stale local batch UI protection"],
    ["databaseBatchSequence++;", "database batch invalidation on query changes"]
]) {
    if (!readNormalizedText(join(webRoot, "data-sources.js"), "utf8").includes(required)) {
        errors.push("data-sources.js is missing " + label + ".");
    }
}

for (const [path, required, label] of [
    ["data-sources.js", "let databaseProfilesSequence=0;", "database profile-list sequencing"],
    ["data-sources.js", "if(sequence!==databaseProfilesSequence)return;", "stale database profile-list rejection"],
    ["printers.js", "let printerProfileLoadSequence=0;", "printer profile-list sequencing"],
    ["printers.js", "if(sequence!==printerProfileLoadSequence)return;", "stale printer profile-list rejection"]
]) {
    if (!readNormalizedText(join(webRoot, path), "utf8").includes(required)) {
        errors.push(path + " is missing " + label + ".");
    }
}

for (const [path, required, label] of [
    ["templates.js", "let detectionSequence=0;", "template-variable detection sequencing"],
    ["templates.js", "dataInput.value!==dataSnapshot", "stale sample-data detection rejection"],
    ["templates.js", "let importSequence=0;", "template import sequencing"],
    ["data-sources.js", 'document.querySelector("#template-data").addEventListener("input"', "local batch invalidation on sample-data edits"]
]) {
    if (!readNormalizedText(join(webRoot, path), "utf8").includes(required)) {
        errors.push(path + " is missing " + label + ".");
    }
}

for (const [path, required, label] of [
    ["templates.js", "if(sequence!==importSequence)return;", "stale import completion rejection"],
    ["templates.js", 'document.querySelector("#template-data").addEventListener("input"', "template data preview invalidation"],
    ["data-sources.js", 'const localBatchButton=document.querySelector("#batch-button")', "local batch control recovery"]
]) {
    if (!readNormalizedText(join(webRoot, path), "utf8").includes(required)) {
        errors.push(path + " is missing " + label + ".");
    }
}

for (const [required, label] of [
    ["async function lockDatabaseVault()", "database vault lock handler"],
    ['button.disabled=true;\n try{\n  const response=await fetch("/api/data/profiles/lock"', "database vault lock busy state"],
    ['if(document.querySelector("#database-profile").value!==name)return;', "stale database connection-test result rejection"]
]) {
    if (!readNormalizedText(join(webRoot, "data-sources.js"), "utf8").includes(required)) {
        errors.push("data-sources.js is missing " + label + ".");
    }
}

for (const [required, label] of [
    ["let restoreSequence=0;", "template restore sequencing"],
    ["let deleteSequence=0;", "template deletion sequencing"],
    ["sequence!==restoreSequence", "stale template restore rejection"],
    ["if(sequence===deleteSequence)", "stale template deletion status rejection"]
]) {
    if (!readNormalizedText(join(webRoot, "templates.js"), "utf8").includes(required)) {
        errors.push("templates.js is missing " + label + ".");
    }
}

for (const [required, label] of [
    ['variable.name+" ["+variable.type+"]', "typed variable catalogue display"],
    ["variable.formats.length", "variable formatting rule display"]
]) {
    if (!readNormalizedText(join(webRoot, "templates.js"), "utf8").includes(required)) {
        errors.push("templates.js is missing " + label + ".");
    }
}

for (const [path, required, label] of [
    ["templates.js", "async function validateTemplate()", "template validation action"],
    ["templates.js", 'fetch("/api/templates/validate"', "template validation endpoint call"],
    ["templates.js", "result.formatDiagnostics", "format diagnostic display"],
    ["index.html", 'id="template-validation-results"', "template validation results panel"],
    ["index.html", 'id="validate-template-button"', "template validation button"]
]) {
    const source = path.endsWith(".html")
        ? html
        : readNormalizedText(join(webRoot, path), "utf8");
    if (!source.includes(required)) {
        errors.push(path + " is missing " + label + ".");
    }
}

for (const [required, label] of [
    ["function invalidateTemplateValidation()", "template validation invalidation handler"],
    ['editor.addEventListener("input",invalidateTemplateValidation)', "template validation source-change recovery"],
    ["output.textContent=\"Validation in progress…\";", "template validation stale-report clearing"]
]) {
    if (!readNormalizedText(join(webRoot, "templates.js"), "utf8").includes(required)) {
        errors.push("templates.js is missing " + label + ".");
    }
}

for (const [path, required, label] of [
    ["templates.js", "outdated validation result was discarded", "stale validation response feedback"],
    ["templates.js", 'dataInput.dispatchEvent(new Event("input",{bubbles:true}))', "validation invalidation after variable detection"],
    ["data-sources.js", 'sampleDataInput.dispatchEvent(new Event("input",{bubbles:true}))', "validation invalidation after Excel import"]
]) {
    if (!readNormalizedText(join(webRoot, path), "utf8").includes(required)) {
        errors.push(path + " is missing " + label + ".");
    }
}

for (const [required, label] of [
    ['class="app-header"', "app header shell"],
    ['class="setup-card"', "label setup card"],
    ['class="pane source-pane"', "source editor pane"],
    ['class="pane preview-pane"', "preview pane"],
    ['class="app-footer"', "workspace footer"],
    ['id="label-width"', "label width control"],
    ['id="label-height"', "label height control"],
    ['id="dpi"', "DPI control"],
    ['id="zpl-editor"', "ZPL editor"],
    ['id="label-preview"', "label preview"],
    ['id="render-mode"', "local/Labelary renderer mode"],
    ['id="export-png-button"', "PNG label export"],
    ['id="export-jpg-button"', "JPEG label export"],
    ['id="proofread-button"', "barcode proof-reading action"],
    ['id="proofread-results"', "barcode proof-reading results"],
    ['id="export-proofread-json"', "JSON barcode report export"],
    ['id="export-proofread-csv"', "CSV barcode report export"]
]) {
    if (!html.includes(required)) errors.push("index.html is missing " + label + ".");
}
for (const [required, label] of [
    ['class="skip-link"', "keyboard skip link"],
    ['aria-label="File and verification actions"', "named action navigation"],
    ['id="workspace" aria-label="Label authoring workspace"', "named authoring workspace"]
]) {
    if (!html.includes(required)) errors.push("index.html is missing " + label + ".");
}
const styles = readNormalizedText(join(webRoot, "styles.css"), "utf8");
for (const [required, label] of [
    [":focus-visible", "visible keyboard focus styling"],
    ["@media(max-width:1050px)", "tablet layout breakpoint"],
    ["@media(max-width:650px)", "mobile layout breakpoint"],
    ["@media(max-width:390px)", "small-phone layout breakpoint"],
    ["@media(prefers-reduced-motion:reduce)", "reduced-motion support"],
    ["min-height:44px", "mobile touch target sizing"],
    ["font-size:16px", "mobile input text sizing"],
    ["overflow-y:auto", "scrollable source tool drawers"],
    [".preview-actions", "label export action layout"],
    [".proofread-panel", "barcode proof-read results panel"],
    [".proofread-actions", "barcode report export controls"],
    [".barcode-location-overlay.matched", "matched barcode location overlay"],
    [".barcode-location-overlay.unexpected", "unexpected barcode location overlay"],
    [".barcode-location-overlay.inconclusive", "inconclusive barcode location overlay"]
]) {
    if (!styles.includes(required)) errors.push("styles.css is missing " + label + ".");
}
if (!appSource.includes('"/api/verification/labelary?labelIndex="+labelaryLabelIndex')) errors.push("app.js is missing Labelary preview mode label navigation.");
if (!appSource.includes('renderModeInput.addEventListener("change"')) errors.push("app.js is missing renderer mode switching.");
if (!appSource.includes('function scheduleEditorRender(){\n setOutputActionsEnabled(false);\n clearProofread();\n labelaryLabelIndex=0;')) errors.push("app.js must disable stale output actions, clear proof-read results and reset remote label navigation after source edits.");
if (!appSource.includes('"/api/preview/proofread"')) errors.push("app.js is missing the local barcode proof-read request.");
if (!appSource.includes('function selectedLabelIndex(){\n return renderModeInput.value==="labelary"?labelaryLabelIndex:currentLabelIndex;\n}')) errors.push("app.js must resolve the selected local or Labelary page index.");
if (!appSource.includes('link.download="label-"+(selectedLabelIndex()+1)+".png"')) errors.push("app.js must name PNG exports with the selected label page number.");
if (!appSource.includes("const labelIndex=selectedLabelIndex();")) errors.push("app.js must use the selected page index for JPEG proof-reading and export.");
if (!appSource.includes('report.verdict.toUpperCase()')) errors.push("app.js is missing the barcode comparison verdict.");
if (!appSource.includes('finding.status.toUpperCase()')) errors.push("app.js is missing per-barcode proof-read findings.");
if (!appSource.includes('renderBarcodeLocationOverlays(report.findings,renderModeInput.value,currentLabelIndex)')) errors.push("app.js must render barcode geometry on the selected local label.");
if (!appSource.includes('labelIndex:index')) errors.push("app.js must associate whole-job findings with their label page.");
const overlaySource = readNormalizedText(join(webRoot, "barcode-overlays.js"), "utf8");
if (!overlaySource.includes('bounds.imageWidth') || !overlaySource.includes('bounds.imageHeight')) errors.push("barcode overlays must scale coordinates against the scanned image dimensions.");
if (!appSource.includes('void proofreadAllLabels();')) errors.push("app.js must automatically proof-read every local rendered label.");
if (!appSource.includes('void proofreadAllLabelary();')) errors.push("app.js must automatically proof-read every Labelary page.");
if (!appSource.includes('for(let index=0;index<pageCount;index++)')) errors.push("app.js must iterate through every Labelary page in a multi-label job.");
if (!appSource.includes('"/api/verification/labelary?labelIndex="+labelIndex')) errors.push("app.js must render each Labelary page for whole-job barcode proof-reading.");
if (!appSource.includes('renderProofreadReport(totals,"All "+pageCount+" Labelary labels")')) errors.push("app.js must display one aggregate Labelary proof-read report.");
const proofreadExportsSource = readNormalizedText(join(webRoot, "proofread-exports.js"), "utf8");
if (!proofreadExportsSource.includes("export function exportProofreadJson(")) errors.push("proofread-exports.js is missing JSON proof-read report export.");
if (!proofreadExportsSource.includes("export function exportProofreadCsv(")) errors.push("proofread-exports.js is missing CSV proof-read report export.");
if (!proofreadExportsSource.includes("schemaVersion:1")) errors.push("JSON proof-read exports must include a schema version.");
if (!proofreadExportsSource.includes("function csvCell(value)")) errors.push("CSV proof-read exports must escape cell values.");
if (!proofreadExportsSource.includes('recordType:"summary"')) errors.push("CSV proof-read exports must include aggregate summary metrics.");
if (!proofreadExportsSource.includes('const firstNonWhitespace=text.trimStart()[0]')) errors.push("CSV proof-read exports must guard against spreadsheet formula injection.");
if (!appSource.includes('for(let index=0;index<images.length;index++)')) errors.push("app.js must iterate through every image in a multi-label render.");
if (!appSource.includes('Label "+(index+1)+" · "+finding.format')) errors.push("app.js must identify the label page for each finding.");
if (!appSource.includes('renderedZplSource')) errors.push("app.js must retain the exact ZPL source associated with the rendered image.");
if (!appSource.includes('proofreadImage(imageBase64,sourceSnapshot,labelIndex,"JPEG export")')) errors.push("app.js must proof-read the actual JPEG export before download.");
if (!appSource.includes('readBlobAsBase64(blob)')) errors.push("app.js is missing JPEG image data conversion for proof-reading.");
if (!appSource.includes('await waitForImage(image)')) errors.push("app.js must wait for the preview image before JPEG conversion.");
if (!readNormalizedText(join(webRoot, "templates.js"), "utf8").includes('result.renderedZpl')) errors.push("templates.js must pass substituted ZPL into barcode proof-reading.");
if (!readNormalizedText(join(webRoot, "data-sources.js"), "utf8").includes('result.renderedZpl')) errors.push("data-sources.js must pass substituted ZPL into barcode proof-reading.");
if (!appSource.includes('canvas.toBlob(resolve,"image/jpeg",0.92)')) errors.push("app.js is missing local JPEG export.");
if (!appSource.includes('control.addEventListener("change",()=>{labelaryLabelIndex=0;render();})')) errors.push("app.js must reset remote label navigation after dimension changes.");
if (!html.includes('id="printer-connection-test-button"')) errors.push("index.html is missing the non-printing printer connection button.");
if (!readNormalizedText(join(webRoot, "printers.js"), "utf8").includes('addEventListener("click",testPrinterConnection)')) errors.push("printers.js is missing the printer connection button handler.");
if (!readNormalizedText(join(webRoot, "printers.js"), "utf8").includes('"/api/printers/test-connection"')) errors.push("printers.js is missing the non-printing TCP connectivity check.");
if (!html.includes('id="printer-identify-zebra-button"')) errors.push("index.html is missing the explicit Zebra identity control.");
if (!readNormalizedText(join(webRoot, "printers.js"), "utf8").includes('"/api/printers/identify-zebra"')) errors.push("printers.js is missing the opt-in Zebra identity request.");
if (!readNormalizedText(join(root, "src", "ZplStuff.Web", "Endpoints", "PrinterEndpoints.cs"), "utf8").includes('"/api/printers/identify-zebra"')) errors.push("PrinterEndpoints is missing the Zebra identity route.");
if (!readNormalizedText(join(root, "src", "ZplStuff.Web", "Endpoints", "PrinterEndpoints.cs"), "utf8").includes('"/api/printers/test-connection"')) errors.push("PrinterEndpoints is missing the non-printing connectivity route.");
const loopbackMiddleware = readNormalizedText(join(root, "src", "ZplStuff.Web", "Security", "LoopbackOnlyMiddleware.cs"), "utf8");
if (!loopbackMiddleware.includes('IsAllowedBrowserOrigin(context.Request.Headers["Origin"].ToString(), context.Request)')) errors.push("Loopback middleware must validate browser Origin headers.");
if (!loopbackMiddleware.includes("IsCrossSiteFetch(context.Request.Headers)")) errors.push("Loopback middleware must reject cross-site Fetch Metadata.");
if (!loopbackMiddleware.includes("parsed.Port == requestPort")) errors.push("Loopback middleware must reject cross-origin loopback ports.");
if (!loopbackMiddleware.includes("parsed.Scheme, requestScheme")) errors.push("Loopback middleware must require the same browser request scheme.");
if (styles.includes("fonts.googleapis.com")) {
    errors.push("styles.css must not require an external font service.");
}

for (const match of html.matchAll(/<script\b[^>]*\bsrc="([^"]+)"/g)) {
    const scriptPath = resolve(webRoot, match[1].replace(/^\//, ""));
    if (!scriptPath.startsWith(webRoot) || !statSyncSafe(scriptPath)) {
        errors.push("HTML references missing or out-of-root script " + match[1] + ".");
    }
}


const printerSource = readNormalizedText(join(webRoot, "printers.js"), "utf8");
for (const required of [
    '"/api/printers/inspect-zebra"',
    'printer-inspect-zebra-button',
    "inspectZebraPrinter"
]) {
    if (!printerSource.includes(required)) {
        errors.push("printers.js is missing read-only printer inspection behaviour: " + required);
    }
}

if (errors.length > 0) {
    for (const error of errors) {
        process.stderr.write("FAIL: " + error + "\n");
    }
    process.exitCode = 1;
} else {
    process.stdout.write("Browser checks passed: " + sourceFiles.length + " JavaScript modules, syntax, selectors, imports and file sizes.\n");
}

function statSyncSafe(path) {
    try {
        return statSync(path).isFile();
    } catch {
        return false;
    }
}
