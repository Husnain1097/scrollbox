(() => {
  const $=id=>document.getElementById(id), C=globalThis.ScrollboxCore;
  let tab, state, enabled=false, changing=Promise.resolve();
  function status(s,warn=false){$("status").textContent=s;$("status").classList.toggle("warn",warn);}
  function fill(o) {
    for(const k of ["min","max","chance","distance","mode"])$(k).value=o[k];
    $("direction").value=o.up?"up":"down";
    $("frame").checked=o.frame;$("quick").checked=o.quick;
    skipNote();
  }
  function skipNote(){
    $("chanceNote").textContent=$("quick").checked?($("chance").value+"% chance of a 2–5 second wait"):"Only use the interval above";
  }
  function read() {
    const min=Number($("min").value),max=Number($("max").value),chance=Number($("chance").value);
    if(![min,max].every(Number.isInteger)||min<1||max>3600||min>max){
      status("Use 1–3600 seconds, with the shorter wait first.",true);return null;
    }
    if(!Number.isInteger(chance)||chance<1||chance>50){
      status("Choose a quick skip chance between 1% and 50%.",true);return null;
    }
    return C.normalize({min,max,chance,quick:$("quick").checked,up:$("direction").value==="up",
      distance:Number($("distance").value),mode:$("mode").value,frame:$("frame").checked});
  }
  function display(s) {
    state=s;
    $("phase").textContent=({empty:"This tab",drawing:"Selecting",ready:"Ready",running:"Running",paused:"Paused"})[s.phase];
    $("phase").classList.toggle("live",s.phase==="running");
    $("areaTitle").textContent=s.selected?"Area selected":"Scroll area";
    $("areaNote").textContent=s.selected?s.dimensions+" · "+s.kind:"Draw a box over the feed.";
    $("pick").textContent=s.selected?"Redraw":"Select area";
    $("pick").disabled=s.phase==="drawing";
    $("stop").disabled=!s.selected&&s.phase!=="drawing";
    $("toggle").disabled=!s.selected||s.phase==="drawing";
    $("test").disabled=$("toggle").disabled||s.phase==="running";
    $("toggle").textContent=s.phase==="running"?"Pause":s.phase==="paused"?"Resume scrolling":"Start scrolling";
    status(s.phase==="drawing"?"Finish the selection on the page or press Esc.":s.selected?
      (s.count+" scrolls sent. Timer waits while this popup is open."):"Select an area, then press Test on the page.");
  }
  function unavailable(){
    enabled=false;
    $("phase").textContent="Unavailable";
    $("settings").disabled=true;
    for(const id of ["pick","test","stop","toggle"])$(id).disabled=true;
    status("Open a normal web page and try again. Chrome blocks extensions on some pages.",true);
  }
  function send(command,settings){
    return chrome.tabs.sendMessage(tab.id,{channel:"scrollbox-v1",command,settings},{frameId:0});
  }
  async function save(settings){
    await chrome.storage.local.set({settings});
    display(await send("config",settings));
  }
  $("settings").addEventListener("input",e=>{
    if(!enabled)return;
    skipNote();
    const o=read();if(!o)return;
    changing=changing.then(()=>save(o)).catch(unavailable);
  });
  for(const cmd of ["pick","test","toggle","stop"])$(cmd).addEventListener("click",async()=>{
    if(!enabled)return;
    try{
      await changing;
      if(cmd==="stop"){display(await send(cmd));return;}
      const o=read();if(!o)return;
      display(await send(cmd,o));
      window.close();
    }catch{unavailable();}
  });
  async function open() {
    try {
      [tab]=await chrome.tabs.query({active:true,currentWindow:true});
      if(tab?.id==null)throw new Error("No active tab.");
      const {settings}=await chrome.storage.local.get("settings");
      await chrome.scripting.executeScript({target:{tabId:tab.id},files:["core.js","content.js"]});
      let s=await send("status");
      if(!s.selected&&s.phase==="empty")s=await send("config",C.normalize(settings));
      fill(s.settings);display(s);
      $("settings").disabled=false;enabled=true;
    }catch{unavailable();}
    try {
      for(const cmd of await chrome.commands.getAll()) {
        const el=$(cmd.name+"Key");if(el)el.textContent=cmd.shortcut||"Unassigned";
      }
    }catch{}
  }
  open();
})();
