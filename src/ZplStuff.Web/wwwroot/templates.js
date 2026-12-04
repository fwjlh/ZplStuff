import {
 editor,
 widthInput,
 heightInput,
 dpiInput,
 render,
 clearVerification,
 invalidateRender,
 getRenderGeneration,
 showRenderedImages,
 setInspection
} from "./app.js";

let currentTemplateId=null;
let previewRequest=null;
let previewSequence=0;
let templateListSequence=0;
let versionLoadSequence=0;
let templateLoadSequence=0;
let detectionSequence=0;
let importSequence=0;
let restoreSequence=0;
let deleteSequence=0;
let validationSequence=0;

function invalidateTemplateValidation(){
 validationSequence++;
 const button=document.querySelector("#validate-template-button");
 button.disabled=false;
 button.textContent="Validate template";
 document.querySelector("#template-validation-status").textContent="Template or sample data changed; validate again.";
}

async function detectTemplateVariables(){
 const status=document.querySelector("#variable-catalogue-status");
 let values;
 try{
  values=JSON.parse(document.querySelector("#template-data").value);
  if(values===null||Array.isArray(values)||typeof values!=="object")
   throw new Error("Template data must be a JSON object.");
  if(Object.values(values).some(value=>value!==null&&typeof value!=="string"))
   throw new Error("Every template value must be a string or null.");
  const existingNames=new Set();
  for(const name of Object.keys(values)){
   const normalized=name.toLocaleLowerCase("en-US");
   if(existingNames.has(normalized))
    throw new Error("Template data contains duplicate variable names ignoring case: "+name);
   existingNames.add(normalized);
  }
 }catch(error){
  status.textContent=error.message;
  return;
 }

 const sourceSnapshot=editor.value;
 const dataInput=document.querySelector("#template-data");
 const dataSnapshot=dataInput.value;
 const sequence=++detectionSequence;
 const button=document.querySelector("#detect-variables-button");
 button.disabled=true;
 button.textContent="Detecting…";
 try{
  const response=await fetch("/api/templates/variables",{
   method:"POST",
   headers:{"Content-Type":"application/json"},
   body:JSON.stringify({zpl:sourceSnapshot})
  });
  const variables=await response.json();
  if(!response.ok)throw new Error(variables.error||"Could not inspect the ZPL variables.");
  if(sequence!==detectionSequence||editor.value!==sourceSnapshot||dataInput.value!==dataSnapshot){
   status.textContent="The ZPL or sample data changed while variables were being detected. Run detection again for the latest values.";
   return;
  }
  let added=0;
  for(const variable of variables){
   const normalized=variable.name.toLocaleLowerCase("en-US");
   if(existingNames.has(normalized))continue;
   values[variable.name]="";
   existingNames.add(normalized);
   added++;
  }
  dataInput.value=JSON.stringify(values,null,2);
  dataInput.dispatchEvent(new Event("input",{bubbles:true}));
  const summary=variables.length===0
   ?"No valid {{placeholders}} found in the current ZPL."
   :variables.map(variable=>variable.name+" ["+variable.type+"] ("+variable.occurrences+")"
    +(variable.formats.length?" · "+variable.formats.join(", "):"")).join(", ");
  status.textContent=variables.length+" variable(s) found; "+added+" empty value(s) added. "+summary;
 }catch(error){
  status.textContent=error.message;
 }finally{
  button.disabled=false;
  button.textContent="Detect variables";
 }
}

async function validateTemplate(){
 const status=document.querySelector("#template-validation-status");
 const output=document.querySelector("#template-validation-results");
 const dataInput=document.querySelector("#template-data");
 const sourceSnapshot=editor.value;
 const dataSnapshot=dataInput.value;
 let values;
 try{
  values=JSON.parse(dataSnapshot);
  if(values===null||Array.isArray(values)||typeof values!=="object")
   throw new Error("Template data must be a JSON object.");
  if(Object.values(values).some(value=>value!==null&&typeof value!=="string"))
   throw new Error("Every template value must be a string or null.");
 }catch(error){
  status.textContent=error.message;
  output.textContent="";
  return;
 }
 const sequence=++validationSequence;
 const button=document.querySelector("#validate-template-button");
 button.disabled=true;
 button.textContent="Validating…";
 status.textContent="Checking placeholders, data and ZPL structure…";
 output.textContent="Validation in progress…";
 try{
  const response=await fetch("/api/templates/validate",{
   method:"POST",
   headers:{"Content-Type":"application/json"},
   body:JSON.stringify({template:sourceSnapshot,values})
  });
  const result=await response.json();
  if(sequence!==validationSequence)return;
  if(editor.value!==sourceSnapshot||dataInput.value!==dataSnapshot){
   status.textContent="Template or sample data changed; validate again.";
   output.textContent="The outdated validation result was discarded.";
   return;
  }
  if(!response.ok)throw new Error(result.error||"Template validation failed.");
  const entries=[
   ...result.formatDiagnostics.map(item=>item.code+" · line "+item.line+", column "+item.column+" · "+item.message),
   ...result.zplDiagnostics.map(item=>item.code+" · line "+item.line+", column "+item.column+" · "+item.message),
   ...result.zplWarnings.filter(message=>!result.zplDiagnostics.some(item=>item.message===message)).map(message=>"ZPL warning · "+message),
   ...result.missingVariables.map(name=>"Missing variable · "+name),
   ...result.unusedVariables.map(name=>"Unused sample value · "+name),
   ...result.dataDiagnostics.map(message=>"Sample data · "+message)
  ];
  status.textContent=entries.length?entries.length+" validation issue(s) found.":"Template validation passed.";
  output.textContent=entries.join("\n")||"No template, data or ZPL issues found.";
 }catch(error){
  if(sequence===validationSequence)status.textContent=error.message;
 }finally{
  if(sequence===validationSequence){
   button.disabled=false;
   button.textContent="Validate template";
  }
 }
}

async function previewWithData(){
 clearVerification();
 const renderGeneration=invalidateRender();
 const requestId=++previewSequence;
 const dataInput=document.querySelector("#template-data");
 const dataSnapshot=dataInput.value;
 const sourceSnapshot=editor.value;
 const dimensionsSnapshot={widthInches:Number(widthInput.value),heightInches:Number(heightInput.value),dpi:Number(dpiInput.value)};
 if(previewRequest)previewRequest.abort();
 let values;
 try{
  values=JSON.parse(document.querySelector("#template-data").value);
  if(values===null||Array.isArray(values)||typeof values!=="object")
   throw new Error("Template data must be a JSON object.");
  if(Object.values(values).some(value=>value!==null&&typeof value!=="string"))
   throw new Error("Every template value must be a string or null.");
 }catch(error){
  setInspection(error.message);
  return;
 }
 setInspection("Substituting variables and rendering locally…");
 previewRequest=new AbortController();
 try{
  const request={
   template:sourceSnapshot,
   values,
   ...dimensionsSnapshot
  };
  const response=await fetch("/api/templates/preview",{
   method:"POST",
   headers:{"Content-Type":"application/json"},
   body:JSON.stringify(request),
   signal:previewRequest.signal
  });
  const result=await response.json();
  if(requestId!==previewSequence||renderGeneration!==getRenderGeneration()
   ||editor.value!==sourceSnapshot||dataInput.value!==dataSnapshot
   ||Number(widthInput.value)!==dimensionsSnapshot.widthInches
   ||Number(heightInput.value)!==dimensionsSnapshot.heightInches
   ||Number(dpiInput.value)!==dimensionsSnapshot.dpi)return;
  if(!response.ok)throw new Error(result.error||"Template preview failed.");
  if(!result.imagesBase64.length)
   throw new Error(result.warnings.join(" ")||"No complete label was produced.");
  showRenderedImages(result.imagesBase64,"Locally rendered ZPL template with sample data",result.renderedZpl);
  const diagnostics=[
   ...result.missingVariables.map(name=>"Missing variable: "+name),
   ...result.unusedVariables.map(name=>"Unused variable: "+name),
   ...result.warnings,
   ...result.unsupportedCommands.map(command=>"Unsupported: "+command)
  ];
  setInspection(
   diagnostics.length?diagnostics.length+" template/render warning(s)":"Template data preview rendered locally",
   diagnostics.join("\n")
  );
 }catch(error){
  if(error.name!=="AbortError"&&requestId===previewSequence&&renderGeneration===getRenderGeneration()
   &&editor.value===sourceSnapshot&&dataInput.value===dataSnapshot)
   setInspection(error.message);
 }
}

async function refreshSavedTemplates(selectedId){
 const select=document.querySelector("#saved-template");
 const sequence=++templateListSequence;
 try{
  const response=await fetch("/api/templates");
  if(!response.ok)throw new Error("Could not load saved templates.");
  const templates=await response.json();
  if(sequence!==templateListSequence)return;
  select.replaceChildren();
  if(templates.length===0){
   const option=document.createElement("option");
   option.value="";
   option.textContent="No saved templates";
   select.append(option);
   document.querySelector("#template-version").replaceChildren();
   document.querySelector("#delete-template-button").disabled=true;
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
  document.querySelector("#delete-template-button").disabled=!select.value;
  await loadTemplateVersions(select.value);
  if(sequence!==templateListSequence)return;
  document.querySelector("#template-status").textContent=templates.length+" saved template(s) on disk.";
 }catch(error){
  if(sequence===templateListSequence)
   document.querySelector("#template-status").textContent=error.message;
 }
}

async function loadTemplateVersions(id){
 const select=document.querySelector("#template-version");
 const sequence=++versionLoadSequence;
 select.replaceChildren();
 if(!id)return;
 try{
  const response=await fetch("/api/templates/"+encodeURIComponent(id)+"/versions");
  if(!response.ok)throw new Error("Could not load template versions.");
  const versions=await response.json();
  if(sequence!==versionLoadSequence||document.querySelector("#saved-template").value!==id)return;
  for(const version of versions){
   const option=document.createElement("option");
   option.value=version.version;
   option.textContent="Version "+version.version;
   select.append(option);
  }
 }catch(error){
  if(sequence===versionLoadSequence)
   document.querySelector("#template-status").textContent=error.message;
 }
}

function applyTemplateDefinition(definition){
 invalidateTemplateValidation();
 currentTemplateId=definition.id;
 document.querySelector("#delete-template-button").disabled=false;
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
 const sequence=++templateLoadSequence;
 try{
  const response=await fetch("/api/templates/"+encodeURIComponent(id));
  const definition=await response.json();
  if(sequence!==templateLoadSequence||document.querySelector("#saved-template").value!==id)return;
  if(!response.ok)throw new Error(definition.error||"Could not load template.");
  applyTemplateDefinition(definition);
  await loadTemplateVersions(id);
  if(sequence!==templateLoadSequence||document.querySelector("#saved-template").value!==id)return;
  document.querySelector("#template-version").value=String(definition.version);
  document.querySelector("#template-status").textContent="Loaded "+definition.name+" version "+definition.version+".";
 }catch(error){
  if(sequence===templateLoadSequence)
   document.querySelector("#template-status").textContent=error.message;
 }
}

function readSampleData(){
 let sampleData=JSON.parse(document.querySelector("#template-data").value);
 if(Array.isArray(sampleData)){
  if(sampleData.length===0)throw new Error("The sample data array is empty.");
  sampleData=sampleData[0];
 }
 if(sampleData===null||Array.isArray(sampleData)||typeof sampleData!=="object")
  throw new Error("Saved sample data must be a JSON object or a non-empty array of row objects.");
 if(Object.values(sampleData).some(value=>value!==null&&typeof value!=="string"))
  throw new Error("Every saved sample value must be a string or null.");
 return sampleData;
}

function buildTemplateRequest(id){
 return {
  id,
  name:document.querySelector("#template-name").value,
  zpl:editor.value,
  widthInches:Number(widthInput.value),
  heightInches:Number(heightInput.value),
  dpi:Number(dpiInput.value),
  sampleData:readSampleData()
 };
}

async function saveTemplateVersion(){
 let request;
 try{
  request=buildTemplateRequest(currentTemplateId);
 }catch(error){
  document.querySelector("#template-status").textContent=error.message;
  return;
 }

 const button=document.querySelector("#save-template-button");
 button.disabled=true;
 button.textContent="Saving…";
 try{
  const response=await fetch("/api/templates",{
   method:"POST",
   headers:{"Content-Type":"application/json"},
   body:JSON.stringify(request)
  });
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

function exportTemplateDefinition(){
 try{
  const definition=buildTemplateRequest(currentTemplateId);
  const blob=new Blob([JSON.stringify(definition,null,2)],{type:"application/json"});
  const url=URL.createObjectURL(blob);
  const link=document.createElement("a");
  const safeName=String(definition.name||"label-template").replace(/[^a-z0-9_-]/gi,"_").slice(0,64)||"label-template";
  link.href=url;
  link.download=safeName+".zpltemplate.json";
  link.click();
  setTimeout(()=>URL.revokeObjectURL(url),1000);
  document.querySelector("#template-status").textContent="Exported portable template JSON.";
 }catch(error){
  document.querySelector("#template-status").textContent=error.message;
 }
}

async function importTemplateDefinition(event){
 const file=event.target.files?.[0];
 if(!file)return;
 const sequence=++importSequence;
 try{
  if(file.size>3_000_000)throw new Error("Template JSON files must be no larger than 3 MB.");
  const imported=JSON.parse(await file.text());
  if(sequence!==importSequence)return;
  if(imported===null||Array.isArray(imported)||typeof imported!=="object")
   throw new Error("The imported template must be a JSON object.");
  const request={
   id:null,
   name:imported.name,
   zpl:imported.zpl,
   widthInches:Number(imported.widthInches),
   heightInches:Number(imported.heightInches),
   dpi:Number(imported.dpi),
   sampleData:imported.sampleData??{}
  };
  if(request.sampleData===null||Array.isArray(request.sampleData)||typeof request.sampleData!=="object")
   throw new Error("Imported sample data must be a JSON object.");
  if(Object.values(request.sampleData).some(value=>value!==null&&typeof value!=="string"))
   throw new Error("Imported sample values must be strings or null.");
  const response=await fetch("/api/templates",{
   method:"POST",
   headers:{"Content-Type":"application/json"},
   body:JSON.stringify(request)
  });
  const definition=await response.json();
  if(sequence!==importSequence)return;
  if(!response.ok)throw new Error(definition.error||definition.detail||"Template import failed.");
  applyTemplateDefinition(definition);
  await refreshSavedTemplates(definition.id);
  if(sequence!==importSequence)return;
  document.querySelector("#template-version").value=String(definition.version);
  document.querySelector("#template-status").textContent="Imported as a new template: "+definition.name+".";
 }catch(error){
  if(sequence===importSequence)
   document.querySelector("#template-status").textContent=error.message;
 }finally{
  if(sequence===importSequence)event.target.value="";
 }
}

async function restoreTemplateVersion(){
 const id=document.querySelector("#saved-template").value;
 const version=Number(document.querySelector("#template-version").value);
 if(!id||!version)return;
 const sequence=++restoreSequence;
 try{
  const response=await fetch("/api/templates/"+encodeURIComponent(id)+"/restore/"+version,{method:"POST"});
  const definition=await response.json();
  if(sequence!==restoreSequence||document.querySelector("#saved-template").value!==id)return;
  if(!response.ok)throw new Error(definition.error||"Template version could not be restored.");
  applyTemplateDefinition(definition);
  await refreshSavedTemplates(id);
  if(sequence!==restoreSequence||document.querySelector("#saved-template").value!==id)return;
  document.querySelector("#template-version").value=String(definition.version);
  document.querySelector("#template-status").textContent="Restored version "+version+" as new version "+definition.version+".";
 }catch(error){
  if(sequence===restoreSequence)
   document.querySelector("#template-status").textContent=error.message;
 }
}

async function deleteSavedTemplate(){
 const select=document.querySelector("#saved-template");
 const id=select.value;
 if(!id)return;
 const name=select.selectedOptions[0]?.textContent||id;
 if(!confirm("Delete "+name+" and all its saved versions?"))return;
 const sequence=++deleteSequence;
 try{
  const response=await fetch("/api/templates/"+encodeURIComponent(id),{method:"DELETE"});
  const result=response.ok?await response.json():{};
  if(!response.ok)throw new Error(result.error||"Template could not be deleted.");
  if(currentTemplateId===id)currentTemplateId=null;
  const selectedId=select.value===id?null:select.value;
  await refreshSavedTemplates(selectedId);
  if(sequence===deleteSequence)
   document.querySelector("#template-status").textContent=
    "Deleted template and its versions. The editor contents remain available as an unsaved copy.";
 }catch(error){
  if(sequence===deleteSequence)
   document.querySelector("#template-status").textContent=error.message;
 }
}

function startNewTemplate(){
 currentTemplateId=null;
 document.querySelector("#delete-template-button").disabled=true;
 document.querySelector("#saved-template").value="";
 document.querySelector("#template-version").replaceChildren();
 document.querySelector("#template-name").value="New label template";
 document.querySelector("#template-status").textContent="New unsaved template. Saving creates version 1.";
}

document.querySelector("#detect-variables-button").addEventListener("click",detectTemplateVariables);
document.querySelector("#validate-template-button").addEventListener("click",validateTemplate);
document.querySelector("#data-preview-button").addEventListener("click",previewWithData);
document.querySelector("#save-template-button").addEventListener("click",saveTemplateVersion);
document.querySelector("#export-template-button").addEventListener("click",exportTemplateDefinition);
document.querySelector("#import-template-button").addEventListener("click",()=>document.querySelector("#template-file-input").click());
document.querySelector("#template-file-input").addEventListener("change",importTemplateDefinition);
document.querySelector("#load-template-button").addEventListener("click",loadSavedTemplate);
document.querySelector("#restore-template-button").addEventListener("click",restoreTemplateVersion);
document.querySelector("#delete-template-button").addEventListener("click",deleteSavedTemplate);
document.querySelector("#saved-template").addEventListener("change",event=>{
 templateLoadSequence++;
 invalidateTemplateValidation();
 importSequence++;
 restoreSequence++;
 deleteSequence++;
 document.querySelector("#delete-template-button").disabled=!event.target.value;
 loadTemplateVersions(event.target.value);
});
document.querySelector("#new-template-button").addEventListener("click",()=>{
 importSequence++;
 startNewTemplate();
});
document.querySelector("#template-data").addEventListener("input",()=>{
 detectionSequence++;
 previewSequence++;
 invalidateTemplateValidation();
});
editor.addEventListener("input",invalidateTemplateValidation);
refreshSavedTemplates();
