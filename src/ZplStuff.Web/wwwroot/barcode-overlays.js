export function renderBarcodeLocationOverlays(findings,renderMode,labelIndex){
 const preview=document.querySelector("#label-preview");
 preview.querySelectorAll(".barcode-location-overlay").forEach(item=>item.remove());
 if(renderMode!=="local")return;
 for(const finding of findings){
  if(finding.labelIndex!==undefined&&finding.labelIndex!==labelIndex)continue;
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
