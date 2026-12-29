// Commands are scoped to the active tab. No persistent site access.
chrome.commands.onCommand.addListener(async (command, tab) => {
  if(!["pick","toggle","stop"].includes(command))return;
  try {
    const id=tab?.id ?? (await chrome.tabs.query({active:true,currentWindow:true}))[0]?.id;
    if(id==null)return;
    const message={channel:"scrollbox-v1",command};
    try { await chrome.tabs.sendMessage(id,message,{frameId:0}); return; }
    catch { if(command==="stop")return; }
    await chrome.scripting.executeScript({target:{tabId:id},files:["core.js","content.js"]});
    const {settings}=await chrome.storage.local.get("settings");
    await chrome.tabs.sendMessage(id,{...message, settings:settings||{}},{frameId:0});
  } catch { /* Chrome's internal pages and other protected URLs do not accept scripts. */ }
});
