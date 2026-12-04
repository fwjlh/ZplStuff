import { editor, downloadTextFile, setInspection, currentRequest, showRenderedImages } from "./app.js";

async function generateBatch(){
 let rows;
 const sourceSnapshot=editor.value;
 const sequence=++localBatchSequence;
 try{
  rows=JSON.parse(document.querySelector("#template-data").value);
  if(!Array.isArray(rows))throw new Error("Batch data must be a JSON array of objects.");
  if(rows.length<1||rows.length>500)throw new Error("Batch data must contain between 1 and 500 rows.");
  for(const row of rows){
   if(row===null||Array.isArray(row)||typeof row!=="object")
    throw new Error("Every batch row must be a JSON object.");
   if(Object.values(row).some(value=>value!==null&&typeof value!=="string"))
    throw new Error("Every batch value must be a string or null.");
  }
 }catch(error){
  setInspection(error.message);
  return;
 }

 const button=document.querySelector("#batch-button");
 button.disabled=true;
 button.textContent="Generating…";
 try{
  const response=await fetch("/api/templates/batch",{
   method:"POST",
   headers:{"Content-Type":"application/json"},
   body:JSON.stringify({template:editor.value,rows})
  });
  const result=await response.json();
  if(sequence!==localBatchSequence||sourceSnapshot!==editor.value)return;
  if(!response.ok)throw new Error(result.error||"Batch generation failed.");
  downloadTextFile(result.zpl,"label-batch.zpl");
  const diagnostics=result.diagnostics.map(item=>"Row "+item.rowNumber+": "+[
   ...item.missingVariables.map(name=>"missing "+name),
   ...item.unusedVariables.map(name=>"unused "+name)
  ].join(", "));
  setInspection(
   "Generated "+result.rowCount+" labels"+(diagnostics.length?" · "+diagnostics.length+" rows with variable warnings":""),
   diagnostics.join("\n")
  );
 }catch(error){
  if(sequence===localBatchSequence)setInspection(error.message);
 }finally{
  if(sequence===localBatchSequence){
   button.disabled=false;
   button.textContent="Generate batch .zpl";
  }
 }
}

let databaseVaultUnlocked=false;
let databaseVaultExists=false;
let databasePreviewRows=[];
let databaseQuerySequence=0;
let databaseLabelSequence=0;
let databaseBatchSequence=0;
let databaseProfilesSequence=0;
let localBatchSequence=0;

async function loadDatabaseProfiles(){
 const sequence=++databaseProfilesSequence;
 invalidateDatabaseOperations();
 const select=document.querySelector("#database-profile");
 const button=document.querySelector("#database-batch-button");
 try{
  const [profilesResponse,statusResponse]=await Promise.all([
   fetch("/api/data/profiles"),
   fetch("/api/data/profiles/status")
  ]);
  if(!profilesResponse.ok||!statusResponse.ok)throw new Error("Could not load database profiles.");
  const profiles=await profilesResponse.json();
  const status=await statusResponse.json();
  if(sequence!==databaseProfilesSequence)return;
  databaseVaultUnlocked=status.isUnlocked;
  databaseVaultExists=status.hasEncryptedStore;
  select.replaceChildren();
  if(profiles.length===0){
   const option=document.createElement("option");
   option.value="";
   option.textContent="No profiles available";
   select.append(option);
  }else{
   for(const profile of profiles){
    const option=document.createElement("option");
    option.value=profile.name;
    option.textContent=profile.name+" ("+profile.provider+")";
    option.dataset.encrypted=String(profile.isEncrypted);
    option.dataset.provider=profile.provider;
    select.append(option);
   }
  }
  button.disabled=profiles.length===0;
  document.querySelector("#database-preview-button").disabled=profiles.length===0;
  document.querySelector("#database-preview-label-button").disabled=profiles.length===0||databasePreviewRows.length===0;
  document.querySelector("#database-status").textContent=profiles.length
   ?profiles.length+" configured profile(s) available."
   :"Unlock the encrypted vault or configure a server profile.";
  document.querySelector("#database-vault-status").textContent=
   status.isUnlocked
    ?"Vault unlocked · "+status.profileCount+" encrypted profile(s) available."
    :status.hasEncryptedStore
     ?"Vault locked. Enter the master password to unlock saved profiles."
     :"No encrypted vault yet. Set a strong master password to create one.";
  document.querySelector("#database-lock-button").disabled=!status.isUnlocked;
  document.querySelector("#database-save-profile-button").disabled=!status.isUnlocked;
  updateDatabaseProfileButtons();
 }catch(error){
  if(sequence===databaseProfilesSequence){
   button.disabled=true;
   document.querySelector("#database-preview-button").disabled=true;
   document.querySelector("#database-preview-label-button").disabled=true;
   document.querySelector("#database-status").textContent=error.message;
  }
 }
}

function updateDatabaseProfileButtons(){
 const selected=document.querySelector("#database-profile").selectedOptions[0];
 if(selected?.value){
  document.querySelector("#database-profile-name").value=selected.value;
  document.querySelector("#database-profile-provider").value=selected.dataset.provider;
 }
 document.querySelector("#database-delete-profile-button").disabled=
  !databaseVaultUnlocked||selected?.dataset.encrypted!=="true";
 document.querySelector("#database-test-profile-button").disabled=!selected?.value;
}

async function unlockDatabaseVault(){
 const password=document.querySelector("#database-master-password").value;
 if(password.length<12){
  document.querySelector("#database-vault-status").textContent="Use a master password with at least 12 characters.";
  return;
 }
 const confirmation=document.querySelector("#database-master-password-confirm").value;
 if(!databaseVaultExists&&password!==confirmation){
  document.querySelector("#database-vault-status").textContent="The master password and confirmation do not match.";
  return;
 }
 const button=document.querySelector("#database-unlock-button");
 button.disabled=true;
 button.textContent="Unlocking…";
 try{
  const response=await fetch("/api/data/profiles/unlock",{
   method:"POST",
   headers:{"Content-Type":"application/json"},
   body:JSON.stringify({password})
  });
  const result=await response.json();
  if(!response.ok)throw new Error(result.error||"The encrypted profile vault could not be unlocked.");
  document.querySelector("#database-master-password").value="";
  document.querySelector("#database-master-password-confirm").value="";
  await loadDatabaseProfiles();
 }catch(error){
  document.querySelector("#database-vault-status").textContent=error.message;
 }finally{
  button.disabled=false;
  button.textContent="Unlock / create vault";
 }
}

async function lockDatabaseVault(){
 const button=document.querySelector("#database-lock-button");
 button.disabled=true;
 try{
  const response=await fetch("/api/data/profiles/lock",{method:"POST"});
  if(!response.ok)throw new Error("The profile vault could not be locked.");
  document.querySelector("#database-master-password").value="";
  document.querySelector("#database-master-password-confirm").value="";
  await loadDatabaseProfiles();
 }catch(error){
  document.querySelector("#database-vault-status").textContent=error.message;
  button.disabled=!databaseVaultUnlocked;
 }
}

async function saveDatabaseProfile(){
 const request={
  name:document.querySelector("#database-profile-name").value,
  provider:document.querySelector("#database-profile-provider").value,
  connectionString:document.querySelector("#database-connection-string").value
 };
 const button=document.querySelector("#database-save-profile-button");
 button.disabled=true;
 try{
  const response=await fetch("/api/data/profiles",{
   method:"POST",
   headers:{"Content-Type":"application/json"},
   body:JSON.stringify(request)
  });
  const result=await response.json();
  if(!response.ok)throw new Error(result.error||"The database profile could not be saved.");
  document.querySelector("#database-connection-string").value="";
  await loadDatabaseProfiles();
  document.querySelector("#database-profile").value=request.name;
  updateDatabaseProfileButtons();
  document.querySelector("#database-vault-status").textContent="Encrypted profile saved. Connection details are not returned to the browser.";
 }catch(error){
  document.querySelector("#database-vault-status").textContent=error.message;
 }finally{
  button.disabled=!databaseVaultUnlocked;
 }
}

async function deleteDatabaseProfile(){
 const select=document.querySelector("#database-profile");
 const selected=select.selectedOptions[0];
 if(selected?.dataset.encrypted!=="true")return;
 if(!confirm("Delete encrypted database profile '"+select.value+"'? This cannot be undone."))return;
 try{
  const response=await fetch("/api/data/profiles/"+encodeURIComponent(select.value),{method:"DELETE"});
  const result=await response.json();
  if(!response.ok)throw new Error(result.error||"The database profile could not be deleted.");
  await loadDatabaseProfiles();
 }catch(error){
  document.querySelector("#database-vault-status").textContent=error.message;
 }
}

async function testDatabaseProfile(){
 const name=document.querySelector("#database-profile").value;
 if(!name)return;
 const button=document.querySelector("#database-test-profile-button");
 button.disabled=true;
 button.textContent="Testing…";
 try{
  const response=await fetch("/api/data/profiles/test",{
   method:"POST",
   headers:{"Content-Type":"application/json"},
   body:JSON.stringify({name})
  });
  const result=await response.json();
  if(document.querySelector("#database-profile").value!==name)return;
  if(!response.ok)throw new Error(result.error||result.detail||"Connection test failed.");
  document.querySelector("#database-status").textContent=name+": "+result.message;
 }catch(error){
  if(document.querySelector("#database-profile").value===name)
   document.querySelector("#database-status").textContent=error.message;
 }finally{
  button.textContent="Test selected connection";
  updateDatabaseProfileButtons();
 }
}

function readDatabaseQueryRequest(){
 const profile=document.querySelector("#database-profile").value;
 if(!profile)throw new Error("Choose a configured profile.");
 let parameters;
 try{
  parameters=JSON.parse(document.querySelector("#database-parameters").value);
 }catch{
  throw new Error("SQL parameters must contain valid JSON.");
 }
 if(parameters===null||Array.isArray(parameters)||typeof parameters!=="object")
  throw new Error("SQL parameters must be a JSON object.");
 if(Object.values(parameters).some(value=>value!==null&&typeof value!=="string"))
  throw new Error("Every SQL parameter must be a string or null.");
 return {
  connectionName:profile,
  query:document.querySelector("#database-query").value,
  parameters
 };
}

async function previewDatabaseQuery(){
 const sequence=++databaseQuerySequence;
 const button=document.querySelector("#database-preview-button");
 const output=document.querySelector("#database-query-preview");
 button.disabled=true;
 button.textContent="Querying…";
 databasePreviewRows=[];
 document.querySelector("#database-preview-label-button").disabled=true;
 output.textContent="Running a read-only query…";
 try{
  const request=readDatabaseQueryRequest();
  const requestSnapshot=JSON.stringify(request);
  const response=await fetch("/api/data/query",{
   method:"POST",
   headers:{"Content-Type":"application/json"},
   body:JSON.stringify(request)
  });
  const result=await response.json();
  if(sequence!==databaseQuerySequence)return;
  if(JSON.stringify(readDatabaseQueryRequest())!==requestSnapshot)return;
  if(!response.ok)throw new Error(result.error||result.detail||"Database query failed.");
  const rows=result.rows||[];
  databasePreviewRows=rows;
  document.querySelector("#database-preview-label-button").disabled=rows.length===0;
  const previewRows=rows.slice(0,20);
  output.textContent=rows.length===0
   ?"Query succeeded but returned no rows."
   :"Returned "+result.rowCount+" row(s). Showing "+previewRows.length+" sample row(s):\n"
    +JSON.stringify(previewRows,null,2)
    +(rows.length>previewRows.length?"\n… "+(rows.length-previewRows.length)+" additional rows are available for batch generation.":"");
  document.querySelector("#database-status").textContent="Read-only query preview completed.";
 }catch(error){
  if(sequence===databaseQuerySequence){
   output.textContent=error.message;
   document.querySelector("#database-status").textContent=error.message;
  }
 }finally{
  if(sequence===databaseQuerySequence){
   button.disabled=false;
   button.textContent="Preview query results";
  }
 }
}

async function previewFirstDatabaseLabel(){
 if(databasePreviewRows.length===0)return;
 const sequence=++databaseLabelSequence;
 const rowsSnapshot=databasePreviewRows;
 const sourceSnapshot=editor.value;
 const dimensionsSnapshot=currentRequest();
 const button=document.querySelector("#database-preview-label-button");
 button.disabled=true;
 button.textContent="Rendering…";
 try{
  const dimensions=currentRequest();
  const response=await fetch("/api/templates/preview",{
   method:"POST",
   headers:{"Content-Type":"application/json"},
   body:JSON.stringify({
    template:sourceSnapshot,
    values:rowsSnapshot[0],
    widthInches:dimensions.widthInches,
    heightInches:dimensions.heightInches,
    dpi:dimensions.dpi
   })
  });
  const result=await response.json();
  if(sequence!==databaseLabelSequence||sourceSnapshot!==editor.value
   ||JSON.stringify(currentRequest())!==JSON.stringify(dimensionsSnapshot)
   ||rowsSnapshot!==databasePreviewRows)return;
  if(!response.ok)throw new Error(result.error||"The first database row could not be rendered.");
  if(!result.imagesBase64?.length)
   throw new Error((result.warnings||[]).join(" ")||"No complete label was rendered.");
  showRenderedImages(result.imagesBase64,"First database row label preview",result.renderedZpl);
  const warnings=[
   ...(result.warnings||[]),
   ...(result.unsupportedCommands||[]).map(command=>"Unsupported: "+command),
   ...(result.missingVariables||[]).map(name=>"Missing variable: "+name),
   ...(result.unusedVariables||[]).map(name=>"Unused variable: "+name)
  ];
  setInspection("Previewing first database row"+(warnings.length?" · "+warnings.length+" warning(s)":""),warnings.join("\n"));
 }catch(error){
  if(sequence===databaseLabelSequence)
   document.querySelector("#database-status").textContent=error.message;
 }finally{
  if(sequence===databaseLabelSequence){
   button.disabled=databasePreviewRows.length===0;
   button.textContent="Preview first label";
  }
 }
}

async function generateFromDatabase(){
 const sequence=++databaseBatchSequence;
 const sourceSnapshot=editor.value;
 let databaseRequest;
 try{
  databaseRequest=readDatabaseQueryRequest();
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
   ...databaseRequest,
   template:editor.value
  };
  const response=await fetch("/api/templates/from-database",{
   method:"POST",
   headers:{"Content-Type":"application/json"},
   body:JSON.stringify(request)
  });
  const result=await response.json();
  if(sequence!==databaseBatchSequence||sourceSnapshot!==editor.value)return;
  if(!response.ok)throw new Error(result.error||result.detail||"Database label generation failed.");
  if(result.rowCount===0)throw new Error("The query returned no rows.");
  downloadTextFile(result.zpl,"database-label-batch.zpl");
  const warningCount=result.diagnostics.length;
  document.querySelector("#database-status").textContent=
   "Generated "+result.rowCount+" label(s)"+(warningCount?" · "+warningCount+" row(s) need attention":"")+".";
  setInspection("Database batch generated · "+result.rowCount+" label(s)",
   result.diagnostics.map(item=>"Row "+item.rowNumber+": missing "+item.missingVariables.join(", ")+"; unused "+item.unusedVariables.join(", ")).join("\n"));
 }catch(error){
  if(sequence===databaseBatchSequence)
   document.querySelector("#database-status").textContent=error.message;
 }finally{
  if(sequence===databaseBatchSequence){
   button.disabled=false;
   button.textContent="Generate labels from database";
  }
 }
}

async function importExcelWorkbook(){
 const file=document.querySelector("#excel-file").files?.[0];
 if(!file)return;
 if(file.size>10_000_000){
  document.querySelector("#excel-status").textContent="Workbook exceeds the 10 MB upload limit.";
  return;
 }
 const button=document.querySelector("#excel-import-button");
 button.disabled=true;
 button.textContent="Importing…";
 const form=new FormData();
 form.append("file",file);
 try{
  const response=await fetch("/api/data/excel",{method:"POST",body:form});
  const result=await response.json();
  if(!response.ok)throw new Error(result.error||"Workbook import failed.");
  const sampleDataInput=document.querySelector("#template-data");
  sampleDataInput.value=JSON.stringify(result.rows,null,2);
  sampleDataInput.dispatchEvent(new Event("input",{bubbles:true}));
  document.querySelector("#excel-status").textContent=
   "Loaded "+result.rowCount+" row(s) from "+result.sheetName+" ("+result.columns.join(", ")+"). Use Generate batch .zpl.";
 }catch(error){
  document.querySelector("#excel-status").textContent=error.message;
 }finally{
  button.disabled=false;
  button.textContent="Import first worksheet";
 }
}

document.querySelector("#database-unlock-button").addEventListener("click",unlockDatabaseVault);
document.querySelector("#database-lock-button").addEventListener("click",lockDatabaseVault);
document.querySelector("#database-save-profile-button").addEventListener("click",saveDatabaseProfile);
document.querySelector("#database-delete-profile-button").addEventListener("click",deleteDatabaseProfile);
document.querySelector("#database-test-profile-button").addEventListener("click",testDatabaseProfile);
function invalidateDatabaseOperations(){
 databaseQuerySequence++;
 databaseLabelSequence++;
 databaseBatchSequence++;
 databasePreviewRows=[];
 const queryButton=document.querySelector("#database-preview-button");
 queryButton.disabled=false;
 queryButton.textContent="Preview query results";
 const labelButton=document.querySelector("#database-preview-label-button");
 labelButton.disabled=true;
 labelButton.textContent="Preview first label";
 const batchButton=document.querySelector("#database-batch-button");
 batchButton.disabled=false;
 batchButton.textContent="Generate labels from database";
 const localBatchButton=document.querySelector("#batch-button");
 localBatchButton.disabled=false;
 localBatchButton.textContent="Generate batch .zpl";
}

document.querySelector("#database-profile").addEventListener("change",()=>{
 invalidateDatabaseOperations();
 updateDatabaseProfileButtons();
});
editor.addEventListener("input",()=>{
 localBatchSequence++;
 databaseLabelSequence++;
 databaseBatchSequence++;
 const localBatchButton=document.querySelector("#batch-button");
 localBatchButton.disabled=false;
 localBatchButton.textContent="Generate batch .zpl";
 const labelButton=document.querySelector("#database-preview-label-button");
 labelButton.disabled=databasePreviewRows.length===0;
 labelButton.textContent="Preview first label";
 const batchButton=document.querySelector("#database-batch-button");
 batchButton.disabled=false;
 batchButton.textContent="Generate labels from database";
});
document.querySelector("#template-data").addEventListener("input",()=>{
 localBatchSequence++;
 const button=document.querySelector("#batch-button");
 button.disabled=false;
 button.textContent="Generate batch .zpl";
});
["#database-query","#database-parameters"].forEach(selector=>{
 document.querySelector(selector).addEventListener("input",()=>{
  invalidateDatabaseOperations();
 });
});
document.querySelector("#batch-button").addEventListener("click",generateBatch);
document.querySelector("#database-batch-button").addEventListener("click",generateFromDatabase);
document.querySelector("#database-preview-button").addEventListener("click",previewDatabaseQuery);
document.querySelector("#database-preview-label-button").addEventListener("click",previewFirstDatabaseLabel);
document.querySelector("#excel-file").addEventListener("change",()=>{
 document.querySelector("#excel-import-button").disabled=!document.querySelector("#excel-file").files?.length;
});
document.querySelector("#excel-import-button").addEventListener("click",importExcelWorkbook);
loadDatabaseProfiles();
