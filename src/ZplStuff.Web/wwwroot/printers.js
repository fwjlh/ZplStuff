import { editor } from "./app.js";

async function loadPrinterProfiles(){
 const select=document.querySelector("#printer-profile");
 try{
  const response=await fetch("/api/printers");
  if(!response.ok)throw new Error("Could not load printer profiles.");
  const profiles=await response.json();
  select.replaceChildren();
  if(profiles.length===0){
   const option=document.createElement("option");
   option.value="";
   option.textContent="No printer profiles configured";
   select.append(option);
   document.querySelector("#printer-status").textContent="Configure a printer host and port on the server.";
   return;
  }
  for(const profile of profiles){
   const option=document.createElement("option");
   option.value=profile;
   option.textContent=profile;
   select.append(option);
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

document.querySelector("#printer-profile").addEventListener("change",updatePrinterButton);
document.querySelector("#printer-confirm").addEventListener("change",updatePrinterButton);
document.querySelector("#printer-test-button").addEventListener("click",sendTestPrint);
loadPrinterProfiles();
