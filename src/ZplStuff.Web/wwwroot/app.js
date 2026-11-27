const editor=document.querySelector("#zpl-editor");
const preview=document.querySelector("#label-preview");
const widthInput=document.querySelector("#label-width");
const heightInput=document.querySelector("#label-height");
const dpiInput=document.querySelector("#dpi");
const verifyButton=document.querySelector("#verify-button");
let activeRequest=null;
let verificationRequest=null;
let latestRequest=0;
let verificationId=0;
let renderedImages=[];
let currentLabelIndex=0;
const sample="^XA\n^FO40,35^A0N,42,42^FDZPL STUFF^FS\n^FO40,100^GB560,3,3^FS\n^FO40,130^A0N,26,26^FDYour label starts here^FS\n^FO40,185^A0N,20,20^FDLocal preview workspace^FS\n^FO40,250^GB560,110,2^FS\n^FO58,275^A0N,22,22^FDORDER: 100042^FS\n^FO58,315^A0N,18,18^FDHANDLE WITH CARE^FS\n^XZ";

function updateLineCount(){document.querySelector("#line-count").textContent=editor.value.split("\n").length+" lines";}
function currentRequest(){return {zpl:editor.value,widthInches:Number(widthInput.value),heightInches:Number(heightInput.value),dpi:Number(dpiInput.value)};}
function downloadTextFile(value,fileName){const url=URL.createObjectURL(new Blob([value],{type:"text/plain;charset=utf-8"})),link=document.createElement("a");link.href=url;link.download=fileName;link.click();URL.revokeObjectURL(url);}
function save(){downloadTextFile(editor.value,"label.zpl");document.querySelector("#save-state").textContent="Saved locally";}
function openFile(event){const file=event.target.files?.[0];if(!file)return;const reader=new FileReader();reader.addEventListener("load",()=>{editor.value=String(reader.result??"");render();});reader.readAsText(file);event.target.value="";}
function showError(message){renderedImages=[];document.querySelector("#label-navigation").hidden=true;preview.replaceChildren();const notice=document.createElement("div");notice.className="empty";notice.textContent=message;preview.append(notice);document.querySelector("#inspection").textContent="Preview unavailable";}
function clearVerification(){if(verificationRequest)verificationRequest.abort();verificationId++;document.querySelector("#labelary-result").hidden=true;document.querySelector("#labelary-image").removeAttribute("src");verifyButton.disabled=false;verifyButton.textContent="Verify with Labelary";}

function displayRenderedLabel(altText){
 preview.replaceChildren();
 const image=document.createElement("img");
 image.alt=altText+" "+(currentLabelIndex+1);
 image.src="data:image/png;base64,"+renderedImages[currentLabelIndex];
 preview.append(image);
 const navigation=document.querySelector("#label-navigation");
 navigation.hidden=renderedImages.length<2;
 document.querySelector("#label-position").textContent="Label "+(currentLabelIndex+1)+" of "+renderedImages.length;
 document.querySelector("#previous-label").disabled=currentLabelIndex===0;
 document.querySelector("#next-label").disabled=currentLabelIndex===renderedImages.length-1;
}
function changeLabel(direction){
 const nextIndex=currentLabelIndex+direction;
 if(nextIndex<0||nextIndex>=renderedImages.length)return;
 currentLabelIndex=nextIndex;
 displayRenderedLabel("Locally rendered ZPL label");
}

async function render(){
 updateLineCount();
 clearVerification();
 if(activeRequest)activeRequest.abort();
 const requestId=++latestRequest;
 preview.style.aspectRatio=widthInput.value+"/"+heightInput.value;
 document.querySelector("#preview-size").textContent=widthInput.value+" × "+heightInput.value+" in · "+dpiInput.value+" DPI";
 if(!editor.value.trim()){showError("Enter ZPL to see the local preview");return;}
 activeRequest=new AbortController();
 document.querySelector("#inspection").textContent="Rendering locally…";
 try{
  const response=await fetch("/api/preview/render",{method:"POST",headers:{"Content-Type":"application/json"},body:JSON.stringify(currentRequest()),signal:activeRequest.signal});
  const result=await response.json();
  if(requestId!==latestRequest)return;
  if(!response.ok){showError(result.error||"The renderer could not process this label.");return;}
  if(!result.imagesBase64.length){showError(result.warnings.join(" ")||"No complete label was found.");return;}
  renderedImages=result.imagesBase64;
  currentLabelIndex=0;
  displayRenderedLabel("Locally rendered ZPL label");
  const warnings=[...result.warnings,...result.unsupportedCommands.map(command=>"Unsupported: "+command)];
  const count=result.imagesBase64.length;
  document.querySelector("#inspection").textContent=(count>1?"Rendered label 1 of "+count:"Rendered locally")+(warnings.length?" · "+warnings.length+" warning(s)":"");
  document.querySelector("#inspection").title=warnings.join("\n");
 }catch(error){if(error.name!=="AbortError"&&requestId===latestRequest)showError("Could not reach the local rendering endpoint.");}
}
async function verifyWithLabelary(){
 clearVerification();
 const requestId=verificationId;
 verificationRequest=new AbortController();
 verifyButton.disabled=true;
 verifyButton.textContent="Verifying…";
 document.querySelector("#inspection").textContent="Sending label to Labelary…";
 try{
  const response=await fetch("/api/verification/labelary",{method:"POST",headers:{"Content-Type":"application/json"},body:JSON.stringify(currentRequest()),signal:verificationRequest.signal});
  const result=await response.json();
  if(requestId!==verificationId)return;
  if(!response.ok)throw new Error(result.error||result.detail||"Labelary verification failed.");
  document.querySelector("#labelary-image").src="data:image/png;base64,"+result.imageBase64;
  document.querySelector("#labelary-result").hidden=false;
  document.querySelector("#inspection").textContent="Labelary verified · "+result.labelCount+" label(s) reported";
 }catch(error){
  if(error.name!=="AbortError"&&requestId===verificationId)document.querySelector("#inspection").textContent=error.message;
 }finally{
  if(requestId===verificationId){verifyButton.disabled=false;verifyButton.textContent="Verify with Labelary";}
 }
}
async function previewWithData(){
 clearVerification();
 if(activeRequest)activeRequest.abort();
 const requestId=++latestRequest;
 let values;
 try{
  values=JSON.parse(document.querySelector("#template-data").value);
  if(values===null||Array.isArray(values)||typeof values!=="object")throw new Error("Template data must be a JSON object.");
  if(Object.values(values).some(value=>value!==null&&typeof value!=="string"))throw new Error("Every template value must be a string or null.");
 }catch(error){
  document.querySelector("#inspection").textContent=error.message;
  return;
 }
 document.querySelector("#inspection").textContent="Substituting variables and rendering locally…";
 try{
  const request={template:editor.value,values,widthInches:Number(widthInput.value),heightInches:Number(heightInput.value),dpi:Number(dpiInput.value)};
  const response=await fetch("/api/templates/preview",{method:"POST",headers:{"Content-Type":"application/json"},body:JSON.stringify(request)});
  const result=await response.json();
  if(requestId!==latestRequest)return;
  if(!response.ok)throw new Error(result.error||"Template preview failed.");
  if(!result.imagesBase64.length)throw new Error(result.warnings.join(" ")||"No complete label was produced.");
  renderedImages=result.imagesBase64;
  currentLabelIndex=0;
  displayRenderedLabel("Locally rendered ZPL template with sample data");
  const diagnostics=[
   ...result.missingVariables.map(name=>"Missing variable: "+name),
   ...result.unusedVariables.map(name=>"Unused variable: "+name),
   ...result.warnings,
   ...result.unsupportedCommands.map(command=>"Unsupported: "+command)
  ];
  document.querySelector("#inspection").textContent=diagnostics.length?diagnostics.length+" template/render warning(s)":"Template data preview rendered locally";
  document.querySelector("#inspection").title=diagnostics.join("\n");
 }catch(error){
  if(requestId===latestRequest)document.querySelector("#inspection").textContent=error.message;
 }
}

async function generateBatch(){
 let rows;
 try{
  rows=JSON.parse(document.querySelector("#template-data").value);
  if(!Array.isArray(rows))throw new Error("Batch data must be a JSON array of objects.");
  if(rows.length<1||rows.length>500)throw new Error("Batch data must contain between 1 and 500 rows.");
  for(const row of rows){
   if(row===null||Array.isArray(row)||typeof row!=="object")throw new Error("Every batch row must be a JSON object.");
   if(Object.values(row).some(value=>value!==null&&typeof value!=="string"))throw new Error("Every batch value must be a string or null.");
  }
 }catch(error){
  document.querySelector("#inspection").textContent=error.message;
  return;
 }
 const button=document.querySelector("#batch-button");
 button.disabled=true;
 button.textContent="Generating…";
 try{
  const response=await fetch("/api/templates/batch",{method:"POST",headers:{"Content-Type":"application/json"},body:JSON.stringify({template:editor.value,rows})});
  const result=await response.json();
  if(!response.ok)throw new Error(result.error||"Batch generation failed.");
  downloadTextFile(result.zpl,"label-batch.zpl");
  const diagnostics=result.diagnostics.map(item=>"Row "+item.rowNumber+": "+[
   ...item.missingVariables.map(name=>"missing "+name),
   ...item.unusedVariables.map(name=>"unused "+name)
  ].join(", "));
  document.querySelector("#inspection").textContent="Generated "+result.rowCount+" labels"+(diagnostics.length?" · "+diagnostics.length+" rows with variable warnings":"");
  document.querySelector("#inspection").title=diagnostics.join("\n");
 }catch(error){
  document.querySelector("#inspection").textContent=error.message;
 }finally{
  button.disabled=false;
  button.textContent="Generate batch .zpl";
 }
}

editor.value=sample;
editor.addEventListener("input",render);
[widthInput,heightInput,dpiInput].forEach(control=>control.addEventListener("change",render));
document.querySelector("#save-button").addEventListener("click",save);
document.querySelector("#data-preview-button").addEventListener("click",previewWithData);
document.querySelector("#batch-button").addEventListener("click",generateBatch);
document.querySelector("#open-button").addEventListener("click",()=>document.querySelector("#file-input").click());
document.querySelector("#file-input").addEventListener("change",openFile);
document.querySelector("#sample-button").addEventListener("click",()=>{editor.value=sample;render();});
verifyButton.addEventListener("click",verifyWithLabelary);
document.querySelector("#previous-label").addEventListener("click",()=>changeLabel(-1));
document.querySelector("#next-label").addEventListener("click",()=>changeLabel(1));
render();
