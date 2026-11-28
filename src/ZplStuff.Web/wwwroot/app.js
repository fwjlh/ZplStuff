export const editor=document.querySelector("#zpl-editor");
export const preview=document.querySelector("#label-preview");
export const widthInput=document.querySelector("#label-width");
export const heightInput=document.querySelector("#label-height");
export const dpiInput=document.querySelector("#dpi");
const verifyButton=document.querySelector("#verify-button");
let activeRequest=null;
let verificationRequest=null;
let latestRequest=0;
let verificationId=0;
let proofreadGeneration=0;
let renderedImages=[];
let currentLabelIndex=0;
let editorRenderTimer=null;
let activeFileReader=null;
let fileReadGeneration=0;
let renderedAltText="Locally rendered ZPL label";
let renderedZplSource=editor.value;
let labelaryLabelCount=1;
let labelaryLabelIndex=0;
const renderModeInput=document.querySelector("#render-mode");
const exportPngButton=document.querySelector("#export-png-button");
const exportJpgButton=document.querySelector("#export-jpg-button");
const proofreadButton=document.querySelector("#proofread-button");
const proofreadPanel=document.querySelector("#proofread-panel");
const proofreadSummary=document.querySelector("#proofread-summary");
const proofreadResults=document.querySelector("#proofread-results");
const exportProofreadJsonButton=document.querySelector("#export-proofread-json");
const exportProofreadCsvButton=document.querySelector("#export-proofread-csv");
let latestProofreadReport=null;
let latestProofreadDescription="";
const sample="^XA\n^FO40,35^A0N,42,42^FDZPL STUFF^FS\n^FO40,100^GB560,3,3^FS\n^FO40,130^A0N,26,26^FDYour label starts here^FS\n^FO40,185^A0N,20,20^FDLocal preview workspace^FS\n^FO40,250^GB560,110,2^FS\n^FO58,275^A0N,22,22^FDORDER: 100042^FS\n^FO58,315^A0N,18,18^FDHANDLE WITH CARE^FS\n^XZ";

export function currentRequest(){
 return {zpl:editor.value,widthInches:Number(widthInput.value),heightInches:Number(heightInput.value),dpi:Number(dpiInput.value)};
}
export function setInspection(message,detail=""){
 const inspection=document.querySelector("#inspection");
 inspection.textContent=message;
 inspection.title=detail;
}
export function downloadTextFile(value,fileName){
 const url=URL.createObjectURL(new Blob([value],{type:"text/plain;charset=utf-8"}));
 const link=document.createElement("a");
 link.href=url;
 link.download=fileName;
 link.click();
 setTimeout(()=>URL.revokeObjectURL(url),1000);
}
export function clearVerification(){
 if(verificationRequest)verificationRequest.abort();
 verificationId++;
 document.querySelector("#labelary-result").hidden=true;
 document.querySelector("#labelary-image").removeAttribute("src");
 verifyButton.disabled=false;
 verifyButton.textContent="Verify with Labelary";
}
export function getRenderGeneration(){
 return latestRequest;
}
export function invalidateRender(){
 if(activeRequest)activeRequest.abort();
 latestRequest++;
 return latestRequest;
}
export function showRenderedImages(images,altText,zplSource=editor.value){
 renderedImages=images;
 renderedAltText=altText;
 renderedZplSource=zplSource;
 currentLabelIndex=0;
 displayRenderedLabel(altText);
 void proofreadAllLabels();
}
function updateLineCount(){
 document.querySelector("#line-count").textContent=editor.value.split("\n").length+" lines";
}
function renderDiagnostics(diagnostics,pending=false){
 const panel=document.querySelector("#diagnostics-panel");
 const results=document.querySelector("#diagnostic-results");
 const count=document.querySelector("#diagnostics-count");
 results.replaceChildren();
 count.textContent=pending?"Checking source…":diagnostics.length
  ? diagnostics.length+" issue"+(diagnostics.length===1?"":"s")
  : "No issues reported";
 panel.open=diagnostics.length>0;
 for(const diagnostic of diagnostics){
  const item=document.createElement("button");
  item.type="button";
  item.className="diagnostic-item "+(diagnostic.severity===1?"error":"warning");
  item.textContent=(diagnostic.severity===1?"Error":"Warning")+" · "+diagnostic.code
   +" · Line "+diagnostic.line+", column "+diagnostic.column+" — "+diagnostic.message;
  item.addEventListener("click",()=>{
   const offset=Math.max(0,Math.min(Number(diagnostic.offset)||0,editor.value.length));
   editor.focus();
   editor.setSelectionRange(offset,Math.min(offset+3,editor.value.length));
  });
  results.append(item);
 }
}
function setOutputActionsEnabled(enabled){
 exportPngButton.disabled=!enabled;
 exportJpgButton.disabled=!enabled;
 proofreadButton.disabled=!enabled;
}
function currentImageBase64(){
 const image=preview.querySelector("img");
 if(!image?.src.startsWith("data:image/png;base64,"))return null;
 return image.src.slice("data:image/png;base64,".length);
}
function selectedLabelIndex(){
 return renderModeInput.value==="labelary"?labelaryLabelIndex:currentLabelIndex;
}
function clearProofreadExport(){
 latestProofreadReport=null;
 latestProofreadDescription="";
 exportProofreadJsonButton.disabled=true;
 exportProofreadCsvButton.disabled=true;
}
function clearProofread(){
 proofreadGeneration++;
 proofreadPanel.hidden=true;
 proofreadSummary.textContent="";
 proofreadResults.replaceChildren();
 clearProofreadExport();
 delete proofreadPanel.dataset.verdict;
}
function displayRenderedLabel(altText){
 preview.replaceChildren();
 const image=document.createElement("img");
 image.alt=altText+" "+(currentLabelIndex+1);
 image.src="data:image/png;base64,"+renderedImages[currentLabelIndex];
 preview.append(image);
 setOutputActionsEnabled(true);
 const navigation=document.querySelector("#label-navigation");
 navigation.hidden=renderedImages.length<2;
 document.querySelector("#label-position").textContent="Label "+(currentLabelIndex+1)+" of "+renderedImages.length;
 document.querySelector("#previous-label").disabled=currentLabelIndex===0;
 document.querySelector("#next-label").disabled=currentLabelIndex===renderedImages.length-1;
}
function changeLabel(direction){
 if(renderModeInput.value==="labelary"){
  clearProofread();
  const nextIndex=labelaryLabelIndex+direction;
  if(nextIndex<0||nextIndex>=labelaryLabelCount)return;
  labelaryLabelIndex=nextIndex;
  void render();
  return;
 }
 const nextIndex=currentLabelIndex+direction;
 if(nextIndex<0||nextIndex>=renderedImages.length)return;
 currentLabelIndex=nextIndex;
 displayRenderedLabel(renderedAltText);
}
function displayLabelaryImage(result){
 renderedImages=[];
 renderedZplSource=editor.value;
 preview.replaceChildren();
 const image=document.createElement("img");
 image.alt="Labelary-rendered ZPL label "+(labelaryLabelIndex+1);
 image.src="data:image/png;base64,"+result.imageBase64;
 preview.append(image);
 setOutputActionsEnabled(true);
 labelaryLabelCount=Math.max(1,Number(result.labelCount)||1);
 const navigation=document.querySelector("#label-navigation");
 navigation.hidden=labelaryLabelCount<2;
 document.querySelector("#label-position").textContent="Label "+(labelaryLabelIndex+1)+" of "+labelaryLabelCount+" · Labelary";
 document.querySelector("#previous-label").disabled=labelaryLabelIndex===0;
 document.querySelector("#next-label").disabled=labelaryLabelIndex>=labelaryLabelCount-1;
 void proofreadAllLabelary();
}
function showError(message,diagnostics=[]){
 setOutputActionsEnabled(false);
 clearProofread();
 renderDiagnostics(diagnostics);
 renderedImages=[];
 document.querySelector("#label-navigation").hidden=true;
 preview.replaceChildren();
 const notice=document.createElement("div");
 notice.className="empty";
 notice.textContent=message;
 preview.append(notice);
 setInspection("Preview unavailable");
}
function exportPng(){
 const image=preview.querySelector("img");
 if(!image)return;
 const link=document.createElement("a");
 link.href=image.src;
 link.download="label-"+(selectedLabelIndex()+1)+".png";
 link.click();
}
async function exportJpg(){
 const image=preview.querySelector("img");
 if(!image)return;
 try{
  await waitForImage(image);
 }catch(error){
  setInspection(error.message);
  return;
 }
 if(!image.naturalWidth||!image.naturalHeight){
  setInspection("The preview image is not ready for JPEG export");
  return;
 }
 const labelIndex=selectedLabelIndex();
 const sourceSnapshot=renderedZplSource;
 const generation=proofreadGeneration;
 const canvas=document.createElement("canvas");
 canvas.width=image.naturalWidth;
 canvas.height=image.naturalHeight;
 const context=canvas.getContext("2d");
 if(!context)return;
 context.fillStyle="#ffffff";
 context.fillRect(0,0,canvas.width,canvas.height);
 context.drawImage(image,0,0);
 const blob=await new Promise(resolve=>canvas.toBlob(resolve,"image/jpeg",0.92));
 if(!blob){setInspection("Could not export JPG");return;}
 let imageBase64;
 try{
  imageBase64=await readBlobAsBase64(blob);
 }catch(error){
  setInspection(error.message);
  return;
 }
 if(generation!==proofreadGeneration)return;
 await proofreadImage(imageBase64,sourceSnapshot,labelIndex,"JPEG export");
 const url=URL.createObjectURL(blob);
 const link=document.createElement("a");
 link.href=url;
 link.download="label-"+(labelIndex+1)+".jpg";
 link.click();
 setTimeout(()=>URL.revokeObjectURL(url),1000);
}
async function waitForImage(image){
 if(image.complete)return;
 await new Promise((resolve,reject)=>{
  image.addEventListener("load",resolve,{once:true});
  image.addEventListener("error",()=>reject(new Error("The preview image could not be loaded.")),{once:true});
 });
}
async function readBlobAsBase64(blob){
 const dataUrl=await new Promise((resolve,reject)=>{
  const reader=new FileReader();
  reader.addEventListener("load",()=>resolve(String(reader.result??"")));
  reader.addEventListener("error",()=>reject(new Error("Could not read the JPEG export.")));
  reader.readAsDataURL(blob);
 });
 return dataUrl.slice(dataUrl.indexOf(",")+1);
}
async function proofreadAllLabelary(){
 const sourceSnapshot=renderedZplSource;
 const pageCount=labelaryLabelCount;
 const requestGeneration=++proofreadGeneration;
 proofreadButton.disabled=true;
 proofreadPanel.hidden=false;
 proofreadResults.replaceChildren();
 clearProofreadExport();
 const totals={expectedCount:0,matchedCount:0,missingCount:0,unexpectedCount:0,inconclusiveCount:0,findings:[]};
 let hasBarcodeFields=false;
 try{
  for(let index=0;index<pageCount;index++){
   if(requestGeneration!==proofreadGeneration)return;
   proofreadSummary.textContent="Checking Labelary page "+(index+1)+" of "+pageCount+"…";
   try{
    const imageBase64=await requestLabelaryImage(index);
    const report=await requestBarcodeReport(imageBase64,sourceSnapshot,index);
    totals.expectedCount+=report.expectedCount;
    totals.matchedCount+=report.matchedCount;
    totals.missingCount+=report.missingCount;
    totals.unexpectedCount+=report.unexpectedCount;
    totals.inconclusiveCount+=report.inconclusiveCount;
    hasBarcodeFields=hasBarcodeFields||report.expectedCount>0;
    totals.findings.push(...report.findings.map(finding=>({
     ...finding,
     labelIndex:index,
     format:"Label "+(index+1)+" · "+finding.format
    })));
   }catch(error){
    totals.inconclusiveCount++;
    totals.findings.push({
     status:"inconclusive",
     format:"Label "+(index+1)+" · Labelary",
     value:"",
     message:error.message
    });
   }
  }
  if(requestGeneration!==proofreadGeneration)return;
  totals.verdict=totals.missingCount||totals.unexpectedCount
   ?"failed"
   :totals.inconclusiveCount
    ?"inconclusive"
    :hasBarcodeFields
     ?"passed"
     :"no-barcodes";
  renderProofreadReport(totals,"All "+pageCount+" Labelary labels");
 }finally{
  if(requestGeneration===proofreadGeneration)
   proofreadButton.disabled=false;
 }
}
async function requestLabelaryImage(labelIndex){
 const response=await fetch("/api/verification/labelary?labelIndex="+labelIndex,{
  method:"POST",
  headers:{"Content-Type":"application/json"},
  body:JSON.stringify(currentRequest())
 });
 const result=await response.json();
 if(!response.ok)throw new Error(result.error||"Labelary could not render label "+(labelIndex+1)+".");
 return result.imageBase64;
}
async function proofreadAllLabels(){
 const images=[...renderedImages];
 if(!images.length)return;
 const sourceSnapshot=renderedZplSource;
 const requestGeneration=++proofreadGeneration;
 proofreadButton.disabled=true;
 proofreadPanel.hidden=false;
 proofreadResults.replaceChildren();
 clearProofreadExport();
 const totals={expectedCount:0,matchedCount:0,missingCount:0,unexpectedCount:0,inconclusiveCount:0,findings:[]};
 let hasBarcodeFields=false;
 try{
  for(let index=0;index<images.length;index++){
   if(requestGeneration!==proofreadGeneration)return;
   proofreadSummary.textContent="Checking label "+(index+1)+" of "+images.length+"…";
   try{
    const report=await requestBarcodeReport(images[index],sourceSnapshot,index);
    totals.expectedCount+=report.expectedCount;
    totals.matchedCount+=report.matchedCount;
    totals.missingCount+=report.missingCount;
    totals.unexpectedCount+=report.unexpectedCount;
    totals.inconclusiveCount+=report.inconclusiveCount;
    hasBarcodeFields=hasBarcodeFields||report.expectedCount>0;
    totals.findings.push(...report.findings.map(finding=>({
     ...finding,
     format:"Label "+(index+1)+" · "+finding.format
    })));
   }catch(error){
    totals.inconclusiveCount++;
    totals.findings.push({
     status:"inconclusive",
     format:"Label "+(index+1),
     value:"",
     message:error.message
    });
   }
  }
  if(requestGeneration!==proofreadGeneration)return;
  totals.verdict=totals.missingCount||totals.unexpectedCount
   ?"failed"
   :totals.inconclusiveCount
    ?"inconclusive"
    :hasBarcodeFields
     ?"passed"
     :"no-barcodes";
  renderProofreadReport(totals,"All "+images.length+" labels");
 }finally{
  if(requestGeneration===proofreadGeneration)
   proofreadButton.disabled=false;
 }
}
async function proofreadImage(imageBase64,zplSource,labelIndex,imageDescription){
 if(!imageBase64)return;
 const requestGeneration=++proofreadGeneration;
 proofreadButton.disabled=true;
 proofreadPanel.hidden=false;
 proofreadSummary.textContent="Scanning "+imageDescription+"…";
 proofreadResults.replaceChildren();
 clearProofreadExport();
 try{
  const report=await requestBarcodeReport(imageBase64,zplSource,labelIndex);
  if(requestGeneration!==proofreadGeneration)return;
  renderProofreadReport(report,imageDescription);
 }catch(error){
  if(requestGeneration===proofreadGeneration){
   proofreadPanel.dataset.verdict="inconclusive";
   proofreadSummary.textContent=error.message;
  }
 }finally{
  if(requestGeneration===proofreadGeneration)
   proofreadButton.disabled=false;
 }
}
async function requestBarcodeReport(imageBase64,zplSource,labelIndex){
 const response=await fetch("/api/preview/proofread",{
  method:"POST",
  headers:{"Content-Type":"application/json"},
  body:JSON.stringify({imageBase64,zpl:zplSource,labelIndex})
 });
 const result=await response.json();
 if(!response.ok)throw new Error(result.error||"Barcode proof-reading failed.");
 return result.report;
}
function renderProofreadReport(report,imageDescription){
 latestProofreadReport=report;
 renderBarcodeLocationOverlays(report.findings);
 latestProofreadDescription=imageDescription;
 exportProofreadJsonButton.disabled=false;
 exportProofreadCsvButton.disabled=false;
 const verdict=report.verdict.toUpperCase();
 proofreadSummary.textContent=imageDescription+" · "+(report.verdict==="no-barcodes"
  ?"NO BARCODE FIELDS · nothing to verify"
  :verdict+" · "+report.matchedCount+"/"+report.expectedCount+" expected matched"
   +(report.missingCount?" · "+report.missingCount+" missing":"")
   +(report.unexpectedCount?" · "+report.unexpectedCount+" unexpected":"")
   +(report.inconclusiveCount?" · "+report.inconclusiveCount+" needs review":""));
 proofreadPanel.dataset.verdict=report.verdict;
 proofreadResults.replaceChildren();
 if(!report.findings.length){
  const item=document.createElement("li");
  item.textContent="No barcode fields were found in the ZPL source.";
  proofreadResults.append(item);
  return;
 }
 for(const finding of report.findings){
  const item=document.createElement("li");
  item.dataset.status=finding.status;
  const heading=document.createElement("strong");
  heading.textContent=finding.status.toUpperCase()+" · "+finding.format;
  item.append(heading);
  if(finding.value)
   item.append(document.createTextNode(" · "+finding.value));
  const detail=document.createElement("span");
  detail.textContent=" — "+finding.message;
  item.append(detail);
  if(finding.location){
   const bounds=finding.location;
   const location=document.createElement("small");
   location.textContent=" Approx. image bounds: x="+Math.round(bounds.x)
    +", y="+Math.round(bounds.y)+", width="+Math.round(bounds.width)
    +", height="+Math.round(bounds.height)+" px.";
   item.append(location);
  }
  proofreadResults.append(item);
 }
}
function renderBarcodeLocationOverlays(findings){
 const preview=document.querySelector("#label-preview");
 preview.querySelectorAll(".barcode-location-overlay").forEach(item=>item.remove());
 if(renderModeInput.value!=="local")return;
 for(const finding of findings){
  if(finding.labelIndex!==undefined&&finding.labelIndex!==currentLabelIndex)continue;
  const bounds=finding.location;
  if(!bounds||!bounds.imageWidth||!bounds.imageHeight)continue;
  const overlay=document.createElement("div");
  overlay.className="barcode-location-overlay "+finding.status;
  overlay.style.left=(bounds.x/bounds.imageWidth*100)+"%";
  overlay.style.top=(bounds.y/bounds.imageHeight*100)+"%";
  overlay.style.width=(Math.max(bounds.width,Math.max(2,bounds.imageWidth*.008))/bounds.imageWidth*100)+"%";
  overlay.style.height=(Math.max(bounds.height,Math.max(2,bounds.imageHeight*.008))/bounds.imageHeight*100)+"%";
  overlay.title=finding.status.toUpperCase()+" · "+finding.format+" · "+(finding.value||finding.message);
  overlay.setAttribute("aria-label",overlay.title);
  preview.append(overlay);
 }
}
function exportProofreadJson(){
 if(!latestProofreadReport)return;
 const payload={
  schemaVersion:1,
  generatedAt:new Date().toISOString(),
  scope:latestProofreadDescription,
  verdict:latestProofreadReport.verdict,
  expectedCount:latestProofreadReport.expectedCount,
  matchedCount:latestProofreadReport.matchedCount,
  missingCount:latestProofreadReport.missingCount,
  unexpectedCount:latestProofreadReport.unexpectedCount,
  inconclusiveCount:latestProofreadReport.inconclusiveCount,
  findings:latestProofreadReport.findings
 };
 downloadReport(JSON.stringify(payload,null,2),"barcode-proofread-report.json","application/json");
}
function exportProofreadCsv(){
 if(!latestProofreadReport)return;
 const columns=["recordType","scope","verdict","expectedCount","matchedCount","missingCount","unexpectedCount","inconclusiveCount","status","format","value","message"];
 const summary={
  recordType:"summary",
  scope:latestProofreadDescription,
  verdict:latestProofreadReport.verdict,
  expectedCount:latestProofreadReport.expectedCount,
  matchedCount:latestProofreadReport.matchedCount,
  missingCount:latestProofreadReport.missingCount,
  unexpectedCount:latestProofreadReport.unexpectedCount,
  inconclusiveCount:latestProofreadReport.inconclusiveCount
 };
 const rows=[summary,...latestProofreadReport.findings.map(finding=>({
  recordType:"finding",
  scope:latestProofreadDescription,
  ...finding
 }))].map(record=>columns.map(column=>csvCell(record[column]??"")).join(","));
 const csv=[columns.join(","),...rows].join("\r\n");
 downloadReport("\uFEFF"+csv,"barcode-proofread-report.csv","text/csv;charset=utf-8");
}
function csvCell(value){
 let text=String(value);
 const firstNonWhitespace=text.trimStart()[0];
 if(["=","+","@","-"].includes(firstNonWhitespace)||["\t","\r","\n"].includes(text[0]))text="'"+text;
 return '"'+text.replaceAll('"','""')+'"';
}
function downloadReport(content,fileName,contentType){
 const url=URL.createObjectURL(new Blob([content],{type:contentType}));
 const link=document.createElement("a");
 link.href=url;
 link.download=fileName;
 link.click();
 setTimeout(()=>URL.revokeObjectURL(url),1000);
}
function save(){
 downloadTextFile(editor.value,"label.zpl");
 document.querySelector("#save-state").textContent="Saved locally";
}
function openFile(event){
 const file=event.target.files?.[0];
 if(!file)return;
 if(activeFileReader)activeFileReader.abort();
 const generation=++fileReadGeneration;
 const maximumFileBytes=4_000_000;
 if(file.size>maximumFileBytes){
  setInspection("File is too large · maximum 4 MB");
  event.target.value="";
  return;
 }
 const reader=new FileReader();
 activeFileReader=reader;
 reader.addEventListener("load",()=>{
  if(generation!==fileReadGeneration)return;
  activeFileReader=null;
  const source=String(reader.result??"");
  if(source.length>1_000_000){
   setInspection("File is too large · maximum 1 million characters");
   return;
  }
  editor.value=source;
  labelaryLabelIndex=0;
  render();
 });
 reader.addEventListener("error",()=>{
  if(generation!==fileReadGeneration)return;
  activeFileReader=null;
  setInspection("Could not read the selected ZPL file");
 });
 reader.addEventListener("abort",()=>{
  if(generation===fileReadGeneration)activeFileReader=null;
 });
 reader.readAsText(file);
 event.target.value="";
}
export async function render(){
 clearTimeout(editorRenderTimer);
 editorRenderTimer=null;
 setOutputActionsEnabled(false);
 clearProofread();
 updateLineCount();
 clearVerification();
 if(activeRequest)activeRequest.abort();
 const requestId=++latestRequest;
 preview.style.aspectRatio=widthInput.value+"/"+heightInput.value;
 document.querySelector("#preview-size").textContent=widthInput.value+" × "+heightInput.value+" in · "+dpiInput.value+" DPI";
 if(!editor.value.trim()){
  showError(renderModeInput.value==="labelary"?"Enter ZPL to render with Labelary":"Enter ZPL to see the local preview");
  return;
 }
 activeRequest=new AbortController();
 setInspection(renderModeInput.value==="labelary"?"Rendering with Labelary…":"Rendering locally…");
 try{
  const labelaryMode=renderModeInput.value==="labelary";
  const endpoint=labelaryMode
   ?"/api/verification/labelary?labelIndex="+labelaryLabelIndex
   :"/api/preview/render";
  const response=await fetch(endpoint,{
   method:"POST",
   headers:{"Content-Type":"application/json"},
   body:JSON.stringify(currentRequest()),
   signal:activeRequest.signal
  });
  const result=await response.json();
  if(requestId!==latestRequest)return;
  if(!response.ok){showError(result.error||"The renderer could not process this label.",result.diagnostics??[]);return;}
  if(labelaryMode){
   displayLabelaryImage(result);
   setInspection("Labelary online · label "+(labelaryLabelIndex+1)+" of "+labelaryLabelCount);
   return;
  }
  renderDiagnostics(result.diagnostics??[]);
  if(!result.imagesBase64.length){showError(result.warnings.join(" ")||"No complete label was found.",result.diagnostics??[]);return;}
  showRenderedImages(result.imagesBase64,"Locally rendered ZPL label",editor.value);
  const warnings=[
   ...result.warnings,
   ...result.unsupportedCommands.map(command=>"Unsupported: "+command)
  ];
  setInspection(
   (result.imagesBase64.length>1?"Rendered label 1 of "+result.imagesBase64.length:"Rendered locally")
    +(warnings.length?" · "+warnings.length+" warning(s)":""),
   warnings.join("\n")
  );
 }catch(error){
  if(error.name!=="AbortError"&&requestId===latestRequest)
   showError(renderModeInput.value==="labelary"?"Could not reach Labelary. Check your internet connection and try again.":"Could not reach the local rendering endpoint.");
 }
}
function scheduleEditorRender(){
 setOutputActionsEnabled(false);
 clearProofread();
 labelaryLabelIndex=0;
 clearTimeout(editorRenderTimer);
 renderDiagnostics([],true);
 clearVerification();
 invalidateRender();
 updateLineCount();
 setInspection("Edits pending preview…");
 editorRenderTimer=setTimeout(()=>{
  editorRenderTimer=null;
  render();
 },180);
}
async function verifyWithLabelary(){
 renderModeInput.value="labelary";
 labelaryLabelIndex=0;
 const pending=render();
 verifyButton.disabled=true;
 await pending;
}
editor.value=sample;
editor.addEventListener("input",scheduleEditorRender);
[widthInput,heightInput,dpiInput].forEach(control=>control.addEventListener("change",()=>{labelaryLabelIndex=0;render();}));
document.querySelector("#save-button").addEventListener("click",save);
document.querySelector("#open-button").addEventListener("click",()=>document.querySelector("#file-input").click());
document.querySelector("#file-input").addEventListener("change",openFile);
document.querySelector("#sample-button").addEventListener("click",()=>{
 editor.value=sample;
 labelaryLabelIndex=0;
 render();
});
document.addEventListener("keydown",event=>{
 const modifier=event.ctrlKey||event.metaKey;
 if(!modifier)return;
 const key=event.key.toLowerCase();
 if(key==="s"){
  event.preventDefault();
  save();
 }else if(key==="o"){
  event.preventDefault();
  document.querySelector("#file-input").click();
 }else if(key==="enter"){
  event.preventDefault();
  render();
 }
});
verifyButton.addEventListener("click",verifyWithLabelary);
exportPngButton.addEventListener("click",exportPng);
exportJpgButton.addEventListener("click",()=>{void exportJpg();});
proofreadButton.addEventListener("click",()=>{
 if(renderModeInput.value==="labelary")void proofreadAllLabelary();
 else void proofreadAllLabels();
});
exportProofreadJsonButton.addEventListener("click",exportProofreadJson);
exportProofreadCsvButton.addEventListener("click",exportProofreadCsv);
document.querySelector("#previous-label").addEventListener("click",()=>changeLabel(-1));
document.querySelector("#next-label").addEventListener("click",()=>changeLabel(1));
renderModeInput.addEventListener("change",()=>{labelaryLabelIndex=0;const pending=render();verifyButton.disabled=renderModeInput.value==="labelary";void pending;});
render();
