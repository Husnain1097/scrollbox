// Local timing and scrolling primitives shared by the popup and the selected tab.
(() => {
  if (globalThis.ScrollboxCore) return;
  const defaults = Object.freeze({
    min:30, max:45, quick:true, chance:12, up:false, mode:"auto", distance:100, frame:true
  });
  function normalize(value) {
    const o = {...defaults, ...value};
    const int = (v, lo, hi, fallback) => Number.isInteger(v) && v>=lo && v<=hi ? v : fallback;
    const min = int(o.min,1,3600,30);
    return {
      min, max:Math.max(min,int(o.max,1,3600,45)),
      quick:o.quick !== false, chance:int(o.chance,1,50,12), up:o.up===true,
      mode:["auto","panel","wheel"].includes(o.mode) ? o.mode : "auto",
      distance:[25,50,75,100].includes(o.distance) ? o.distance : 100,
      frame:o.frame!==false
    };
  }
  function plan(o,previous,rand=Math.random) {
    const short=!!(o.quick && previous && !previous.short && rand()*100<o.chance);
    const low=short?2:o.min, high=short?5:o.max;
    return {short,ms:Math.round(1000*(low+rand()*(high-low)))};
  }
  function advance(remain,dt,waiting) {
    return waiting || dt<=0 || dt>1000 ? remain : Math.max(0,remain-dt);
  }
  const mid = box=>({x:Math.round(box.left+box.width/2),y:Math.round(box.top+box.height/2)});
  const rect = (a,b)=>({left:Math.min(a.x,b.x),top:Math.min(a.y,b.y),width:Math.abs(a.x-b.x),height:Math.abs(a.y-b.y)});
  function surface(hit,root,mode,style=getComputedStyle) {
    if (!hit || hit.tagName==="IFRAME" || hit.tagName==="FRAME") return null;
    let hidden=null;
    for(let n=hit;n && n!==root;n=n.parentElement || n.getRootNode?.().host){
      if(n.clientHeight<24 || n.scrollHeight<=n.clientHeight+2)continue;
      const y=style(n).overflowY;
      if(/^(auto|scroll|overlay)$/.test(y)) return n;
      if(y==="hidden" && !hidden)hidden=n;
    }
    if(mode==="panel" && hidden) return hidden;
    return root && root.scrollHeight>root.clientHeight+2 ? root : null;
  }
  // Use CSS snap positions when cards expose them. No video text, identifiers or media data.
  function distance(el,hit,o,style=getComputedStyle) {
    const sign=o.up?-1:1;
    const size=el.clientHeight;
    const ordinary=sign*Math.max(1,Math.round(size*o.distance/100));
    if(o.distance!==100 || !/^(y|both|block)\b/.test(style(el).scrollSnapType))return ordinary;
    for(let n=hit;n && n!==el;n=n.parentElement) {
      if(!n.parentElement) break;
      if(!/^(start|center|end)\b/.test(style(n).scrollSnapAlign))continue;
      const r=n.getBoundingClientRect();
      let next=o.up?n.previousElementSibling:n.nextElementSibling;
      for(let i=0;i<6 && next;i++,next=o.up?next.previousElementSibling:next.nextElementSibling){
        if(!/^(start|center|end)\b/.test(style(next).scrollSnapAlign))continue;
        const b=next.getBoundingClientRect();
        const gap=b.top-r.top;
        if(gap*sign>4 && Math.abs(gap)<size*2.2)return Math.round(gap);
      }
      if(r.height>size*.5 && r.height<size*1.5)return sign*Math.round(r.height);
    }
    return ordinary;
  }
  globalThis.ScrollboxCore=Object.freeze({defaults,normalize,plan,advance,mid,rect,surface,distance});
})();
