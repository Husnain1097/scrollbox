// Runs in Chrome's isolated world in the top frame of a tab the user activated.
(() => {
  if (globalThis.__scrollboxActive) return;
  const C=globalThis.ScrollboxCore, channel="scrollbox-v1";
  let opts=C.normalize(), box=null, panel=null, phase="empty", plan=null, remaining=0;
  let last=0, timer=0, stableSince=0, hold="", count=0, host, root, frame, bar, mask, label, toggle, test;
  let drawing=null, toast="", toastUntil=0, pending=0, resetNotice=0, previous="empty", scope;
  let lastAction=-1000;
  const css=[
    "*{box-sizing:border-box;font:13px/1.25 system-ui,'Segoe UI',sans-serif;color:#f4f8fc;letter-spacing:normal;text-align:left}",
    "[hidden]{display:none!important}",
    ".frame{position:absolute;pointer-events:none;border:1.5px solid #61efc7;border-radius:8px;box-shadow:0 0 0 1px #00171255 inset}",
    ".frame.busy{border-color:#ffcd7a}.frame.draw{background:#59f1bf17;box-shadow:0 0 0 9999px #05131f90}",
    ".mask{position:absolute;inset:0;pointer-events:auto;cursor:crosshair;user-select:none;touch-action:none;background:#0b142669}",
    ".bar{position:absolute;display:flex;align-items:center;max-width:calc(100vw - 12px);padding:4px;gap:3px;border-radius:11px;border:1px solid #394852;background:#12191ff7;box-shadow:0 5px 20px #0003;pointer-events:auto;user-select:none;white-space:nowrap}",
    ".bar.picking{left:50%!important;top:18px!important;transform:translateX(-50%);padding:10px 13px;pointer-events:none}",
    ".label{display:flex;align-items:center;gap:7px;font-weight:600;overflow:hidden;padding:0 7px;min-width:24px;max-width:min(320px,calc(100vw - 190px));text-overflow:ellipsis;white-space:nowrap}",
    ".picking .label{max-width:calc(100vw - 36px)}.label:before{content:'';background:#65efc6;width:7px;height:7px;flex:none;border-radius:50%}.busy .label:before{background:#ffca78}",
    "button{cursor:pointer;padding:7px 9px;border:0;border-radius:7px;background:#25313b;font-size:12px;font-weight:600;color:white;white-space:nowrap;outline-offset:1px}",
    "button:hover{filter:brightness(1.18)}button:focus-visible{outline:2px solid white}button:disabled{opacity:.42;cursor:default}.primary{background:#67f0c8;color:#102a23}.close{font-size:18px;line-height:15px;padding:7px 8px;background:transparent}",
    ".picking button{display:none}.bar.compact:not(:hover):not(:focus-within) .extra{display:none}.bar.compact:not(:hover):not(:focus-within) .label{max-width:min(310px,calc(100vw - 120px))}",
    "@media(max-width:375px){.extra{display:none}.label{max-width:calc(100vw - 120px)}}"
  ].join("\n");
  function create(tag,cls,parent,text) {
    const el=document.createElement(tag); el.className=cls;
    if(text)el.textContent=text;
    parent.append(el);return el;
  }
  function ensureUI(){
    if(host?.isConnected)return;
    host=document.createElement("div");
    host.setAttribute("data-scrollbox-ui","");
    host.style.cssText="all:initial;pointer-events:none!important;position:fixed!important;inset:0!important;display:block!important;width:100vw!important;height:100vh!important;z-index:2147483647!important;contain:layout style!important;direction:ltr!important;color-scheme:dark!important";
    root=host.attachShadow({mode:"closed"});
    document.documentElement.append(host);
    const sheet=new CSSStyleSheet();sheet.replaceSync(css);root.adoptedStyleSheets=[sheet];
    mask=create("div","mask",root);mask.hidden=true;
    frame=create("div","frame",root);frame.hidden=true;
    bar=create("div","bar",root);bar.setAttribute("role","toolbar");bar.setAttribute("aria-label","Scrollbox");
    label=create("span","label",bar);
    function button(cls,text,title,fn) {
      const b=create("button",cls,bar,text);
      b.type="button";b.title=title;b.setAttribute("aria-label",title);
      b.addEventListener("click",e=>{e.stopPropagation();if(e.isTrusted)fn();});
      return b;
    }
    toggle=button("primary","Start","Start or pause",startPause);
    test=button("extra","Test","Scroll once",testOnce);
    button("extra","Redraw","Redraw area",pick);
    button("close","×","Stop and remove area",stop);
    for (const type of ["pointerdown","pointerup","mousedown","mouseup","dblclick","contextmenu"]) {
      bar.addEventListener(type,e=>e.stopPropagation());
    }
    mask.addEventListener("pointerdown",begin);
    mask.addEventListener("pointermove",move);
    mask.addEventListener("pointerup",finish);
    mask.addEventListener("pointercancel",cancel);
    mask.addEventListener("contextmenu",e=>{e.preventDefault();cancel();});
    mask.addEventListener("wheel",e=>{e.preventDefault();e.stopPropagation();},{passive:false});
    mask.addEventListener("click",e=>{e.preventDefault();e.stopPropagation();});
    scope?.abort();scope=new AbortController();
    const signal=scope.signal;
    window.addEventListener("keydown",e=>{
      if(phase==="drawing" && e.key==="Escape"){
        e.preventDefault();e.stopPropagation();cancel();
      }
    },{capture:true,signal});
    window.addEventListener("pagehide",stop,{signal});
    document.addEventListener("visibilitychange",resetFocus,{signal});
    window.addEventListener("focus",resetFocus,{signal});
    window.addEventListener("blur",resetFocus,{signal});
    window.addEventListener("resize",resize,{signal});
  }
  function resetFocus(){last=performance.now();stableSince=0;}
  function showBox(b) {
    if(!b){frame.hidden=true;return;}
    frame.hidden=false;
    Object.assign(frame.style,{left:b.left+"px",top:b.top+"px",width:b.width+"px",height:b.height+"px"});
  }
  function positionBar(){
    if(!box||phase==="drawing")return;
    // Keep the small toolbar out of the middle of the selected panel.
    const width=bar.offsetWidth, height=bar.offsetHeight;
    const left=Math.max(6,Math.min(innerWidth-width-6,box.left+7));
    const top=box.top>=height+15 ? box.top-height-7 :
      (innerHeight-box.top-box.height>height+15 ? box.top+box.height+7 : box.top+7);
    bar.style.left=left+"px";bar.style.top=Math.max(5,Math.min(top,innerHeight-height-5))+"px";
  }
  function render(){
    if(!host || phase==="drawing")return;
    const running=phase==="running";
    bar.classList.toggle("compact",running);
    const busy=!!hold;
    bar.classList.toggle("busy",busy);frame.classList.toggle("busy",busy);
    const word=running?"Pause":phase==="paused"?"Resume":"Start";
    if(toggle.textContent!==word) toggle.textContent=word;
    test.disabled=running;
    const text=hold || (performance.now()<toastUntil && toast) ||
      (running ? (plan?.short?"Skip in ":"")+Math.ceil(remaining/1000)+"s" : phase==="paused"?"Paused":"Ready");
    if(label.textContent!==text){label.textContent=text;label.title=text;}
    showBox(opts.frame || !running ? box : null);
    positionBar();
  }
  function notice(text,ms=2200){
    toast=text;toastUntil=performance.now()+ms;
    clearTimeout(resetNotice);resetNotice=setTimeout(render,ms+40);
    render();
  }
  function clearTimers(){
    clearInterval(timer);clearTimeout(pending);clearTimeout(resetNotice);timer=0;pending=0;
  }
  function stop(){
    clearTimers();scope?.abort();scope=null;
    host?.remove();host=root=frame=bar=mask=label=toggle=test=null;
    box=panel=plan=drawing=null;remaining=count=0;phase="empty";hold=toast="";toastUntil=0;
  }
  function resize(){
    if(phase==="drawing"){
      drawing=null;showBox(null);mask.style.background="";
      label.textContent="Drag over the feed   ·   Esc to cancel";return;
    }
    if(!box)return;
    const sx=innerWidth/box.vw,sy=innerHeight/box.vh;
    if(!isFinite(sx+sy)||sx<=0||sy<=0)return;
    box={left:box.left*sx,top:box.top*sy,width:box.width*sx,height:box.height*sy,vw:innerWidth,vh:innerHeight};
    resetFocus();render();
  }
  function pick(){
    if(phase==="drawing")return;
    clearTimers();
    previous=phase==="running"?"paused":phase;
    phase="drawing";drawing=null;hold=toast="";toastUntil=0;
    ensureUI();
    bar.className="bar picking";
    label.textContent="Drag over the feed   ·   Esc to cancel";
    frame.className="frame draw";frame.hidden=true;
    mask.style.background="";mask.hidden=false;
  }
  function cancel(){
    if(phase!=="drawing")return;
    if(!box){stop();return;}
    drawing=null;mask.hidden=true;frame.className="frame";bar.className="bar";
    phase=previous;render();
  }
  const point=e=>({x:Math.max(0,Math.min(innerWidth,e.clientX)),y:Math.max(0,Math.min(innerHeight,e.clientY))});
  function begin(e){
    if(e.button!==0 || !e.isPrimary)return;
    e.preventDefault();e.stopPropagation();drawing=point(e);
    mask.setPointerCapture(e.pointerId);mask.style.background="transparent";showBox(null);
  }
  function move(e){
    if(!drawing||!e.isPrimary)return;
    const b=C.rect(drawing,point(e));showBox(b);label.textContent=Math.round(b.width)+" × "+Math.round(b.height)+" px";
  }
  function beneath(b){
    const p=C.mid(b);
    const el=document.elementFromPoint(p.x,p.y);
    if(!el || el===host || /^(IFRAME|FRAME)$/.test(el.tagName))return null;
    return el;
  }
  function finish(e){
    if(!drawing||!e.isPrimary||e.button!==0)return;
    e.preventDefault();e.stopPropagation();
    const b=C.rect(drawing,point(e));drawing=null;
    if(b.width<52 || b.height<52){
      showBox(null);mask.style.background="";label.textContent="Draw a larger box   ·   At least 52 × 52 px";return;
    }
    mask.hidden=true;
    const hit=beneath(b);
    if(!hit){
      showBox(null);mask.hidden=false;mask.style.background="";
      label.textContent="Select the main page outside embedded frames";return;
    }
    box={...b,vw:innerWidth,vh:innerHeight};
    panel=C.surface(hit,document.scrollingElement,opts.mode);
    plan=null;remaining=count=0;phase="ready";lastAction=-1000;
    frame.className="frame";bar.className="bar";render();
  }
  function blocked(){
    if(document.hidden||!document.hasFocus())return "Waiting for tab";
    const a=document.activeElement;
    if(a && (a.isContentEditable || /^(INPUT|TEXTAREA|SELECT|IFRAME)$/.test(a.tagName)))return "Finish typing";
    if(document.querySelector("dialog[open], [aria-modal='true']:not([aria-hidden='true'])")?.getClientRects().length)
      return "Close dialog";
    if(!box||!host?.isConnected)return "Redraw area";
    const hit=beneath(box);
    if(!hit)return "Area covered";
    if(hit.closest("input, textarea, select, [contenteditable=true]"))return "Area covered";
    if(panel && (!panel.isConnected || !panel.contains(hit)))return "Panel changed · Redraw";
    const current=C.surface(hit,document.scrollingElement,opts.mode);
    if(current!==panel)return "Panel changed · Redraw";
    return "";
  }
  function send(){
    const now=performance.now();
    if(now-lastAction<550)return "Wait a moment";
    const reason=blocked();
    if(reason)return reason;
    const hit=beneath(box);
    if(!hit)return "Redraw area";
    if(opts.mode==="wheel" || (!panel && opts.mode==="auto")){
      const p=C.mid(box);
      hit.dispatchEvent(new WheelEvent("wheel",{
        clientX:p.x,clientY:p.y,deltaY:(opts.up?-1:1)*120*opts.distance/100,
        deltaMode:0,bubbles:true,composed:true,cancelable:true,view:window
      }));
    } else {
      if(!panel)return "No scroll panel · Try Wheel";
      const delta=C.distance(panel,hit,opts);
      if((delta<0 && panel.scrollTop<=1)||(delta>0 && panel.scrollTop+panel.clientHeight>=panel.scrollHeight-1))
        return "End of panel";
      panel.scrollBy({top:delta,behavior:matchMedia("(prefers-reduced-motion: reduce)").matches?"instant":"smooth"});
    }
    lastAction=now;count++;
    return "";
  }
  function tick(){
    if(phase!=="running")return;
    if(!chrome.runtime?.id||!host?.isConnected){stop();return;}
    const now=performance.now(),dt=now-last;last=now;
    hold=blocked();
    if(hold){stableSince=0;render();return;}
    if(!stableSince)stableSince=now;
    remaining=C.advance(remaining,dt,now-stableSince<400);
    if(remaining<=0){
      const issue=send();
      if(issue){pause();notice(issue,5000);return;}
      plan=C.plan(opts,plan);remaining=plan.ms;
    }
    render();
  }
  function pause(){
    clearInterval(timer);timer=0;phase="paused";hold="";render();
  }
  function startPause(){
    if(phase==="drawing")return;
    if(!box){pick();return;}
    if(phase==="running"){pause();return;}
    clearTimeout(pending);pending=0;
    if(remaining<=0){plan=C.plan(opts,null);remaining=plan.ms;}
    toast="";phase="running";resetFocus();timer=setInterval(tick,160);tick();
  }
  function testOnce(){
    if(!box||phase==="drawing"||pending)return;
    if(phase==="running")pause();
    // Allow a Chrome popup to close and focus to return to the page before the test.
    pending=setTimeout(()=>{
      pending=0;
      if(!box||phase==="drawing")return;
      const result=send();
      notice(result || (opts.mode==="wheel"||!panel?"Wheel sent":"Test sent"),result?4300:1700);
    },260);
  }
  function configure(next){
    const n=C.normalize(next);
    const method=n.mode!==opts.mode;
    const changed=["min","max","quick","chance"].some(k=>n[k]!==opts[k]);
    opts=n;
    if(box && phase!=="drawing"){
      const hit=beneath(box);
      if(method&&hit)panel=C.surface(hit,document.scrollingElement,opts.mode);
      if(changed){plan=C.plan(opts,null);remaining=plan.ms;resetFocus();}
      render();
    }
  }
  chrome.runtime.onMessage.addListener((msg,sender,respond)=>{
    if(msg?.channel!==channel || sender.id!==chrome.runtime.id)return;
    if(msg.settings)configure(msg.settings);
    switch(msg.command){
      case "pick":pick();break;
      case "toggle":startPause();break;
      case "stop":stop();break;
      case "test":testOnce();break;
      case "config":case "status":break;
      default:return;
    }
    respond({phase,selected:!!box,dimensions:box?Math.round(box.width)+" × "+Math.round(box.height)+" px":"",
      count,kind:opts.mode==="wheel"||(!panel&&opts.mode==="auto")?"Wheel":"Panel",settings:opts});
  });
  globalThis.__scrollboxActive=true;
})();
