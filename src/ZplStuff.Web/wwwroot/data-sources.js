import { editor, downloadTextFile, setInspection } from "./app.js";

async function generateBatch(){
 let rows;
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
  setInspection(error.message);
 }finally{
  button.disabled=false;
  button.textContent="Generate batch .zpl";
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
 if(!profile){
  document.querySelector("#database-status").textContent="Choose a configured profile.";
  return;
 }

 let parameters;
 try{
  parameters=JSON.parse(document.querySelector("#database-parameters").value);
  if(parameters===null||Array.isArray(parameters)||typeof parameters!=="object")
   throw new Error("SQL parameters must be a JSON object.");
  if(Object.values(parameters).some(value=>value!==null&&typeof value!=="string"))
   throw new Error("Every SQL parameter must be a string or null.");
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
  const response=await fetch("/api/templates/from-database",{
   method:"POST",
   headers:{"Content-Type":"application/json"},
   body:JSON.stringify(request)
  });
  const result=await response.json();
  if(!response.ok)throw new Error(result.error||result.detail||"Database label generation failed.");
  if(result.rowCount===0)throw new Error("The query returned no rows.");
  downloadTextFile(result.zpl,"database-label-batch.zpl");
  const warningCount=result.diagnostics.length;
  document.querySelector("#database-status").textContent=
   "Generated "+result.rowCount+" label(s)"+(warningCount?" · "+warningCount+" row(s) need attention":"")+".";
  setInspection("Database batch generated · "+result.rowCount+" label(s)",
   result.diagnostics.map(item=>"Row "+item.rowNumber+": missing "+item.missingVariables.join(", ")+"; unused "+item.unusedVariables.join(", ")).join("\n"));
 }catch(error){
  document.querySelector("#database-status").textContent=error.message;
 }finally{
  button.disabled=false;
  button.textContent="Generate labels from database";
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
  document.querySelector("#template-data").value=JSON.stringify(result.rows,null,2);
  document.querySelector("#excel-status").textContent=
   "Loaded "+result.rowCount+" row(s) from "+result.sheetName+" ("+result.columns.join(", ")+"). Use Generate batch .zpl.";
 }catch(error){
  document.querySelector("#excel-status").textContent=error.message;
 }finally{
  button.disabled=false;
  button.textContent="Import first worksheet";
 }
}

document.querySelector("#batch-button").addEventListener("click",generateBatch);
document.querySelector("#database-batch-button").addEventListener("click",generateFromDatabase);
document.querySelector("#excel-file").addEventListener("change",()=>{
 document.querySelector("#excel-import-button").disabled=!document.querySelector("#excel-file").files?.length;
});
document.querySelector("#excel-import-button").addEventListener("click",importExcelWorkbook);
loadDatabaseProfiles();
