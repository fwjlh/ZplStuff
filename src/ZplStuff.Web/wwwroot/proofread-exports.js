export function exportProofreadJson(report,description){
 if(!report)return;
 const payload={
  schemaVersion:1,
  generatedAt:new Date().toISOString(),
  scope:description,
  verdict:report.verdict,
  expectedCount:report.expectedCount,
  matchedCount:report.matchedCount,
  missingCount:report.missingCount,
  unexpectedCount:report.unexpectedCount,
  inconclusiveCount:report.inconclusiveCount,
  findings:report.findings
 };
 downloadReport(JSON.stringify(payload,null,2),"barcode-proofread-report.json","application/json");
}
export function exportProofreadCsv(report,description){
 if(!report)return;
 const columns=["recordType","scope","verdict","expectedCount","matchedCount","missingCount","unexpectedCount","inconclusiveCount","status","format","value","message"];
 const summary={
  recordType:"summary",
  scope:description,
  verdict:report.verdict,
  expectedCount:report.expectedCount,
  matchedCount:report.matchedCount,
  missingCount:report.missingCount,
  unexpectedCount:report.unexpectedCount,
  inconclusiveCount:report.inconclusiveCount
 };
 const rows=[summary,...report.findings.map(finding=>({
  recordType:"finding",
  scope:description,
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
