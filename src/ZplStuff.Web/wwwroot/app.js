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

let currentTemplateId=null;
async function refreshSavedTemplates(selectedId){
 const select=document.querySelector("#saved-template");
 try{
  const response=await fetch("/api/templates");
  if(!response.ok)throw new Error("Could not load saved templates.");
  const templates=await response.json();
  select.replaceChildren();
  if(templates.length===0){
   const option=document.createElement("option");option.value="";option.textContent="No saved templates";select.append(option);
   document.querySelector("#template-version").replaceChildren();
   document.querySelector("#template-status").textContent="No templates saved yet.";
   return;
  }
  for(const template of templates){
   const option=document.createElement("option");
   option.value=template.id;
   option.textContent=template.name+" · v"+template.version;
   select.append(option);
  }
  select.value=selectedId||templates[0].id;
  await loadTemplateVersions(select.value);
  document.querySelector("#template-status").textContent=templates.length+" saved template(s) on disk.";
 }catch(error){
  document.querySelector("#template-status").textContent=error.message;
 }
}
async function loadTemplateVersions(id){
 const select=document.querySelector("#template-version");
 select.replaceChildren();
 if(!id)return;
 try{
  const response=await fetch("/api/templates/"+encodeURIComponent(id)+"/versions");
  if(!response.ok)throw new Error("Could not load template versions.");
  const versions=await response.json();
  for(const version of versions){
   const option=document.createElement("option");
   option.value=version.version;
   option.textContent="Version "+version.version;
   select.append(option);
  }
 }catch(error){
  document.querySelector("#template-status").textContent=error.message;
 }
}
function applyTemplateDefinition(definition){
 currentTemplateId=definition.id;
 document.querySelector("#template-name").value=definition.name;
 editor.value=definition.zpl;
 widthInput.value=definition.widthInches;
 heightInput.value=definition.heightInches;
 dpiInput.value=String(definition.dpi);
 document.querySelector("#template-data").value=JSON.stringify(definition.sampleData,null,2);
 render();
}
async function loadSavedTemplate(){
 const id=document.querySelector("#saved-template").value;
 if(!id)return;
 try{
  const response=await fetch("/api/templates/"+encodeURIComponent(id));
  const definition=await response.json();
  if(!response.ok)throw new Error(definition.error||"Could not load template.");
  applyTemplateDefinition(definition);
  await loadTemplateVersions(id);
  document.querySelector("#template-version").value=String(definition.version);
  document.querySelector("#template-status").textContent="Loaded "+definition.name+" version "+definition.version+".";
 }catch(error){
  document.querySelector("#template-status").textContent=error.message;
 }
}
async function saveTemplateVersion(){
 let sampleData;
 try{
  sampleData=JSON.parse(document.querySelector("#template-data").value);
  if(Array.isArray(sampleData)){
   if(sampleData.length===0)throw new Error("The sample data array is empty.");
   sampleData=sampleData[0];
  }
  if(sampleData===null||Array.isArray(sampleData)||typeof sampleData!=="object")throw new Error("Saved sample data must be a JSON object or a non-empty array of row objects.");
  if(Object.values(sampleData).some(value=>value!==null&&typeof value!=="string"))throw new Error("Every saved sample value must be a string or null.");
 }catch(error){
  document.querySelector("#template-status").textContent=error.message;
  return;
 }
 const button=document.querySelector("#save-template-button");
 button.disabled=true;
 button.textContent="Saving…";
 try{
  const request={
   id:currentTemplateId,
   name:document.querySelector("#template-name").value,
   zpl:editor.value,
   widthInches:Number(widthInput.value),
   heightInches:Number(heightInput.value),
   dpi:Number(dpiInput.value),
   sampleData
  };
  const response=await fetch("/api/templates",{method:"POST",headers:{"Content-Type":"application/json"},body:JSON.stringify(request)});
  const definition=await response.json();
  if(!response.ok)throw new Error(definition.error||definition.detail||"Template could not be saved.");
  currentTemplateId=definition.id;
  document.querySelector("#template-name").value=definition.name;
  await refreshSavedTemplates(definition.id);
  document.querySelector("#template-version").value=String(definition.version);
  document.querySelector("#template-status").textContent="Saved version "+definition.version+" to disk.";
 }catch(error){
  document.querySelector("#template-status").textContent=error.message;
 }finally{
  button.disabled=false;
  button.textContent="Save template version";
 }
}
async function restoreTemplateVersion(){
 const id=document.querySelector("#saved-template").value;
 const version=Number(document.querySelector("#template-version").value);
 if(!id||!version)return;
 try{
  const response=await fetch("/api/templates/"+encodeURIComponent(id)+"/restore/"+version,{method:"POST"});
  const definition=await response.json();
  if(!response.ok)throw new Error(definition.error||"Template version could not be restored.");
  applyTemplateDefinition(definition);
  await refreshSavedTemplates(id);
  document.querySelector("#template-version").value=String(definition.version);
  document.querySelector("#template-status").textContent="Restored version "+version+" as new version "+definition.version+".";
 }catch(error){
  document.querySelector("#template-status").textContent=error.message;
 }
}
function startNewTemplate(){
 currentTemplateId=null;
 document.querySelector("#saved-template").value="";
 document.querySelector("#template-version").replaceChildren();
 document.querySelector("#template-name").value="New label template";
 document.querySelector("#template-status").textContent="New unsaved template. Saving creates version 1.";
}

async function loadPrinterProfiles(){
 const select=document.querySelector("#printer-profile");
 try{
  const response=await fetch("/api/printers");
  if(!response.ok)throw new Error("Could not load printer profiles.");
  const profiles=await response.json();
  select.replaceChildren();
  if(profiles.length===0){
   const option=document.createElement("option");option.value="";option.textContent="No printer profiles configured";select.append(option);
   document.querySelector("#printer-status").textContent="Configure a printer host and port on the server.";
   return;
  }
  for(const profile of profiles){
   const option=document.createElement("option");option.value=profile;option.textContent=profile;select.append(option);
  }
  document.querySelector("#printer-status").textContent=profiles.length+" configured printer profile(s).";
  updatePrinterButton();
 }catch(error){
  document.querySelector("#printer-status").textContent=error.message;
 }
}
function updatePrinterButton(){
 document.querySelector("#printer-test-button").disabled=
  !document.querySelector("#printer-profile").value||!document.querySelector("#printer-confirm").checked;
}
async function sendTestPrint(){
 if(!document.querySelector("#printer-confirm").checked){
  document.querySelector("#printer-status").textContent="Tick the confirmation box before printing.";
  return;
 }
 if(/\{\{[^}]+\}\}/.test(editor.value)){
  document.querySelector("#printer-status").textContent="Resolve template placeholders before test printing.";
  return;
 }
 const button=document.querySelector("#printer-test-button");
 button.disabled=true;
 button.textContent="Sending…";
 try{
  const request={profileName:document.querySelector("#printer-profile").value,zpl:editor.value,confirmed:true};
  const response=await fetch("/api/printers/test-print",{method:"POST",headers:{"Content-Type":"application/json"},body:JSON.stringify(request)});
  const result=await response.json();
  if(!response.ok)throw new Error(result.error||result.detail||"Test print failed.");
  document.querySelector("#printer-status").textContent="Sent "+result.bytesSent+" bytes to "+result.profileName+". This confirms network delivery only, not physical printing.";
  document.querySelector("#printer-confirm").checked=false;
 }catch(error){
  document.querySelector("#printer-status").textContent=error.message;
 }finally{
  button.textContent="Send one test label";
  updatePrinterButton();
 }
}

async function importExcelWorkbook(){
 const file=document.querySelector("#excel-file").files?.[0];
 if(!file)return;
 if(file.size>10_000_000){document.querySelector("#excel-status").textContent="Workbook exceeds the 10 MB upload limit.";return;}
 const button=document.querySelector("#excel-import-button");
 button.disabled=true;
 button.textContent="Importing…";
 const form=new FormData();
 form.append("file",file);
 try{
  const response=await fetch("/api/data/excel",{method:"POST",body:form});
  const result=await response.json();
  if(!response.ok)throw new Error(result.error||"Workbook import failed.");
  document.querySelector("#template-data").value=JSON.stringify(result.rows,null,2);
  document.querySelector("#excel-status").textContent="Loaded "+result.rowCount+" row(s) from "+result.sheetName+" ("+result.columns.join(", ")+"). Use Generate batch .zpl.";
 }catch(error){
  document.querySelector("#excel-status").textContent=error.message;
 }finally{
  button.disabled=false;
  button.textContent="Import first worksheet";
 }
}

async function loadDatabaseProfiles(){
 const select=document.querySelector("#database-profile");
 const button=document.querySelector("#database-batch-button");
 try{
  const response=await fetch("/api/data/profiles");
  if(!response.ok)throw new Error("Could not load configured profiles.");
  const profiles=await response.json();
  select.replaceChildren();
  if(profiles.length===0){
   const option=document.createElement("option");
   option.value="";
   option.textContent="No profiles configured";
   select.append(option);
   button.disabled=true;
   document.querySelector("#database-status").textContent="Add a read-only profile in application configuration. No credentials are stored in the browser.";
   return;
  }
  for(const profile of profiles){
   const option=document.createElement("option");
   option.value=profile.name;
   option.textContent=profile.name+" ("+profile.provider+")";
   select.append(option);
  }
  button.disabled=false;
  document.querySelector("#database-status").textContent=profiles.length+" configured profile(s) available.";
 }catch(error){
  button.disabled=true;
  document.querySelector("#database-status").textContent=error.message;
 }
}
async function generateFromDatabase(){
 const profile=document.querySelector("#database-profile").value;
 if(!profile){document.querySelector("#database-status").textContent="Choose a configured profile.";return;}
 let parameters;
 try{
  parameters=JSON.parse(document.querySelector("#database-parameters").value);
  if(parameters===null||Array.isArray(parameters)||typeof parameters!=="object")throw new Error("SQL parameters must be a JSON object.");
  if(Object.values(parameters).some(value=>value!==null&&typeof value!=="string"))throw new Error("Every SQL parameter must be a string or null.");
 }catch(error){
  document.querySelector("#database-status").textContent=error.message;
  return;
 }
 const button=document.querySelector("#database-batch-button");
 button.disabled=true;
 button.textContent="Querying database…";
 document.querySelector("#database-status").textContent="Running a read-only query…";
 try{
  const request={
   connectionName:profile,
   query:document.querySelector("#database-query").value,
   parameters,
   template:editor.value
  };
  const response=await fetch("/api/templates/from-database",{method:"POST",headers:{"Content-Type":"application/json"},body:JSON.stringify(request)});
  const result=await response.json();
  if(!response.ok)throw new Error(result.error||result.detail||"Database label generation failed.");
  if(result.rowCount===0)throw new Error("The query returned no rows.");
  downloadTextFile(result.zpl,"database-label-batch.zpl");
  const warningCount=result.diagnostics.length;
  document.querySelector("#database-status").textContent="Generated "+result.rowCount+" label(s)"+(warningCount?" · "+warningCount+" row(s) need attention":"")+".";
  document.querySelector("#inspection").textContent="Database batch generated · "+result.rowCount+" label(s)";
  document.querySelector("#inspection").title=result.diagnostics.map(item=>"Row "+item.rowNumber+": missing "+item.missingVariables.join(", ")+"; unused "+item.unusedVariables.join(", ")).join("\n");
 }catch(error){
  document.querySelector("#database-status").textContent=error.message;
 }finally{
  button.disabled=false;
  button.textContent="Generate labels from database";
 }
}

editor.value=sample;
editor.addEventListener("input",render);
[widthInput,heightInput,dpiInput].forEach(control=>control.addEventListener("change",render));
document.querySelector("#save-button").addEventListener("click",save);
document.querySelector("#data-preview-button").addEventListener("click",previewWithData);
document.querySelector("#batch-button").addEventListener("click",generateBatch);
document.querySelector("#database-batch-button").addEventListener("click",generateFromDatabase);
document.querySelector("#excel-file").addEventListener("change",()=>{document.querySelector("#excel-import-button").disabled=!document.querySelector("#excel-file").files?.length;});
document.querySelector("#excel-import-button").addEventListener("click",importExcelWorkbook);
document.querySelector("#save-template-button").addEventListener("click",saveTemplateVersion);
document.querySelector("#load-template-button").addEventListener("click",loadSavedTemplate);
document.querySelector("#saved-template").addEventListener("change",event=>loadTemplateVersions(event.target.value));
document.querySelector("#restore-template-button").addEventListener("click",restoreTemplateVersion);
document.querySelector("#new-template-button").addEventListener("click",startNewTemplate);
document.querySelector("#printer-profile").addEventListener("change",updatePrinterButton);
document.querySelector("#printer-confirm").addEventListener("change",updatePrinterButton);
document.querySelector("#printer-test-button").addEventListener("click",sendTestPrint);
loadPrinterProfiles();
refreshSavedTemplates();
loadDatabaseProfiles();
document.querySelector("#open-button").addEventListener("click",()=>document.querySelector("#file-input").click());
document.querySelector("#file-input").addEventListener("change",openFile);
document.querySelector("#sample-button").addEventListener("click",()=>{editor.value=sample;render();});
verifyButton.addEventListener("click",verifyWithLabelary);
document.querySelector("#previous-label").addEventListener("click",()=>changeLabel(-1));
document.querySelector("#next-label").addEventListener("click",()=>changeLabel(1));
render();
