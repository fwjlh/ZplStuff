import { editor } from "./app.js";

let printerProfileLoadSequence=0;

async function loadPrinterProfiles(selectedName){
 const sequence=++printerProfileLoadSequence;
 const select=document.querySelector("#printer-profile");
 try{
  const response=await fetch("/api/printers");
  if(!response.ok)throw new Error("Could not load printer profiles.");
  const profiles=await response.json();
  if(sequence!==printerProfileLoadSequence)return;
  select.replaceChildren();
  if(profiles.length===0){
   const option=document.createElement("option");
   option.value="";
   option.textContent="No printer profiles configured";
   select.append(option);
  }else{
   for(const profile of profiles){
    const option=document.createElement("option");
    option.value=profile.name;
    option.textContent=profile.name+" · "+profile.host+":"+profile.port;
    option.dataset.host=profile.host;
    option.dataset.port=String(profile.port);
    option.dataset.saved=String(profile.isSaved);
    select.append(option);
   }
   select.value=selectedName&&profiles.some(profile=>profile.name===selectedName)
    ?selectedName
    :profiles[0].name;
  }
  document.querySelector("#printer-status").textContent=profiles.length
   ?profiles.length+" printer profile(s) available."
   :"Add a printer name, host and port to create a profile.";
  updatePrinterProfileEditor();
  updatePrinterButton();
 }catch(error){
  if(sequence===printerProfileLoadSequence)
   document.querySelector("#printer-status").textContent=error.message;
 }
}

function updatePrinterProfileEditor(){
 const selected=document.querySelector("#printer-profile").selectedOptions[0];
 if(selected?.value){
  document.querySelector("#printer-profile-name").value=selected.value;
  document.querySelector("#printer-host").value=selected.dataset.host;
  document.querySelector("#printer-port").value=selected.dataset.port;
 }
 document.querySelector("#printer-delete-profile-button").disabled=
  selected?.dataset.saved!=="true";
 updatePrinterSaveButton();
}

function updatePrinterSaveButton(){
 const name=document.querySelector("#printer-profile-name").value.trim();
 const host=document.querySelector("#printer-host").value.trim();
 const port=Number(document.querySelector("#printer-port").value);
 document.querySelector("#printer-save-profile-button").disabled=
  !name||!host||!Number.isInteger(port)||port<1||port>65535;
}

function updatePrinterButton(){
 const hasProfile=Boolean(document.querySelector("#printer-profile").value);
 document.querySelector("#printer-test-button").disabled=
  !hasProfile||!document.querySelector("#printer-confirm").checked;
 document.querySelector("#printer-connection-test-button").disabled=!hasProfile;
 document.querySelector("#printer-identify-zebra-button").disabled=!hasProfile;
 document.querySelector("#printer-inspect-zebra-button").disabled=!hasProfile;
}

async function savePrinterProfile(){
 const request={
  name:document.querySelector("#printer-profile-name").value.trim(),
  host:document.querySelector("#printer-host").value.trim(),
  port:Number(document.querySelector("#printer-port").value)
 };
 const button=document.querySelector("#printer-save-profile-button");
 button.disabled=true;
 try{
  const response=await fetch("/api/printers/profiles",{
   method:"POST",
   headers:{"Content-Type":"application/json"},
   body:JSON.stringify(request)
  });
  const result=await response.json();
  if(!response.ok)throw new Error(result.error||"Printer profile could not be saved.");
  await loadPrinterProfiles(request.name);
  document.querySelector("#printer-status").textContent="Saved printer profile "+request.name+".";
 }catch(error){
  document.querySelector("#printer-status").textContent=error.message;
 }finally{
  updatePrinterSaveButton();
 }
}

async function deletePrinterProfile(){
 const select=document.querySelector("#printer-profile");
 const selected=select.selectedOptions[0];
 if(selected?.dataset.saved!=="true")return;
 if(!confirm("Delete saved printer profile '"+select.value+"'?"))return;
 try{
  const response=await fetch("/api/printers/profiles/"+encodeURIComponent(select.value),{method:"DELETE"});
  const result=await response.json();
  if(!response.ok)throw new Error(result.error||"Printer profile could not be deleted.");
  await loadPrinterProfiles();
 }catch(error){
  document.querySelector("#printer-status").textContent=error.message;
 }
}

async function testPrinterConnection(){
 const button=document.querySelector("#printer-connection-test-button");
 button.disabled=true;
 button.textContent="Checking…";
 try{
  const response=await fetch("/api/printers/test-connection",{
   method:"POST",
   headers:{"Content-Type":"application/json"},
   body:JSON.stringify({profileName:document.querySelector("#printer-profile").value})
  });
  const result=await response.json();
  if(!response.ok)throw new Error(result.error||result.detail||"Printer connection check failed.");
  document.querySelector("#printer-status").textContent=
   "TCP connection succeeded to "+result.host+":"+result.port+" in "+result.elapsedMilliseconds+" ms. No data was sent; this does not confirm printer language, readiness or print capability.";
 }catch(error){
  document.querySelector("#printer-status").textContent=error.message;
 }finally{
  button.textContent="Test connection (no print)";
  updatePrinterButton();
 }
}

async function identifyZebraPrinter(){
 const button=document.querySelector("#printer-identify-zebra-button");
 button.disabled=true;
 button.textContent="Querying…";
 try{
  const response=await fetch("/api/printers/identify-zebra",{
   method:"POST",
   headers:{"Content-Type":"application/json"},
   body:JSON.stringify({profileName:document.querySelector("#printer-profile").value})
  });
  const result=await response.json();
  if(!response.ok)throw new Error(result.error||result.detail||"Printer identification failed.");
  if(result.outcome==="identified"){
   document.querySelector("#printer-status").textContent=
    "Zebra SGD response: "+result.productName+". "+result.detail;
  }else{
   document.querySelector("#printer-status").textContent=
    "Zebra identification: "+result.outcome+". "+result.detail;
  }
 }catch(error){
  document.querySelector("#printer-status").textContent=error.message;
 }finally{
  button.textContent="Identify Zebra (read-only)";
  updatePrinterButton();
 }
}

async function inspectZebraPrinter(){
 const button=document.querySelector("#printer-inspect-zebra-button");
 button.disabled=true;
 button.textContent="Inspecting…";
 try{
  const response=await fetch("/api/printers/inspect-zebra",{
   method:"POST",
   headers:{"Content-Type":"application/json"},
   body:JSON.stringify({profileName:document.querySelector("#printer-profile").value})
  });
  const result=await response.json();
  if(!response.ok)throw new Error(result.error||result.detail||"Printer inspection failed.");
  const identity=result.model
   ?result.model+" · firmware "+(result.firmware||"unknown")+" · "+(result.printheadDotsPerMm||"unknown")+" dots/mm · "+(result.memory||"unknown")+" · options "+(result.options||"none reported")
   :"Model/firmware identification unavailable ("+result.outcome+").";
  document.querySelector("#printer-status").textContent=
   "Read-only Zebra inspection: "+identity+" System status: "+(result.systemStatusRaw||"not returned")+". "+result.detail;
 }catch(error){
  document.querySelector("#printer-status").textContent=error.message;
 }finally{
  button.textContent="Inspect Zebra status (read-only)";
  updatePrinterButton();
 }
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
  const request={
   profileName:document.querySelector("#printer-profile").value,
   zpl:editor.value,
   confirmed:true
  };
  const response=await fetch("/api/printers/test-print",{
   method:"POST",
   headers:{"Content-Type":"application/json"},
   body:JSON.stringify(request)
  });
  const result=await response.json();
  if(!response.ok)throw new Error(result.error||result.detail||"Test print failed.");
  document.querySelector("#printer-status").textContent=
   "Sent "+result.bytesSent+" bytes to "+result.profileName+". This confirms network delivery only, not physical printing.";
  document.querySelector("#printer-confirm").checked=false;
 }catch(error){
  document.querySelector("#printer-status").textContent=error.message;
 }finally{
  button.textContent="Send one test label";
  updatePrinterButton();
 }
}

document.querySelector("#printer-profile").addEventListener("change",()=>{
 updatePrinterProfileEditor();
 updatePrinterButton();
});
document.querySelector("#printer-confirm").addEventListener("change",updatePrinterButton);
["#printer-profile-name","#printer-host","#printer-port"].forEach(selector=>{
 document.querySelector(selector).addEventListener("input",updatePrinterSaveButton);
});
document.querySelector("#printer-save-profile-button").addEventListener("click",savePrinterProfile);
document.querySelector("#printer-delete-profile-button").addEventListener("click",deletePrinterProfile);
document.querySelector("#printer-test-button").addEventListener("click",sendTestPrint);
document.querySelector("#printer-connection-test-button").addEventListener("click",testPrinterConnection);
document.querySelector("#printer-identify-zebra-button").addEventListener("click",identifyZebraPrinter);
document.querySelector("#printer-inspect-zebra-button").addEventListener("click",inspectZebraPrinter);
loadPrinterProfiles();
